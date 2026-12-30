using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ElectroShop
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;
        private byte[] _photo;
        private bool _loaded;

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                var categories = ShopService.GetCategories();
                CategoryCombo.ItemsSource = categories;
                if (_productId.HasValue)
                {
                    var p = ShopService.GetProduct(_productId.Value);
                    if (p == null) { Ui.Error(this, "Товар не найден."); Close(); return; }
                    Title = "Редактирование товара";
                    TitleText.Text = "Редактирование товара";
                    SubtitleText.Text = "Измените данные товара и сохраните изменения";
                    NameBox.Text = p.Name;
                    ArticleBox.Text = p.Article;
                    CategoryCombo.SelectedValue = p.CategoryId;
                    PriceBox.Text = p.Price.ToString("0.##", CultureInfo.CurrentCulture);
                    StockBox.Text = p.Stock.ToString();
                    DescBox.Text = p.Description ?? "";
                    SpecsBox.Text = p.Specs ?? "";
                    _photo = p.Photo;
                }
                else
                {
                    Title = "Новый товар";
                    TitleText.Text = "Новый товар";
                    SubtitleText.Text = "Заполните карточку нового товара";
                    if (categories.Count > 0) CategoryCombo.SelectedIndex = 0;
                    PriceBox.Text = "";
                    StockBox.Text = "0";
                }
                RefreshPhoto();
                _loaded = true;
                NameBox.Focus();
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось открыть товар: " + ex.Message);
                Close();
            }
        }

        private void RefreshPhoto()
        {
            PhotoPreview.Source = _photo != null ? Ui.BytesToImage(_photo, 360) : null;
            PhotoPlaceholder.Visibility = _photo == null ? Visibility.Visible : Visibility.Collapsed;
            PhotoInfo.Text = _photo == null ? "Фото не загружено" : "Загружено, " + (_photo.Length / 1024) + " КБ (512×512 PNG)";
        }

        private void PickPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Выбор фотографии товара",
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Все файлы|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var fi = new FileInfo(dlg.FileName);
                if (fi.Length > 8 * 1024 * 1024)
                {
                    Ui.Error(this, "Файл слишком большой (максимум 8 МБ).");
                    return;
                }
                _photo = NormalizePhoto(dlg.FileName);
                RefreshPhoto();
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось загрузить изображение: " + ex.Message);
            }
        }

        private static byte[] NormalizePhoto(string path)
        {
            using (var src = new Bitmap(path))
            {
                int side = Math.Min(src.Width, src.Height);
                int sx = (src.Width - side) / 2;
                int sy = (src.Height - side) / 2;
                const int size = 512;
                using (var dst = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(dst))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.White);
                        g.DrawImage(src, new Rectangle(0, 0, size, size), new Rectangle(sx, sy, side, side), GraphicsUnit.Pixel);
                    }
                    using (var ms = new MemoryStream())
                    {
                        dst.Save(ms, ImageFormat.Png);
                        return ms.ToArray();
                    }
                }
            }
        }

        private void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            _photo = null;
            RefreshPhoto();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!_loaded) return;
            var errors = new System.Collections.Generic.List<string>();
            var name = (NameBox.Text ?? "").Trim();
            var article = (ArticleBox.Text ?? "").Trim();
            var catId = CategoryCombo.SelectedValue != null ? Convert.ToInt32(CategoryCombo.SelectedValue) : 0;
            if (name.Length < 2) errors.Add("Укажите название товара (не менее 2 символов).");
            if (name.Length > 150) errors.Add("Название не должно превышать 150 символов.");
            if (article.Length < 2) errors.Add("Укажите артикул (не менее 2 символов).");
            if (article.Length > 40) errors.Add("Артикул не должен превышать 40 символов.");
            if (catId <= 0) errors.Add("Выберите категорию.");

            decimal price = 0;
            var priceRaw = (PriceBox.Text ?? "").Trim().Replace(" ", "").Replace("\u00A0", "").Replace(',', '.');
            if (!decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out price) || price < 0)
                errors.Add("Укажите корректную цену (неотрицательное число).");
            if (price > 100000000m) errors.Add("Слишком большая цена.");

            int stock = 0;
            if (!int.TryParse((StockBox.Text ?? "").Trim(), out stock) || stock < 0)
                errors.Add("Укажите корректный остаток (целое неотрицательное число).");

            if (errors.Count == 0)
            {
                try
                {
                    var dup = _productId.HasValue
                        ? Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Products WHERE Article = @a AND Id <> @id", Db.P("a", article), Db.P("id", _productId.Value)))
                        : Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Products WHERE Article = @a", Db.P("a", article)));
                    if (dup > 0) errors.Add("Товар с таким артикулом уже существует.");
                }
                catch (Exception ex) { errors.Add("Ошибка проверки артикула: " + ex.Message); }
            }
            if (errors.Count > 0)
            {
                ErrorText.Text = string.Join(" ", errors);
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                var desc = (DescBox.Text ?? "").Trim();
                var specs = (SpecsBox.Text ?? "").Trim();
                if (_productId.HasValue)
                {
                    Db.Execute(@"UPDATE dbo.Products SET Name=@n, Article=@a, CategoryId=@c, Price=@p, Stock=@s,
                                 Description=@d, Specs=@sp, Photo=@ph WHERE Id=@id",
                        Db.P("n", name), Db.P("a", article), Db.P("c", catId), Db.P("p", price), Db.P("s", stock),
                        Db.P("d", desc), Db.P("sp", specs), Db.P("ph", _photo), Db.P("id", _productId.Value));
                    Audit.Write("Изменение товара", "Товар", "Товар №" + _productId.Value + " «" + name + "», цена " + price.ToString("N2") + " ₽, остаток " + stock);
                }
                else
                {
                    var id = Db.Insert(@"INSERT INTO dbo.Products (Name, Article, CategoryId, Price, Stock, Description, Specs, Photo, IsActive)
                                         VALUES (@n, @a, @c, @p, @s, @d, @sp, @ph, 1)",
                        Db.P("n", name), Db.P("a", article), Db.P("c", catId), Db.P("p", price), Db.P("s", stock),
                        Db.P("d", desc), Db.P("sp", specs), Db.P("ph", _photo));
                    Audit.Write("Добавление товара", "Товар", "Добавлен товар №" + id + " «" + name + "», цена " + price.ToString("N2") + " ₽");
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось сохранить товар: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }
    }
}
