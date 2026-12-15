using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;

namespace Яковлев
{
    public static class DarkMessageBox
    {
        public enum MessageBoxButtons
        {
            OK,
            OKCancel,
            YesNo
        }

        public static void Show(string message, string title = "", MessageBoxButtons buttons = MessageBoxButtons.OK)
        {

            var contentStack = new StackPanel();

            contentStack.Children.Add(new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 300,
                Margin = new Thickness(10),
                Foreground = Brushes.White
            });

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 15, 0, 0)
            };

            switch (buttons)
            {
                case MessageBoxButtons.OK:
                    buttonPanel.Children.Add(CreateButton("OK", true));
                    break;
                case MessageBoxButtons.OKCancel:
                    buttonPanel.Children.Add(CreateButton("OK", true));
                    buttonPanel.Children.Add(CreateButton("Cancel", false));
                    break;
                case MessageBoxButtons.YesNo:
                    buttonPanel.Children.Add(CreateButton("Да", true));
                    buttonPanel.Children.Add(CreateButton("Нет", false));
                    break;
            }

            contentStack.Children.Add(buttonPanel);

            var window = new Window
            {
                Title = title,
                Content = contentStack,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                SizeToContent = SizeToContent.WidthAndHeight
            };

            var windowStyle = Application.Current.TryFindResource("DarkMessageBoxWindow") as Style;
            if (windowStyle != null)
            {
                window.Style = windowStyle;
            }

            window.ShowDialog();
        }

        private static Button CreateButton(string text, bool isDefault)
        {
            var button = new Button
            {
                Content = text,
                IsDefault = isDefault,
                IsCancel = !isDefault
            };

            var buttonStyle = Application.Current.TryFindResource("DarkMessageBoxButtonStyle") as Style;
            if (buttonStyle != null)
            {
                button.Style = buttonStyle;
            }

            button.Click += (sender, args) =>
            {
                Window.GetWindow((DependencyObject)sender)?.Close();
            };

            return button;
        }
    }
}
