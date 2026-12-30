using System;
using System.Collections.Generic;

namespace ElectroShop
{
    public class ReportData
    {
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public int OrdersCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal AvgCheck { get; set; }
        public int UnitsSold { get; set; }
        public int CancelledCount { get; set; }
        public List<TopProductRow> TopProducts { get; set; } = new List<TopProductRow>();
        public List<OrderRow> Orders { get; set; } = new List<OrderRow>();
        public List<SalesBar> Chart { get; set; } = new List<SalesBar>();
        public decimal ChartMax { get; set; }
        public string PeriodText { get { return Start.ToString("dd.MM.yyyy") + " — " + End.ToString("dd.MM.yyyy"); } }
    }
}
