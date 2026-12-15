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
    /// Логика взаимодействия для Istoriy.xaml
    /// </summary>
    public partial class Istoriy : Window
    {
        private Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        private List<История_покупок> allHistory;

        public Istoriy(Window ownerWindow = null)
        {
            InitializeComponent();
            var allDates = connection.История_покупок
                .Where(h => CurrentUser.IsClientLoggedIn ? h.ID_Клиента == CurrentUser.Client.ID_Клиента : true)
                .Select(h => h.Дата)
                .ToList();

            if (allDates.Any())
            {
                dateFrom.SelectedDate = allDates.Min();
                dateTo.SelectedDate = allDates.Max();
            }
            else
            {
                dateFrom.SelectedDate = DateTime.Today.AddMonths(-1);
                dateTo.SelectedDate = DateTime.Today;
            }

            LoadHistory();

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

        private void LoadHistory()
        {
            try
            {
                IQueryable<История_покупок> query = connection.История_покупок;

                if (CurrentUser.IsClientLoggedIn)
                {
                    query = query.Where(h => h.ID_Клиента == CurrentUser.Client.ID_Клиента);
                }

                if (dateFrom.SelectedDate.HasValue)
                {
                    query = query.Where(h => h.Дата >= dateFrom.SelectedDate.Value);
                }

                if (dateTo.SelectedDate.HasValue)
                {
                    DateTime endDate = dateTo.SelectedDate.Value.AddDays(1);
                    query = query.Where(h => h.Дата < endDate);
                }

                query = query.OrderByDescending(h => h.Дата);

                allHistory = query.ToList();
                ist.ItemsSource = allHistory;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории: {ex.Message}");
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы действительно хотите удалить ВСЮ историю покупок?\nЭто действие нельзя отменить!","Подтверждение удаления",MessageBoxButton.YesNo,MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    var allHistory = connection.История_покупок.ToList();
                    connection.История_покупок.RemoveRange(allHistory);
                    int count = connection.SaveChanges();

                    MessageBox.Show($"Удалено записей: {count}");
                    LoadHistory();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.InnerException?.Message ?? ex.Message}");
                }
            }
        }

        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadHistory();
        }

        private void ButtonResetFilter_Click(object sender, RoutedEventArgs e)
        {
            dateFrom.SelectedDate = DateTime.Today.AddMonths(-1);
            dateTo.SelectedDate = DateTime.Today;
            LoadHistory();
        }

        private void kar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void ChangeDateButton_Click(object sender, RoutedEventArgs e)
        {
            if (ist.SelectedItem is История_покупок selectedItem && selectedItem.Дата.HasValue)
            {
                var dateWindow = new DateChangeWindow(selectedItem.Дата.Value);
                if (dateWindow.ShowDialog() == true)
                {
                    try
                    {
                        var historyItem = connection.История_покупок.Find(selectedItem.ID_Истории);
                        if (historyItem != null)
                        {
                            historyItem.Дата = dateWindow.NewDate;
                            connection.SaveChanges();
                            LoadHistory();
                            MessageBox.Show("Дата успешно изменена");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при изменении даты: {ex.Message}");
                    }
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите запись с корректной датой для изменения");
            }
        }
    }
}
