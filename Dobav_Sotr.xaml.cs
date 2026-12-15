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
    /// Логика взаимодействия для Dobav_Sotr.xaml
    /// </summary>
    public partial class Dobav_Sotr : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        private List<Товары> allProducts;
        public Dobav_Sotr(Window ownerWindow = null)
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
            LoadDolznosti();
        }

        public void LoadDolznosti()
        {
            try
            {
                var dolznosti = connection.Справочник_Должностей.AsEnumerable().Select(s => s.Должность?.ToString()).Where(d => !string.IsNullOrEmpty(d)).Distinct().ToList();
                Dolzn.ItemsSource = dolznosti;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке должностей: {ex.Message}");
            }
        }

        private void fio_TextChanged(object sender, TextChangedEventArgs e)
        {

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

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string FIO = fio.Text.Trim();
            string log = login.Text.Trim();
            string par = parol.Text.Trim();
            string Dol = Dolzn.SelectedItem?.ToString();
            string DaR = DataRoz.Text;
            string DaN = DataNaim.Text;

            // Проверка заполнения полей
            if (string.IsNullOrWhiteSpace(FIO) || string.IsNullOrWhiteSpace(log) ||
                string.IsNullOrWhiteSpace(par) || string.IsNullOrWhiteSpace(Dol) ||
                string.IsNullOrWhiteSpace(DaR) || string.IsNullOrWhiteSpace(DaN))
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
            if (connection.Сотрудники.Any(s => s.Логин == log) ||
                connection.Клиенты.Any(c => c.Логин == log))
            {
                MessageBox.Show("Этот логин уже занят!");
                return;
            }

            if (!DateTime.TryParse(DaR, out DateTime датаРождения))
            {
                MessageBox.Show("Неверный формат даты рождения.");
                return;
            }

            if (!DateTime.TryParse(DaN, out DateTime датаНайма))
            {
                MessageBox.Show("Неверный формат даты найма.");
                return;
            }

            try
            {
                using (var newContext = new Магазин_электротехникиEntities())
                {
                    int maxId = newContext.Сотрудники.Any() ? newContext.Сотрудники.Max(t => t.ID_Сотрудника) : 0;

                    Сотрудники user = new Сотрудники
                    {
                        ID_Сотрудника = maxId + 1,
                        ФИО_Cотрудника = FIO,
                        Логин = log,
                        Пароль = par,
                        Должность = Dol,
                        Дата_рождения = датаРождения,
                        Дата_найма = датаНайма
                    };

                    newContext.Сотрудники.Add(user);
                    newContext.SaveChanges();
                }

                MessageBox.Show("Сотрудник добавлен!");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении: {ex.Message}");
            }
        }

        private void TextBox_TextChanged_1(object sender, TextChangedEventArgs e)
        {

        }

        private void Dolzn_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            var dobavDolzWindow = new Dobav_Dolz(this);
            dobavDolzWindow.Show();
        }
    }
}