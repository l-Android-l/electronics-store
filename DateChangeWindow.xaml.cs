using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Яковлев
{
    /// <summary>
    /// Логика взаимодействия для DateChangeWindow.xaml
    /// </summary>
    public partial class DateChangeWindow : Window
    {
        public DateTime NewDate { get; private set; }

        public DateChangeWindow(DateTime? currentDate)
        {
            InitializeComponent();
            datePicker.SelectedDate = currentDate ?? DateTime.Now;
        }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (datePicker.SelectedDate.HasValue)
            {
                NewDate = datePicker.SelectedDate.Value;
                DialogResult = true;
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите дату");
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
