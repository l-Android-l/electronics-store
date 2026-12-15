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
    /// Логика взаимодействия для Redacted.xaml
    /// </summary>
    public partial class Redacted : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Товары usert = null;
        public event Action DataUpdated;

        public Redacted(Товары _user, Window ownerWindow = null)
        {
            InitializeComponent();
            naz.Text = _user.Назнвание;
            kol.Text = _user.Количество?.ToString() ?? string.Empty;
            thena.Text = _user.Цена?.ToString() ?? string.Empty;
            kateg.Text = _user.Категория;
            usert = _user;

            if (ownerWindow != null)
            {
                Owner = ownerWindow;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            LoadKateg1();
        }

        public void LoadKateg1()
        {
            try
            {
                if (connection != null)
                {
                    connection.Dispose();
                }
                connection = new Магазин_электротехникиEntities();

                var dolznosti = connection.Справочник_Категории.ToList();

                kateg.ItemsSource = dolznosti;
                kateg.DisplayMemberPath = "Категория";
                kateg.SelectedValuePath = "ID_Категории";

                if (usert != null && !string.IsNullOrEmpty(usert.Категория))
                {
                    var current = dolznosti.FirstOrDefault(d => d.Категория == usert.Категория);
                    if (current != null)
                    {
                        kateg.SelectedItem = current;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке должностей: {ex.Message}");
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(naz.Text))
                {
                    MessageBox.Show("Введите название товара");
                    return;
                }

                if (!int.TryParse(kol.Text, out int parsedQuantity) || parsedQuantity < 0)
                {
                    MessageBox.Show("Введите корректное количество (целое число, больше или равно 0)");
                    return;
                }

                if (!decimal.TryParse(thena.Text, out decimal parsedPrice) || parsedPrice <= 0)
                {
                    MessageBox.Show("Введите корректную цену (положительное число)");
                    return;
                }

                if (kateg.SelectedItem == null)
                {
                    MessageBox.Show("Выберите категорию");
                    return;
                }

                using (var transaction = connection.Database.BeginTransaction())
                {
                    try
                    {
                        var product = connection.Товары.Find(usert.ID_Товара);
                        if (product == null)
                        {
                            MessageBox.Show("Товар не найден в базе данных");
                            return;
                        }

                        product.Назнвание = naz.Text.Trim();
                        product.Количество = parsedQuantity;
                        product.Категория = (kateg.SelectedItem as Справочник_Категории)?.Категория;
                        product.Цена = parsedPrice;

                        var priceRecord = connection.Никултитул.FirstOrDefault(p => p.ID_Товара == product.ID_Товара);
                        if (priceRecord != null)
                        {
                            priceRecord.Цена = parsedPrice;
                        }
                        else
                        {
                            connection.Никултитул.Add(new Никултитул
                            {
                                ID_Товара = product.ID_Товара,
                                Цена = parsedPrice
                            });
                        }

                        connection.SaveChanges();
                        transaction.Commit();
                        MessageBox.Show("Товар успешно обновлен!");
                        DataUpdated?.Invoke();
                        foreach (Window window in Application.Current.Windows)
                        {
                            if (window is MainWindow mainWindow)
                            {
                                mainWindow.Close();
                                break;
                            }
                        }
                        new MainWindow().Show();
                        Close();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ShowDetailedErrorMessage(ex);
                    }
                }
            }
            catch (Exception ex)
            {
                ShowDetailedErrorMessage(ex);
            }
        }

        private void ShowDetailedErrorMessage(Exception ex)
        {
            string errorMessage = $"Ошибка: {ex.Message}";

            if (ex.InnerException != null)
            {
                errorMessage += $"\nВнутренняя ошибка: {ex.InnerException.Message}";

                if (ex.InnerException.InnerException != null)
                {
                    errorMessage += $"\nДетали: {ex.InnerException.InnerException.Message}";
                }
            }

            MessageBox.Show(errorMessage, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            var selectedKateghnost = kateg.SelectedItem as Справочник_Категории;

            if (selectedKateghnost == null)
            {
                MessageBox.Show("Вы не выбрали должность для редактирования");
                return;
            }
            try
            {
                new Redact_Kateg(selectedKateghnost, this).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии редактора должности: {ex.Message}");
            }
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            var selectedDolzhnost = kateg.SelectedItem as Справочник_Категории;

            if (selectedDolzhnost == null)
            {
                MessageBox.Show("Вы не выбрали должность для удаления");
                return;
            }

            try
            {
                using (var newContext = new Магазин_электротехникиEntities())
                {
                    var dolzhnostToDelete = newContext.Справочник_Категории
                        .FirstOrDefault(d => d.ID_Категории == selectedDolzhnost.ID_Категории);

                    if (dolzhnostToDelete == null)
                    {
                        MessageBox.Show("Должность не найдена в базе данных");
                        return;
                    }
                    bool isUsed = newContext.Товары.AsEnumerable().Any(s => s.Категория == dolzhnostToDelete.Категория.ToString());

                    newContext.Справочник_Категории.Remove(dolzhnostToDelete);
                    newContext.SaveChanges();
                }

                LoadKateg1();
                MessageBox.Show("Категория успешно удалена");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        private void Dolzn_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
        private void pone_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void adres_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void fio_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
