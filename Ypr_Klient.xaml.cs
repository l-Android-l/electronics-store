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
    /// Логика взаимодействия для Ypr_Klient.xaml
    /// </summary>
    public partial class Ypr_Klient : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        private List<Клиенты> allProducts;
        public Ypr_Klient()
        {
            InitializeComponent();
            Conect.Главная = new Магазин_электротехникиEntities();
            allProducts = Conect.Главная.Клиенты.ToList();
            Tadl.ItemsSource = allProducts;
            MainComboBox.SelectedItem = MainComboBox.Items.Cast<ComboBoxItem>().FirstOrDefault(item => item.Content.ToString() == "Управление клиентами");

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
                    case "Управление сотрудниками":
                        var employeeManagementWindow = new Ypr_Sotr();
                        employeeManagementWindow.Show();
                        this.Close();
                        break;
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var dobavWindow = new Dobav_Klient();
            dobavWindow.Closed += (s, args) =>
            {
                allProducts = Conect.Главная.Клиенты.ToList();
                Tadl.ItemsSource = allProducts;
            };
            dobavWindow.Show();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Клиенты user = (Клиенты)Tadl.SelectedItem;

            if (user == null)
            {
                MessageBox.Show("Вы не выбрали пользователя, которого хотите редактировать");
                return;
            }

            new Redact_Klient(user).Show();
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Клиенты user = (Клиенты)Tadl.SelectedItem;

            if (user == null)
            {
                MessageBox.Show("Вы не выбрали пользователя, которого хотите удалить");
                return;
            }

            Клиенты userToDelete = connection.Клиенты.Find(user.ID_Клиента);

            if (userToDelete != null)
            {
                connection.Клиенты.Remove(userToDelete);
                connection.SaveChanges();
                Tadl.ItemsSource = connection.Клиенты.ToList();
            }
            else
            {
                MessageBox.Show("Пользователь не найден в базе данных.");
            }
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
            var filteredList = connection.Клиенты.ToList().Where(user =>
                user.ID_Клиента.ToString().ToLower().Contains(s) == true ||
                user.ID_Клиента.ToString().ToLower().Contains(s) == true ||
                user.Никнейм.ToLower().Contains(s) ||
                user.Логин.ToLower().Contains(s) ||
                user.Пароль.ToLower().Contains(s)
                ).Distinct().ToList();

            Tadl.ItemsSource = filteredList;
        }

        private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void Tadl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
