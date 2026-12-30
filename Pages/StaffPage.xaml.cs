using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElectroShop
{
    public partial class StaffPage : UserControl, IPage
    {
        private readonly MainWindow _host;

        public StaffPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
        }

        public void Reload() { LoadStaff(); }

        private void LoadStaff()
        {
            try
            {
                var rows = ShopService.GetEmployees(SearchBox.Text ?? "");
                StaffGrid.ItemsSource = rows;
                StaffGrid.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                EmptyPanel.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                FoundText.Text = "Найдено: " + rows.Count;
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить сотрудников: " + ex.Message);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e) { LoadStaff(); }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            LoadStaff();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var w = new EmployeeEditWindow(null) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadStaff();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            OpenEdit(id);
        }

        private void StaffGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = StaffGrid.SelectedItem as EmployeeRow;
            if (row != null) OpenEdit(row.Id);
        }

        private void OpenEdit(int id)
        {
            var w = new EmployeeEditWindow(id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadStaff();
        }
    }
}
