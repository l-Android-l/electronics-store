using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ElectroShop
{
    public partial class SettingsPage : UserControl, IPage
    {
        private readonly MainWindow _host;

        public SettingsPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
            BackupPanel.Visibility = AppSession.CanBackup ? Visibility.Visible : Visibility.Collapsed;
        }

        public void Reload()
        {
            UpdateThemeButtons();
            LoadDbInfo();
            PassStatus.Visibility = Visibility.Collapsed;
            BackupStatus.Visibility = Visibility.Collapsed;
        }

        private void StyleThemeButton(Button b, bool selected)
        {
            if (selected)
            {
                b.Style = (Style)FindResource("PrimaryButton");
            }
            else
            {
                b.Style = (Style)FindResource("SecondaryButton");
            }
        }

        private void UpdateThemeButtons()
        {
            bool dark = ThemeManager.Current == "dark";
            StyleThemeButton(DarkThemeButton, dark);
            StyleThemeButton(LightThemeButton, !dark);
        }

        private void DarkTheme_Click(object sender, RoutedEventArgs e) { SwitchTheme("dark"); }
        private void LightTheme_Click(object sender, RoutedEventArgs e) { SwitchTheme("light"); }

        private void SwitchTheme(string theme)
        {
            if (ThemeManager.Current == theme) return;
            ThemeManager.Apply(theme);
            if (MainWindow.Current != null)
            {
                MainWindow.Current.RefreshThemeIcon();
                MainWindow.Current.RefreshCurrentPage();
            }
            else UpdateThemeButtons();
        }

        private void LoadDbInfo()
        {
            try
            {
                var b = new SqlConnectionStringBuilder(Db.ConnectionString);
                string version = Convert.ToString(Db.Scalar("SELECT CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(50)) + N' (' + CAST(SERVERPROPERTY('Edition') AS NVARCHAR(100)) + N')'"));
                int products = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Products"));
                int orders = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Orders"));
                int clients = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Clients"));
                int employees = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Employees"));
                int reviews = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Reviews"));
                double sizeMb = Convert.ToDouble(Db.Scalar("SELECT CAST(SUM(CAST(size AS BIGINT)) * 8.0 / 1024 AS FLOAT) FROM sys.database_files"));
                ServerText.Text = "Сервер: " + b.DataSource + " · SQL Server " + version;
                DbStatsText.Text = "База «" + Db.DatabaseName + "» (" + sizeMb.ToString("0.0") + " МБ): товаров — " + products + ", заказов — " + orders +
                                   ", клиентов — " + clients + ", сотрудников — " + employees + ", отзывов — " + reviews + ". Подключение установлено.";
                DbStatsText.Foreground = Ui.Brush("MutedBrush");
            }
            catch (Exception ex)
            {
                ServerText.Text = "Нет подключения к базе данных";
                DbStatsText.Text = ex.Message;
                DbStatsText.Foreground = Ui.Brush("DangerBrush");
            }
        }

        private void CheckDb_Click(object sender, RoutedEventArgs e)
        {
            LoadDbInfo();
            Ui.Info(_host, "Подключение к базе данных работает.", "Проверка подключения");
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var u = AppSession.CurrentUser;
            if (u == null) return;
            string cur = CurPassBox.Password ?? "";
            string np = NewPassBox.Password ?? "";
            string np2 = NewPassBox2.Password ?? "";
            string error = null;
            if (cur.Length == 0) error = "Введите текущий пароль.";
            else if (np.Length < 6) error = "Новый пароль должен содержать не менее 6 символов.";
            else if (np.Length > 100) error = "Новый пароль слишком длинный (максимум 100 символов).";
            else if (np != np2) error = "Новый пароль и подтверждение не совпадают.";
            else if (np == cur) error = "Новый пароль должен отличаться от текущего.";

            if (error == null)
            {
                try
                {
                    string table = u.IsEmployee ? "dbo.Employees" : "dbo.Clients";
                    var dt = Db.Query("SELECT PasswordHash, PasswordSalt FROM " + table + " WHERE Id = @id", Db.P("id", u.Id));
                    if (dt.Rows.Count == 0) error = "Учётная запись не найдена.";
                    else if (!Security.Verify(cur, Db.Str(dt.Rows[0], "PasswordSalt"), Db.Str(dt.Rows[0], "PasswordHash")))
                        error = "Текущий пароль указан неверно.";
                    else
                    {
                        var salt = Security.NewSalt();
                        var hash = Security.Hash(np, salt);
                        Db.Execute("UPDATE " + table + " SET PasswordHash = @h, PasswordSalt = @s WHERE Id = @id",
                            Db.P("h", hash), Db.P("s", salt), Db.P("id", u.Id));
                        Audit.Write("Смена пароля", u.IsEmployee ? "Сотрудник" : "Клиент", "Пользователь " + u.Login + " сменил пароль");
                        CurPassBox.Password = ""; NewPassBox.Password = ""; NewPassBox2.Password = "";
                        ShowPassStatus("Пароль успешно изменён. Используйте новый пароль при следующем входе.", true);
                        return;
                    }
                }
                catch (Exception ex) { error = "Не удалось изменить пароль: " + ex.Message; }
            }
            ShowPassStatus(error, false);
        }

        private void ShowPassStatus(string text, bool ok)
        {
            PassStatus.Text = text;
            PassStatus.Foreground = ok ? Ui.Brush("SuccessBrush") : Ui.Brush("DangerBrush");
            PassStatus.Visibility = Visibility.Visible;
        }

        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            if (!AppSession.CanBackup) { Ui.Error(_host, "Резервное копирование доступно только администратору."); return; }
            var dlg = new SaveFileDialog
            {
                Title = "Сохранение резервной копии базы данных",
                Filter = "Резервная копия SQL Server (*.bak)|*.bak",
                FileName = "Магазин_электротехники_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".bak",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dlg.ShowDialog(_host) != true) return;
            try
            {
                var path = dlg.FileName;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var sql = "BACKUP DATABASE [" + Db.DatabaseName + "] TO DISK = N'" + path.Replace("'", "''") +
                          "' WITH FORMAT, INIT, NAME = N'Магазин электротехники — полная резервная копия', STATS = 25";
                using (var cn = Db.Open())
                using (var cmd = new SqlCommand(sql, cn) { CommandTimeout = 180 })
                {
                    cmd.ExecuteNonQuery();
                }
                var size = new FileInfo(path).Length / 1024.0 / 1024.0;
                BackupStatus.Text = "Резервная копия создана: " + path + " (" + size.ToString("0.00") + " МБ, " + DateTime.Now.ToString("HH:mm:ss") + ")";
                BackupStatus.Foreground = Ui.Brush("SuccessBrush");
                BackupStatus.Visibility = Visibility.Visible;
                Audit.Write("Резервное копирование", "База данных", "Создана резервная копия БД: " + path);
            }
            catch (Exception ex)
            {
                BackupStatus.Text = "Не удалось создать резервную копию: " + ex.Message;
                BackupStatus.Foreground = Ui.Brush("DangerBrush");
                BackupStatus.Visibility = Visibility.Visible;
            }
        }
    }
}
