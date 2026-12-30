using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElectroShop
{
    public partial class MainWindow : Window
    {
        public static MainWindow Current { get; private set; }

        private readonly List<RadioButton> _navButtons = new List<RadioButton>();
        private string _currentKey;
        private UserControl _currentControl;
        private bool _sidebarCollapsed;

        public MainWindow()
        {
            InitializeComponent();
            Current = this;
            _navButtons.AddRange(new[] { NavDashboard, NavCatalog, NavOrders, NavClients, NavStaff, NavRefs, NavReports, NavAudit, NavSettings });
            foreach (var b in _navButtons) b.ToolTip = b.Content;

            ApplyPermissions();
            UpdateSidebarUser();
            ThemeIcon.Text = ThemeManager.Current == "dark" ? "\uE706" : "\uE708";
            AppSession.CartChanged += OnCartChanged;
            Closed += (s, e) =>
            {
                AppSession.CartChanged -= OnCartChanged;
                if (Current == this) Current = null;
            };
            RefreshCartButton();

            var start = AppSession.CanSee("dashboard") ? "dashboard" : "catalog";
            var startButton = _navButtons.Find(b => Convert.ToString(b.Uid) == start);
            if (startButton != null) startButton.IsChecked = true; else Navigate(start);
        }

        private void ApplyPermissions()
        {
            NavDashboard.Visibility = Vis(AppSession.CanSee("dashboard"));
            NavCatalog.Visibility = Vis(AppSession.CanSee("catalog"));
            NavOrders.Visibility = Vis(AppSession.CanSee("orders"));
            NavClients.Visibility = Vis(AppSession.CanSee("clients"));
            NavStaff.Visibility = Vis(AppSession.CanSee("staff"));
            NavRefs.Visibility = Vis(AppSession.CanSee("refs"));
            NavReports.Visibility = Vis(AppSession.CanSee("reports"));
            NavAudit.Visibility = Vis(AppSession.CanSee("audit"));
            NavSettings.Visibility = Vis(AppSession.CanSee("settings"));
            if (AppSession.CurrentUser != null && !AppSession.CurrentUser.IsEmployee)
                NavOrders.Content = "Мои заказы";
            NavCatalog.ToolTip = NavCatalog.Content;
            NavOrders.ToolTip = NavOrders.Content;
        }

        private static Visibility Vis(bool v) { return v ? Visibility.Visible : Visibility.Collapsed; }

        private void UpdateSidebarUser()
        {
            var u = AppSession.CurrentUser;
            if (u == null) return;
            UserName.Text = u.FullName ?? u.Login;
            UserName.ToolTip = u.FullName ?? u.Login;
            UserRole.Text = u.IsEmployee ? (u.RoleName ?? "Сотрудник") : "Клиент";
            UserInitials.Text = Ui.Initials(u.FullName);
            var brush = Ui.PhotoBrush(u.Photo, 96);
            if (brush != null)
            {
                UserPhoto.Fill = brush;
                UserPhoto.Visibility = Visibility.Visible;
                UserInitials.Visibility = Visibility.Collapsed;
            }
            else
            {
                UserPhoto.Visibility = Visibility.Collapsed;
                UserInitials.Visibility = Visibility.Visible;
            }
        }

        private void OnCartChanged()
        {
            if (Dispatcher.CheckAccess()) RefreshCartButton();
            else Dispatcher.BeginInvoke(new Action(RefreshCartButton));
        }

        public void RefreshCartButton()
        {
            int count = AppSession.CartCount;
            CartCount.Text = count.ToString();
            CartBadge.Background = count > 0 ? Ui.Brush("AccentBrush") : Ui.Brush("MutedBrush");
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            var rb = sender as RadioButton;
            if (rb == null) return;
            Navigate(Convert.ToString(rb.Uid));
        }

        public void Navigate(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_currentKey == key && _currentControl != null)
            {
                (_currentControl as IPage)?.Reload();
                return;
            }

            UserControl page;
            switch (key)
            {
                case "dashboard": page = new DashboardPage(this); break;
                case "catalog": page = new CatalogPage(this); break;
                case "orders": page = new OrdersPage(this); break;
                case "clients": page = new ClientsPage(this); break;
                case "staff": page = new StaffPage(this); break;
                case "refs": page = new RefsPage(this); break;
                case "reports": page = new ReportsPage(this); break;
                case "audit": page = new AuditPage(this); break;
                case "settings": page = new SettingsPage(this); break;
                default: page = new CatalogPage(this); key = "catalog"; break;
            }

            _currentKey = key;
            _currentControl = page;
            SetHeader(key);
            PageHost.Content = page;
            (page as IPage)?.Reload();
        }

        private void SetHeader(string key)
        {
            bool client = AppSession.CurrentUser != null && !AppSession.CurrentUser.IsEmployee;
            switch (key)
            {
                case "dashboard":
                    PageTitle.Text = "Сводка";
                    PageSubtitle.Text = "Ключевые показатели магазина за последние 30 дней";
                    break;
                case "catalog":
                    PageTitle.Text = "Каталог товаров";
                    PageSubtitle.Text = client ? "Выберите товары и добавьте их в корзину" : "Поиск, фильтры, остатки и добавление товаров в корзину";
                    break;
                case "orders":
                    PageTitle.Text = client ? "Мои заказы" : "Заказы";
                    PageSubtitle.Text = client ? "История ваших заказов и текущие статусы" : "Оформление, сборка, выдача и отмена заказов";
                    break;
                case "clients":
                    PageTitle.Text = "Клиенты";
                    PageSubtitle.Text = "Учётные записи покупателей и статистика заказов";
                    break;
                case "staff":
                    PageTitle.Text = "Сотрудники";
                    PageSubtitle.Text = "Пользователи, должности и права доступа";
                    break;
                case "refs":
                    PageTitle.Text = "Справочники";
                    PageSubtitle.Text = "Категории товаров и должности сотрудников";
                    break;
                case "reports":
                    PageTitle.Text = "Отчёт по продажам";
                    PageSubtitle.Text = "Выручка, топ товаров, график и выгрузка отчёта";
                    break;
                case "audit":
                    PageTitle.Text = "Журнал действий";
                    PageSubtitle.Text = "История операций сотрудников и клиентов";
                    break;
                case "settings":
                    PageTitle.Text = "Настройки";
                    PageSubtitle.Text = "Оформление, резервное копирование и информация о программе";
                    break;
            }
        }

        public void RefreshCurrentPage()
        {
            (_currentControl as IPage)?.Reload();
        }

        private void Cart_Click(object sender, RoutedEventArgs e)
        {
            var w = new CartWindow { Owner = this };
            w.ShowDialog();
            RefreshCartButton();
            if (w.OrderPlaced)
            {
                RefreshCurrentPage();
            }
            if (w.OpenCatalog)
            {
                Navigate("catalog");
            }
        }

        private void Theme_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.Toggle();
            RefreshThemeIcon();
            (_currentControl as IPage)?.Reload();
        }

        public void RefreshThemeIcon()
        {
            ThemeIcon.Text = ThemeManager.Current == "dark" ? "\uE706" : "\uE708";
        }

        public void RefreshSidebarUser()
        {
            UpdateSidebarUser();
        }

        private void Collapse_Click(object sender, RoutedEventArgs e)
        {
            _sidebarCollapsed = !_sidebarCollapsed;
            SidebarColumn.Width = new GridLength(_sidebarCollapsed ? 68 : 240);
            BrandExpanded.Visibility = Vis(!_sidebarCollapsed);
            BrandCollapsed.Visibility = Vis(_sidebarCollapsed);
            SectionCaption.Visibility = Vis(!_sidebarCollapsed);
            CollapseIcon.Text = _sidebarCollapsed ? "\uE76C" : "\uE76B";
            CollapseText.Visibility = Vis(!_sidebarCollapsed);
            CollapseButton.HorizontalContentAlignment = _sidebarCollapsed ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            foreach (var b in _navButtons) Nav.SetIsCollapsed(b, _sidebarCollapsed);
            UserInfoColumn.Width = _sidebarCollapsed ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            UserInfo.Visibility = Vis(!_sidebarCollapsed);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.Confirm(this, "Завершить сеанс и выйти из учётной записи?", "Выход")) return;
            Audit.Write("Выход из системы", CurrentUserEntity(), "Пользователь вышел из системы");
            AppSession.Logout();
            var login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }

        private static string CurrentUserEntity()
        {
            return AppSession.CurrentUser != null && AppSession.CurrentUser.IsEmployee ? "Сотрудник" : "Клиент";
        }
    }
}
