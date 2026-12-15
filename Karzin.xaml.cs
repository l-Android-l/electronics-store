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
    /// Логика взаимодействия для Karzin.xaml
    /// </summary>
    public partial class Заказ
    {
        public decimal Summa
        {
            get
            {
                if (Товары != null && !string.IsNullOrEmpty(Количество))
                {
                    int quantity = int.Parse(Количество);
                    return (Товары.Цена ?? 0) * quantity;
                }
                return 0;
            }
        }
    }
    public partial class Karzin : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        private List<Заказ> allProducts;
        private List<Заказ> selectedProducts = new List<Заказ>();

        public class Sum
        {
            public string Summa { get; set; }
        }
        public Karzin()
        {
            InitializeComponent();
            Conect.Главная = new Магазин_электротехникиEntities();
            LoadProducts();
            UpdateSelectedInfo();
        }

        private void LoadProducts()
        {
            if (CurrentUser.IsClientLoggedIn && CurrentUser.Client != null)
            {
                allProducts = Conect.Главная.Заказ.Where(z => z.ID_Клиента == CurrentUser.Client.ID_Клиента).ToList();
            }
            else if (CurrentUser.IsEmployeeLoggedIn)
            {
                allProducts = Conect.Главная.Заказ.ToList();
            }
            else
            {
                allProducts = new List<Заказ>();
            }

            foreach (var product in allProducts)
            {
                product.IsSelected = false;
            }

            kar.ItemsSource = allProducts;
            UpdateSelectedInfo();
        }

        public string ConfirmButtonText
        {
            get { return CurrentUser.IsEmployeeLoggedIn ? "Подтвердить заказ" : "Оформить заказ"; }
        }

        private void UpdateSelectedInfo()
        {
            selectedProducts = allProducts?.Where(p => p.IsSelected ?? false).ToList() ?? new List<Заказ>();

            SelectedCountLabel.Text = selectedProducts.Count.ToString();
            decimal totalPrice = allProducts?.Sum(p => p.Summa) ?? 0;
            TotalPriceLabel.Text = totalPrice.ToString("N2");
        }

        private void CheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            UpdateSelectedInfo();
        }

        private void AddToCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is Заказ selectedProduct)
            {
                ProcessOrder(selectedProduct);
            }
        }

        private void ProcessOrder(Заказ order)
        {
            try
            {
                if (CurrentUser.IsEmployeeLoggedIn)
                {
                    ConfirmOrderByEmployee(order);
                }
                else
                {
                    CompleteOrderByClient(order);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        private void ConfirmOrderByEmployee(Заказ order)
        {
            var orderToUpdate = connection.Заказ.Find(order.ID_Заказа);
            if (orderToUpdate != null)
            {
                orderToUpdate.ID_Сотрудника = CurrentUser.Employee.ID_Сотрудника;
                orderToUpdate.Статус = "Подтвержден";
                connection.SaveChanges();

                AddToPurchaseHistory(orderToUpdate, "Подтвержден");
                MessageBox.Show($"Заказ подтвержден сотрудником {CurrentUser.Employee.ФИО_Cотрудника}");
                LoadProducts();
            }
        }

        private void AddToPurchaseHistory(Заказ order, string status)
        {
            int newHistoryId = connection.История_покупок.Any()? connection.История_покупок.Max(h => h.ID_Истории) + 1: 1;

            connection.История_покупок.Add(new История_покупок
            {
                ID_Истории = newHistoryId,
                ID_Заказа = order.ID_Заказа,
                ID_Клиента = order.ID_Клиента,
                Назнвание = order.Назнвание,
                Количество = order.Количество,
                Цена = order.Цена,
                Дата = order.Дата,
                Статус = status,
                ID_Сотрудника = order.ID_Сотрудника
            });
            connection.SaveChanges();
        }

        private void AddToCartButton_Click1(object sender, RoutedEventArgs e)
        {
            if (kar.SelectedItem is Заказ selectedOrder)
            {
                var orderToDelete = connection.Заказ.Find(selectedOrder.ID_Заказа);
                if (orderToDelete != null)
                {
                    connection.Заказ.Remove(orderToDelete);
                    connection.SaveChanges();
                    LoadProducts();
                }
                else
                {
                    MessageBox.Show("Заказ не найден в базе данных.");
                }
            }
            else
            {
                MessageBox.Show("Вы не выбрали заказ для удаления");
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            Close();
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            if (selectedProducts.Count == 0)
            {
                MessageBox.Show("Вы не выбрали ни одного заказа для оформления");
                return;
            }

            var result = MessageBox.Show(
                $"Оформить {selectedProducts.Count} выбранных товаров на сумму {selectedProducts.Sum(p => p.Summa):N2} руб.?",
                "Подтверждение оформления",
                MessageBoxButton.YesNo);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    int maxHistoryId = connection.История_покупок.Any()? connection.История_покупок.Max(h => h.ID_Истории): 0;

                    int maxOrderId = connection.Заказ.Any()? connection.Заказ.Max(o => o.ID_Заказа): 0;

                    foreach (var product in selectedProducts.ToList())
                    {
                        maxHistoryId++;

                        var historyRecord = new История_покупок
                        {
                            ID_Истории = maxHistoryId,
                            ID_Заказа = product.ID_Заказа,
                            ID_Клиента = CurrentUser.Client?.ID_Клиента,
                            Назнвание = product.Назнвание,
                            Количество = product.Количество,
                            Цена = product.Summa,
                            Дата = DateTime.Now,
                            Статус = "Оформлен",
                            ID_Сотрудника = CurrentUser.Employee?.ID_Сотрудника
                        };

                        connection.История_покупок.Add(historyRecord);

                        var orderToDelete = connection.Заказ.Find(product.ID_Заказа);
                        if (orderToDelete != null)
                        {
                            connection.Заказ.Remove(orderToDelete);
                        }
                    }

                    connection.SaveChanges();
                    LoadProducts();
                    MessageBox.Show($"Заказ успешно оформлен! Сумма: {selectedProducts.Sum(p => p.Summa):N2} руб.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}\n{ex.InnerException?.Message}");
                }
            }
        }

        private void Button_Click_3(object sender, RoutedEventArgs e)
        {
            if (selectedProducts.Count == 0)
            {
                MessageBox.Show("Вы не выбрали ни одного заказа для удаления");
                return;
            }

            var result = MessageBox.Show(
                $"Удалить {selectedProducts.Count} выбранных заказов?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    foreach (var product in selectedProducts.ToList())
                    {
                        var orderToDelete = connection.Заказ.Find(product.ID_Заказа);
                        if (orderToDelete != null)
                        {
                            connection.Заказ.Remove(orderToDelete);
                        }
                    }
                    connection.SaveChanges();
                    LoadProducts();
                    MessageBox.Show("Выбранные заказы успешно удалены");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}");
                }
            }
        }
        private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is Заказ order)
            {
                var product = connection.Товары.Find(order.ID_Товара);
                if (product == null || product.Количество <= int.Parse(order.Количество))
                {
                    MessageBox.Show("Недостаточно товара на складе.");
                    return;
                }

                int newQuantity = int.Parse(order.Количество) + 1;
                order.Количество = newQuantity.ToString();
                order.Цена = newQuantity * (product.Цена ?? 0);

                connection.SaveChanges();
                LoadProducts();
                UpdateSelectedInfo();
            }
        }

        private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is Заказ order)
            {
                int currentQuantity = int.Parse(order.Количество);
                if (currentQuantity <= 1) return;

                var product = connection.Товары.Find(order.ID_Товара);
                int newQuantity = currentQuantity - 1;
                order.Количество = newQuantity.ToString();
                order.Цена = newQuantity * (product.Цена ?? 0);

                connection.SaveChanges();
                LoadProducts();
                UpdateSelectedInfo();
            }
        }

        private void CompleteOrderByClient(Заказ order)
        {
            var orderToDelete = connection.Заказ.Find(order.ID_Заказа);
            if (orderToDelete != null)
            {
                var product = connection.Товары.Find(order.ID_Товара);
                decimal pricePerItem = product?.Цена ?? 0;
                int quantity = int.Parse(order.Количество);
                decimal totalPrice = quantity * pricePerItem;

                AddToPurchaseHistory(orderToDelete, "Оформлен", totalPrice);
                connection.Заказ.Remove(orderToDelete);
                connection.SaveChanges();

                allProducts.Remove(order);
                kar.ItemsSource = null;
                kar.ItemsSource = allProducts;
                UpdateSelectedInfo();

                MessageBox.Show($"Заказ оформлен. Сумма: {totalPrice.ToString("0.00")}");
            }
        }

        private void AddToPurchaseHistory(Заказ order, string status, decimal totalPrice)
        {
            int newHistoryId = connection.История_покупок.Any() ?
                connection.История_покупок.Max(h => h.ID_Истории) + 1 : 1;

            connection.История_покупок.Add(new История_покупок
            {
                ID_Истории = newHistoryId,
                ID_Заказа = order.ID_Заказа,
                ID_Клиента = order.ID_Клиента,
                Назнвание = order.Назнвание,
                Количество = order.Количество,
                Цена = totalPrice,
                Дата = order.Дата,
                Статус = status,
                ID_Сотрудника = order.ID_Сотрудника
            });
            connection.SaveChanges();
        }

        private void kar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
