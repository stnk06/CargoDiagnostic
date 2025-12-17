using System;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using Microsoft.Xaml.Behaviors;

namespace CargoDiagnostic.Helpers
{
    public class PlateInputBehavior : Behavior<TextBox>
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
            int caretIndex = textBox.CaretIndex;
            string text = textBox.Text;

            string cleanText = Regex.Replace(text.ToUpper(), "[^А-Я0-9A-Z]", "");

            if (cleanText.Length > 9)
            {
                cleanText = cleanText.Substring(0, 9);
            }

            if (text != cleanText)
            {
                textBox.TextChanged -= OnTextChanged;
                textBox.Text = cleanText;
                textBox.CaretIndex = Math.Min(caretIndex, textBox.Text.Length);
                textBox.TextChanged += OnTextChanged;
            }
        }
    }
}