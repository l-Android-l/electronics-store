using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Яковлев
{
    public partial class zakaz : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Товары usert = null;
        private int _value = 1;
        private int _maxQuantity;
        private decimal _pricePerItem;
        private decimal _totalPrice;

        public zakaz(Товары user, Window ownerWindow = null)
        {
            InitializeComponent();
            usert = user;

            naz.Content = user.Назнвание;
            _pricePerItem = user.Цена ?? 0;
            thena.Content = _pricePerItem.ToString("0.00");
            _maxQuantity = user.Количество ?? 1;

            txtValue.Text = _value.ToString();
            UpdateTotalPrice();
            UpdateButtonsState();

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

        private void UpdateTotalPrice()
        {
            _totalPrice = _value * _pricePerItem;
            totalPriceLabel.Content = _totalPrice.ToString("0.00");
        }

        private void btnMinus_Click(object sender, RoutedEventArgs e)
        {
            if (_value > 1)
            {
                _value--;
                txtValue.Text = _value.ToString();
                UpdateTotalPrice();
                UpdateButtonsState();
            }
        }

        private void btnPlus_Click(object sender, RoutedEventArgs e)
        {
            if (_value < _maxQuantity)
            {
                _value++;
                txtValue.Text = _value.ToString();
                UpdateTotalPrice();
                UpdateButtonsState();
            }
            else
            {
                MessageBox.Show($"Нельзя заказать больше {_maxQuantity} единиц товара.");
            }
        }

        private void UpdateButtonsState()
        {
            btnMinus.IsEnabled = _value > 1;
            btnPlus.IsEnabled = _value < _maxQuantity;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var product = connection.Товары.Find(usert.ID_Товара);
                if (product == null || product.Количество < _value)
                {
                    MessageBox.Show("Недостаточно товара на складе.");
                    return;
                }

                product.Количество -= _value;

                Никултитул existingPrice = connection.Никултитул.FirstOrDefault(x => x.Цена == _pricePerItem);
                if (existingPrice == null)
                {
                    existingPrice = new Никултитул { Цена = _pricePerItem };
                    connection.Никултитул.Add(existingPrice);
                    connection.SaveChanges();
                }

                int maxId = connection.Заказ.Any() ? connection.Заказ.Max(t => t.ID_Заказа) + 1 : 1;
                Заказ newOrder = new Заказ
                {
                    ID_Товара = usert.ID_Товара,
                    ID_Заказа = maxId,
                    Назнвание = usert.Назнвание,
                    Количество = _value.ToString(),
                    Цена = usert.Цена,
                    ID_Клиента = CurrentUser.IsClientLoggedIn ? CurrentUser.Client.ID_Клиента : (int?)null,
                    Дата = DateTime.Now,
                    ID_Сотрудника = null,
                    Статус = "В обработке"
                };

                connection.Заказ.Add(newOrder);
                connection.SaveChanges();

                MessageBox.Show($"Заказ успешно оформлен! Итоговая сумма: {_totalPrice.ToString("0.00")}");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.InnerException?.Message ?? ex.Message}");
            }
        }
    }
}