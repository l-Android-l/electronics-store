using System;
using System.Linq;
using System.Windows;
using System.ComponentModel;
using LiveCharts;
using LiveCharts.Wpf;
using System.Collections.Generic;

namespace Яковлев
{
    public partial class Othet : Window, INotifyPropertyChanged
    {
        private Магазин_электротехникиEntities _context = new Магазин_электротехникиEntities();

        private SeriesCollection _seriesCollection;
        public SeriesCollection SeriesCollection
        {
            get => _seriesCollection;
            set
            {
                _seriesCollection = value;
                OnPropertyChanged(nameof(SeriesCollection));
            }
        }

        private string[] _labels;
        public string[] Labels
        {
            get => _labels;
            set
            {
                _labels = value;
                OnPropertyChanged(nameof(Labels));
            }
        }

        public Othet()
        {
            InitializeComponent();
            DataContext = this;
            EndDatePicker.SelectedDate = DateTime.Today;
            StartDatePicker.SelectedDate = DateTime.Today.AddDays(-7);

            LoadInitialData();
        }

        private void LoadInitialData()
        {
            try
            {
                var minDate = _context.История_покупок.Where(s => s.Дата != null).Min(s => s.Дата)?.Date;
                var maxDate = _context.История_покупок.Where(s => s.Дата != null).Max(s => s.Дата)?.Date;

                if (minDate != null && maxDate != null)
                {
                    StartDatePicker.SelectedDate = minDate.Value;
                    EndDatePicker.SelectedDate = maxDate.Value;
                }

                GenerateReport();
            }
            catch
            {
                GenerateReport();
            }
        }

        private void DatePicker_SelectedDateChanged(object sender, RoutedEventArgs e)
        {
            GenerateReport();
        }

        private void GenerateReport()
        {
            DateTime startDate = StartDatePicker.SelectedDate ?? DateTime.Today.AddDays(-7);
            DateTime endDate = EndDatePicker.SelectedDate ?? DateTime.Today;
            endDate = endDate.AddDays(1);

            try
            {
                var salesQuery = _context.История_покупок.Where(s => s.Дата != null && s.Дата >= startDate && s.Дата < endDate).AsEnumerable()
                    .Select(s => new
                    {
                        s.ID_Истории,
                        s.Назнвание,
                        s.Количество,
                        Цена = s.Цена ?? 0m,
                        Дата = s.Дата?.Date ?? DateTime.MinValue,
                        s.Статус,
                        Клиент = _context.Клиенты.FirstOrDefault(c => c.ID_Клиента == s.ID_Клиента)?.Никнейм ?? "Гость",
                        Сотрудник = _context.Сотрудники.FirstOrDefault(e => e.ID_Сотрудника == s.ID_Сотрудника)?.ФИО_Cотрудника ?? "Не указан"
                    }).Where(s => s.Дата != DateTime.MinValue).ToList();

                var daysInRange = (int)(endDate - startDate).TotalDays;
                var allDates = Enumerable.Range(0, daysInRange).Select(i => startDate.AddDays(i)).ToList();
                var salesByDate = salesQuery.GroupBy(s => s.Дата).ToDictionary(g => g.Key, g => g.Sum(s => s.Цена));
                var chartData = allDates
                    .Select(date => new
                    {
                        Date = date,
                        Total = salesByDate.ContainsKey(date) ? salesByDate[date] : 0m
                    }).OrderBy(x => x.Date).ToList();

                Application.Current.Dispatcher.Invoke(() =>
                {
                    SeriesCollection = new SeriesCollection
                    {
                        new ColumnSeries
                        {
                            Title = "Продажи (руб)",
                            Values = new ChartValues<decimal>(chartData.Select(d => d.Total))
                        }
                    };

                    Labels = chartData.Select(d => d.Date.ToString("dd.MM.yy")).ToArray();
                    ReportDataGrid.ItemsSource = salesQuery;
                });
            }
            catch
            {
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}