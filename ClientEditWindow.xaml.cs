using System;
using System.Windows;

namespace ElectroShop
{
    public partial class ClientEditWindow : Window
    {
        private readonly int? _clientId;

        public ClientEditWindow(int? clientId)
        {
            InitializeComponent();
            _clientId = clientId;
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            if (_clientId.HasValue)
            {
                var c = ShopService.GetClient(_clientId.Value);
                if (c == null) { Ui.Error(this, "Клиент не найден."); Close(); return; }
                Title = "Редактирование клиента";
                TitleText.Text = "Редактирование клиента";
                SubtitleText.Text = "Измените данные или задайте новый пароль";
                PasswordLabel.Text = "НОВЫЙ ПАРОЛЬ (необязательно)";
                NameBox.Text = c.FullName;
                LoginBox.Text = c.Login;
                PhoneBox.Text = c.Phone;
                EmailBox.Text = c.Email;
                AddressBox.Text = c.Address;
                ActiveCheck.IsChecked = c.IsActive;
            }
            NameBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var errors = new System.Collections.Generic.List<string>();
            var name = (NameBox.Text ?? "").Trim();
            var login = (LoginBox.Text ?? "").Trim();
            var pass = PassBox.Password ?? "";
            if (name.Length < 3) errors.Add("Укажите ФИО (не менее 3 символов).");
            if (login.Length < 3) errors.Add("Логин должен содержать не менее 3 символов.");
            if (!_clientId.HasValue && pass.Length < 6) errors.Add("Пароль должен содержать не менее 6 символов.");
            if (pass.Length > 0 && pass.Length < 6) errors.Add("Пароль должен содержать не менее 6 символов.");
            if (errors.Count == 0)
            {
                try
                {
                    var sql = "SELECT (SELECT COUNT(*) FROM dbo.Clients WHERE Login = @l" + (_clientId.HasValue ? " AND Id <> @id" : "") + ") + " +
                              "(SELECT COUNT(*) FROM dbo.Employees WHERE Login = @l)";
                    int cnt = _clientId.HasValue
                        ? Convert.ToInt32(Db.Scalar(sql, Db.P("l", login), Db.P("id", _clientId.Value)))
                        : Convert.ToInt32(Db.Scalar(sql, Db.P("l", login)));
                    if (cnt > 0) errors.Add("Пользователь с таким логином уже существует.");
                }
                catch (Exception ex) { errors.Add("Ошибка проверки логина: " + ex.Message); }
            }
            if (errors.Count > 0)
            {
                ErrorText.Text = string.Join(" ", errors);
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            try
            {
                string phone = (PhoneBox.Text ?? "").Trim();
                string email = (EmailBox.Text ?? "").Trim();
                string address = (AddressBox.Text ?? "").Trim();
                bool active = ActiveCheck.IsChecked == true;
                if (_clientId.HasValue)
                {
                    if (pass.Length > 0)
                    {
                        var salt = Security.NewSalt();
                        Db.Execute(@"UPDATE dbo.Clients SET FullName=@n, Login=@l, Phone=@p, Email=@e, Address=@a, IsActive=@act,
                                     PasswordHash=@h, PasswordSalt=@s WHERE Id=@id",
                            Db.P("n", name), Db.P("l", login), Db.P("p", phone), Db.P("e", email), Db.P("a", address), Db.P("act", active),
                            Db.P("h", Security.Hash(pass, salt)), Db.P("s", salt), Db.P("id", _clientId.Value));
                    }
                    else
                    {
                        Db.Execute(@"UPDATE dbo.Clients SET FullName=@n, Login=@l, Phone=@p, Email=@e, Address=@a, IsActive=@act WHERE Id=@id",
                            Db.P("n", name), Db.P("l", login), Db.P("p", phone), Db.P("e", email), Db.P("a", address), Db.P("act", active), Db.P("id", _clientId.Value));
                    }
                    Audit.Write("Изменение клиента", "Клиент", "Клиент №" + _clientId.Value + " «" + name + "»");
                }
                else
                {
                    var salt = Security.NewSalt();
                    var id = Db.Insert(@"INSERT INTO dbo.Clients (FullName, Login, PasswordHash, PasswordSalt, Phone, Email, Address, IsActive)
                                         VALUES (@n, @l, @h, @s, @p, @e, @a, @act)",
                        Db.P("n", name), Db.P("l", login), Db.P("h", Security.Hash(pass, salt)), Db.P("s", salt),
                        Db.P("p", phone), Db.P("e", email), Db.P("a", address), Db.P("act", active));
                    Audit.Write("Добавление клиента", "Клиент", "Добавлен клиент №" + id + " «" + name + "»");
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось сохранить клиента: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }
    }
}
