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
    /// Логика взаимодействия для Dobav_Dolz.xaml
    /// </summary>
    public partial class Dobav_Dolz : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Dobav_Dolz(Window ownerWindow = null)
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
            string Dol = Dolzn.Text;

            if (string.IsNullOrWhiteSpace(Dol))
            {
                MessageBox.Show("Пожалуйста, введите название должности.");
                return;
            }

            int maxId = connection.Справочник_Должностей.Any() ? connection.Справочник_Должностей.Max(t => t.ID_Должности) : 0;
            Справочник_Должностей user = new Справочник_Должностей();
            user.ID_Должности = maxId + 1;
            user.Должность = Dol;
            connection.Справочник_Должностей.Add(user);
            connection.SaveChanges();

            var ownerWindow = this.Owner as Dobav_Sotr;
            if (ownerWindow != null)
            {
                ownerWindow.LoadDolznosti();
            }
            Close();
        }
    }
}
