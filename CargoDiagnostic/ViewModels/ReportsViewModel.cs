using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using CargoDiagnostic.Services.Interfaces;
using CargoDiagnostic.Models;

namespace CargoDiagnostic.ViewModels
{
    public partial class ReportsViewModel : ObservableObject
    {
        private readonly IOrderService _orderService;
        private readonly IReportService _reportService;
        private readonly ILookupService _lookupService;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private DashboardStats? _stats;

        [ObservableProperty]
        private DateTime _startDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

        [ObservableProperty]
        private DateTime _endDate = DateTime.Now;

        [ObservableProperty]
        private ObservableCollection<KeyValuePair<string, int>> _statusChartData = new();

        [ObservableProperty]
        private ObservableCollection<MasterPerformanceStats> _masterStats = new();

        // Основная коллекция для графика или экспорта (плоская или агрегированная для обратной совместимости)
        [ObservableProperty]
        private ObservableCollection<BrandStats> _brandStats = new();

        // НОВЫЕ КОЛЛЕКЦИИ
        [ObservableProperty]
        private ObservableCollection<BrandStats> _carBrandStats = new();

        [ObservableProperty]
        private ObservableCollection<BrandStats> _trailerBrandStats = new();

        public ReportsViewModel(IOrderService orderService, IReportService reportService, ILookupService lookupService)
        {
            _orderService = orderService;
            _reportService = reportService;
            _lookupService = lookupService;

            LoadDashboardDataAsync();
        }

        [RelayCommand]
        private async Task LoadDashboardDataAsync()
        {
            IsBusy = true;
            try
            {
                var endDay = EndDate.Date.AddDays(1).AddTicks(-1);

                var dashboardTask = _orderService.GetDashboardStatsAsync(StartDate, endDay);
                var masterStatsTask = _orderService.GetMasterPerformanceStatsAsync(StartDate, endDay);
                var brandStatsTask = _orderService.GetBrandStatisticsAsync(StartDate, endDay);

                await Task.WhenAll(dashboardTask, masterStatsTask, brandStatsTask);

                Stats = dashboardTask.Result;
                MasterStats = new ObservableCollection<MasterPerformanceStats>(masterStatsTask.Result);

                // Обработка данных по брендам
                var rawBrandData = brandStatsTask.Result;

                // 1. Для совместимости с экспортом PDF (пока оставим сырые данные или можно агрегировать только по брендам)
                BrandStats = new ObservableCollection<BrandStats>(rawBrandData);

                // 2. Группировка для Автомобилей
                var cars = rawBrandData.Where(x => x.Category == "Автомобиль");
                var totalCars = cars.Sum(x => x.Count);

                var carGroups = cars.GroupBy(x => x.BrandName)
                                    .Select(g => new BrandStats
                                    {
                                        BrandName = g.Key,
                                        Category = "Автомобиль",
                                        Count = g.Sum(x => x.Count),
                                        Percentage = totalCars > 0 ? (double)g.Sum(x => x.Count) / totalCars * 100 : 0,
                                        Models = g.Select(m => new BrandModelStat { Name = m.ModelName, Count = m.Count }).OrderByDescending(m => m.Count).ToList()
                                    })
                                    .OrderByDescending(x => x.Count);

                CarBrandStats = new ObservableCollection<BrandStats>(carGroups);

                // 3. Группировка для Прицепов
                var trailers = rawBrandData.Where(x => x.Category == "Прицеп");
                var totalTrailers = trailers.Sum(x => x.Count);

                var trailerGroups = trailers.GroupBy(x => x.BrandName)
                                            .Select(g => new BrandStats
                                            {
                                                BrandName = g.Key,
                                                Category = "Прицеп",
                                                Count = g.Sum(x => x.Count),
                                                Percentage = totalTrailers > 0 ? (double)g.Sum(x => x.Count) / totalTrailers * 100 : 0,
                                                Models = g.Select(m => new BrandModelStat { Name = m.ModelName, Count = m.Count }).OrderByDescending(m => m.Count).ToList()
                                            })
                                            .OrderByDescending(x => x.Count);

                TrailerBrandStats = new ObservableCollection<BrandStats>(trailerGroups);


                StatusChartData.Clear();
                foreach (var item in Stats.OrdersByStatus)
                {
                    StatusChartData.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task ExportAllOrders()
        {
            await ExportAsync("Отчет_Заявки", async (path) =>
            {
                var orders = await _orderService.GetOrdersAsync();
                await _reportService.GenerateOrdersReportAsync(orders, path);
            });
        }

        [RelayCommand]
        private async Task ExportMastersReport()
        {
            await ExportAsync("Отчет_Персонал", async (path) =>
            {
                await _reportService.GenerateMasterReportAsync(MasterStats, path, StartDate, EndDate);
            });
        }


        [RelayCommand]
        private async Task ExportBrandsReport()
        {
            await ExportAsync("Отчет_Производители_Статистика", async (path) =>
            {
                // Для экспорта используем агрегированный список (Бренд - Категория - Кол-во)
                // Чтобы PDF сервис не сломался от дублей моделей
                var exportList = new List<BrandStats>();
                exportList.AddRange(CarBrandStats);
                exportList.AddRange(TrailerBrandStats);

                await _reportService.GenerateBrandReportAsync(exportList, path, StartDate, EndDate);
            });
        }

        private async Task ExportAsync(string fileNamePrefix, Func<string, Task> generateAction)
        {
            IsBusy = true;
            try
            {
                var dialog = new SaveFileDialog
                {
                    Filter = "PDF файлы (*.pdf)|*.pdf",
                    FileName = $"{fileNamePrefix}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                };

                if (dialog.ShowDialog() == true)
                {
                    await generateAction(dialog.FileName);

                    if (MessageBox.Show("Отчет успешно сформирован! Открыть файл?", "Экспорт завершен", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                    {
                        var p = new System.Diagnostics.Process();
                        p.StartInfo = new System.Diagnostics.ProcessStartInfo(dialog.FileName)
                        {
                            UseShellExecute = true
                        };
                        p.Start();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании отчета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}