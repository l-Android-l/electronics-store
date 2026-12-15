using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Яковлев
{
    /// <summary>
    /// Логика взаимодействия для Redact_Klient.xaml
    /// </summary>
    public partial class Redact_Klient : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Клиенты usert = null;
        public Redact_Klient(Клиенты _user, Window ownerWindow = null)
        {
            InitializeComponent();
            nik.Text = _user.Никнейм;
            login.Text = _user.Логин;
            parol.Text = _user.Пароль;
            usert = _user;
            if (ownerWindow != null)
            {
                Owner = ownerWindow;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string Nik = nik.Text.Trim();
            string log = login.Text.Trim();
            string par = parol.Text.Trim();

            // Проверка заполнения полей
            if (string.IsNullOrWhiteSpace(Nik) || string.IsNullOrWhiteSpace(log) || string.IsNullOrWhiteSpace(par))
            {
                MessageBox.Show("Пожалуйста, заполните все поля.");
                return;
            }

            // Проверка на одинаковые логин и пароль
            if (log == par)
            {
                MessageBox.Show("Логин и пароль не должны совпадать!");
                return;
            }

            // Проверка уникальности логина (исключая текущего пользователя)
            if ((connection.Клиенты.Any(c => c.Логин == log && c.ID_Клиента != usert.ID_Клиента)) ||
                (connection.Сотрудники.Any(s => s.Логин == log)))
            {
                MessageBox.Show("Этот логин уже занят!");
                return;
            }

            try
            {
                Клиенты user = connection.Клиенты.FirstOrDefault(x => x.ID_Клиента == usert.ID_Клиента);
                if (user != null)
                {
                    user.Никнейм = Nik;
                    user.Логин = log;
                    user.Пароль = par;

                    connection.SaveChanges();

                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is Ypr_Klient mainWindow)
                        {
                            mainWindow.Close();
                            break;
                        }
                    }
                    new Ypr_Klient().Show();
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
            }
        }

        private void adres_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void pone_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
