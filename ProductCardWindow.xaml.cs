using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ElectroShop
{
    public partial class ProductCardWindow : Window
    {
        private readonly int _productId;
        private Product _product;
        private ReviewRow _myReview;

        public ProductCardWindow(int productId)
        {
            InitializeComponent();
            _productId = productId;
            Loaded += (s, e) => Reload();
        }

        private void Reload()
        {
            try
            {
                _product = ShopService.GetProduct(_productId);
                if (_product == null)
                {
                    Ui.Error(this, "Товар не найден или удалён.");
                    Close();
                    return;
                }
                var p = _product;
                Title = p.Name + " — Карточка товара";
                CategoryText.Text = (p.Category ?? "Без категории").ToUpperInvariant();
                NameText.Text = p.Name;
                ArticleText.Text = "Артикул: " + (p.Article ?? "—");
                PriceText.Text = p.PriceText;
                StockText.Text = p.StockText;
                StockChip.Background = p.StockBg;
                StockText.Foreground = p.StockBrush;
                DescriptionText.Text = string.IsNullOrWhiteSpace(p.Description) ? "Описание не заполнено." : p.Description;
                SpecsText.Text = string.IsNullOrWhiteSpace(p.Specs) ? "Характеристики не указаны." : p.Specs;
                ProductImage.Source = Ui.BytesToImage(p.Photo, 640);

                var client = AppSession.CurrentUser != null && !AppSession.CurrentUser.IsEmployee ? AppSession.CurrentUser : null;
                var reviews = ShopService.GetReviews(_productId);
                foreach (var r in reviews)
                {
                    r.IsMine = client != null && r.ClientId == client.Id;
                    r.CanDelete = r.IsMine || AppSession.IsInRole("admin");
                }
                _myReview = client != null ? reviews.FirstOrDefault(r => r.IsMine) : null;
                ReviewsItems.ItemsSource = reviews;
                ReviewsEmpty.Visibility = reviews.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                double avg = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;
                RatingValue.Text = avg.ToString("0.0");
                int full = (int)Math.Round(avg, MidpointRounding.AwayFromZero);
                full = Math.Max(0, Math.Min(5, full));
                RatingStars.Text = new string('★', full) + new string('☆', 5 - full);
                RatingCount.Text = reviews.Count + " " + Plural(reviews.Count, "отзыв", "отзыва", "отзывов");

                bool isClient = client != null;
                MyReviewEditButton.Visibility = isClient && _myReview != null ? Visibility.Visible : Visibility.Collapsed;
                MyReviewDeleteButton.Visibility = isClient && _myReview != null ? Visibility.Visible : Visibility.Collapsed;
                AddReviewButton.Visibility = isClient && _myReview == null ? Visibility.Visible : Visibility.Collapsed;
                ReviewHint.Visibility = !isClient ? Visibility.Visible : Visibility.Collapsed;

                EditButton.Visibility = AppSession.CanEditProducts ? Visibility.Visible : Visibility.Collapsed;

                if (p.Stock <= 0)
                {
                    AddToCartButton.IsEnabled = false;
                    AddToCartButton.Content = "Нет в наличии";
                }
                else
                {
                    AddToCartButton.IsEnabled = true;
                    AddToCartButton.Content = "В корзину";
                }
                if (!int.TryParse(QtyBox.Text, out int q) || q < 1) QtyBox.Text = "1";
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось загрузить товар: " + ex.Message);
            }
        }

        private static string Plural(int n, string one, string few, string many)
        {
            int mod10 = n % 10, mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return one;
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few;
            return many;
        }

        private void QtyMinus_Click(object sender, RoutedEventArgs e)
        {
            int q = 1;
            int.TryParse(QtyBox.Text, out q);
            QtyBox.Text = Math.Max(1, q - 1).ToString();
        }

        private void QtyPlus_Click(object sender, RoutedEventArgs e)
        {
            int q = 1;
            int.TryParse(QtyBox.Text, out q);
            int max = _product != null ? Math.Max(1, _product.Stock) : 1;
            QtyBox.Text = Math.Min(max, q + 1).ToString();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var w = new ProductEditWindow(_productId) { Owner = this };
            if (w.ShowDialog() == true) { Reload(); AddedText.Text = ""; }
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (_product == null) return;
            int qty;
            if (!int.TryParse((QtyBox.Text ?? "").Trim(), out qty) || qty < 1)
            {
                Ui.Error(this, "Укажите корректное количество (целое число больше нуля).");
                return;
            }
            var fresh = ShopService.GetProduct(_product.Id);
            if (fresh == null) { Ui.Error(this, "Товар больше недоступен."); return; }
            int already = AppSession.Cart.Where(i => i.Product.Id == fresh.Id).Sum(i => i.Quantity);
            int available = fresh.Stock - already;
            if (available <= 0)
            {
                Ui.Error(this, "В корзине уже максимальное доступное количество этого товара (" + fresh.Stock + " шт).");
                return;
            }
            if (qty > available)
            {
                Ui.Error(this, "Недостаточно товара на складе: доступно " + available + " шт" + (already > 0 ? " (в корзине уже " + already + " шт)" : "") + ".");
                return;
            }
            AppSession.AddToCart(fresh, qty);
            AddedText.Text = "Добавлено в корзину: " + qty + " шт";
        }

        private void AddReview_Click(object sender, RoutedEventArgs e)
        {
            var w = new ReviewWindow(_productId, null) { Owner = this };
            if (w.ShowDialog() == true) Reload();
        }

        private void EditMyReview_Click(object sender, RoutedEventArgs e)
        {
            if (_myReview == null) return;
            var w = new ReviewWindow(_productId, _myReview) { Owner = this };
            if (w.ShowDialog() == true) Reload();
        }

        private void DeleteMyReview_Click(object sender, RoutedEventArgs e)
        {
            if (_myReview == null) return;
            DeleteReviewById(_myReview.Id);
        }

        private void DeleteReview_Click(object sender, RoutedEventArgs e)
        {
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            DeleteReviewById(id);
        }

        private void DeleteReviewById(int id)
        {
            if (!Ui.Confirm(this, "Удалить отзыв? Это действие нельзя отменить.", "Удаление отзыва")) return;
            try
            {
                Db.Execute("DELETE FROM dbo.Reviews WHERE Id = @id", Db.P("id", id));
                Audit.Write("Удаление отзыва", "Отзыв", "Удалён отзыв №" + id);
                Reload();
            }
            catch (Exception ex) { Ui.Error(this, "Не удалось удалить отзыв: " + ex.Message); }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
