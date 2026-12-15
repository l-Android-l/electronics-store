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
    /// Логика взаимодействия для Dobav.xaml
    /// </summary>
    public partial class Dobav : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Dobav(Window ownerWindow = null)
        {
            InitializeComponent();
            if (ownerWindow != null)
            {
                Owner = ownerWindow;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            LoadKateg();
        }

        public void LoadKateg()
        {
            try
            {
                var kat = connection.Справочник_Категории.AsEnumerable().Select(s => s.Категория?.ToString()).Where(d => !string.IsNullOrEmpty(d)).Distinct().ToList();
                kateg.ItemsSource = kat;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке категорий: {ex.Message}");
            }
        }

        private void fio_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void adres_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void pone_TextChanged(object sender, TextChangedEventArgs e)
        {
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string nazv = naz.Text;
            string koli = kol.Text;
            string then = thena.Text;
            string kategoriyName = kateg.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(nazv) || string.IsNullOrWhiteSpace(koli) ||
                string.IsNullOrWhiteSpace(then) || string.IsNullOrWhiteSpace(kategoriyName))
            {
                MessageBox.Show("Пожалуйста, заполните все поля.");
                return;
            }

            int maxTovarId = connection.Товары.Any() ? connection.Товары.Max(t => t.ID_Товара) : 0;
            int newTovarId = maxTovarId + 1;
            int maxCardId = connection.Карточка_товара.Any() ? connection.Карточка_товара.Max(t => t.ID_Карточки) : 0;
            int newCardId = maxCardId + 1;

            var card = new Карточка_товара
            {
                ID_Карточки = newCardId,
            };
            connection.Карточка_товара.Add(card);
            connection.SaveChanges();

            Никултитул man = new Никултитул();
            man.ID_Товара = newTovarId;

            try
            {
                man.Цена = string.IsNullOrWhiteSpace(then) ? 0 : decimal.Parse(then);
            }
            catch (FormatException)
            {
                MessageBox.Show("Пожалуйста, введите корректное значение для цены.");
                return;
            }
            catch (OverflowException)
            {
                MessageBox.Show("Слишком большое значение для цены.");
                return;
            }

            connection.Никултитул.Add(man);

            int? quantity = null;
            try
            {
                quantity = string.IsNullOrWhiteSpace(koli) ? (int?)null : int.Parse(koli);
            }
            catch (FormatException)
            {
                MessageBox.Show("Пожалуйста, введите корректное значение для количества.");
                return;
            }
            catch (OverflowException)
            {
                MessageBox.Show("Слишком большое значение для количества.");
                return;
            }

            Товары user = new Товары();
            user.ID_Товара = newTovarId;
            user.Назнвание = nazv;
            user.Количество = quantity;
            user.Цена = man.Цена;
            user.Категория = kategoriyName;
            user.ID_Карточки = card.ID_Карточки;
            connection.Товары.Add(user);

            using (var transaction = connection.Database.BeginTransaction())
            {
                connection.SaveChanges();
                transaction.Commit();
                MessageBox.Show("Товар добавлен!");
                Close();
                    
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            var dobavKategWindow = new Dobav_Kateg(this);
            dobavKategWindow.Show();
        }

        private void Dolzn_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}

