using System;
using System.Linq;
using System.Windows;

namespace ElectroShop
{
    public partial class CartWindow : Window
    {
        public bool OrderPlaced { get; private set; }
        public bool OpenCatalog { get; private set; }

        public CartWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => { SetupBuyer(); Reload(); };
        }

        private void SetupBuyer()
        {
            var u = AppSession.CurrentUser;
            if (u == null) return;
            if (!u.IsEmployee)
            {
                BuyerLabel.Text = "Покупатель: " + u.FullName;
                ClientCombo.Visibility = Visibility.Collapsed;
                ClientColumn.Width = new GridLength(0);
                ClientGap.Width = new GridLength(0);
            }
            else
            {
                BuyerLabel.Text = "Клиент:";
                var clients = ShopService.GetClients();
                ClientCombo.ItemsSource = clients;
                if (clients.Count > 0) ClientCombo.SelectedIndex = 0;
            }
        }

        private void Reload()
        {
            try
            {
                foreach (var item in AppSession.Cart.ToList())
                {
                    var fresh = ShopService.GetProduct(item.Product.Id);
                    if (fresh == null || fresh.Stock <= 0 || !fresh.IsActive)
                    {
                        AppSession.RemoveFromCart(item.Product.Id);
                        continue;
                    }
                    item.Product = fresh;
                    if (item.Quantity > fresh.Stock) AppSession.SetQuantity(fresh.Id, fresh.Stock);
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось обновить остатки: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }

            var items = AppSession.Cart.ToList();
            CartItems.ItemsSource = items;
            bool empty = items.Count == 0;
            EmptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            CartItems.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            TotalCountText.Text = "Товаров: " + AppSession.CartCount + " шт";
            TotalText.Text = AppSession.CartTotal.ToString("N2") + " ₽";
            ClearButton.IsEnabled = !empty;
            CheckoutButton.IsEnabled = !empty;
            SubtitleText.Text = empty ? "Добавьте товары из каталога" : "Проверьте состав заказа перед оформлением — остаток спишется при оформлении";
        }

        private void Minus_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var item = AppSession.Cart.FirstOrDefault(i => i.Product.Id == id);
            if (item == null) return;
            AppSession.SetQuantity(id, item.Quantity - 1);
            Reload();
        }

        private void Plus_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var item = AppSession.Cart.FirstOrDefault(i => i.Product.Id == id);
            if (item == null) return;
            if (item.Quantity >= item.Product.Stock)
            {
                ErrorText.Text = "На складе доступно " + item.Product.Stock + " шт товара «" + item.Product.Name + "».";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            AppSession.SetQuantity(id, item.Quantity + 1);
            Reload();
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            AppSession.RemoveFromCart(id);
            ErrorText.Visibility = Visibility.Collapsed;
            Reload();
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.Cart.Count == 0) return;
            if (!Ui.Confirm(this, "Очистить корзину?", "Очистка корзины")) return;
            AppSession.ClearCart();
            Reload();
        }

        private void Checkout_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            if (AppSession.Cart.Count == 0)
            {
                ErrorText.Text = "Корзина пуста.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            int clientId = 0;
            if (!AppSession.CurrentUser.IsEmployee)
            {
                clientId = AppSession.CurrentUser.Id;
            }
            else
            {
                if (ClientCombo.SelectedValue == null)
                {
                    ErrorText.Text = "Выберите клиента, для которого оформляется заказ.";
                    ErrorText.Visibility = Visibility.Visible;
                    return;
                }
                clientId = Convert.ToInt32(ClientCombo.SelectedValue);
            }
            var comment = (CommentBox.Text ?? "").Trim();
            if (comment.Length > 500)
            {
                ErrorText.Text = "Комментарий не должен превышать 500 символов.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            try
            {
                int orderId = ShopService.Checkout(clientId, comment);
                Audit.Write("Создание заказа", "Заказ", "Оформлен заказ З-" + orderId.ToString("D5") + " на сумму " + AppSession.CartTotal.ToString("N2") + " ₽");
                AppSession.ClearCart();
                OrderPlaced = true;
                Ui.Info(this, "Заказ З-" + orderId.ToString("D5") + " успешно оформлен!\n\nСтатус: Новый. Остатки товаров списаны со склада.", "Заказ оформлен");
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
                ErrorText.Visibility = Visibility.Visible;
                Reload();
            }
        }

        private void GoCatalog_Click(object sender, RoutedEventArgs e)
        {
            OpenCatalog = true;
            Close();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
