using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElectroShop
{
    public class StatusFilterOption
    {
        public string Value { get; set; }
        public string Title { get; set; }
    }

    public partial class OrdersPage : UserControl, IPage
    {
        private readonly MainWindow _host;
        private bool _loading;

        public OrdersPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
            _loading = true;
            var opts = new List<StatusFilterOption> { new StatusFilterOption { Value = "", Title = "Все статусы" } };
            opts.Add(new StatusFilterOption { Value = StatusHelper.New, Title = StatusHelper.Title(StatusHelper.New) });
            opts.Add(new StatusFilterOption { Value = StatusHelper.Assembling, Title = StatusHelper.Title(StatusHelper.Assembling) });
            opts.Add(new StatusFilterOption { Value = StatusHelper.Ready, Title = StatusHelper.Title(StatusHelper.Ready) });
            opts.Add(new StatusFilterOption { Value = StatusHelper.Issued, Title = StatusHelper.Title(StatusHelper.Issued) });
            opts.Add(new StatusFilterOption { Value = StatusHelper.Cancelled, Title = StatusHelper.Title(StatusHelper.Cancelled) });
            StatusCombo.ItemsSource = opts;
            StatusCombo.SelectedIndex = 0;
            _loading = false;
        }

        public void Reload()
        {
            bool client = AppSession.CurrentUser != null && !AppSession.CurrentUser.IsEmployee;
            ClientCol.Visibility = client ? Visibility.Collapsed : Visibility.Visible;
            EmployeeCol.Visibility = client ? Visibility.Collapsed : Visibility.Visible;
            HintText.Text = client
                ? "Здесь отображаются только ваши заказы. Двойной клик открывает состав заказа."
                : "Двойной клик по строке открывает состав заказа и управление статусами.";
            EmptyCatalogButton.Visibility = client ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            if (_loading) return;
            try
            {
                bool client = AppSession.CurrentUser != null && !AppSession.CurrentUser.IsEmployee;
                int clientId = client ? AppSession.CurrentUser.Id : 0;
                string status = Convert.ToString(StatusCombo.SelectedValue) ?? "";
                var rows = ShopService.GetOrders(status, SearchBox.Text ?? "", clientId);
                OrdersGrid.ItemsSource = rows;
                OrdersGrid.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                EmptyPanel.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                FoundText.Text = "Найдено: " + rows.Count;
                if (client && rows.Count == 0)
                {
                    EmptyTitle.Text = "У вас пока нет заказов";
                    EmptyHint.Text = "Добавьте товары в корзину и оформите первый заказ.";
                }
                else
                {
                    EmptyTitle.Text = "Заказы не найдены";
                    EmptyHint.Text = "Измените запрос или выберите другой статус.";
                }
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить заказы: " + ex.Message);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            _loading = true;
            SearchBox.Text = "";
            StatusCombo.SelectedIndex = 0;
            _loading = false;
            LoadOrders();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void GoCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Current != null) MainWindow.Current.Navigate("catalog");
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            OpenOrder(id);
        }

        private void OrdersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = OrdersGrid.SelectedItem as OrderRow;
            if (row != null) OpenOrder(row.Id);
        }

        private void OpenOrder(int id)
        {
            var w = new OrderWindow(id) { Owner = Window.GetWindow(this) };
            w.ShowDialog();
            LoadOrders();
        }
    }
}
