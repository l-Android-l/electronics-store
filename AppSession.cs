using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace ElectroShop
{
    public static class AppSession
    {
        public static User CurrentUser { get; set; }
        public static List<CartItem> Cart { get; private set; } = new List<CartItem>();
        public static event Action CartChanged;

        public static int CartCount
        {
            get { return Cart.Sum(i => i.Quantity); }
        }

        public static decimal CartTotal
        {
            get { return Cart.Sum(i => i.Total); }
        }

        public static string RoleCode
        {
            get { return CurrentUser != null ? (CurrentUser.RoleCode ?? "") : ""; }
        }

        public static bool IsInRole(params string[] roles)
        {
            return roles.Any(r => string.Equals(r, RoleCode, StringComparison.OrdinalIgnoreCase));
        }

        public static bool CanSee(string page)
        {
            if (CurrentUser == null) return false;
            if (RoleCode == "admin") return true;
            switch (page)
            {
                case "dashboard": return RoleCode == "manager" || RoleCode == "warehouse";
                case "catalog": return true;
                case "orders": return true;
                case "clients": return RoleCode == "manager";
                case "staff": return false;
                case "refs": return RoleCode == "manager";
                case "reports": return RoleCode == "manager";
                case "audit": return false;
                case "settings": return true;
                default: return false;
            }
        }

        public static bool CanEditProducts { get { return IsInRole("admin", "manager", "warehouse"); } }
        public static bool CanManageClients { get { return IsInRole("admin", "manager"); } }
        public static bool CanManageStaff { get { return IsInRole("admin"); } }
        public static bool CanManageReferences { get { return IsInRole("admin", "manager"); } }
        public static bool CanViewReports { get { return IsInRole("admin", "manager"); } }
        public static bool CanViewAudit { get { return IsInRole("admin"); } }
        public static bool CanChangeOrderStatus { get { return IsInRole("admin", "manager", "warehouse"); } }
        public static bool CanBackup { get { return IsInRole("admin"); } }

        public static void AddToCart(Product product, int qty)
        {
            if (product == null || qty <= 0) return;
            var item = Cart.FirstOrDefault(i => i.Product.Id == product.Id);
            int already = item != null ? item.Quantity : 0;
            int canAdd = Math.Max(0, product.Stock - already);
            int add = Math.Min(qty, canAdd);
            if (add <= 0) return;
            if (item != null) item.Quantity += add;
            else Cart.Add(new CartItem { Product = product, Quantity = add });
            CartChanged?.Invoke();
        }

        public static void SetQuantity(int productId, int qty)
        {
            var item = Cart.FirstOrDefault(i => i.Product.Id == productId);
            if (item == null) return;
            if (qty <= 0) { Cart.Remove(item); CartChanged?.Invoke(); return; }
            item.Quantity = Math.Min(qty, Math.Max(0, item.Product.Stock));
            CartChanged?.Invoke();
        }

        public static void RemoveFromCart(int productId)
        {
            var item = Cart.FirstOrDefault(i => i.Product.Id == productId);
            if (item != null) { Cart.Remove(item); CartChanged?.Invoke(); }
        }

        public static void ClearCart()
        {
            Cart.Clear();
            CartChanged?.Invoke();
        }

        public static void Logout()
        {
            CurrentUser = null;
            Cart.Clear();
        }
    }

    public static class ThemeManager
    {
        public static string Current { get; private set; } = "dark";

        private static string FilePath
        {
            get
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ElectroShop");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "theme.txt");
            }
        }

        public static string Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var t = File.ReadAllText(FilePath).Trim().ToLowerInvariant();
                    if (t == "light" || t == "dark") return t;
                }
            }
            catch { }
            return "dark";
        }

        public static void Apply(string theme)
        {
            Current = theme == "light" ? "light" : "dark";
            var app = Application.Current;
            if (app != null)
            {
                var dict = new ResourceDictionary
                {
                    Source = new Uri("Themes/" + (Current == "light" ? "Light" : "Dark") + ".xaml", UriKind.Relative)
                };
                var merged = app.Resources.MergedDictionaries;
                int idx = -1;
                for (int i = 0; i < merged.Count; i++)
                {
                    var src = merged[i].Source != null ? merged[i].Source.OriginalString : "";
                    if (src.IndexOf("Themes/", StringComparison.OrdinalIgnoreCase) >= 0) { idx = i; break; }
                }
                if (idx >= 0) merged[idx] = dict; else merged.Insert(0, dict);
            }
            try { File.WriteAllText(FilePath, Current); } catch { }
        }

        public static void Toggle()
        {
            Apply(Current == "dark" ? "light" : "dark");
        }
    }

    public static class Nav
    {
        public static readonly DependencyProperty IsCollapsedProperty =
            DependencyProperty.RegisterAttached("IsCollapsed", typeof(bool), typeof(Nav),
                new FrameworkPropertyMetadata(false));

        public static bool GetIsCollapsed(DependencyObject obj) { return (bool)obj.GetValue(IsCollapsedProperty); }
        public static void SetIsCollapsed(DependencyObject obj, bool value) { obj.SetValue(IsCollapsedProperty, value); }
    }
}
