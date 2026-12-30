using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ElectroShop
{
    public class RoleCodeOption
    {
        public string Code { get; set; }
        public string Title { get; set; }
    }

    public partial class RefEditWindow : Window
    {
        private readonly bool _isRole;
        private readonly int? _id;
        private bool _loaded;

        public static readonly RoleCodeOption[] RoleCodes =
        {
            new RoleCodeOption { Code = "admin", Title = "admin — администратор (полный доступ)" },
            new RoleCodeOption { Code = "manager", Title = "manager — менеджер (продажи и справочники)" },
            new RoleCodeOption { Code = "warehouse", Title = "warehouse — кладовщик (склад и заказы)" }
        };

        public RefEditWindow(bool isRole, int? id)
        {
            InitializeComponent();
            _isRole = isRole;
            _id = id;
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                if (_isRole)
                {
                    Title = _id.HasValue ? "Редактирование должности" : "Новая должность";
                    TitleText.Text = Title;
                    SubtitleText.Text = "Должность определяет права сотрудника в системе";
                    DescPanel.Visibility = Visibility.Collapsed;
                    CodePanel.Visibility = Visibility.Visible;
                    CodeCombo.ItemsSource = RoleCodes;
                    if (_id.HasValue)
                    {
                        var r = ShopService.GetRoles().FirstOrDefault(x => x.Id == _id.Value);
                        if (r == null) { Ui.Error(this, "Должность не найдена."); Close(); return; }
                        NameBox.Text = r.Name;
                        CodeCombo.SelectedValue = r.Code;
                        var curRole = AppSession.CurrentUser != null ? AppSession.CurrentUser.RoleCode : "";
                        if (string.Equals(r.Code, curRole, StringComparison.OrdinalIgnoreCase))
                        {
                            CodeCombo.IsEnabled = false;
                            SubtitleText.Text = "Код вашей собственной роли изменить нельзя";
                        }
                    }
                    else CodeCombo.SelectedIndex = 1;
                }
                else
                {
                    Title = _id.HasValue ? "Редактирование категории" : "Новая категория";
                    TitleText.Text = Title;
                    SubtitleText.Text = "Категории группируют товары в каталоге";
                    if (_id.HasValue)
                    {
                        var c = ShopService.GetCategories().FirstOrDefault(x => x.Id == _id.Value);
                        if (c == null) { Ui.Error(this, "Категория не найдена."); Close(); return; }
                        NameBox.Text = c.Name;
                        DescBox.Text = c.Description ?? "";
                    }
                }
                _loaded = true;
                NameBox.Focus();
            }
            catch (Exception ex)
            {
                Ui.Error(this, "Не удалось открыть запись: " + ex.Message);
                Close();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!_loaded) return;
            var errors = new List<string>();
            var name = (NameBox.Text ?? "").Trim();
            if (name.Length < 2) errors.Add("Укажите название (не менее 2 символов).");
            if (name.Length > 100) errors.Add("Название не должно превышать 100 символов.");

            string code = null;
            var desc = (DescBox.Text ?? "").Trim();
            if (_isRole)
            {
                code = CodeCombo.SelectedValue as string;
                if (string.IsNullOrEmpty(code)) errors.Add("Выберите код роли.");
            }
            else if (desc.Length > 300) errors.Add("Описание не должно превышать 300 символов.");

            if (errors.Count == 0)
            {
                try
                {
                    if (_isRole)
                    {
                        int dup = _id.HasValue
                            ? Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Roles WHERE (Name = @n OR Code = @c) AND Id <> @id", Db.P("n", name), Db.P("c", code), Db.P("id", _id.Value)))
                            : Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Roles WHERE Name = @n OR Code = @c", Db.P("n", name), Db.P("c", code)));
                        if (dup > 0) errors.Add("Должность с таким названием или кодом уже существует.");
                    }
                    else
                    {
                        int dup = _id.HasValue
                            ? Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Categories WHERE Name = @n AND Id <> @id", Db.P("n", name), Db.P("id", _id.Value)))
                            : Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM dbo.Categories WHERE Name = @n", Db.P("n", name)));
                        if (dup > 0) errors.Add("Категория с таким названием уже существует.");
                    }
                }
                catch (Exception ex) { errors.Add("Ошибка проверки: " + ex.Message); }
            }

            if (errors.Count > 0)
            {
                ErrorText.Text = string.Join(" ", errors);
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                if (_isRole)
                {
                    if (_id.HasValue)
                    {
                        Db.Execute("UPDATE dbo.Roles SET Name=@n, Code=@c WHERE Id=@id", Db.P("n", name), Db.P("c", code), Db.P("id", _id.Value));
                        Audit.Write("Изменение должности", "Справочник", "Должность №" + _id.Value + " «" + name + "», код " + code);
                    }
                    else
                    {
                        var id = Db.Insert("INSERT INTO dbo.Roles (Name, Code) VALUES (@n, @c)", Db.P("n", name), Db.P("c", code));
                        Audit.Write("Добавление должности", "Справочник", "Добавлена должность №" + id + " «" + name + "», код " + code);
                    }
                }
                else
                {
                    if (_id.HasValue)
                    {
                        Db.Execute("UPDATE dbo.Categories SET Name=@n, Description=@d WHERE Id=@id", Db.P("n", name), Db.P("d", desc), Db.P("id", _id.Value));
                        Audit.Write("Изменение категории", "Справочник", "Категория №" + _id.Value + " «" + name + "»");
                    }
                    else
                    {
                        var id = Db.Insert("INSERT INTO dbo.Categories (Name, Description) VALUES (@n, @d)", Db.P("n", name), Db.P("d", desc));
                        Audit.Write("Добавление категории", "Справочник", "Добавлена категория №" + id + " «" + name + "»");
                    }
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось сохранить: " + ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }
    }
}
