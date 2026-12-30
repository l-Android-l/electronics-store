using System;
using System.Windows;

namespace ElectroShop
{
    public partial class OrderWindow : Window
    {
        private readonly int _orderId;
        private OrderRow _order;

        public OrderWindow(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            Loaded += (s, e) => Reload();
        }

        private void Reload()
        {
            try
            {
                _order = ShopService.GetOrder(_orderId);
                if (_order == null) { Ui.Error(this, "Заказ не найден."); Close(); return; }
                var o = _order;
                Title = "Заказ " + o.Number;
                TitleText.Text = "Заказ " + o.Number;
                DateText.Text = "Создан " + o.CreatedText;
                StatusText.Text = o.StatusText;
                StatusChip.Background = o.StatusBg;
                StatusText.Foreground = o.StatusBrush;
                ClientText.Text = o.ClientName;
                EmployeeText.Text = o.EmployeeText;
                ItemsCountText.Text = o.ItemsText;
                CommentPanel.Visibility = string.IsNullOrWhiteSpace(o.Comment) ? Visibility.Collapsed : Visibility.Visible;
                CommentText.Text = o.Comment ?? "";
                ItemsGrid.ItemsSource = ShopService.GetOrderItems(o.Id);
                TotalText.Text = o.TotalText;

                bool canManage = AppSession.CanChangeOrderStatus;
                string next = null, nextTitle = null;
                switch (o.Status)
                {
                    case StatusHelper.New: next = StatusHelper.Assembling; nextTitle = "Взять в сборку"; break;
                    case StatusHelper.Assembling: next = StatusHelper.Ready; nextTitle = "Готов к выдаче"; break;
                    case StatusHelper.Ready: next = StatusHelper.Issued; nextTitle = "Выдать заказ"; break;
                }
                bool terminal = o.Status == StatusHelper.Issued || o.Status == StatusHelper.Cancelled;
                NextStatusButton.Visibility = canManage && next != null ? Visibility.Visible : Visibility.Collapsed;
                NextStatusButton.Content = nextTitle ?? "";
                CancelOrderButton.Visibility = canManage && !terminal ? Visibility.Visible : Visibility.Collapsed;

                if (o.Status == StatusHelper.Issued)
                {
                    NoteText.Text = "Заказ выдан клиенту и закрыт.";
                    NoteText.Visibility = Visibility.Visible;
                }
                else if (o.Status == StatusHelper.Cancelled)
                {
                    NoteText.Text = "Заказ отменён, остатки товаров возвращены на склад.";
                    NoteText.Visibility = Visibility.Visible;
                }
                else if (!canManage)
                {
                    NoteText.Text = "Статус заказа изменяет сотрудник магазина.";
                    NoteText.Visibility = Visibility.Visible;
                }
                else
                {
                    NoteText.Visibility = Visibility.Collapsed;
                }
                ErrorText.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось загрузить заказ: " + ex.Message);
            }
        }

        private void NextStatus_Click(object sender, RoutedEventArgs e)
        {
            if (_order == null) return;
            string next, nextTitle;
            switch (_order.Status)
            {
                case StatusHelper.New: next = StatusHelper.Assembling; nextTitle = "В сборке"; break;
                case StatusHelper.Assembling: next = StatusHelper.Ready; nextTitle = "Готов"; break;
                case StatusHelper.Ready: next = StatusHelper.Issued; nextTitle = "Выдан"; break;
                default: return;
            }
            if (next == StatusHelper.Issued && !Ui.Confirm(this, "Подтвердить выдачу заказа " + _order.Number + " клиенту?", "Выдача заказа")) return;
            try
            {
                string oldTitle = StatusHelper.Title(_order.Status);
                ShopService.ChangeOrderStatus(_order.Id, next);
                Audit.Write("Изменение статуса заказа", "Заказ", "Заказ " + _order.Number + ": " + oldTitle + " → " + nextTitle);
                Reload();
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }

        private void CancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_order == null) return;
            if (!Ui.Confirm(this, "Отменить заказ " + _order.Number + "?\n\nТовары будут возвращены на склад, отменить действие нельзя.", "Отмена заказа")) return;
            try
            {
                ShopService.ChangeOrderStatus(_order.Id, StatusHelper.Cancelled);
                Audit.Write("Отмена заказа", "Заказ", "Заказ " + _order.Number + " отменён, остаток возвращён на склад");
                Reload();
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
