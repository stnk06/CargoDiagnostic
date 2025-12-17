using System.Windows;
using System.Windows.Input;
using MaterialDesignThemes.Wpf;

namespace CargoDiagnostic
{
    public partial class MainWindow : Window
    {
        public static readonly DependencyProperty MaximizeIconKindProperty =
            DependencyProperty.Register(nameof(MaximizeIconKind), typeof(PackIconKind), typeof(MainWindow), new PropertyMetadata(PackIconKind.WindowMaximize));

        public PackIconKind MaximizeIconKind
        {
            get => (PackIconKind)GetValue(MaximizeIconKindProperty);
            set => SetValue(MaximizeIconKindProperty, value);
        }

        public MainWindow(ViewModels.MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;

            this.StateChanged += MainWindow_StateChanged;
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                MaximizeIconKind = PackIconKind.WindowRestore;
                this.BorderThickness = new Thickness(7);
            }
            else
            {
                MaximizeIconKind = PackIconKind.WindowMaximize;
                this.BorderThickness = new Thickness(0);
            }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
                this.WindowState = WindowState.Normal;
            else
                this.WindowState = WindowState.Maximized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}