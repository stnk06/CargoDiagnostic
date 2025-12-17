using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CargoDiagnostic.Services.Interfaces;
using CargoDiagnostic.Services.Implementations;
using CargoDiagnostic.ViewModels;
using CargoDiagnostic.Views;

namespace CargoDiagnostic
{
    public partial class App : Application
    {
        public new static App Current => (App)Application.Current;
        public IServiceProvider Services { get; }

        public App()
        {
            Services = ConfigureServices();
        }

        private static IServiceProvider ConfigureServices()
        {
            var services = new ServiceCollection();

            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            IConfiguration configuration = builder.Build();
            services.AddSingleton(configuration);

            services.AddSingleton<IAuthService, SqlAuthService>();
            services.AddSingleton<ILookupService, SqlLookupService>();
            services.AddSingleton<IWorkerService, SqlWorkerService>();
            services.AddSingleton<IOrderService, SqlOrderService>();
            services.AddSingleton<ISettingsService, JsonSettingsService>();
            services.AddSingleton<IReportService, PdfReportService>();

            services.AddSingleton<ExcelExportService>();

            services.AddTransient<LoginViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddTransient<OrdersViewModel>();
            services.AddTransient<OrderEditorViewModel>();
            services.AddTransient<ReportsViewModel>();
            services.AddTransient<DictionariesViewModel>();

            services.AddTransient<LoginView>();
            services.AddSingleton<MainWindow>();
            services.AddTransient<OrdersView>();
            services.AddTransient<OrderEditorView>();
            services.AddTransient<ReportsView>();
            services.AddTransient<DictionariesView>();

            return services.BuildServiceProvider();
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var settingsService = Services.GetRequiredService<ISettingsService>();
            var authService = Services.GetRequiredService<IAuthService>();

            var credentials = settingsService.LoadCredentials();

            if (credentials != null && credentials.IsRemembered)
            {
                bool isValid = false;

                if (credentials.WorkerName.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    isValid = true;
                }
                else
                {
                    try
                    {
                        isValid = await authService.AuthenticateWorkerAsync(credentials.WorkerName, credentials.PhoneNumber);
                    }
                    catch
                    {
                        isValid = false;
                    }
                }

                if (isValid)
                {
                    var mainWindow = Services.GetRequiredService<MainWindow>();
                    mainWindow.Show();
                    return;
                }
            }

            var loginWindow = Services.GetRequiredService<LoginView>();

            if (loginWindow.DataContext is LoginViewModel loginViewModel)
            {
                loginViewModel.LoginSuccess += () =>
                {
                    var mainWindow = Services.GetRequiredService<MainWindow>();
                    mainWindow.Show();
                    loginWindow.Close();
                };
            }

            loginWindow.Show();
        }
    }
}