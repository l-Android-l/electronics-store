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
    /// Логика взаимодействия для Redact_Kateg.xaml
    /// </summary>
    public partial class Redact_Kateg : Window
    {
        public Магазин_электротехникиEntities connection = new Магазин_электротехникиEntities();
        public Справочник_Категории usery = null;

        public Redact_Kateg(Справочник_Категории selectedSotr, Window ownerWindow = null)
        {
            InitializeComponent();
            usery = selectedSotr;
            Kateg.Text = usery.Категория;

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
            string dol = Kateg.Text.Trim();

            if (string.IsNullOrEmpty(dol))
            {
                MessageBox.Show("Введите название категории");
                return;
            }

            try
            {
                using (var newContext = new Магазин_электротехникиEntities())
                {
                    var dolzhnost = newContext.Справочник_Категории
                        .FirstOrDefault(x => x.ID_Категории == usery.ID_Категории);

                    if (dolzhnost != null)
                    {
                        string oldCategory = dolzhnost.Категория;
                        dolzhnost.Категория = dol;
                        newContext.SaveChanges();

                        if (Owner is Redacted parentWindow)
                        {
                            parentWindow.kateg.ItemsSource = newContext.Справочник_Категории.ToList();

                            if (parentWindow.usert != null && parentWindow.usert.Категория == oldCategory)
                            {
                                parentWindow.usert.Категория = dol;
                                parentWindow.kateg.SelectedValue = dol;
                            }
                        }

                        MessageBox.Show("Категория успешно изменена");
                        Close();
                    }
                    else
                    {
                        MessageBox.Show("Категория не найдена в базе данных");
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
