using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Microsoft.Win32;

namespace ElectroShop
{
    public partial class ReportsPage : UserControl, IPage
    {
        private readonly MainWindow _host;
        private ReportData _data;
        private bool _loaded;

        public ReportsPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
            var ru = XmlLanguage.GetLanguage("ru-RU");
            StartPicker.Language = ru;
            EndPicker.Language = ru;
            var today = DateTime.Today;
            StartPicker.SelectedDate = today.AddDays(-29);
            EndPicker.SelectedDate = today;
            _loaded = true;
        }

        public void Reload()
        {
            BuildReport();
        }

        private static readonly string[] MonthShort = { "янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек" };

        private void Build_Click(object sender, RoutedEventArgs e) { BuildReport(); }

        private void Preset30_Click(object sender, RoutedEventArgs e)
        {
            StartPicker.SelectedDate = DateTime.Today.AddDays(-29);
            EndPicker.SelectedDate = DateTime.Today;
            BuildReport();
        }

        private void Preset7_Click(object sender, RoutedEventArgs e)
        {
            StartPicker.SelectedDate = DateTime.Today.AddDays(-6);
            EndPicker.SelectedDate = DateTime.Today;
            BuildReport();
        }

        private void BuildReport()
        {
            if (!_loaded) return;
            var start = (StartPicker.SelectedDate ?? DateTime.Today.AddDays(-29)).Date;
            var end = (EndPicker.SelectedDate ?? DateTime.Today).Date;
            if (start > end)
            {
                Ui.Error(_host, "Дата начала периода не может быть позже даты окончания.");
                return;
            }
            try
            {
                var data = new ReportData { Start = start, End = end };
                Func<System.Data.SqlClient.SqlParameter[]> ps = () => new[] { Db.P("s", start), Db.P("e", end) };

                var dtOrders = Db.Query(@"SELECT o.Id, o.ClientId, o.CreatedAt, c.FullName AS ClientName, e.FullName AS EmployeeName,
                                                 o.Status, o.Total, o.Comment,
                                                 (SELECT COUNT(*) FROM dbo.OrderItems oi WHERE oi.OrderId = o.Id) AS ItemsCount
                                          FROM dbo.Orders o
                                          JOIN dbo.Clients c ON c.Id = o.ClientId
                                          LEFT JOIN dbo.Employees e ON e.Id = o.EmployeeId
                                          WHERE o.CreatedAt >= @s AND o.CreatedAt < DATEADD(day, 1, @e) AND o.Status <> N'cancelled'
                                          ORDER BY o.CreatedAt DESC, o.Id DESC", ps());
                data.Orders = dtOrders.Rows.Cast<DataRow>().Select(r => new OrderRow
                {
                    Id = Db.Int(r, "Id"), ClientId = Db.Int(r, "ClientId"), CreatedAt = Db.Date(r, "CreatedAt"),
                    ClientName = Db.Str(r, "ClientName"), EmployeeName = Db.Str(r, "EmployeeName"),
                    Status = Db.Str(r, "Status"), Total = Db.Dec(r, "Total"), Comment = Db.Str(r, "Comment"),
                    ItemsCount = Db.Int(r, "ItemsCount")
                }).ToList();

                data.OrdersCount = data.Orders.Count;
                data.Revenue = data.Orders.Sum(o => o.Total);
                data.AvgCheck = data.OrdersCount > 0 ? data.Revenue / data.OrdersCount : 0;

                data.CancelledCount = Convert.ToInt32(Db.Scalar(
                    "SELECT COUNT(*) FROM dbo.Orders WHERE CreatedAt >= @s AND CreatedAt < DATEADD(day, 1, @e) AND Status = N'cancelled'", ps()));
                data.UnitsSold = Convert.ToInt32(Db.Scalar(
                    @"SELECT ISNULL(SUM(oi.Quantity), 0) FROM dbo.OrderItems oi JOIN dbo.Orders o ON o.Id = oi.OrderId
                      WHERE o.Status <> N'cancelled' AND o.CreatedAt >= @s AND o.CreatedAt < DATEADD(day, 1, @e)", ps()));

                var dtTop = Db.Query(@"SELECT TOP 5 p.Name, SUM(oi.Quantity) AS Quantity, SUM(oi.LineTotal) AS Revenue
                                       FROM dbo.OrderItems oi
                                       JOIN dbo.Orders o ON o.Id = oi.OrderId
                                       JOIN dbo.Products p ON p.Id = oi.ProductId
                                       WHERE o.Status <> N'cancelled' AND o.CreatedAt >= @s AND o.CreatedAt < DATEADD(day, 1, @e)
                                       GROUP BY p.Name
                                       ORDER BY SUM(oi.LineTotal) DESC, SUM(oi.Quantity) DESC", ps());
                data.TopProducts = dtTop.Rows.Cast<DataRow>().Select(r => new TopProductRow
                {
                    Name = Db.Str(r, "Name"), Quantity = Db.Int(r, "Quantity"), Revenue = Db.Dec(r, "Revenue")
                }).ToList();
                if (data.TopProducts.Count > 0)
                {
                    decimal maxRev = data.TopProducts.Max(t => t.Revenue);
                    foreach (var t in data.TopProducts) t.BarWidth = maxRev > 0 ? Math.Max(8, 230.0 * (double)t.Revenue / (double)maxRev) : 8;
                }

                // ---- график по интервалам ----
                int days = (end - start).Days + 1;
                var bars = new List<SalesBar>();
                if (days <= 31)
                {
                    for (var d = start; d <= end; d = d.AddDays(1))
                    {
                        decimal total = data.Orders.Where(o => o.CreatedAt.Date == d).Sum(o => o.Total);
                        bars.Add(new SalesBar { Day = d, Label = days <= 14 ? d.ToString("dd.MM") : d.ToString("dd"), Total = total });
                    }
                }
                else if (days <= 180)
                {
                    for (var b = start; b <= end; b = b.AddDays(7))
                    {
                        var bEnd = b.AddDays(7);
                        decimal total = data.Orders.Where(o => o.CreatedAt.Date >= b && o.CreatedAt.Date < bEnd).Sum(o => o.Total);
                        bars.Add(new SalesBar { Day = b, Label = b.Day + "." + b.Month, Total = total });
                    }
                }
                else
                {
                    var m = new DateTime(start.Year, start.Month, 1);
                    while (m <= end)
                    {
                        var mEnd = m.AddMonths(1);
                        decimal total = data.Orders.Where(o => o.CreatedAt.Date >= m && o.CreatedAt.Date < mEnd).Sum(o => o.Total);
                        bars.Add(new SalesBar { Day = m, Label = MonthShort[m.Month - 1] + " " + m.ToString("yy"), Total = total });
                        m = mEnd;
                    }
                }
                data.ChartMax = bars.Count > 0 ? bars.Max(b => b.Total) : 0;
                foreach (var b in bars)
                    b.Height = data.ChartMax > 0 ? Math.Max(2, 126.0 * (double)b.Total / (double)data.ChartMax) : 2;
                int hideStep = Math.Max(1, (int)Math.Ceiling(bars.Count / 14.0));
                for (int i = 0; i < bars.Count; i++) if (i % hideStep != 0) bars[i].Label = "";
                data.Chart = bars;

                _data = data;
                Render(data);
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось сформировать отчёт: " + ex.Message);
            }
        }

        private void Render(ReportData d)
        {
            ReportOrders.Text = d.OrdersCount.ToString("N0");
            ReportOrdersSub.Text = d.CancelledCount > 0 ? "отменённых: " + d.CancelledCount : "без отменённых";
            ReportRevenue.Text = d.Revenue.ToString("N0") + " ₽";
            ReportRevenueSub.Text = "за период " + d.PeriodText;
            ReportAvg.Text = d.AvgCheck.ToString("N0") + " ₽";
            ReportAvgSub.Text = "на один заказ";
            ReportUnits.Text = d.UnitsSold.ToString("N0") + " шт";
            ReportUnitsSub.Text = "единиц товара";

            ChartItems.ItemsSource = d.Chart;
            ChartEmpty.Visibility = d.OrdersCount == 0 ? Visibility.Visible : Visibility.Collapsed;
            ChartItems.Visibility = d.OrdersCount == 0 ? Visibility.Collapsed : Visibility.Visible;
            ChartTotal.Text = "Итого: " + d.Revenue.ToString("N2") + " ₽" + (d.ChartMax > 0 ? " · максимум: " + d.ChartMax.ToString("N0") + " ₽" : "");

            TopItems.ItemsSource = d.TopProducts;
            TopEmpty.Visibility = d.TopProducts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            TopItems.Visibility = d.TopProducts.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

            SalesGrid.ItemsSource = d.Orders;
            SalesEmpty.Visibility = d.Orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            SalesCount.Text = "Заказов: " + d.Orders.Count + " · выручка " + d.Revenue.ToString("N2") + " ₽";
        }

        private string DefaultName(string ext)
        {
            var d = _data;
            return d == null
                ? "Отчёт_продажи." + ext
                : "Отчёт_продажи_" + d.Start.ToString("yyyy-MM-dd") + "_" + d.End.ToString("yyyy-MM-dd") + "." + ext;
        }

        private void Export(string kind, string ext, string filter, Action<string, ReportData> writer)
        {
            if (_data == null) BuildReport();
            if (_data == null) return;
            var dlg = new SaveFileDialog
            {
                Title = "Экспорт отчёта (" + kind + ")",
                Filter = filter,
                FileName = DefaultName(ext),
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dlg.ShowDialog(_host) != true) return;
            try
            {
                writer(dlg.FileName, _data);
                Audit.Write("Экспорт отчёта", "Отчёт", "Отчёт " + _data.PeriodText + " экспортирован в " + kind + ": " + dlg.FileName);
                Ui.Info(_host, "Отчёт сохранён:\n" + dlg.FileName, "Экспорт (" + kind + ")");
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось сохранить файл: " + ex.Message);
            }
        }

        private void Csv_Click(object sender, RoutedEventArgs e)
        {
            Export("CSV", "csv", "CSV-файл (*.csv)|*.csv", ReportExport.ExportCsv);
        }

        private void Excel_Click(object sender, RoutedEventArgs e)
        {
            Export("Excel", "xls", "Книга Excel (*.xls)|*.xls", ReportExport.ExportExcel);
        }

        private void Pdf_Click(object sender, RoutedEventArgs e)
        {
            Export("PDF", "pdf", "Документ PDF (*.pdf)|*.pdf", ReportExport.ExportPdf);
        }
    }
}
