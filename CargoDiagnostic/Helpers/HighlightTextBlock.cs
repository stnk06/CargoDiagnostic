using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace CargoDiagnostic.Helpers
{

    public class HighlightTextBlock : TextBlock
    {
        public string HighlightText
        {
            get { return (string)GetValue(HighlightTextProperty); }
            set { SetValue(HighlightTextProperty, value); }
        }

        public static readonly DependencyProperty HighlightTextProperty =
            DependencyProperty.Register("HighlightText", typeof(string), typeof(HighlightTextBlock), new PropertyMetadata(string.Empty, OnHighlightTextChanged));

        public Brush HighlightBrush
        {
            get { return (Brush)GetValue(HighlightBrushProperty); }
            set { SetValue(HighlightBrushProperty, value); }
        }

        public static readonly DependencyProperty HighlightBrushProperty =
            DependencyProperty.Register("HighlightBrush", typeof(Brush), typeof(HighlightTextBlock), new PropertyMetadata(Brushes.Orange));

        private static void OnHighlightTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is HighlightTextBlock textBlock)
            {
                textBlock.UpdateHighlighting();
            }
        }

        public new string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public new static readonly DependencyProperty TextProperty =
            DependencyProperty.Register("Text", typeof(string), typeof(HighlightTextBlock), new PropertyMetadata(string.Empty, OnTextChanged));

        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is HighlightTextBlock textBlock)
            {
                textBlock.UpdateHighlighting();
            }
        }

        private void UpdateHighlighting()
        {
            Inlines.Clear();

            string text = Text;
            string highlight = HighlightText;

            if (string.IsNullOrEmpty(text))
                return;

            if (string.IsNullOrEmpty(highlight))
            {
                Inlines.Add(new Run(text));
                return;
            }

            int index = text.IndexOf(highlight, StringComparison.OrdinalIgnoreCase);

            if (index < 0)
            {
                Inlines.Add(new Run(text));
                return;
            }

            while (index >= 0 && index < text.Length)
            {
                if (index > 0)
                {
                    Inlines.Add(new Run(text.Substring(0, index)));
                    text = text.Substring(index);
                }

                var run = new Run(text.Substring(0, highlight.Length))
                {
                    Background = HighlightBrush,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold
                };
                Inlines.Add(run);

                text = text.Substring(highlight.Length);
                index = text.IndexOf(highlight, StringComparison.OrdinalIgnoreCase);
            }

            if (text.Length > 0)
            {
                Inlines.Add(new Run(text));
            }
        }
    }
}