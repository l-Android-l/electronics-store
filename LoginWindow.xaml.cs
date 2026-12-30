using System;
using System.Windows;
using System.Windows.Input;

namespace ElectroShop
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                LoginBox.Focus();
                ThemeIcon.Text = ThemeManager.Current == "dark" ? "\uE706" : "\uE708";
                try
                {
                    var login = Environment.GetEnvironmentVariable("ELECTROSHOP_LOGIN");
                    var pass = Environment.GetEnvironmentVariable("ELECTROSHOP_PASSWORD");
                    if (!string.IsNullOrEmpty(login)) LoginBox.Text = login;
                    if (!string.IsNullOrEmpty(pass)) PassBox.Password = pass;
                }
                catch { }
            };
        }

        private void Theme_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.Toggle();
            ThemeIcon.Text = ThemeManager.Current == "dark" ? "\uE706" : "\uE708";
        }

        private void Field_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Login_Click(sender, e);
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            ErrorPanel.Visibility = Visibility.Collapsed;
            var login = (LoginBox.Text ?? "").Trim();
            var pass = PassBox.Password ?? "";
            if (login.Length == 0 || pass.Length == 0)
            {
                ShowError("Введите логин и пароль.");
                return;
            }
            try
            {
                var user = ShopService.Authenticate(login, pass);
                if (user == null)
                {
                    ShowError("Неверный логин или пароль. Проверьте раскладку и Caps Lock.");
                    PassBox.SelectAll();
                    PassBox.Focus();
                    return;
                }
                AppSession.CurrentUser = user;
                AppSession.ClearCart();
                Audit.Write("Вход в систему", user.IsEmployee ? "Сотрудник" : "Клиент", login + " вошёл(ла) в систему");
                var main = new MainWindow();
                Application.Current.MainWindow = main;
                main.Show();
                Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось подключиться к базе данных: " + ex.Message);
            }
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            var w = new RegisterWindow { Owner = this };
            if (w.ShowDialog() == true)
            {
                LoginBox.Text = w.RegisteredLogin;
                PassBox.Focus();
                ErrorPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorPanel.Visibility = Visibility.Visible;
        }
    }
}
