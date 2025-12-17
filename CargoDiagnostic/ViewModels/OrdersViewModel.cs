using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;
using CargoDiagnostic.Services.Implementations;

namespace CargoDiagnostic.ViewModels
{
    public partial class OrdersViewModel : ObservableObject
    {
        private readonly IOrderService _orderService;
        private readonly ILookupService _lookupService;
        private readonly IWorkerService _workerService;
        private readonly ExcelExportService _excelExportService;

        [ObservableProperty]
        private ObservableCollection<Order> _orders = new();

        [ObservableProperty]
        private ObservableCollection<Status> _filterStatuses = new();

        [ObservableProperty]
        private ObservableCollection<Worker> _filterMasters = new();

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private Status? _selectedFilterStatus;

        [ObservableProperty]
        private Worker? _selectedFilterMaster;

        [ObservableProperty]
        private bool _isLoading;

        public event Action? RequestCreateOrder;
        public event Action<Order>? RequestEditOrder;

        public OrdersViewModel(IOrderService orderService, ILookupService lookupService, IWorkerService workerService, ExcelExportService excelExportService)
        {
            _orderService = orderService;
            _lookupService = lookupService;
            _workerService = workerService;
            _excelExportService = excelExportService;

            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            IsLoading = true;
            try
            {
                var statuses = await _lookupService.GetStatusesAsync();
                FilterStatuses = new ObservableCollection<Status>(statuses);

                var masters = await _workerService.GetWorkersAsync();
                FilterMasters = new ObservableCollection<Worker>(masters);

                await LoadOrdersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        partial void OnSearchTextChanged(string value)
        {
        }

        partial void OnSelectedFilterStatusChanged(Status? value)
        {
            LoadOrdersCommand.Execute(null);
        }

        partial void OnSelectedFilterMasterChanged(Worker? value)
        {
            LoadOrdersCommand.Execute(null);
        }

        [RelayCommand]
        private async Task LoadOrdersAsync()
        {
            try
            {
                var list = await _orderService.GetOrdersAsync(
                    "",
                    SelectedFilterStatus?.Id,
                    SelectedFilterMaster?.Id
                );
                Orders = new ObservableCollection<Order>(list);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task ExportToExcel()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx", 
                FileName = $"Заявки_{DateTime.Now:yyyyMMdd}.xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {

                    var exportData = Orders.Select(o => new
                    {
                        o.Id,
                        Date = o.DateOfCreation, 
                        o.StatusTitle,
                        Car = $"{o.Car.Brand} {o.Car.Model} ({o.Car.NumPlate})",
                        Client = o.Client.FullName,
                        Worker = o.Worker?.FullName ?? "",
                        o.Comment
                    });

                    var exportMap = new Dictionary<string, string>
                    {
                        { "Id", "Номер" },
                        { "Date", "Дата" },
                        { "StatusTitle", "Статус" },
                        { "Car", "Автомобиль" },
                        { "Client", "Клиент" },
                        { "Worker", "Мастер" },
                        { "Comment", "Комментарий" }
                    };

                    await _excelExportService.ExportToExcelAsync(exportData, dialog.FileName, exportMap);
                    MessageBox.Show("Экспорт в Excel выполнен успешно!", "Успех");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка");
                }
            }
        }

        [RelayCommand]
        private void ClearFilters()
        {
            SearchText = string.Empty;
            SelectedFilterStatus = null;
            SelectedFilterMaster = null;
            LoadOrdersCommand.Execute(null);
        }

        [RelayCommand]
        private void CreateNew()
        {
            RequestCreateOrder?.Invoke();
        }

        [RelayCommand]
        private void EditOrder(Order order)
        {
            if (order != null)
                RequestEditOrder?.Invoke(order);
        }

        [RelayCommand]
        private async Task DeleteOrderAsync(Order order)
        {
            if (order == null) return;

            var result = MessageBox.Show($"Вы уверены, что хотите удалить заявку #{order.Id}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _orderService.DeleteOrderAsync(order.Id);
                    Orders.Remove(order);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        private async Task UpdateStatusAsync(Order order)
        {
            if (order == null) return;

            try
            {
                await _orderService.UpdateOrderStatusAsync(order.Id, order.StatusId);

                var statusObj = FilterStatuses.FirstOrDefault(s => s.Id == order.StatusId);
                if (statusObj != null)
                {
                    order.StatusTitle = statusObj.Title;
                }

                MessageBox.Show("Статус успешно обновлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось обновить статус: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}