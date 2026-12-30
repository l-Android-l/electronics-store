using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElectroShop
{
    /// <summary>Тематизированный диалог сообщений (информация, ошибка, подтверждение) в стиле приложения.</summary>
    public class MessageDialog : Window
    {
        private MessageDialog(Window owner, string title, string text, string okText, string cancelText, bool danger)
        {
            Title = string.IsNullOrWhiteSpace(title) ? "Магазин электротехники" : title;
            Width = 470;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            if (owner != null && owner.IsLoaded) Owner = owner;
            Background = Ui.Brush("SurfaceBrush");
            Foreground = Ui.Brush("TextBrush");
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 13;
            UseLayoutRounding = true;
            AutomationProperties.SetAutomationId(this, "MessageDialog");

            bool isQuestion = cancelText != null;
            string glyph = isQuestion ? "\uE897" : (danger ? "\uE783" : "\uE946");
            string bgKey = isQuestion ? "InfoSoftBrush" : (danger ? "DangerSoftBrush" : "AccentSoftBrush");
            string fgKey = isQuestion ? "InfoBrush" : (danger ? "DangerBrush" : "AccentBrush");

            var panel = new StackPanel { Margin = new Thickness(26, 22, 26, 20) };

            var head = new StackPanel { Orientation = Orientation.Horizontal };
            var badge = new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(10),
                Background = Ui.Brush(bgKey),
                Child = new TextBlock
                {
                    Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16,
                    Foreground = Ui.Brush(fgKey),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            };
            head.Children.Add(badge);
            head.Children.Add(new TextBlock
            {
                Text = Title, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Ui.Brush("TextBrush"),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
            panel.Children.Add(head);

            panel.Children.Add(new TextBlock
            {
                Text = text ?? "", FontSize = 13, Foreground = Ui.Brush("TextBrush"), LineHeight = 20,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0)
            });

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
            if (isQuestion)
            {
                var no = new Button
                {
                    Content = cancelText, Style = (Style)FindResource("SecondaryButton"),
                    MinWidth = 96, Height = 38, IsCancel = true, Margin = new Thickness(0, 0, 10, 0)
                };
                AutomationProperties.SetAutomationId(no, "DlgNo");
                no.Click += (s, e) => { DialogResult = false; };
                buttons.Children.Add(no);
            }
            Style okStyle = (Style)FindResource("PrimaryButton");
            var ok = new Button
            {
                Content = okText, Style = okStyle, MinWidth = 110, Height = 38,
                IsDefault = true, IsCancel = !isQuestion
            };
            if (danger && isQuestion)
            {
                ok.Background = Ui.Brush("DangerBrush");
                ok.BorderBrush = Ui.Brush("DangerBrush");
                ok.Foreground = Brushes.White;
            }
            AutomationProperties.SetAutomationId(ok, "DlgOk");
            ok.Click += (s, e) => { DialogResult = true; };
            buttons.Children.Add(ok);
            panel.Children.Add(buttons);

            Content = panel;
            Loaded += (s, e) => { try { ok.Focus(); } catch { } };
        }

        private static bool? Run(Window owner, string title, string text, string okText, string cancelText, bool danger)
        {
            var app = Application.Current;
            if (app == null || app.Dispatcher == null) return null;
            var dlg = new MessageDialog(owner, title, text, okText, cancelText, danger);
            return dlg.ShowDialog();
        }

        public static bool Confirm(Window owner, string text, string title = "Подтверждение")
        {
            bool danger = !string.IsNullOrEmpty(title) &&
                (title.IndexOf("Удал", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 title.IndexOf("Отмен", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 title.IndexOf("Очист", StringComparison.OrdinalIgnoreCase) >= 0);
            var r = Run(owner, title, text, "Да", "Нет", danger);
            return r.HasValue && r.Value;
        }

        public static void Info(Window owner, string text, string title = "Магазин электротехники")
        {
            Run(owner, title, text, "ОК", null, false);
        }

        public static void Error(Window owner, string text, string title = "Ошибка")
        {
            Run(owner, title, text, "ОК", null, true);
        }
    }
}
