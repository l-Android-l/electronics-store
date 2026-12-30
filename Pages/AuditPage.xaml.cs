using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ElectroShop
{
    public partial class AuditPage : UserControl, IPage
    {
        private readonly MainWindow _host;
        private List<AuditRow> _rows = new List<AuditRow>();

        public AuditPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
        }

        public void Reload() { LoadAudit(); }

        private void LoadAudit()
        {
            try
            {
                _rows = ShopService.GetAudit(SearchBox.Text ?? "");
                AuditGrid.ItemsSource = _rows;
                AuditGrid.Visibility = _rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                EmptyPanel.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                FoundText.Text = "Записей: " + _rows.Count;
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось загрузить журнал: " + ex.Message);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e) { LoadAudit(); }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            LoadAudit();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) { LoadAudit(); }

        private static string Csv(string s)
        {
            s = s ?? "";
            if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Экспорт журнала действий",
                Filter = "CSV-файл (*.csv)|*.csv",
                FileName = "Журнал_действий_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".csv",
                AddExtension = true
            };
            if (dlg.ShowDialog(_host) != true) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Дата и время;Сотрудник;Действие;Объект;Детали");
                foreach (var r in _rows)
                    sb.AppendLine(Csv(r.CreatedText) + ";" + Csv(r.EmployeeText) + ";" + Csv(r.Action) + ";" + Csv(r.Entity) + ";" + Csv(r.Details));
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                Audit.Write("Экспорт журнала", "Журнал", "Записей: " + _rows.Count + ", файл: " + dlg.FileName);
                Ui.Info(_host, "Журнал сохранён:\n" + dlg.FileName, "Экспорт CSV");
                LoadAudit();
            }
            catch (Exception ex)
            {
                Ui.Error(_host, "Не удалось сохранить файл: " + ex.Message);
            }
        }
    }
}
