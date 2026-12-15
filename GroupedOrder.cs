using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Яковлев
{
    public class GroupedOrder
    {
        public int GroupId { get; set; }
        public DateTime Date { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; }
        public List<История_покупок> Items { get; set; } = new List<История_покупок>();
    }
}
