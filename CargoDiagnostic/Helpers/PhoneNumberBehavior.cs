using System;
using System.Linq;
using System.Windows.Controls;
using Microsoft.Xaml.Behaviors;

namespace CargoDiagnostic.Helpers
{
    public class PhoneNumberBehavior : Behavior<TextBox>
    {
        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.TextChanged += OnTextChanged;
        }

        protected override void OnDetaching()
        {
            base.OnDetaching();
            AssociatedObject.TextChanged -= OnTextChanged;
        }

        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            var textBox = AssociatedObject;

            textBox.TextChanged -= OnTextChanged;

            string text = textBox.Text;

            string digits = new string(text.Where(char.IsDigit).ToArray());

            if (digits.Length > 0)
            {
                if (digits.StartsWith("7") || digits.StartsWith("8"))
                {
                    digits = digits.Substring(1);
                }
            }

            if (digits.Length > 10)
            {
                digits = digits.Substring(0, 10);
            }

            string formatted = "";

            if (digits.Length > 0 || text.StartsWith("+") || text.StartsWith("8"))
            {
                formatted = "+7(";

                if (digits.Length <= 3)
                {
                    formatted += digits;
                }
                else
                {
                    formatted += digits.Substring(0, 3) + ")";

                    if (digits.Length > 3)
                    {
                        formatted += digits.Substring(3);
                    }
                }
            }

            if (textBox.Text != formatted)
            {
                textBox.Text = formatted;
                textBox.CaretIndex = textBox.Text.Length;
            }

            textBox.TextChanged += OnTextChanged;
        }
    }
}