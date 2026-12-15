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
    /// Логика взаимодействия для Redact_Sotr.xaml
    /// </summary>
    public partial class Redact_Sotr : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Сотрудники usert = null;

        public Redact_Sotr(Сотрудники selectedSotr, Window ownerWindow = null)
        {
            InitializeComponent();
            usert = selectedSotr;

            fio.Text = usert.ФИО_Cотрудника;
            login.Text = usert.Логин;
            parol.Text = usert.Пароль;
            Dolzn.Text = usert.Должность;
            DataRoz.Text = usert.Дата_рождения?.ToString("yyyy-MM-dd");
            DataNaim.Text = usert.Дата_найма?.ToString("yyyy-MM-dd");
            DataYvol.Text = usert.Дата_увальнения?.ToString("yyyy-MM-dd");
            if (ownerWindow != null)
            {
                Owner = ownerWindow;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            LoadDolznosti1();
        }
        public void LoadDolznosti1()
        {
            try
            {
                if (connection != null)
                {
                    connection.Dispose();
                }
                connection = new Магазин_электротехникиEntities();

                var dolznosti = connection.Справочник_Должностей.ToList();

                Dolzn.ItemsSource = dolznosti;
                Dolzn.DisplayMemberPath = "Должность";
                Dolzn.SelectedValuePath = "ID_Должности";

                if (usert != null && !string.IsNullOrEmpty(usert.Должность))
                {
                    var current = dolznosti.FirstOrDefault(d => d.Должность == usert.Должность);
                    if (current != null)
                    {
                        Dolzn.SelectedItem = current;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке должностей: {ex.Message}");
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

        private void TextBox_TextChanged_1(object sender, TextChangedEventArgs e)
        {

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string FIO = fio.Text.Trim();
            string log = login.Text.Trim();
            string par = parol.Text.Trim();
            string dol = Dolzn.Text;
            string DaR = DataRoz.Text;
            string DaN = DataNaim.Text;
            string DaY = DataYvol.Text;

            // Проверка заполнения полей
            if (string.IsNullOrWhiteSpace(FIO) || string.IsNullOrWhiteSpace(log) ||
                string.IsNullOrWhiteSpace(par) || string.IsNullOrWhiteSpace(dol) ||
                string.IsNullOrWhiteSpace(DaR) || string.IsNullOrWhiteSpace(DaN))
            {
                MessageBox.Show("Пожалуйста, заполните все обязательные поля.");
                return;
            }

            // Проверка на одинаковые логин и пароль
            if (log == par)
            {
                MessageBox.Show("Логин и пароль не должны совпадать!");
                return;
            }

            // Проверка уникальности логина (исключая текущего пользователя)
            if ((connection.Сотрудники.Any(s => s.Логин == log && s.ID_Сотрудника != usert.ID_Сотрудника)) ||
                (connection.Клиенты.Any(c => c.Логин == log)))
            {
                MessageBox.Show("Этот логин уже занят!");
                return;
            }

            if (!DateTime.TryParse(DaR, out DateTime tempDaR))
            {
                MessageBox.Show("Неверный формат даты рождения.");
                return;
            }

            if (!DateTime.TryParse(DaN, out DateTime tempDaN))
            {
                MessageBox.Show("Неверный формат даты найма.");
                return;
            }

            try
            {
                Сотрудники user = connection.Сотрудники.FirstOrDefault(x => x.ID_Сотрудника == usert.ID_Сотрудника);
                if (user != null)
                {
                    user.ФИО_Cотрудника = FIO;
                    user.Логин = log;
                    user.Пароль = par;
                    user.Должность = dol;
                    user.Дата_рождения = tempDaR;
                    user.Дата_найма = tempDaN;

                    if (DateTime.TryParse(DaY, out DateTime tempDaY))
                    {
                        user.Дата_увальнения = tempDaY;
                    }
                    else if (!string.IsNullOrWhiteSpace(DaY))
                    {
                        MessageBox.Show("Неверный формат даты увольнения. Поле будет очищено.");
                        user.Дата_увальнения = null;
                    }

                    connection.SaveChanges();

                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is Ypr_Sotr mainWindow)
                        {
                            mainWindow.Close();
                            break;
                        }
                    }
                    new Ypr_Sotr().Show();
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            var selectedDolzhnost = Dolzn.SelectedItem as Справочник_Должностей;

            if (selectedDolzhnost == null)
            {
                MessageBox.Show("Вы не выбрали должность для редактирования");
                return;
            }

            try
            {
                new Redact_Dolz(selectedDolzhnost, this).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии редактора должности: {ex.Message}");
            }
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            var selectedDolzhnost = Dolzn.SelectedItem as Справочник_Должностей;

            if (selectedDolzhnost == null)
            {
                MessageBox.Show("Вы не выбрали должность для удаления");
                return;
            }

            try
            {
                using (var newContext = new Магазин_электротехникиEntities())
                {
                    var dolzhnostToDelete = newContext.Справочник_Должностей
                        .FirstOrDefault(d => d.ID_Должности == selectedDolzhnost.ID_Должности);

                    if (dolzhnostToDelete == null)
                    {
                        MessageBox.Show("Должность не найдена в базе данных");
                        return;
                    }

                    bool isUsed = newContext.Сотрудники.AsEnumerable().Any(s => s.Должность == dolzhnostToDelete.Должность.ToString());

                    newContext.Справочник_Должностей.Remove(dolzhnostToDelete);
                    newContext.SaveChanges();
                }

                LoadDolznosti1();
                MessageBox.Show("Должность успешно удалена");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        private void Dolzn_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
