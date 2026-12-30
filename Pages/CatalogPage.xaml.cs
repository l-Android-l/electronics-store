using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ElectroShop
{
    public class SortOption
    {
        public string Title { get; set; }
        public string Value { get; set; }
    }

    public partial class CatalogPage : UserControl, IPage
    {
        private readonly MainWindow _host;
        private bool _loading;
        private DispatcherTimer _toastTimer;

        public CatalogPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
            _loading = true;
            SortCombo.ItemsSource = new List<SortOption>
            {
                new SortOption { Title = "По названию", Value = "name" },
                new SortOption { Title = "Цена: по возрастанию", Value = "price_asc" },
                new SortOption { Title = "Цена: по убыванию", Value = "price_desc" },
                new SortOption { Title = "По остатку (меньше сначала)", Value = "stock" },
            };
            SortCombo.SelectedValue = "name";
            _loading = false;
        }

        public void Reload()
        {
            AddButton.Visibility = AppSession.CanEditProducts ? Visibility.Visible : Visibility.Collapsed;
            LoadCategories();
            LoadProducts();
        }

        private void LoadCategories()
        {
            int selectedId = 0;
            if (CategoryCombo.SelectedItem is Category prev) selectedId = prev.Id;
            bool wasLoading = _loading;
            _loading = true;
            try
            {
                var list = new List<Category> { new Category { Id = 0, Name = "Все категории" } };
                list.AddRange(ShopService.GetCategories());
                CategoryCombo.ItemsSource = list;
                CategoryCombo.SelectedItem = list.FirstOrDefault(c => c.Id == selectedId) ?? list[0];
            }
            finally { _loading = wasLoading; }
        }

        private void LoadProducts()
        {
            if (_loading) return;
            try
            {
                int cat = CategoryCombo.SelectedItem is Category c ? c.Id : 0;
                string sort = Convert.ToString(SortCombo.SelectedValue) ?? "name";
                var items = ShopService.GetProducts(SearchBox.Text ?? "", cat, sort);
                CatalogItems.ItemsSource = items;
                CatalogItems.Visibility = items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                EmptyPanel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                FoundText.Text = "Найдено товаров: " + items.Count;
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить каталог: " + ex.Message);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            _loading = true;
            SearchBox.Text = "";
            if (CategoryCombo.Items.Count > 0) CategoryCombo.SelectedIndex = 0;
            SortCombo.SelectedValue = "name";
            _loading = false;
            LoadProducts();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var w = new ProductEditWindow(null) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) Reload();
        }

        private void Details_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var w = new ProductCardWindow(id) { Owner = Window.GetWindow(this) };
            w.ShowDialog();
            Reload();
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var product = ShopService.GetProduct(id);
            if (product == null) return;
            if (product.Stock <= 0)
            {
                Ui.Error(_host, "Товара «" + product.Name + "» нет в наличии.");
                return;
            }
            int already = AppSession.Cart.Where(i => i.Product.Id == product.Id).Sum(i => i.Quantity);
            if (already >= product.Stock)
            {
                Ui.Error(_host, "В корзине уже максимальное доступное количество товара «" + product.Name + "» (" + product.Stock + " шт).");
                return;
            }
            AppSession.AddToCart(product, 1);
            ShowToast("«" + product.Name + "» добавлен в корзину");
        }

        private void ShowToast(string text)
        {
            ToastText.Text = text;
            Toast.Visibility = Visibility.Visible;
            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
                _toastTimer.Tick += (s, e) => { _toastTimer.Stop(); Toast.Visibility = Visibility.Collapsed; };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }
    }
}
