using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Яковлев
{
    public class CartViewModel : INotifyPropertyChanged
    {
        private Магазин_электротехникиEntities _context = new Магазин_электротехникиEntities();

        public event PropertyChangedEventHandler PropertyChanged;

        public CartViewModel()
        {
            Products = new ObservableCollection<CartItem>();
            LoadProducts();

            ProcessSelectedCommand = new RelayCommand(ProcessSelected);
            DeleteSelectedCommand = new RelayCommand(DeleteSelected);
        }

        public ObservableCollection<CartItem> Products { get; set; }

        public int SelectedItemsCount => Products.Count(p => p.IsSelected);

        public ICommand ProcessSelectedCommand { get; }

        public ICommand DeleteSelectedCommand { get; }

        private void LoadProducts()
        {
            Products.Clear();

            var orders = CurrentUser.IsClientLoggedIn && CurrentUser.Client != null? _context.Заказ.Where(z => z.ID_Клиента == CurrentUser.Client.ID_Клиента).ToList(): CurrentUser.IsEmployeeLoggedIn? _context.Заказ.ToList(): new List<Заказ>();

            foreach (var order in orders)
            {
                Products.Add(new CartItem(order)
                {
                    IsSelected = false
                });
            }
            OnPropertyChanged(nameof(SelectedItemsCount));
        }

        private void ProcessSelected()
        {
            var selected = Products.Where(p => p.IsSelected).ToList();
            if (!selected.Any())
            {
                MessageBox.Show("Выберите товары для оформления");
                return;
            }

            try
            {
                if (CurrentUser.IsEmployeeLoggedIn)
                {
                    ConfirmOrders(selected);
                }
                else
                {
                    PlaceOrders(selected);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void ConfirmOrders(List<CartItem> selected)
        {
            foreach (var item in selected)
            {
                var order = _context.Заказ.Find(item.ID_Заказа);
                if (order != null)
                {
                    order.ID_Сотрудника = CurrentUser.Employee.ID_Сотрудника;
                    order.Статус = "Подтвержден";
                    AddHistoryRecord(order, "Подтвержден");
                }
            }
            _context.SaveChanges();
            MessageBox.Show($"Подтверждено заказов: {selected.Count}");
            LoadProducts();
        }

        private void PlaceOrders(List<CartItem> selected)
        {
            foreach (var item in selected)
            {
                var order = _context.Заказ.Find(item.ID_Заказа);
                if (order != null)
                {
                    order.Статус = "Ожидание";
                    AddHistoryRecord(order, "Ожидание");
                }
            }
            _context.SaveChanges();
            MessageBox.Show($"Оформлено заказов: {selected.Count}");
            LoadProducts();
            new Istoriy().Show();
        }

        private void AddHistoryRecord(Заказ order, string status)
        {
            _context.История_покупок.Add(new История_покупок
            {
                ID_Истории = _context.История_покупок.Any()? _context.История_покупок.Max(h => h.ID_Истории) + 1: 1,
                ID_Заказа = order.ID_Заказа,
                ID_Клиента = order.ID_Клиента,
                Назнвание = order.Назнвание,
                Количество = order.Количество,
                Цена = order.Цена ?? 0,
                Дата = order.Дата ?? DateTime.Now,
                Статус = status,
                ID_Сотрудника = order.ID_Сотрудника
            });
        }

        private void DeleteSelected()
        {
            var selected = Products.Where(p => p.IsSelected).ToList();
            if (!selected.Any())
            {
                MessageBox.Show("Выберите товары для удаления");
                return;
            }

            try
            {
                foreach (var item in selected)
                {
                    var order = _context.Заказ.Find(item.ID_Заказа);
                    if (order != null)
                    {
                        _context.Заказ.Remove(order);
                    }
                }
                _context.SaveChanges();
                MessageBox.Show($"Удалено заказов: {selected.Count}");
                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}");
            }
        }

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class CartItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public CartItem(Заказ order)
        {
            ID_Заказа = order.ID_Заказа;
            Назнвание = order.Назнвание;
            Количество = order.Количество;
            Цена = order.Цена ?? 0;
            Дата = order.Дата ?? DateTime.Now;
            Статус = order.Статус;
        }

        public int ID_Заказа { get; }
        public string Назнвание { get; }
        public string Количество { get; }
        public decimal Цена { get; }
        public DateTime Дата { get; }
        public string Статус { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public event EventHandler CanExecuteChanged;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object parameter) => _execute();

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}