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
    /// Логика взаимодействия для Ypr_Sotr.xaml
    /// </summary>
    public partial class Ypr_Sotr : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        private List<Сотрудники> allProducts;
        public Ypr_Sotr()
        {
            InitializeComponent();
            Conect.Главная = new Магазин_электротехникиEntities();
            allProducts = Conect.Главная.Сотрудники.ToList();
            Tadl.ItemsSource = allProducts;
            LoadCategories();
            MainComboBox.SelectedItem = MainComboBox.Items.Cast<ComboBoxItem>().FirstOrDefault(item => item.Content.ToString() == "Управление сотрудниками");
        }
        public void RefreshData()
        {
            allProducts = Conect.Главная.Сотрудники.ToList();
            var categories = allProducts.Select(p => p.Должность).Distinct().ToList();

            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add("Все");
            foreach (var category in categories)
            {
                CategoryComboBox.Items.Add(category);
            }
            CategoryComboBox_SelectionChanged(null, null);
        }
        private void LoadCategories()
        {
            var categories = connection.Сотрудники.Select(t => t.Должность).ToList().Distinct().ToList();
            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add("Все");
            foreach (var category in categories)
            {
                CategoryComboBox.Items.Add(category);
            }

            CategoryComboBox.SelectedIndex = 0;
        }

        private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (allProducts == null) return;

            string selectedCategory = CategoryComboBox.SelectedItem as string;

            if (selectedCategory == "Все" || string.IsNullOrEmpty(selectedCategory))
            {
                Tadl.ItemsSource = allProducts;
            }
            else
            {
                var filteredProducts = allProducts.Where(p => p.Должность == selectedCategory).ToList();
                Tadl.ItemsSource = filteredProducts;
            }
        }
        private void MainComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                switch (selectedItem.Content.ToString())
                {
                    case "Главная":
                        var glavManagementWindow = new MainWindow();
                        glavManagementWindow.Show();
                        this.Close();
                        break;
                    case "Управление клиентами":
                        var clientManagementWindow = new Ypr_Klient();
                        clientManagementWindow.Show();
                        this.Close();
                        break;
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var dobavWindow = new Dobav_Sotr(this);
            if (dobavWindow.ShowDialog() == true)
            {
                allProducts = Conect.Главная.Сотрудники.ToList();
                Tadl.ItemsSource = allProducts;
                LoadCategories();

                if (!string.IsNullOrEmpty(Poisk.Text) && Poisk.Text != "Поиск...")
                {
                    TextBox_TextChanged(null, null);
                }
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Сотрудники user = (Сотрудники)Tadl.SelectedItem;

            if (user == null)
            {
                MessageBox.Show("Вы не выбрали пользователя, которого хотите редактировать");
                return;
            }

            new Redact_Sotr(user).Show();
            RefreshData();
            CategoryComboBox.SelectedItem = "Все";
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Сотрудники user = (Сотрудники)Tadl.SelectedItem;

            if (user == null)
            {
                MessageBox.Show("Вы не выбрали пользователя, которого хотите удалить");
                return;
            }

            try
            {
                using (var newContext = new Магазин_электротехникиEntities())
                {
                    var userToDelete = newContext.Сотрудники.Find(user.ID_Сотрудника);
                    if (userToDelete != null)
                    {
                        newContext.Сотрудники.Remove(userToDelete);
                        newContext.SaveChanges();
                    }
                }

                RefreshData();
                CategoryComboBox.SelectedItem = "Все";
                MessageBox.Show("Сотрудник успешно удален");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.Message}");
            }
        }

        private void Tadl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
        private void Poisk_GotFocus(object sender, RoutedEventArgs e)
        {
            if (Poisk.Text == "Поиск...")
            {
                Poisk.Text = "";
                Poisk.Foreground = new SolidColorBrush(Colors.White);
            }
        }

        private void Poisk_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Poisk.Text))
            {
                Poisk.Text = "Поиск...";
                Poisk.Foreground = new SolidColorBrush(Colors.Gray);
            }
        }
        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string s = Poisk.Text.ToLower();
            var filteredList = connection.Сотрудники.ToList().Where(user =>
                user.ID_Сотрудника.ToString().ToLower().Contains(s) == true ||
                user.ФИО_Cотрудника.ToLower().Contains(s) ||
                user.Логин.ToLower().Contains(s) ||
                user.Пароль.ToLower().Contains(s) ||
                user.Должность.ToLower().Contains(s) ||
                user.Дата_рождения?.ToString().ToLower().Contains(s) == true ||
                user.Дата_найма?.ToString().ToLower().Contains(s) == true ||
                user.Дата_увальнения?.ToString().ToLower().Contains(s) == true
                )
                .Distinct().ToList();

            Tadl.ItemsSource = filteredList;
        }
    }
}
