using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using Microsoft.Xaml.Behaviors;

namespace CargoDiagnostic.Helpers
{
    public class VinInputBehavior : Behavior<TextBox>
    {
        private static readonly Dictionary<char, char> CyrillicToLatinMap = new()
        {
            {'А', 'A'}, {'В', 'B'}, {'Е', 'E'}, {'К', 'K'}, {'М', 'M'},
            {'Н', 'H'}, {'О', 'O'}, {'Р', 'P'}, {'С', 'C'}, {'Т', 'T'},
            {'У', 'Y'}, {'Х', 'X'}
        };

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

            var sb = new StringBuilder();
            foreach (char c in text.ToUpper())
            {
                if (CyrillicToLatinMap.ContainsKey(c))
                    sb.Append(CyrillicToLatinMap[c]);
                else
                    sb.Append(c);
            }
            string upperText = sb.ToString();

            string cleanText = Regex.Replace(upperText, "[^A-Z0-9]", "");

            if (cleanText.Length > 17)
            {
                cleanText = cleanText.Substring(0, 17);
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