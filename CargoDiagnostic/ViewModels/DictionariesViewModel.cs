using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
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
    public partial class DictionariesViewModel : ObservableObject
    {
        private readonly ILookupService _lookupService;
        private readonly IWorkerService _workerService;
        private readonly ExcelExportService _excelExportService;

        [ObservableProperty] private ObservableCollection<Worker> _workers = new();
        [ObservableProperty] private ObservableCollection<Position> _positions = new();
        [ObservableProperty] private ObservableCollection<TypeCar> _carTypes = new();
        [ObservableProperty] private ObservableCollection<TypeTrailer> _trailerTypes = new();
        [ObservableProperty] private ObservableCollection<Car> _cars = new();
        [ObservableProperty] private ObservableCollection<Trailer> _trailers = new();
        [ObservableProperty] private ObservableCollection<Client> _clients = new();

        [ObservableProperty] private string _newWorkerFirstName = string.Empty;
        [ObservableProperty] private string _newWorkerLastName = string.Empty;
        [ObservableProperty] private string _newWorkerPhone = string.Empty; // Добавлено поле телефона сотрудника
        [ObservableProperty] private Position? _selectedNewWorkerPosition;
        [ObservableProperty] private bool _isWorkerEditing;
        private int? _editingWorkerId;

        [ObservableProperty] private string _newClientFirstName = string.Empty;
        [ObservableProperty] private string _newClientLastName = string.Empty;
        [ObservableProperty] private string _newClientPhone = string.Empty;
        [ObservableProperty] private bool _isClientEditing;
        private int? _editingClientId;

        [ObservableProperty] private string _newCarTypeTitle = string.Empty;
        [ObservableProperty] private bool _isCarTypeEditing;
        private int? _editingCarTypeId;

        [ObservableProperty] private string _newTrailerTypeTitle = string.Empty;
        [ObservableProperty] private bool _isTrailerTypeEditing;
        private int? _editingTrailerTypeId;

        [ObservableProperty] private string _newCarBrand = string.Empty;
        [ObservableProperty] private string _newCarModel = string.Empty;
        [ObservableProperty] private string _newCarYear = string.Empty;
        [ObservableProperty] private string _newCarVin = string.Empty;
        [ObservableProperty] private string _newCarNumPlate = string.Empty;
        [ObservableProperty] private TypeCar? _selectedNewCarType;
        [ObservableProperty] private bool _isCarEditing;
        private int? _editingCarId;

        [ObservableProperty] private string _newTrailerBrand = string.Empty;
        [ObservableProperty] private string _newTrailerModel = string.Empty;
        [ObservableProperty] private string _newTrailerVin = string.Empty;
        [ObservableProperty] private string _newTrailerNumPlate = string.Empty;
        [ObservableProperty] private TypeTrailer? _selectedNewTrailerType;
        [ObservableProperty] private bool _isTrailerEditing;
        private int? _editingTrailerId;

        public DictionariesViewModel(ILookupService lookupService, IWorkerService workerService, ExcelExportService excelExportService)
        {
            _lookupService = lookupService;
            _workerService = workerService;
            _excelExportService = excelExportService;
            LoadDataCommand.Execute(null);
        }

        [RelayCommand]
        private async Task LoadDataAsync()
        {
            try
            {
                var p = await _lookupService.GetPositionsAsync();
                Positions = new ObservableCollection<Position>(p);

                var w = await _workerService.GetWorkersAsync();
                Workers = new ObservableCollection<Worker>(w);

                var ct = await _lookupService.GetCarTypesAsync();
                CarTypes = new ObservableCollection<TypeCar>(ct);

                var tt = await _lookupService.GetTrailerTypesAsync();
                TrailerTypes = new ObservableCollection<TypeTrailer>(tt);

                var c = await _lookupService.GetExistingCarsAsync();
                Cars = new ObservableCollection<Car>(c);

                var t = await _lookupService.GetExistingTrailersAsync();
                Trailers = new ObservableCollection<Trailer>(t);

                var cl = await _lookupService.GetClientsAsync();
                Clients = new ObservableCollection<Client>(cl);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private SqlException? FindSqlException(Exception? ex)
        {
            if (ex == null) return null;
            if (ex is SqlException sqlEx) return sqlEx;
            return FindSqlException(ex.InnerException);
        }

        private void HandleDeleteException(Exception ex, string entityName)
        {
            if (ex is AggregateException agg) ex = agg.Flatten().InnerException ?? ex;
            var sqlEx = FindSqlException(ex);
            bool isForeignKeyError = sqlEx != null && (sqlEx.Number == 547 || sqlEx.Message.Contains("REFERENCE") || sqlEx.Message.Contains("constraint"));

            if (isForeignKeyError)
                MessageBox.Show($"СТОП! Невозможно удалить '{entityName}'. Эта запись используется в ЗАКАЗАХ.\nУдаление запрещено для сохранения истории.", "Блокировка", MessageBoxButton.OK, MessageBoxImage.Stop);
            else
                MessageBox.Show($"Не удалось удалить {entityName}. {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        [RelayCommand]
        private async Task ExportTable(string tableName)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx",
                FileName = $"{tableName}_{DateTime.Now:yyyyMMdd}.xlsx"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                switch (tableName)
                {
                    case "Сотрудники":
                        await _excelExportService.ExportToExcelAsync(Workers, dialog.FileName, new Dictionary<string, string> { { "LastName", "Фамилия" }, { "FirstName", "Имя" }, { "Phone", "Телефон" }, { "PositionTitle", "Должность" } });
                        break;
                    case "Клиенты":
                        await _excelExportService.ExportToExcelAsync(Clients, dialog.FileName, new Dictionary<string, string> { { "LastName", "Фамилия" }, { "FirstName", "Имя" }, { "Phone", "Телефон" } });
                        break;
                    case "Автомобили":
                        await _excelExportService.ExportToExcelAsync(Cars, dialog.FileName, new Dictionary<string, string> { { "Brand", "Марка" }, { "Model", "Модель" }, { "NumPlate", "Гос. номер" }, { "Vin", "VIN" }, { "Year", "Год" }, { "TypeCarTitle", "Тип кузова" } });
                        break;
                    case "Прицепы":
                        await _excelExportService.ExportToExcelAsync(Trailers, dialog.FileName, new Dictionary<string, string> { { "Brand", "Марка" }, { "Model", "Модель" }, { "NumPlate", "Гос. номер" }, { "Vin", "VIN" }, { "TypeTrailerTitle", "Тип прицепа" } });
                        break;
                    case "Типы кузовов":
                        await _excelExportService.ExportToExcelAsync(CarTypes, dialog.FileName, new Dictionary<string, string> { { "Title", "Название" } });
                        break;
                    case "Типы прицепов":
                        await _excelExportService.ExportToExcelAsync(TrailerTypes, dialog.FileName, new Dictionary<string, string> { { "Title", "Название" } });
                        break;
                }
                MessageBox.Show("Экспорт завершен!", "Успех");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}");
            }
        }


        [RelayCommand]
        private async Task SaveWorkerAsync()
        {
            if (string.IsNullOrWhiteSpace(NewWorkerFirstName) || string.IsNullOrWhiteSpace(NewWorkerLastName) || SelectedNewWorkerPosition == null)
            {
                MessageBox.Show("Заполните Имя, Фамилию и выберите Должность.");
                return;
            }
            try
            {
                if (IsWorkerEditing && _editingWorkerId.HasValue)
                {
                    // ИСПРАВЛЕНО: Сохранение телефона
                    await _workerService.UpdateWorkerAsync(new Worker { Id = _editingWorkerId.Value, FirstName = NewWorkerFirstName, LastName = NewWorkerLastName, Phone = NewWorkerPhone, PositionId = SelectedNewWorkerPosition.Id });
                }
                else
                {
                    // ИСПРАВЛЕНО: Сохранение телефона
                    await _workerService.AddWorkerAsync(new Worker { FirstName = NewWorkerFirstName, LastName = NewWorkerLastName, Phone = NewWorkerPhone, PositionId = SelectedNewWorkerPosition.Id });
                }
                CancelWorkerEdit();
                await LoadDataAsync();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        [RelayCommand]
        private void EditWorker(Worker worker)
        {
            if (worker == null) return;
            NewWorkerFirstName = worker.FirstName;
            NewWorkerLastName = worker.LastName;
            NewWorkerPhone = worker.Phone; // Загрузка телефона
            SelectedNewWorkerPosition = Positions.FirstOrDefault(p => p.Id == worker.PositionId);
            _editingWorkerId = worker.Id;
            IsWorkerEditing = true;
        }

        [RelayCommand]
        private void CancelWorkerEdit()
        {
            NewWorkerFirstName = ""; NewWorkerLastName = ""; NewWorkerPhone = ""; SelectedNewWorkerPosition = null;
            _editingWorkerId = null; IsWorkerEditing = false;
        }

        [RelayCommand]
        private async Task DeleteWorkerAsync(Worker worker)
        {
            if (MessageBox.Show($"Удалить сотрудника {worker.FullName}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { await _workerService.DeleteWorkerAsync(worker.Id); await LoadDataAsync(); }
                catch (Exception ex) { HandleDeleteException(ex, "сотрудника"); }
            }
        }

        [RelayCommand]
        private async Task SaveClientAsync()
        {
            if (string.IsNullOrWhiteSpace(NewClientFirstName) || string.IsNullOrWhiteSpace(NewClientLastName) || string.IsNullOrWhiteSpace(NewClientPhone))
            {
                MessageBox.Show("Заполните Имя, Фамилию и Телефон.");
                return;
            }
            try
            {
                var client = new Client
                {
                    FirstName = NewClientFirstName,
                    LastName = NewClientLastName,
                    Phone = NewClientPhone
                };

                if (IsClientEditing && _editingClientId.HasValue)
                {
                    client.Id = _editingClientId.Value;
                    await _lookupService.UpdateClientAsync(client);
                }
                else
                {
                    await _lookupService.AddClientAsync(client);
                }
                CancelClientEdit();
                await LoadDataAsync();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        [RelayCommand]
        private void EditClient(Client client)
        {
            if (client == null) return;
            NewClientFirstName = client.FirstName;
            NewClientLastName = client.LastName;
            NewClientPhone = client.Phone;
            _editingClientId = client.Id;
            IsClientEditing = true;
        }

        [RelayCommand]
        private void CancelClientEdit()
        {
            NewClientFirstName = ""; NewClientLastName = ""; NewClientPhone = "";
            _editingClientId = null; IsClientEditing = false;
        }

        [RelayCommand]
        private async Task DeleteClientAsync(Client client)
        {
            if (MessageBox.Show($"Удалить клиента {client.FullName}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { await _lookupService.DeleteClientAsync(client.Id); await LoadDataAsync(); }
                catch (Exception ex) { HandleDeleteException(ex, "клиента"); }
            }
        }

        [RelayCommand]
        private async Task SaveCarTypeAsync()
        {
            if (string.IsNullOrWhiteSpace(NewCarTypeTitle)) return;
            try
            {
                if (IsCarTypeEditing && _editingCarTypeId.HasValue)
                    await _lookupService.UpdateCarTypeAsync(new TypeCar { Id = _editingCarTypeId.Value, Title = NewCarTypeTitle });
                else
                    await _lookupService.AddCarTypeAsync(NewCarTypeTitle);
                CancelCarTypeEdit();
                await LoadDataAsync();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        [RelayCommand]
        private void EditCarType(TypeCar type)
        {
            if (type == null) return;
            NewCarTypeTitle = type.Title;
            _editingCarTypeId = type.Id;
            IsCarTypeEditing = true;
        }

        [RelayCommand]
        private void CancelCarTypeEdit()
        {
            NewCarTypeTitle = ""; _editingCarTypeId = null; IsCarTypeEditing = false;
        }

        [RelayCommand]
        private async Task DeleteCarTypeAsync(TypeCar item)
        {
            try
            {
                bool inUse = await _lookupService.IsCarTypeInUseAsync(item.Id);

                if (inUse)
                {
                    var result = MessageBox.Show(
                        $"ВНИМАНИЕ! Тип кузова '{item.Title}' используется у существующих автомобилей.\n\n" +
                        $"Вы хотите удалить этот тип И ВСЕ АВТОМОБИЛИ с этим типом кузова безвозвратно?\n" +
                        $"(Если автомобили участвовали в заказах, удаление будет заблокировано для сохранения истории)",
                        "ЖЕСТКОЕ УДАЛЕНИЕ",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        await _lookupService.DeleteCarTypeCascadeAsync(item.Id);
                        await LoadDataAsync();
                        MessageBox.Show("Тип кузова и связанные автомобили удалены.", "Успех");
                    }
                }
                else
                {
                    if (MessageBox.Show($"Удалить тип '{item.Title}'?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        await _lookupService.DeleteCarTypeAsync(item.Id);
                        await LoadDataAsync();
                    }
                }
            }
            catch (Exception ex) { HandleDeleteException(ex, "тип кузова и связанные авто"); }
        }

        [RelayCommand]
        private async Task SaveTrailerTypeAsync()
        {
            if (string.IsNullOrWhiteSpace(NewTrailerTypeTitle)) return;
            try
            {
                if (IsTrailerTypeEditing && _editingTrailerTypeId.HasValue)
                    await _lookupService.UpdateTrailerTypeAsync(new TypeTrailer { Id = _editingTrailerTypeId.Value, Title = NewTrailerTypeTitle });
                else
                    await _lookupService.AddTrailerTypeAsync(NewTrailerTypeTitle);
                CancelTrailerTypeEdit();
                await LoadDataAsync();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        [RelayCommand]
        private void EditTrailerType(TypeTrailer type)
        {
            if (type == null) return;
            NewTrailerTypeTitle = type.Title;
            _editingTrailerTypeId = type.Id;
            IsTrailerTypeEditing = true;
        }

        [RelayCommand]
        private void CancelTrailerTypeEdit()
        {
            NewTrailerTypeTitle = ""; _editingTrailerTypeId = null; IsTrailerTypeEditing = false;
        }

        [RelayCommand]
        private async Task DeleteTrailerTypeAsync(TypeTrailer item)
        {
            try
            {
                bool inUse = await _lookupService.IsTrailerTypeInUseAsync(item.Id);

                if (inUse)
                {
                    var result = MessageBox.Show(
                        $"ВНИМАНИЕ! Тип прицепа '{item.Title}' используется.\n\n" +
                        $"Вы хотите удалить этот тип И ВСЕ ПРИЦЕПЫ с этим типом безвозвратно?\n" +
                        $"(Если прицепы участвовали в заказах, удаление будет заблокировано)",
                        "ЖЕСТКОЕ УДАЛЕНИЕ",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        await _lookupService.DeleteTrailerTypeCascadeAsync(item.Id);
                        await LoadDataAsync();
                        MessageBox.Show("Тип прицепа и связанные прицепы удалены.", "Успех");
                    }
                }
                else
                {
                    if (MessageBox.Show($"Удалить тип '{item.Title}'?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        await _lookupService.DeleteTrailerTypeAsync(item.Id);
                        await LoadDataAsync();
                    }
                }
            }
            catch (Exception ex) { HandleDeleteException(ex, "тип прицепа"); }
        }

        [RelayCommand]
        private async Task SaveCarAsync()
        {
            if (SelectedNewCarType == null) return;
            if (!int.TryParse(NewCarYear, out int year)) return;
            if (string.IsNullOrWhiteSpace(NewCarVin) || NewCarVin.Length != 17)
            {
                MessageBox.Show("VIN автомобиля должен содержать ровно 17 символов.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var car = new Car { Brand = NewCarBrand, Model = NewCarModel, Year = year, Vin = NewCarVin, NumPlate = NewCarNumPlate, TypeCarId = SelectedNewCarType.Id };
                if (IsCarEditing && _editingCarId.HasValue)
                {
                    car.Id = _editingCarId.Value;
                    await _lookupService.UpdateCarAsync(car);
                }
                else await _lookupService.AddCarAsync(car);
                CancelCarEdit();
                await LoadDataAsync();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        [RelayCommand]
        private void EditCar(Car car)
        {
            if (car == null) return;
            NewCarBrand = car.Brand; NewCarModel = car.Model; NewCarYear = car.Year.ToString(); NewCarNumPlate = car.NumPlate; NewCarVin = car.Vin;
            SelectedNewCarType = CarTypes.FirstOrDefault(t => t.Id == car.TypeCarId);
            _editingCarId = car.Id; IsCarEditing = true;
        }

        [RelayCommand]
        private void CancelCarEdit()
        {
            NewCarBrand = ""; NewCarModel = ""; NewCarYear = ""; NewCarVin = ""; NewCarNumPlate = ""; SelectedNewCarType = null;
            _editingCarId = null; IsCarEditing = false;
        }

        [RelayCommand]
        private async Task DeleteCarAsync(Car car)
        {
            if (MessageBox.Show($"Удалить {car.NumPlate}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { await _lookupService.DeleteCarAsync(car.Id); await LoadDataAsync(); }
                catch (Exception ex) { HandleDeleteException(ex, "авто"); }
            }
        }

        [RelayCommand]
        private async Task SaveTrailerAsync()
        {
            if (SelectedNewTrailerType == null) return;
            if (string.IsNullOrWhiteSpace(NewTrailerVin) || NewTrailerVin.Length != 17)
            {
                MessageBox.Show("VIN прицепа должен содержать ровно 17 символов.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var trailer = new Trailer { Brand = NewTrailerBrand, Model = NewTrailerModel, Vin = NewTrailerVin, NumPlate = NewTrailerNumPlate, TypeTrailerId = SelectedNewTrailerType.Id };
                if (IsTrailerEditing && _editingTrailerId.HasValue)
                {
                    trailer.Id = _editingTrailerId.Value;
                    await _lookupService.UpdateTrailerAsync(trailer);
                }
                else await _lookupService.AddTrailerAsync(trailer);
                CancelTrailerEdit();
                await LoadDataAsync();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        [RelayCommand]
        private void EditTrailer(Trailer trailer)
        {
            if (trailer == null) return;
            NewTrailerBrand = trailer.Brand; NewTrailerModel = trailer.Model; NewTrailerNumPlate = trailer.NumPlate; NewTrailerVin = trailer.Vin;
            SelectedNewTrailerType = TrailerTypes.FirstOrDefault(t => t.Id == trailer.TypeTrailerId);
            _editingTrailerId = trailer.Id; IsTrailerEditing = true;
        }

        [RelayCommand]
        private void CancelTrailerEdit()
        {
            NewTrailerBrand = ""; NewTrailerModel = ""; NewTrailerVin = ""; NewTrailerNumPlate = ""; SelectedNewTrailerType = null;
            _editingTrailerId = null; IsTrailerEditing = false;
        }

        [RelayCommand]
        private async Task DeleteTrailerAsync(Trailer trailer)
        {
            if (MessageBox.Show($"Удалить?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { await _lookupService.DeleteTrailerAsync(trailer.Id); await LoadDataAsync(); }
                catch (Exception ex) { HandleDeleteException(ex, "прицеп"); }
            }
        }
    }
}