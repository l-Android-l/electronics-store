using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElectroShop
{
    public partial class ClientsPage : UserControl, IPage
    {
        private readonly MainWindow _host;

        public ClientsPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
        }

        public void Reload()
        {
            bool can = AppSession.CanManageClients;
            AddButton.Visibility = can ? Visibility.Visible : Visibility.Collapsed;
            EditCol.Visibility = can ? Visibility.Visible : Visibility.Collapsed;
            LoadClients();
        }

        private void LoadClients()
        {
            try
            {
                var rows = ShopService.GetClients(SearchBox.Text ?? "");
                ClientsGrid.ItemsSource = rows;
                ClientsGrid.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                EmptyPanel.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                FoundText.Text = "Найдено: " + rows.Count;
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить клиентов: " + ex.Message);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e) { LoadClients(); }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            LoadClients();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var w = new ClientEditWindow(null) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadClients();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (!AppSession.CanManageClients) return;
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var w = new ClientEditWindow(id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadClients();
        }

        private void ClientsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!AppSession.CanManageClients) return;
            var row = ClientsGrid.SelectedItem as ClientRow;
            if (row == null) return;
            var w = new ClientEditWindow(row.Id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadClients();
        }
    }
}
