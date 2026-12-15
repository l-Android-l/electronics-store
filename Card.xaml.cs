using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Яковлев
{
    public partial class Card : Window
    {
        private Товары _product;
        private Магазин_электротехникиEntities _context = new Магазин_электротехникиEntities();

        public bool IsAdmin => CurrentUser.IsAdmin;
        public bool IsLoggedIn => CurrentUser.IsEmployeeLoggedIn || CurrentUser.IsClientLoggedIn;
        public Товары Product => _product;

        public Card(Товары product)
        {
            InitializeComponent();
            DataContext = this;
            _product = _context.Товары.Find(product.ID_Товара);

            if (_product.Карточка_товара == null)
            {
                _product.Карточка_товара = new Карточка_товара
                {
                    Назнвание = _product.Назнвание,
                    Цена = _product.Цена
                };
                _context.SaveChanges();
            }

            LoadProductData();
            LoadReviews();
        }

        private void LoadProductData()
        {
            TitleText.Text = _product.Назнвание;
            PriceText.Text = _product.Цена?.ToString("C2") ?? "не указана";
            CategoryText.Text = _product.Категория;
            QuantityText.Text = _product.Количество?.ToString() ?? "нет";
            DescriptionTextBox.Text = _product.Карточка_товара?.Описание ?? "";
            SpecsTextBox.Text = _product.Карточка_товара?.Характеристики ?? "";

            if (_product.Карточка_товара?.Картинка != null && _product.Карточка_товара.Картинка.Length > 0)
            {
                LoadProductImage(_product.Карточка_товара.Картинка);
            }
            else
            {
                ProductImage.Source = null;
            }
        }

        private void LoadProductImage(byte[] imageData)
        {
            try
            {
                using (var stream = new MemoryStream(imageData))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    ProductImage.Source = bitmap;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}");
            }
        }

        private void LoadReviews()
        {
            if (!string.IsNullOrEmpty(_product.Карточка_товара?.Отзывы))
            {
                var reviews = _product.Карточка_товара.Отзывы.Split(new[] { "|||" }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r =>
                    {
                        var parts = r.Split(new[] { ":::" }, StringSplitOptions.None);
                        return new Review
                        {
                            Author = parts.Length > 0 ? parts[0] : "Аноним",
                            Text = parts.Length > 1 ? parts[1] : string.Empty,
                            IsEditable = parts.Length > 0 && (CurrentUser.Client?.Никнейм == parts[0] || CurrentUser.IsAdmin)
                        };
                    }).ToList();

                ReviewsItemsControl.ItemsSource = reviews;
            }
        }

        private void AddImageButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg, *.jpeg, *.png)|*.jpg;*.jpeg;*.png|All files (*.*)|*.*",
                Title = "Выберите изображение товара"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    byte[] imageData = File.ReadAllBytes(openFileDialog.FileName);
                    _product.Карточка_товара.Картинка = imageData;
                    _context.SaveChanges();
                    LoadProductImage(imageData);
                    MessageBox.Show("Изображение успешно добавлено!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке изображения: {ex.Message}");
                }
            }
        }

        private void RemoveImageButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите удалить изображение товара?", "Подтверждение удаления", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                _product.Карточка_товара.Картинка = null;
                _context.SaveChanges();
                ProductImage.Source = null;
                MessageBox.Show("Изображение удалено");
            }
        }

        private void EditDescriptionBtn_Click(object sender, RoutedEventArgs e)
        {
            DescriptionTextBox.IsReadOnly = !DescriptionTextBox.IsReadOnly;
            DescriptionTextBox.Style = DescriptionTextBox.IsReadOnly? (Style)FindResource("ReadOnlyTextBox"): (Style)FindResource("EditableTextBox");
            EditDescriptionBtn.Content = DescriptionTextBox.IsReadOnly ? "Редактировать" : "Сохранить";

            if (!DescriptionTextBox.IsReadOnly)
            {
                DescriptionTextBox.Focus();
            }
            else
            {
                _product.Карточка_товара.Описание = DescriptionTextBox.Text;
                SaveChanges();
            }
        }

        private void EditSpecsBtn_Click(object sender, RoutedEventArgs e)
        {
            SpecsTextBox.IsReadOnly = !SpecsTextBox.IsReadOnly;
            SpecsTextBox.Style = SpecsTextBox.IsReadOnly? (Style)FindResource("ReadOnlyTextBox"): (Style)FindResource("EditableTextBox");

            EditSpecsBtn.Content = SpecsTextBox.IsReadOnly ? "Редактировать" : "Сохранить";

            if (!SpecsTextBox.IsReadOnly)
            {
                SpecsTextBox.Focus();
            }
            else
            {
                _product.Карточка_товара.Характеристики = SpecsTextBox.Text;
                SaveChanges();
            }
        }

        private void SaveChanges()
        {
            try
            {
                var validationErrors = _context.GetValidationErrors();
                if (validationErrors.Any())
                {
                    string errorMessage = "Ошибки валидации:\n";
                    foreach (var error in validationErrors)
                    {
                        foreach (var err in error.ValidationErrors)
                        {
                            errorMessage += $"- {err.PropertyName}: {err.ErrorMessage}\n";
                        }
                    }
                    MessageBox.Show(errorMessage);
                    return;
                }

                _context.SaveChanges();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
                Console.WriteLine(ex.ToString());
            }
        }

        private void AddReviewButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NewReviewTextBox.Text))
            {
                MessageBox.Show("Введите текст отзыва");
                return;
            }
            try
            {
                string author = CurrentUser.Client?.Никнейм ?? CurrentUser.Employee?.ФИО_Cотрудника ?? "Аноним";
                string reviewText = NewReviewTextBox.Text.Trim();

                if (reviewText.Length > 500)
                {
                    reviewText = reviewText.Substring(0, 500);
                    MessageBox.Show("Отзыв был сокращен до 500 символов");
                }

                string newReview = $"{author}:::{reviewText}";

                if (string.IsNullOrEmpty(_product.Карточка_товара.Отзывы))
                {
                    _product.Карточка_товара.Отзывы = newReview;
                }
                else
                {
                    _product.Карточка_товара.Отзывы += "|||" + newReview;
                }

                _context.SaveChanges();
                NewReviewTextBox.Clear();
                LoadReviews();
                MessageBox.Show("Ваш отзыв добавлен!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении отзыва: {ex.Message}");
            }
        }

        private void EditReview_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is Review review)
            {
                var button = (Button)sender;
                var parentStackPanel = button.Parent as StackPanel;
                if (parentStackPanel == null) return;

                var stackPanel = parentStackPanel.Parent as StackPanel;
                if (stackPanel == null) return;

                var textBox = stackPanel.Children.OfType<TextBox>().FirstOrDefault();
                if (textBox != null)
                {
                    textBox.IsReadOnly = !textBox.IsReadOnly;
                    textBox.Style = textBox.IsReadOnly
                        ? (Style)FindResource("ReadOnlyTextBox")
                        : (Style)FindResource("EditableTextBox");

                    button.Content = textBox.IsReadOnly ? "Изменить" : "Сохранить";

                    if (!textBox.IsReadOnly)
                    {
                        textBox.Focus();
                    }
                    else
                    {
                        SaveReviewChanges(review, textBox.Text);
                    }
                }
            }
        }

        private void SaveReviewChanges(Review review, string newText)
        {
            if (newText.Length > 500)
            {
                newText = newText.Substring(0, 500);
                MessageBox.Show("Отзыв был сокращен до 500 символов");
            }

            var reviews = _product.Карточка_товара.Отзывы.Split(new[] { "|||" }, StringSplitOptions.None)
                .Select(r => r.StartsWith(review.Author + ":::") ? $"{review.Author}:::{newText}" : r)
                .ToArray();

            _product.Карточка_товара.Отзывы = string.Join("|||", reviews);
            _context.SaveChanges();
            LoadReviews();
        }

        private void DeleteReview_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is Review review &&
                MessageBox.Show("Вы уверены, что хотите удалить этот отзыв?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var reviews = _product.Карточка_товара.Отзывы.Split(new[] { "|||" }, StringSplitOptions.None)
                    .Where(r => !r.StartsWith(review.Author + ":::"))
                    .ToArray();

                _product.Карточка_товара.Отзывы = string.Join("|||", reviews);
                _context.SaveChanges();
                LoadReviews();
            }
        }

        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                    return result;
                else
                {
                    var descendant = FindVisualChild<T>(child);
                    if (descendant != null)
                        return descendant;
                }
            }
            return null;
        }

        private void AddToCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsLoggedIn)
            {
                MessageBox.Show("Для добавления товаров в корзину необходимо войти в систему");
                return;
            }

            new zakaz(_product).Show();
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            SaveChanges();
        }
    }

    public class Review
    {
        public string Author { get; set; }
        public string Text { get; set; }
        public bool IsEditable { get; set; }
    }
}