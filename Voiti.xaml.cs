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
    /// Логика взаимодействия для Voiti.xaml
    /// </summary>
    public partial class Voiti : Window
    {
        public event Action<Сотрудники> EmployeeLoggedIn;
        public event Action<Клиенты> ClientLoggedIn;

        public Voiti(Window ownerWindow = null)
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

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            Магазин_электротехникиEntities db = new Магазин_электротехникиEntities();

            string login = LoginTextBox.Text;
            string password = PasswordBox.Password;

            Сотрудники user = db.Сотрудники.FirstOrDefault(u => u.Логин == login && u.Пароль == password);
            Клиенты client = db.Клиенты.FirstOrDefault(u => u.Логин == login && u.Пароль == password);

            if (user != null)
            {
                MessageBox.Show("Успешно!", $"Здравствуйте, {user.ФИО_Cотрудника}!");
                EmployeeLoggedIn?.Invoke(user);
                this.Close();
            }
            else if (client != null)
            {
                MessageBox.Show("Успешно!", $"Здравствуйте, {client.Никнейм}!");
                ClientLoggedIn?.Invoke(client);
                this.Close();
            }
            else
            {
                MessageBox.Show("Ошибка!", "Неверный логин или пароль!");
            }
        }

        private void RegistButton_Click(object sender, RoutedEventArgs e)
        {
            new Dobav_Klient().Show();
        }
    }
}
