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
using System.Windows.Navigation;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;

namespace Яковлев
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        private List<Товары> allProducts;
        public MainWindow()
        {
            InitializeComponent();
            Conect.Главная = new Магазин_электротехникиEntities();
            allProducts = Conect.Главная.Товары.ToList();
            Tadl.ItemsSource = allProducts;
            LoadCategories();
            MainComboBox.SelectedItem = MainComboBox.Items.Cast<ComboBoxItem>().FirstOrDefault(item => item.Content.ToString() == "Главная");
            UpdateAccountButton();
            UpdateUIForCurrentUser();
            UpdateLoginLogoutButtons();
        }
        public void RefreshData()
        {
            allProducts = Conect.Главная.Товары.ToList();
            var categories = allProducts.Select(p => p.Категория).Distinct().ToList();

            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add("Все");
            foreach (var category in categories)
            {
                CategoryComboBox.Items.Add(category);
            }
            CategoryComboBox_SelectionChanged(null, null);
            Tadl.ItemsSource = connection.Товары.ToList();
        }
        private void LoadCategories()
        {
            var categories = connection.Товары.Select(t => t.Категория).ToList().Distinct().ToList();
            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add("Все");
            foreach (var category in categories)
            {
                CategoryComboBox.Items.Add(category);
            }

            CategoryComboBox.SelectedIndex = 0;
        }
        private void UpdateLoginLogoutButtons()
        {
            if (CurrentUser.IsEmployeeLoggedIn || CurrentUser.IsClientLoggedIn)
            {
                LoginButton.Visibility = Visibility.Collapsed;
                LogoutButton.Visibility = Visibility.Visible;
            }
            else
            {
                LoginButton.Visibility = Visibility.Visible;
                LogoutButton.Visibility = Visibility.Collapsed;
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new Voiti();
            loginWindow.EmployeeLoggedIn += (employee) =>
            {
                CurrentUser.Employee = employee;
                CurrentUser.Client = null;
                UpdateAccountButton();
                UpdateUIForCurrentUser();
                UpdateLoginLogoutButtons();
            };
            loginWindow.ClientLoggedIn += (client) =>
            {
                CurrentUser.Client = client;
                CurrentUser.Employee = null;
                UpdateAccountButton();
                UpdateUIForCurrentUser();
                UpdateLoginLogoutButtons();
            };
            loginWindow.Show();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            CurrentUser.Employee = null;
            CurrentUser.Client = null;
            UpdateAccountButton();
            UpdateUIForCurrentUser();
            UpdateLoginLogoutButtons();
            MessageBox.Show("Вы успешно вышли из системы");
        }

        private void UpdateUIForCurrentUser()
        {
            bool isLoggedIn = CurrentUser.IsLoggedIn;

            MainComboBox.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            bool canEditProducts = CurrentUser.IsAdmin || CurrentUser.IsDirector || CurrentUser.IsSklad;
            DobavitBat.Visibility = canEditProducts ? Visibility.Visible : Visibility.Collapsed;
            RedaktBat.Visibility = canEditProducts ? Visibility.Visible : Visibility.Collapsed;
            YdalBat.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in Tadl.Items)
            {
                if (Tadl.Columns[5] is DataGridTemplateColumn templateColumn)
                {
                    var contentPresenter = Tadl.Columns[5].GetCellContent(item) as ContentPresenter;
                    if (contentPresenter != null)
                    {
                        var button = templateColumn.CellTemplate.FindName("OformBat", contentPresenter) as Button;
                        if (button != null)
                        {
                            button.IsEnabled = isLoggedIn;
                        }
                    }
                }
            }
            KarzBat.IsEnabled = isLoggedIn;
        }

        private void UpdateAccountButton()
        {
            if (CurrentUser.Employee != null)
            {
                Акаунт.Content = CurrentUser.Employee.ФИО_Cотрудника;
            }
            else if (CurrentUser.Client != null)
            {
                Акаунт.Content = CurrentUser.Client.Никнейм;
            }
            else
            {
                Акаунт.Content = "Гость";
            }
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
                var filteredProducts = allProducts.Where(p => p.Категория == selectedCategory).ToList();
                Tadl.ItemsSource = filteredProducts;
            }
        }
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var dobavWindow = new Dobav();
            dobavWindow.Closed += (s, args) =>
            {
                RefreshData();
                CategoryComboBox.SelectedItem = "Все";
                allProducts = Conect.Главная.Товары.ToList();
                Tadl.ItemsSource = allProducts;
            };
            dobavWindow.Show();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Товары user = (Товары)Tadl.SelectedItem;

            if (user == null)
            {
                MessageBox.Show("Вы не выбрали пользователя, которого хотите редактировать");
                return;
            }

            new Redacted(user).Show();
            RefreshData();
            CategoryComboBox.SelectedItem = "Все";
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Товары товар = (Товары)Tadl.SelectedItem;

            if (товар == null)
            {
                MessageBox.Show("Вы не выбрали товар для удаления");
                return;
            }

            using (var транзакция = connection.Database.BeginTransaction())
            {
                try
                {
                    var связанныеЗаказы = connection.Заказ.Where(z => z.ID_Товара == товар.ID_Товара).ToList();
                    foreach (var заказ in связанныеЗаказы)
                    {
                        connection.Заказ.Remove(заказ);
                    }
                    Никултитул никултитулДляУдаления = connection.Никултитул
                        .FirstOrDefault(n => n.ID_Товара == товар.ID_Товара);

                    if (никултитулДляУдаления != null)
                    {
                        connection.Никултитул.Remove(никултитулДляУдаления);
                    }
                    Товары товарДляУдаления = connection.Товары.Find(товар.ID_Товара);
                    if (товарДляУдаления != null)
                    {
                        connection.Товары.Remove(товарДляУдаления);
                    }

                    connection.SaveChanges();
                    транзакция.Commit();
                    RefreshData();
                    CategoryComboBox.SelectedItem = "Все";
                    Tadl.ItemsSource = connection.Товары.ToList();
                    MessageBox.Show("Товар и все связанные данные успешно удалены!");
                }
                catch (Exception ex)
                {
                    транзакция.Rollback();
                    MessageBox.Show($"Ошибка при удалении: {ex.InnerException?.Message ?? ex.Message}");
                }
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
            if (Poisk == null || Tadl == null) return;
            string s = Poisk.Text.ToLower();
            if (s == "поиск...")
            {
                Tadl.ItemsSource = allProducts;
                return;
            }

            var filteredList = allProducts.Where(user =>
                user.ID_Товара.ToString().ToLower().Contains(s) ||
                user.Назнвание.ToLower().Contains(s) ||
                user.Количество?.ToString().ToLower().Contains(s) == true ||
                user.Цена?.ToString().ToLower().Contains(s) == true ||
                user.Категория.ToLower().Contains(s)
            )
            .Distinct()
            .ToList();

            Tadl.ItemsSource = filteredList;
        }

        private void AddToCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(CurrentUser.IsEmployeeLoggedIn || CurrentUser.IsClientLoggedIn))
            {
                MessageBox.Show("Для добавления товаров в корзину необходимо войти в систему");
                return;
            }

            Товары user = (Товары)Tadl.SelectedItem;
            if (user == null)
            {
                MessageBox.Show("Вы не выбрали товар, который хотите добавить");
                return;
            }

            new zakaz(user).Show();
        }

        private void Button_Click_4(object sender, RoutedEventArgs e)
        {

        }

        private void Button_Click_5(object sender, RoutedEventArgs e)
        {
            if (!(CurrentUser.IsEmployeeLoggedIn || CurrentUser.IsClientLoggedIn))
            {
                MessageBox.Show("Для просмотра корзины необходимо войти в систему");
                return;
            }

            new Karzin().Show();
            Close();
        }

        private void MainComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                switch (selectedItem.Content.ToString())
                {
                    case "Управление сотрудниками":
                        var employeeManagementWindow = new Ypr_Sotr();
                        employeeManagementWindow.Show();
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
        private void Акаунт_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (CurrentUser.IsEmployeeLoggedIn)
            {
                if (CurrentUser.IsAdmin || CurrentUser.IsBygal || CurrentUser.IsDirector || CurrentUser.IsAnalyst)
                {
                    var employeeWindow = new Othet();
                    employeeWindow.Show();
                }
            }
            else if (CurrentUser.IsClientLoggedIn)
            {
                var clientWindow = new Istoriy();
                clientWindow.Show();
            }
        }
        private void Tadl_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Tadl.SelectedItem is Товары selectedProduct)
            {
                var cardWindow = new Card(selectedProduct);
                cardWindow.Show();
            }
        }
    }
}
