using System;
using System.Windows;
using System.Collections.Generic;
using System.Windows.Media;

namespace ElectroShop
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string RoleCode { get; set; }
        public string RoleName { get; set; }
        public bool IsEmployee { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public byte[] Photo { get; set; }
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Article { get; set; }
        public int CategoryId { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string Description { get; set; }
        public string Specs { get; set; }
        public byte[] Photo { get; set; }
        public bool IsActive { get; set; } = true;
        public string PriceText => Price.ToString("N2") + " ₽";
        public string StockText => Stock <= 0 ? "Нет в наличии" : (Stock <= 5 ? "Осталось " + Stock + " шт" : "В наличии: " + Stock + " шт");
        public Brush StockBrush => Stock <= 0 ? Ui.Brush("DangerBrush") : (Stock <= 5 ? Ui.Brush("WarningBrush") : Ui.Brush("SuccessBrush"));
        public Brush StockBg => Stock <= 0 ? Ui.Brush("DangerSoftBrush") : (Stock <= 5 ? Ui.Brush("WarningSoftBrush") : Ui.Brush("SuccessSoftBrush"));
        public string CategoryLine => Category ?? "Без категории";
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int ProductCount { get; set; }
        public string Display => Name;
    }

    public class Role
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public int EmployeeCount { get; set; }
        public string Display => Name;
    }

    public class CartItem
    {
        public Product Product { get; set; }
        public int Quantity { get; set; }
        public decimal Total => Product.Price * Quantity;
        public string Name => Product.Name;
        public string PriceText => Product.Price.ToString("N2") + " ₽";
        public string TotalText => Total.ToString("N2") + " ₽";
    }

    public class ClientRow
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public DateTime RegisteredAt { get; set; }
        public bool IsActive { get; set; }
        public int OrdersCount { get; set; }
        public decimal TotalSpent { get; set; }
        public string RegisteredText => RegisteredAt.ToString("dd.MM.yyyy");
        public string TotalSpentText => TotalSpent.ToString("N2") + " ₽";
        public string StatusText => IsActive ? "Активен" : "Заблокирован";
    }

    public class EmployeeRow
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public string RoleCode { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public DateTime HireDate { get; set; }
        public bool IsActive { get; set; }
        public byte[] Photo { get; set; }
        public string HireDateText => HireDate.ToString("dd.MM.yyyy");
        public string StatusText => IsActive ? "Работает" : "Неактивен";
        public Brush AvatarBrush => Ui.PhotoBrush(Photo, 96);
        public string Initials => Ui.Initials(FullName);
    }

    public class OrderRow
    {
        public int Id { get; set; }
        public string Number => "З-" + Id.ToString("D5");
        public DateTime CreatedAt { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; }
        public string EmployeeName { get; set; }
        public string Status { get; set; }
        public decimal Total { get; set; }
        public int ItemsCount { get; set; }
        public string Comment { get; set; }
        public string CreatedText => CreatedAt.ToString("dd.MM.yyyy HH:mm");
        public string TotalText => Total.ToString("N2") + " ₽";
        public string StatusText => StatusHelper.Title(Status);
        public Brush StatusBrush => StatusHelper.Brush(Status);
        public Brush StatusBg => StatusHelper.Bg(Status);
        public string ItemsText => ItemsCount + " поз.";
        public string EmployeeText => string.IsNullOrWhiteSpace(EmployeeName) ? "—" : EmployeeName;
    }

    public class OrderItemRow
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Article { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal LineTotal { get; set; }
        public string PriceText => Price.ToString("N2") + " ₽";
        public string LineTotalText => LineTotal.ToString("N2") + " ₽";
    }

    public class ReviewRow
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; }
        public int Rating { get; set; }
        public string Text { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool CanDelete { get; set; }
        public bool IsMine { get; set; }
        public Visibility DeleteVisibility => CanDelete ? Visibility.Visible : Visibility.Collapsed;
        public string DateText => CreatedAt.ToString("dd.MM.yyyy");
        public string Stars => new string('★', Math.Max(0, Math.Min(5, Rating))) + new string('☆', 5 - Math.Max(0, Math.Min(5, Rating)));
        public string MineText => IsMine ? "Ваш отзыв" : "";
        public Visibility MineVisibility => IsMine ? Visibility.Visible : Visibility.Collapsed;
    }

    public class AuditRow
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string EmployeeName { get; set; }
        public string Action { get; set; }
        public string Entity { get; set; }
        public string Details { get; set; }
        public string CreatedText => CreatedAt.ToString("dd.MM.yyyy HH:mm:ss");
        public string EmployeeText => string.IsNullOrWhiteSpace(EmployeeName) ? "Система / клиент" : EmployeeName;
    }

    public class SalesBar
    {
        public DateTime Day { get; set; }
        public string Label { get; set; }
        public decimal Total { get; set; }
        public double Height { get; set; }
        public string TotalText => Total.ToString("N0") + " ₽";
    }

    public class TopProductRow
    {
        public string Name { get; set; }
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
        public string RevenueText => Revenue.ToString("N2") + " ₽";
        public string QuantityText => Quantity + " шт";
        public double BarWidth { get; set; }
    }

    public class LowStockRow
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Stock { get; set; }
        public string StockText => Stock <= 0 ? "нет" : Stock + " шт";
        public Brush StockBrush => Stock <= 0 ? Ui.Brush("DangerBrush") : Ui.Brush("WarningBrush");
    }

    public static class StatusHelper
    {
        public const string New = "new";
        public const string Assembling = "assembling";
        public const string Ready = "ready";
        public const string Issued = "issued";
        public const string Cancelled = "cancelled";

        public static readonly string[] All = { New, Assembling, Ready, Issued, Cancelled };

        public static string Title(string s)
        {
            switch (s)
            {
                case New: return "Новый";
                case Assembling: return "В сборке";
                case Ready: return "Готов";
                case Issued: return "Выдан";
                case Cancelled: return "Отменён";
                default: return s ?? "";
            }
        }

        public static Brush Brush(string s)
        {
            switch (s)
            {
                case New: return Ui.Brush("InfoBrush");
                case Assembling: return Ui.Brush("WarningBrush");
                case Ready: return Ui.Brush("AccentBrush");
                case Issued: return Ui.Brush("SuccessBrush");
                case Cancelled: return Ui.Brush("DangerBrush");
                default: return Ui.Brush("MutedBrush");
            }
        }

        public static Brush Bg(string s)
        {
            switch (s)
            {
                case New: return Ui.Brush("InfoSoftBrush");
                case Assembling: return Ui.Brush("WarningSoftBrush");
                case Ready: return Ui.Brush("AccentSoftBrush");
                case Issued: return Ui.Brush("SuccessSoftBrush");
                case Cancelled: return Ui.Brush("DangerSoftBrush");
                default: return Ui.Brush("SurfaceAltBrush");
            }
        }
    }
}
