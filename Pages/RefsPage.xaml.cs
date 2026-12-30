using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElectroShop
{
    public partial class RefsPage : UserControl, IPage
    {
        private readonly MainWindow _host;

        public RefsPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
        }

        public void Reload() { LoadRefs(); }

        private void LoadRefs()
        {
            try
            {
                var cats = ShopService.GetCategories();
                CategoriesGrid.ItemsSource = cats;
                CategoriesGrid.Visibility = cats.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                CategoriesEmpty.Visibility = cats.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                CategoriesCount.Text = "Категорий: " + cats.Count;

                var roles = ShopService.GetRoles();
                RolesGrid.ItemsSource = roles;
                RolesGrid.Visibility = roles.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                RolesEmpty.Visibility = roles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                RolesCount.Text = "Должностей: " + roles.Count;
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить справочники: " + ex.Message);
            }
        }

        private void AddCategory_Click(object sender, RoutedEventArgs e) { OpenCategory(null); }
        private void EditCategory_Click(object sender, RoutedEventArgs e) { OpenCategory(Convert.ToInt32((sender as FrameworkElement).Tag)); }
        private void CategoriesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = CategoriesGrid.SelectedItem as Category;
            if (row != null) OpenCategory(row.Id);
        }
        private void OpenCategory(int? id)
        {
            if (!AppSession.CanManageReferences) { Ui.Error(_host, "Недостаточно прав для изменения справочников."); return; }
            var w = new RefEditWindow(false, id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadRefs();
        }

        private void DeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (!AppSession.CanManageReferences) { Ui.Error(_host, "Недостаточно прав для изменения справочников."); return; }
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var c = ShopService.GetCategories().FirstOrDefault(x => x.Id == id);
            if (c == null) return;
            if (c.ProductCount > 0)
            {
                Ui.Error(_host, "Нельзя удалить категорию «" + c.Name + "»: в ней " + c.ProductCount + " товар(ов). Сначала перенесите товары в другую категорию.");
                return;
            }
            if (!Ui.Confirm(_host, "Удалить категорию «" + c.Name + "»?", "Удаление категории")) return;
            try
            {
                Db.Execute("DELETE FROM dbo.Categories WHERE Id = @id", Db.P("id", id));
                Audit.Write("Удаление категории", "Справочник", "Удалена категория №" + id + " «" + c.Name + "»");
                LoadRefs();
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось удалить категорию: " + ex.Message);
            }
        }

        private void AddRole_Click(object sender, RoutedEventArgs e) { OpenRole(null); }
        private void EditRole_Click(object sender, RoutedEventArgs e) { OpenRole(Convert.ToInt32((sender as FrameworkElement).Tag)); }
        private void RolesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = RolesGrid.SelectedItem as Role;
            if (row != null) OpenRole(row.Id);
        }
        private void OpenRole(int? id)
        {
            if (!AppSession.CanManageReferences) { Ui.Error(_host, "Недостаточно прав для изменения справочников."); return; }
            var w = new RefEditWindow(true, id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) LoadRefs();
        }

        private void DeleteRole_Click(object sender, RoutedEventArgs e)
        {
            if (!AppSession.CanManageReferences) { Ui.Error(_host, "Недостаточно прав для изменения справочников."); return; }
            int id = Convert.ToInt32((sender as FrameworkElement).Tag);
            var r = ShopService.GetRoles().FirstOrDefault(x => x.Id == id);
            if (r == null) return;
            if (r.EmployeeCount > 0)
            {
                Ui.Error(_host, "Нельзя удалить должность «" + r.Name + "»: она назначена " + r.EmployeeCount + " сотрудник(ам). Сначала переведите сотрудников на другую должность.");
                return;
            }
            if (string.Equals(r.Code, "admin", StringComparison.OrdinalIgnoreCase))
            {
                Ui.Error(_host, "Нельзя удалить должность с кодом роли администратора.");
                return;
            }
            if (!Ui.Confirm(_host, "Удалить должность «" + r.Name + "» (код " + r.Code + ")?", "Удаление должности")) return;
            try
            {
                Db.Execute("DELETE FROM dbo.Roles WHERE Id = @id", Db.P("id", id));
                Audit.Write("Удаление должности", "Справочник", "Удалена должность №" + id + " «" + r.Name + "»");
                LoadRefs();
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось удалить должность: " + ex.Message);
            }
        }
    }
}
