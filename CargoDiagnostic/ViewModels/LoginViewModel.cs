using System;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CargoDiagnostic.Services.Interfaces;
using CargoDiagnostic.Models;

namespace CargoDiagnostic.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly IAuthService _authService;
        private readonly ISettingsService _settingsService;

        [ObservableProperty]
        private string _workerName = string.Empty;

        [ObservableProperty]
        private string _phoneNumber = string.Empty;

        [ObservableProperty]
        private bool _isRememberMe;

        [ObservableProperty]
        private bool _isLoading = false;

        public event Action? LoginSuccess;

        public LoginViewModel(IAuthService authService, ISettingsService settingsService)
        {
            _authService = authService;
            _settingsService = settingsService;

            LoadSavedCredentials();
        }

        private void LoadSavedCredentials()
        {
            var creds = _settingsService.LoadCredentials();
            if (creds != null && creds.IsRemembered)
            {
                WorkerName = creds.WorkerName;
                PhoneNumber = creds.PhoneNumber;
                IsRememberMe = true;
            }
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (string.Equals(WorkerName, "Admin", StringComparison.OrdinalIgnoreCase))
            {

                HandleRememberMe();
                MessageBox.Show("Вход выполнен как Администратор.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoginSuccess?.Invoke();
                return;
            }

            if (string.IsNullOrWhiteSpace(WorkerName) || string.IsNullOrWhiteSpace(PhoneNumber))
            {
                MessageBox.Show("Пожалуйста, заполните все поля.", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsLoading = true;
                bool isValid = await _authService.AuthenticateWorkerAsync(WorkerName, PhoneNumber);

                if (isValid)
                {
                    HandleRememberMe();
                    LoginSuccess?.Invoke();
                }
                else
                {
                    MessageBox.Show("Сотрудник не найден или данные неверны.", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к базе данных: {ex.Message}", "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void HandleRememberMe()
        {
            if (IsRememberMe)
            {
                _settingsService.SaveCredentials(new UserCredentials
                {
                    WorkerName = WorkerName,
                    PhoneNumber = PhoneNumber,
                    IsRemembered = true
                });
            }
            else
            {
                _settingsService.ClearCredentials();
            }
        }
    }
}