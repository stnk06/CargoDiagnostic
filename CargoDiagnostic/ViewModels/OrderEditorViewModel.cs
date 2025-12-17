using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;

namespace CargoDiagnostic.ViewModels
{
    public partial class OrderEditorViewModel : ObservableObject
    {
        private readonly IOrderService _orderService;
        private readonly ILookupService _lookupService;
        private readonly IWorkerService _workerService;

        [ObservableProperty]
        private Order _currentOrder = new();

        [ObservableProperty]
        private ObservableCollection<TypeCar> _carTypes = new();

        [ObservableProperty]
        private ObservableCollection<TypeTrailer> _trailerTypes = new();

        [ObservableProperty]
        private ObservableCollection<Worker> _workers = new();

        [ObservableProperty]
        private ObservableCollection<Status> _statuses = new();

        [ObservableProperty]
        private ObservableCollection<Car> _existingCars = new();

        [ObservableProperty]
        private ObservableCollection<Trailer> _existingTrailers = new();

        [ObservableProperty]
        private ObservableCollection<Client> _existingClients = new();

        [ObservableProperty]
        private string _pageTitle = "Новая заявка";

        [ObservableProperty]
        private bool _isBusy;

        public event Action? RequestClose;

        public OrderEditorViewModel(
            IOrderService orderService,
            ILookupService lookupService,
            IWorkerService workerService)
        {
            _orderService = orderService;
            _lookupService = lookupService;
            _workerService = workerService;
        }

        public async Task InitializeAsync(int? orderId = null)
        {
            IsBusy = true;
            try
            {
                var t1 = _lookupService.GetCarTypesAsync();
                var t2 = _lookupService.GetTrailerTypesAsync();
                var t3 = _workerService.GetWorkersAsync();
                var t4 = _lookupService.GetStatusesAsync();
                var t5 = _lookupService.GetExistingCarsAsync();
                var t6 = _lookupService.GetExistingTrailersAsync();
                var t7 = _lookupService.GetClientsAsync();

                await Task.WhenAll(t1, t2, t3, t4, t5, t6, t7);

                CarTypes = new ObservableCollection<TypeCar>(t1.Result);
                TrailerTypes = new ObservableCollection<TypeTrailer>(t2.Result);
                Workers = new ObservableCollection<Worker>(t3.Result);
                Statuses = new ObservableCollection<Status>(t4.Result);
                ExistingCars = new ObservableCollection<Car>(t5.Result);
                ExistingTrailers = new ObservableCollection<Trailer>(t6.Result);
                ExistingClients = new ObservableCollection<Client>(t7.Result);

                if (orderId.HasValue)
                {
                    PageTitle = $"Редактирование заявки #{orderId}";
                    var existingOrder = await _orderService.GetOrderByIdAsync(orderId.Value);
                    if (existingOrder != null)
                    {
                        CurrentOrder = existingOrder;
                    }
                    else
                    {
                        MessageBox.Show("Заказ не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        RequestClose?.Invoke();
                    }
                }
                else
                {
                    PageTitle = "Новая заявка";
                    CurrentOrder = new Order
                    {
                        DateOfCreation = DateTime.Now,
                        StatusId = 1
                    };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool ValidateOrder(out string errorMessage)
        {
            errorMessage = string.Empty;
            var errors = new System.Collections.Generic.List<string>();

            if (string.IsNullOrWhiteSpace(CurrentOrder.Car.Brand))
                errors.Add("- Не указана Марка автомобиля");

            if (string.IsNullOrWhiteSpace(CurrentOrder.Car.Vin))
                errors.Add("- Не указан VIN номер");
            else if (CurrentOrder.Car.Vin.Length != 17)
                errors.Add($"- VIN номер должен содержать ровно 17 символов (сейчас {CurrentOrder.Car.Vin.Length})");

            int currentYear = DateTime.Now.Year;
            if (CurrentOrder.Car.Year < 1900 || CurrentOrder.Car.Year > currentYear + 1)
                errors.Add($"- Некорректный год выпуска (1900-{currentYear + 1})");

            if (CurrentOrder.Car.TypeCarId == 0)
                errors.Add("- Не выбран тип кузова");

            if (string.IsNullOrWhiteSpace(CurrentOrder.Client.LastName))
                errors.Add("- Не указана Фамилия клиента");

            if (string.IsNullOrWhiteSpace(CurrentOrder.Client.Phone))
            {
                errors.Add("- Не указан Телефон клиента");
            }
            else
            {
                string digitsOnly = Regex.Replace(CurrentOrder.Client.Phone, @"[^\d]", "");
                if (digitsOnly.Length < 10)
                    errors.Add($"- Номер телефона слишком короткий.");
            }

            if (errors.Count > 0)
            {
                errorMessage = "Обнаружены ошибки заполнения:\n" + string.Join("\n", errors);
                return false;
            }

            return true;
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (IsBusy) return;
            if (!ValidateOrder(out string errorMsg))
            {
                MessageBox.Show(errorMsg, "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsBusy = true;
            try
            {
                if (CurrentOrder.Id == 0)
                {
                    CurrentOrder.DateOfCreation = DateTime.Now;
                    await _orderService.CreateOrderAsync(CurrentOrder);
                    MessageBox.Show("Заказ успешно создан!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    await _orderService.UpdateOrderAsync(CurrentOrder);
                    MessageBox.Show("Заказ обновлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                RequestClose?.Invoke();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void Cancel()
        {
            RequestClose?.Invoke();
        }

        [RelayCommand]
        private void SelectExistingCar(Car? car)
        {
            if (car == null) return;
            CurrentOrder.Car.Brand = car.Brand;
            CurrentOrder.Car.Model = car.Model;
            CurrentOrder.Car.Year = car.Year;
            CurrentOrder.Car.Vin = car.Vin;
            CurrentOrder.Car.NumPlate = car.NumPlate;
            CurrentOrder.Car.TypeCarId = car.TypeCarId;
        }

        [RelayCommand]
        private void SelectExistingTrailer(Trailer? trailer)
        {
            if (trailer == null) return;
            CurrentOrder.Trailer.Brand = trailer.Brand;
            CurrentOrder.Trailer.Model = trailer.Model;
            CurrentOrder.Trailer.Vin = trailer.Vin;
            CurrentOrder.Trailer.NumPlate = trailer.NumPlate;
            CurrentOrder.Trailer.TypeTrailerId = trailer.TypeTrailerId;
        }

        [RelayCommand]
        private void SelectExistingClient(Client? client)
        {
            if (client == null) return;
            CurrentOrder.Client.Id = client.Id;
            CurrentOrder.Client.FirstName = client.FirstName;
            CurrentOrder.Client.LastName = client.LastName;
            CurrentOrder.Client.Phone = client.Phone;
        }
    }
}