using System.Windows.Controls;
using System.Windows.Input;

namespace CargoDiagnostic.Views
{
    public partial class OrderEditorView : UserControl
    {
        public OrderEditorView()
        {
            InitializeComponent();
        }

        private void ComboBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ComboBox comboBox && !comboBox.IsDropDownOpen)
            {
                e.Handled = true;
            }
        }
    }
}