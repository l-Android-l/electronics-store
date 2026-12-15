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
    /// Логика взаимодействия для Redact_Dolz.xaml
    /// </summary>
    public partial class Redact_Dolz : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Справочник_Должностей usery = null;
        public Redact_Dolz(Справочник_Должностей selectedSotr, Window ownerWindow = null)
        {
            usery = selectedSotr;
            InitializeComponent();
            Dolzn.Text = usery.Должность;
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
            string dol = Dolzn.Text.Trim();

            if (string.IsNullOrEmpty(dol))
            {
                MessageBox.Show("Введите название должности");
                return;
            }

            try
            {
                using (var newContext = new Магазин_электротехникиEntities())
                {
                    var dolzhnost = newContext.Справочник_Должностей
                        .FirstOrDefault(x => x.ID_Должности == usery.ID_Должности);

                    if (dolzhnost != null)
                    {
                        dolzhnost.Должность = dol;
                        newContext.SaveChanges();

                        if (this.Owner is Redact_Sotr ownerWindow)
                        {
                            ownerWindow.LoadDolznosti1();
                            ownerWindow.Activate();
                            ownerWindow.Topmost = true;
                            ownerWindow.Focus();

                            Dispatcher.BeginInvoke(new Action(() =>
                            {
                                ownerWindow.Topmost = false;
                            }), 
                            System.Windows.Threading.DispatcherPriority.Background);
                        }

                        MessageBox.Show("Должность успешно изменена");
                        Close();
                    }
                    else
                    {
                        MessageBox.Show("Должность не найдена в базе данных");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
            }
        }
    }
}
