using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ElectroShop
{
    public class RatingOption
    {
        public int Value { get; set; }
        public string Title { get; set; }
    }

    public partial class ReviewWindow : Window
    {
        private readonly int _productId;
        private readonly ReviewRow _existing;

        public ReviewWindow(int productId, ReviewRow existing)
        {
            InitializeComponent();
            _productId = productId;
            _existing = existing;
            TitleText.Text = existing == null ? "Оставить отзыв" : "Редактировать отзыв";
            var product = ShopService.GetProduct(productId);
            ProductText.Text = product != null ? product.Name : "";
            RatingCombo.ItemsSource = new List<RatingOption>
            {
                new RatingOption { Value = 5, Title = "★★★★★  5 — отлично" },
                new RatingOption { Value = 4, Title = "★★★★☆  4 — хорошо" },
                new RatingOption { Value = 3, Title = "★★★☆☆  3 — нормально" },
                new RatingOption { Value = 2, Title = "★★☆☆☆  2 — так себе" },
                new RatingOption { Value = 1, Title = "★☆☆☆☆  1 — плохо" },
            };
            RatingCombo.SelectedValue = existing != null ? existing.Rating : 5;
            if (existing != null) TextBox.Text = existing.Text ?? "";
            Loaded += (s, e) => TextBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var user = AppSession.CurrentUser;
            if (user == null || user.IsEmployee)
            {
                ErrorText.Text = "Оставлять отзывы могут только клиенты.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            int rating = RatingCombo.SelectedValue != null ? Convert.ToInt32(RatingCombo.SelectedValue) : 0;
            var text = (TextBox.Text ?? "").Trim();
            if (rating < 1 || rating > 5)
            {
                ErrorText.Text = "Выберите оценку от 1 до 5.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            if (text.Length < 5)
            {
                ErrorText.Text = "Текст отзыва должен содержать не менее 5 символов.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }
            if (text.Length > 1000) text = text.Substring(0, 1000);
            try
            {
                if (_existing == null)
                {
                    var id = Db.Insert(@"INSERT INTO dbo.Reviews (ProductId, ClientId, Rating, Text, IsApproved)
                                         VALUES (@p, @c, @r, @t, 1)",
                        Db.P("p", _productId), Db.P("c", user.Id), Db.P("r", rating), Db.P("t", text));
                    Audit.Write("Отзыв оставлен", "Отзыв", "Отзыв №" + id + " на товар №" + _productId + ", оценка " + rating);
                }
                else
                {
                    Db.Execute("UPDATE dbo.Reviews SET Rating = @r, Text = @t, CreatedAt = SYSDATETIME() WHERE Id = @id AND ClientId = @c",
                        Db.P("r", rating), Db.P("t", text), Db.P("id", _existing.Id), Db.P("c", user.Id));
                    Audit.Write("Отзыв изменён", "Отзыв", "Отзыв №" + _existing.Id + ", оценка " + rating);
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось сохранить отзыв: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }
    }
}
