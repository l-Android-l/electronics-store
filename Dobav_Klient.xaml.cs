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
    /// Логика взаимодействия для Dobav_Klient.xaml
    /// </summary>
    public partial class Dobav_Klient : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities ();
        public Dobav_Klient(Window ownerWindow = null)
        {
            InitializeComponent();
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

            // Проверка уникальности логина
            if (connection.Клиенты.Any(c => c.Логин == log) ||
                connection.Сотрудники.Any(s => s.Логин == log))
            {
                MessageBox.Show("Этот логин уже занят!");
                return;
            }

            try
            {
                int maxId = connection.Клиенты.Any() ? connection.Клиенты.Max(t => t.ID_Клиента) : 0;

                Клиенты user = new Клиенты
                {
                    ID_Клиента = maxId + 1,
                    Никнейм = Nik,
                    Логин = log,
                    Пароль = par,
                };

                connection.Клиенты.Add(user);
                connection.SaveChanges();

                MessageBox.Show("Клиент добавлен!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении: {ex.Message}");
            }
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void pone_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void adres_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
