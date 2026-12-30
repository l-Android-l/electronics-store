using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElectroShop
{
    public partial class DashboardPage : UserControl, IPage
    {
        private readonly MainWindow _host;

        public DashboardPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
        }

        public void Reload()
        {
            try
            {
                var p = Db.Query(@"SELECT COUNT(*) AS Cnt, ISNULL(SUM(Stock), 0) AS Stock FROM dbo.Products WHERE IsActive = 1").Rows[0];
                KpiProducts.Text = Db.Int(p, "Cnt").ToString();
                KpiStock.Text = Db.Int(p, "Stock").ToString("N0") + " шт на складе";

                var o = Db.Query(@"SELECT
                        SUM(CASE WHEN Status <> N'cancelled' THEN 1 ELSE 0 END) AS Cnt,
                        SUM(CASE WHEN Status IN (N'new', N'assembling', N'ready') THEN 1 ELSE 0 END) AS ActiveCnt,
                        ISNULL(SUM(CASE WHEN Status <> N'cancelled' THEN Total ELSE 0 END), 0) AS Revenue
                    FROM dbo.Orders WHERE CreatedAt >= DATEADD(day, -30, SYSDATETIME())").Rows[0];
                int cnt = o["Cnt"] == DBNull.Value ? 0 : Convert.ToInt32(o["Cnt"]);
                int active = o["ActiveCnt"] == DBNull.Value ? 0 : Convert.ToInt32(o["ActiveCnt"]);
                decimal revenue = Convert.ToDecimal(o["Revenue"]);
                KpiOrders.Text = cnt.ToString();
                KpiOrdersSub.Text = "активных: " + active;
                KpiRevenue.Text = revenue.ToString("N0") + " ₽";
                KpiRevenueSub.Text = "средний чек: " + (cnt > 0 ? (revenue / cnt).ToString("N0") + " ₽" : "—");

                var c = Db.Query("SELECT COUNT(*) AS Total, SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) AS ActiveCnt FROM dbo.Clients").Rows[0];
                KpiClients.Text = Db.Int(c, "Total").ToString();
                KpiClientsSub.Text = "активных: " + (c["ActiveCnt"] == DBNull.Value ? 0 : Convert.ToInt32(c["ActiveCnt"]));

                var low = ShopService.GetLowStock(6);
                LowStockItems.ItemsSource = low;
                LowStockEmpty.Visibility = low.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                var orders = ShopService.GetOrders();
                var recent = orders.Take(6).ToList();
                RecentGrid.ItemsSource = recent;
                RecentEmpty.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                RecentGrid.Visibility = recent.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

                var byDay = new Dictionary<DateTime, decimal>();
                var dt = Db.Query(@"SELECT CAST(CreatedAt AS date) AS D, SUM(Total) AS Total
                                    FROM dbo.Orders
                                    WHERE Status <> N'cancelled' AND CreatedAt >= DATEADD(day, -13, CAST(SYSDATETIME() AS date))
                                    GROUP BY CAST(CreatedAt AS date)");
                foreach (DataRow r in dt.Rows) byDay[Convert.ToDateTime(r["D"]).Date] = Convert.ToDecimal(r["Total"]);
                var today = DateTime.Today;
                var days = Enumerable.Range(0, 14).Select(i => today.AddDays(-13 + i)).ToList();
                decimal max = days.Max(d => byDay.ContainsKey(d) ? byDay[d] : 0m);
                if (max <= 0) max = 1;
                var bars = days.Select(d =>
                {
                    decimal val = byDay.ContainsKey(d) ? byDay[d] : 0m;
                    return new SalesBar
                    {
                        Day = d, Label = d.ToString("dd.MM"), Total = val,
                        Height = Math.Max(0, (double)(val / max) * 132.0)
                    };
                }).ToList();
                ChartItems.ItemsSource = bars;
                ChartTotal.Text = days.Sum(d => byDay.ContainsKey(d) ? byDay[d] : 0m).ToString("N0") + " ₽ за 14 дней";
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить сводку: " + ex.Message);
            }
        }

        private void GoCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Current != null) MainWindow.Current.Navigate("catalog");
        }

        private void GoOrders_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Current != null) MainWindow.Current.Navigate("orders");
        }

        private void RecentGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = RecentGrid.SelectedItem as OrderRow;
            if (row == null) return;
            var w = new OrderWindow(row.Id) { Owner = Window.GetWindow(this) };
            w.ShowDialog();
            Reload();
        }
    }
}
