using System.Text.RegularExpressions;
using System.Windows.Controls;
using Microsoft.Xaml.Behaviors;

namespace CargoDiagnostic.Helpers
{
    public class LettersOnlyInputBehavior : Behavior<TextBox>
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

            string cleanText = Regex.Replace(text, @"[^a-zA-Zа-яА-ЯёЁ\-\s]", "");

            if (text != cleanText)
            {
                textBox.TextChanged -= OnTextChanged;
                textBox.Text = cleanText;
                textBox.CaretIndex = caretIndex > 0 ? caretIndex - 1 : 0;
                textBox.TextChanged += OnTextChanged;
            }
        }
    }
}