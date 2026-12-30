using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace ElectroShop
{
    public partial class EmployeeEditWindow : Window
    {
        private readonly int? _employeeId;
        private byte[] _photo;
        private bool _loaded;
        private bool _isSelf;

        public EmployeeEditWindow(int? employeeId)
        {
            InitializeComponent();
            _employeeId = employeeId;
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                var roles = ShopService.GetRoles();
                RoleCombo.ItemsSource = roles;
                if (_employeeId.HasValue)
                {
                    var e = ShopService.GetEmployees("").FirstOrDefault(x => x.Id == _employeeId.Value);
                    if (e == null) { Ui.Error(this, "Сотрудник не найден."); Close(); return; }
                    _isSelf = AppSession.CurrentUser != null && AppSession.CurrentUser.IsEmployee && AppSession.CurrentUser.Id == e.Id;
                    Title = "Редактирование сотрудника";
                    TitleText.Text = "Редактирование сотрудника";
                    SubtitleText.Text = "Измените данные сотрудника и сохраните изменения";
                    NameBox.Text = e.FullName;
                    LoginBox.Text = e.Login;
                    RoleCombo.SelectedValue = e.RoleId;
                    PhoneBox.Text = e.Phone;
                    EmailBox.Text = e.Email;
                    HirePicker.SelectedDate = e.HireDate == DateTime.MinValue ? DateTime.Today : e.HireDate;
                    ActiveCheck.IsChecked = e.IsActive;
                    PasswordLabel.Text = "НОВЫЙ ПАРОЛЬ (если нужно сменить)";
                    _photo = e.Photo;
                }
                else
                {
                    Title = "Новый сотрудник";
                    TitleText.Text = "Новый сотрудник";
                    SubtitleText.Text = "Заполните данные нового сотрудника";
                    if (roles.Count > 0) RoleCombo.SelectedIndex = 0;
                    HirePicker.SelectedDate = DateTime.Today;
                    ActiveCheck.IsChecked = true;
                }

                if (_isSelf)
                {
                    RoleCombo.IsEnabled = false;
                    ActiveCheck.IsEnabled = false;
                    ActiveCheck.IsChecked = true;
                    SelfNote.Visibility = Visibility.Visible;
                }
                else if (_employeeId.HasValue)
                {
                    ActiveCheck.Content = "Сотрудник активен (может входить в систему)";
                }

                RefreshPhoto();
                _loaded = true;
                NameBox.Focus();
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось открыть сотрудника: " + ex.Message);
                Close();
            }
        }

        private void RefreshPhoto()
        {
            PhotoPlaceholder.Visibility = _photo == null ? Visibility.Visible : Visibility.Collapsed;
            PhotoPreview.Background = _photo != null ? Ui.PhotoBrush(_photo, 300) : null;
            PhotoInfo.Text = _photo == null ? "Фото не загружено" : "Загружено, " + Math.Max(1, _photo.Length / 1024) + " КБ (256×256 PNG)";
        }

        private void PickPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Выбор фотографии сотрудника",
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Все файлы|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var fi = new FileInfo(dlg.FileName);
                if (fi.Length > 8 * 1024 * 1024)
                {
                    Ui.Error(this, "Файл слишком большой (максимум 8 МБ).");
                    return;
                }
                _photo = NormalizePhoto(dlg.FileName);
                RefreshPhoto();
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось загрузить изображение: " + ex.Message);
            }
        }

        private static byte[] NormalizePhoto(string path)
        {
            using (var src = new Bitmap(path))
            {
                int side = Math.Min(src.Width, src.Height);
                int sx = (src.Width - side) / 2;
                int sy = (src.Height - side) / 2;
                const int size = 256;
                using (var dst = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(dst))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(System.Drawing.Color.White);
                        g.DrawImage(src, new Rectangle(0, 0, size, size), new Rectangle(sx, sy, side, side), GraphicsUnit.Pixel);
                    }
                    using (var ms = new MemoryStream())
                    {
                        dst.Save(ms, ImageFormat.Png);
                        return ms.ToArray();
                    }
                }
            }
        }

        private void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            _photo = null;
            RefreshPhoto();
        }

        private static bool LooksLikeEmail(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return true;
            int at = s.IndexOf('@');
            return at > 0 && at < s.Length - 1 && s.IndexOf('.', at) > at + 1 && !s.Contains(" ");
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!_loaded) return;
            var errors = new List<string>();
            var name = (NameBox.Text ?? "").Trim();
            var login = (LoginBox.Text ?? "").Trim();
            var phone = (PhoneBox.Text ?? "").Trim();
            var email = (EmailBox.Text ?? "").Trim();
            int roleId = RoleCombo.SelectedValue != null ? Convert.ToInt32(RoleCombo.SelectedValue) : 0;
            var password = PasswordBox.Password ?? "";
            var active = ActiveCheck.IsChecked == true;
            var hire = HirePicker.SelectedDate ?? DateTime.Today;

            if (name.Length < 3) errors.Add("Укажите ФИО сотрудника (не менее 3 символов).");
            if (name.Length > 150) errors.Add("ФИО не должно превышать 150 символов.");
            if (login.Length < 3) errors.Add("Укажите логин (не менее 3 символов).");
            if (login.Length > 50) errors.Add("Логин не должен превышать 50 символов.");
            if (login.Any(char.IsWhiteSpace)) errors.Add("Логин не должен содержать пробелы.");
            if (roleId <= 0) errors.Add("Выберите должность.");
            if (phone.Length > 30) errors.Add("Телефон слишком длинный.");
            if (email.Length > 120) errors.Add("Email слишком длинный.");
            if (!LooksLikeEmail(email)) errors.Add("Укажите корректный email.");
            if (hire > DateTime.Today.AddDays(1)) errors.Add("Дата приёма не может быть в будущем.");
            if (!_employeeId.HasValue && password.Length < 6) errors.Add("Пароль должен содержать не менее 6 символов.");
            if (password.Length > 0 && password.Length < 6) errors.Add("Пароль должен содержать не менее 6 символов.");

            if (_isSelf && _employeeId.HasValue)
            {
                active = true;
                var cur = ShopService.GetEmployees("").FirstOrDefault(x => x.Id == _employeeId.Value);
                if (cur != null) roleId = cur.RoleId;
            }

            if (errors.Count == 0)
            {
                try
                {
                    int dup = _employeeId.HasValue
                        ? Convert.ToInt32(Db.Scalar(@"SELECT (SELECT COUNT(*) FROM dbo.Employees WHERE Login = @l AND Id <> @id) +
                                                            (SELECT COUNT(*) FROM dbo.Clients WHERE Login = @l)", Db.P("l", login), Db.P("id", _employeeId.Value)))
                        : Convert.ToInt32(Db.Scalar(@"SELECT (SELECT COUNT(*) FROM dbo.Employees WHERE Login = @l) +
                                                            (SELECT COUNT(*) FROM dbo.Clients WHERE Login = @l)", Db.P("l", login)));
                    if (dup > 0) errors.Add("Логин уже занят другим пользователем.");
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
                if (_employeeId.HasValue)
                {
                    if (password.Length > 0)
                    {
                        var salt = Security.NewSalt();
                        var hash = Security.Hash(password, salt);
                        Db.Execute(@"UPDATE dbo.Employees SET FullName=@n, Login=@l, RoleId=@r, Phone=@ph, Email=@em, HireDate=@h,
                                     IsActive=@a, Photo=@p, PasswordHash=@hash, PasswordSalt=@salt WHERE Id=@id",
                            Db.P("n", name), Db.P("l", login), Db.P("r", roleId), Db.P("ph", phone), Db.P("em", email),
                            Db.P("h", hire.Date), Db.P("a", active), Db.P("p", _photo), Db.P("hash", hash), Db.P("salt", salt),
                            Db.P("id", _employeeId.Value));
                        Audit.Write("Изменение сотрудника", "Сотрудник", "Сотрудник №" + _employeeId.Value + " «" + name + "» (пароль изменён)");
                    }
                    else
                    {
                        Db.Execute(@"UPDATE dbo.Employees SET FullName=@n, Login=@l, RoleId=@r, Phone=@ph, Email=@em, HireDate=@h,
                                     IsActive=@a, Photo=@p WHERE Id=@id",
                            Db.P("n", name), Db.P("l", login), Db.P("r", roleId), Db.P("ph", phone), Db.P("em", email),
                            Db.P("h", hire.Date), Db.P("a", active), Db.P("p", _photo), Db.P("id", _employeeId.Value));
                        Audit.Write("Изменение сотрудника", "Сотрудник", "Сотрудник №" + _employeeId.Value + " «" + name + "»");
                    }
                    if (_isSelf && AppSession.CurrentUser != null)
                    {
                        AppSession.CurrentUser.FullName = name;
                        AppSession.CurrentUser.Login = login;
                        AppSession.CurrentUser.Photo = _photo;
                    }
                }
                else
                {
                    var salt = Security.NewSalt();
                    var hash = Security.Hash(password, salt);
                    var id = Db.Insert(@"INSERT INTO dbo.Employees (FullName, Login, PasswordHash, PasswordSalt, RoleId, Phone, Email, HireDate, IsActive, Photo)
                                        VALUES (@n, @l, @hash, @salt, @r, @ph, @em, @h, @a, @p)",
                        Db.P("n", name), Db.P("l", login), Db.P("hash", hash), Db.P("salt", salt), Db.P("r", roleId),
                        Db.P("ph", phone), Db.P("em", email), Db.P("h", hire.Date), Db.P("a", active), Db.P("p", _photo));
                    Audit.Write("Добавление сотрудника", "Сотрудник", "Добавлен сотрудник №" + id + " «" + name + "», логин " + login);
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось сохранить сотрудника: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }
    }
}
