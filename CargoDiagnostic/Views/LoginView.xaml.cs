using System.Windows;

namespace CargoDiagnostic.Views
{
    public partial class LoginView : Window
    {
        public LoginView(ViewModels.LoginViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void CloseApp_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}