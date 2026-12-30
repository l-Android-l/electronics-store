using System;
using System.Linq;
using System.Windows;

namespace ElectroShop
{
    public partial class RegisterWindow : Window
    {
        public string RegisteredLogin { get; private set; }

        public RegisterWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => NameBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var errors = new System.Collections.Generic.List<string>();
            var name = (NameBox.Text ?? "").Trim();
            var login = (LoginBox.Text ?? "").Trim();
            if (name.Length < 3) errors.Add("Укажите ФИО (не менее 3 символов).");
            if (login.Length < 3) errors.Add("Логин должен содержать не менее 3 символов.");
            if ((PassBox.Password ?? "").Length < 6) errors.Add("Пароль должен содержать не менее 6 символов.");
            if (PassBox.Password != PassBox2.Password) errors.Add("Пароли не совпадают.");
            if (errors.Count == 0)
            {
                var exists = Convert.ToInt32(Db.Scalar("SELECT (SELECT COUNT(*) FROM dbo.Clients WHERE Login = @l) + (SELECT COUNT(*) FROM dbo.Employees WHERE Login = @l)", Db.P("l", login))) > 0;
                if (exists) errors.Add("Пользователь с таким логином уже существует.");
            }
            if (errors.Count > 0)
            {
                ErrorText.Text = string.Join(" ", errors);
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            try
            {
                var salt = Security.NewSalt();
                var hash = Security.Hash(PassBox.Password, salt);
                Db.Execute(@"INSERT INTO dbo.Clients (FullName, Login, PasswordHash, PasswordSalt, Phone, Email, Address, IsActive)
                             VALUES (@n, @l, @h, @s, @p, @e, @a, 1)",
                    Db.P("n", name), Db.P("l", login), Db.P("h", hash), Db.P("s", salt),
                    Db.P("p", (PhoneBox.Text ?? "").Trim()), Db.P("e", (EmailBox.Text ?? "").Trim()), Db.P("a", (AddressBox.Text ?? "").Trim()));
                Audit.Write("Регистрация клиента", "Клиент", "Зарегистрирован клиент " + name + " (" + login + ")");
                RegisteredLogin = login;
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось сохранить: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }
    }
}
