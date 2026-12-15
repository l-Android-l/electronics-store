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
    /// Логика взаимодействия для Dobav_Kateg.xaml
    /// </summary>
    public partial class Dobav_Kateg : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Dobav_Kateg(Window ownerWindow = null)
        {
            InitializeComponent();
            if (ownerWindow != null)
            {
                Owner = ownerWindow;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string Kat = Kateg.Text;

            if (string.IsNullOrWhiteSpace(Kat))
            {
                MessageBox.Show("Пожалуйста, введите название категории.");
                return;
            }

            int maxId = connection.Справочник_Категории.Any() ? connection.Справочник_Категории.Max(t => t.ID_Категории) : 0;
            Справочник_Категории user = new Справочник_Категории();
            user.ID_Категории = maxId + 1;
            user.Категория = Kat;
            connection.Справочник_Категории.Add(user);
            connection.SaveChanges();
            var ownerWindow = this.Owner as Dobav;
            if (ownerWindow != null)
            {
                ownerWindow.LoadKateg();
            }
            Close();
        }
    }
}
