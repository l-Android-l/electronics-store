using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Яковлев
{
    public static class CurrentUser
    {
        public static Сотрудники Employee { get; set; }
        public static Клиенты Client { get; set; }

        public static bool IsEmployeeLoggedIn => Employee != null;
        public static bool IsClientLoggedIn => Client != null;
        public static bool IsLoggedIn => IsEmployeeLoggedIn || IsClientLoggedIn;

        public static bool IsAdmin => IsEmployeeLoggedIn &&
            (Employee?.Должность?.ToLower() == "администратор" ||
             Employee?.Должность?.ToLower() == "админ");

        public static bool IsSklad => IsEmployeeLoggedIn &&
            (Employee?.Должность?.ToLower() == "складской работник" ||
             Employee?.Должность?.ToLower() == "cкладской_работник");

        public static bool IsBygal => IsEmployeeLoggedIn &&
            (Employee?.Должность?.ToLower() == "бухгалтер" ||
             Employee?.Должность?.ToLower() == "бугалтер");
        public static bool IsDirector => IsEmployeeLoggedIn &&
            Employee?.Должность?.ToLower() == "директор";

        public static bool IsSeller => IsEmployeeLoggedIn &&
            Employee?.Должность?.ToLower() == "продавец-консультант";

        public static bool IsAnalyst => IsEmployeeLoggedIn &&
            Employee?.Должность?.ToLower() == "аналитик";

        public static void Logout()
        {
            Employee = null;
            Client = null;
        }
    }
}
