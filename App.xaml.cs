using System;
using System.Windows;
using System.Windows.Threading;

namespace ElectroShop
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            ThemeManager.Apply(ThemeManager.Load());
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "electroshop-error.txt"), e.Exception.ToString()); } catch { }
            MessageBox.Show("Произошла ошибка:\n\n" + e.Exception.Message,
                "Магазин электротехники", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
