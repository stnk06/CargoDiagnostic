using System;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;
using CargoDiagnostic.Views; 

namespace CargoDiagnostic.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IServiceProvider _serviceProvider;

        [ObservableProperty]
        private ObservableObject? _currentViewModel;

        [ObservableProperty]
        private string _pageTitle = "Главная";

        [ObservableProperty]
        private bool _isOrdersSelected = true;

        public MainViewModel(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            Navigate("Orders");
        }

        [RelayCommand]
        private void Navigate(string viewName)
        {
            switch (viewName)
            {
                case "Orders":
                    var ordersVm = _serviceProvider.GetRequiredService<OrdersViewModel>();
                    ordersVm.RequestCreateOrder += () => OpenEditor(null);
                    ordersVm.RequestEditOrder += (order) => OpenEditor(order.Id);
                    CurrentViewModel = ordersVm;
                    PageTitle = "Все заявки";
                    IsOrdersSelected = true;
                    break;

                case "Create":
                    OpenEditor(null);
                    break;

                case "Reports":
                    CurrentViewModel = _serviceProvider.GetRequiredService<ReportsViewModel>();
                    PageTitle = "Отчеты и статистика";
                    IsOrdersSelected = false;
                    break;

                case "Dictionaries":
                    CurrentViewModel = _serviceProvider.GetRequiredService<DictionariesViewModel>();
                    PageTitle = "Управление справочниками";
                    IsOrdersSelected = false;
                    break;
            }
        }

        private async void OpenEditor(int? orderId)
        {
            var editorVm = _serviceProvider.GetRequiredService<OrderEditorViewModel>();
            editorVm.RequestClose += () => Navigate("Orders");
            CurrentViewModel = editorVm;
            PageTitle = orderId.HasValue ? $"Редактирование заявки #{orderId}" : "Новая заявка";
            IsOrdersSelected = false;
            await editorVm.InitializeAsync(orderId);
        }

        [RelayCommand]
        private void OpenHelp()
        {
            var helpWindow = new HelpWindow();
            helpWindow.ShowDialog();
        }

        [RelayCommand]
        private void Logout()
        {
            var settings = _serviceProvider.GetRequiredService<ISettingsService>();
            settings.ClearCredentials();

            var currentPath = Environment.ProcessPath;
            if (currentPath != null)
            {
                System.Diagnostics.Process.Start(currentPath);
            }
            Application.Current.Shutdown();
        }

        [RelayCommand]
        private void Close()
        {
            Application.Current.Shutdown();
        }
    }
}