using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace ElectroShop
{
    public static class ShopService
    {
        public static User Authenticate(string login, string password)
        {
            login = (login ?? "").Trim();
            if (login.Length == 0 || string.IsNullOrEmpty(password)) return null;

            var dt = Db.Query(@"SELECT e.Id, e.FullName, e.Login, e.PasswordHash, e.PasswordSalt, e.Phone, e.Email, e.Photo,
                                       r.Code AS RoleCode, r.Name AS RoleName
                                FROM dbo.Employees e JOIN dbo.Roles r ON r.Id = e.RoleId
                                WHERE e.Login = @l AND e.IsActive = 1", Db.P("l", login));
            if (dt.Rows.Count > 0)
            {
                var r = dt.Rows[0];
                if (!Security.Verify(password, Db.Str(r, "PasswordSalt"), Db.Str(r, "PasswordHash"))) return null;
                return new User
                {
                    Id = Db.Int(r, "Id"), Login = Db.Str(r, "Login"), FullName = Db.Str(r, "FullName"),
                    RoleCode = Db.Str(r, "RoleCode"), RoleName = Db.Str(r, "RoleName"), IsEmployee = true,
                    Phone = Db.Str(r, "Phone"), Email = Db.Str(r, "Email"), Photo = Db.Bytes(r, "Photo")
                };
            }

            dt = Db.Query(@"SELECT Id, FullName, Login, PasswordHash, PasswordSalt, Phone, Email
                            FROM dbo.Clients WHERE Login = @l AND IsActive = 1", Db.P("l", login));
            if (dt.Rows.Count > 0)
            {
                var r = dt.Rows[0];
                if (!Security.Verify(password, Db.Str(r, "PasswordSalt"), Db.Str(r, "PasswordHash"))) return null;
                return new User
                {
                    Id = Db.Int(r, "Id"), Login = Db.Str(r, "Login"), FullName = Db.Str(r, "FullName"),
                    RoleCode = "client", RoleName = "Клиент", IsEmployee = false,
                    Phone = Db.Str(r, "Phone"), Email = Db.Str(r, "Email")
                };
            }
            return null;
        }

        public static List<Category> GetCategories()
        {
            var dt = Db.Query(@"SELECT c.Id, c.Name, c.Description, (SELECT COUNT(*) FROM dbo.Products p WHERE p.CategoryId = c.Id AND p.IsActive = 1) AS ProductCount
                                FROM dbo.Categories c ORDER BY c.Name");
            return dt.Rows.Cast<DataRow>().Select(r => new Category
            {
                Id = Db.Int(r, "Id"), Name = Db.Str(r, "Name"), Description = Db.Str(r, "Description"), ProductCount = Db.Int(r, "ProductCount")
            }).ToList();
        }

        public static List<Role> GetRoles()
        {
            var dt = Db.Query(@"SELECT r.Id, r.Name, r.Code, (SELECT COUNT(*) FROM dbo.Employees e WHERE e.RoleId = r.Id) AS EmployeeCount
                                FROM dbo.Roles r ORDER BY r.Id");
            return dt.Rows.Cast<DataRow>().Select(r => new Role
            {
                Id = Db.Int(r, "Id"), Name = Db.Str(r, "Name"), Code = Db.Str(r, "Code"), EmployeeCount = Db.Int(r, "EmployeeCount")
            }).ToList();
        }

        public static Product MapProduct(DataRow r)
        {
            return new Product
            {
                Id = Db.Int(r, "Id"), Name = Db.Str(r, "Name"), Article = Db.Str(r, "Article"),
                CategoryId = Db.Int(r, "CategoryId"), Category = Db.Str(r, "CategoryName"),
                Price = Db.Dec(r, "Price"), Stock = Db.Int(r, "Stock"),
                Description = Db.Str(r, "Description"), Specs = Db.Str(r, "Specs"),
                Photo = Db.Bytes(r, "Photo"), IsActive = Db.Bool(r, "IsActive")
            };
        }

        private const string ProductSelect = @"SELECT p.Id, p.Name, p.Article, p.CategoryId, c.Name AS CategoryName, p.Price, p.Stock,
                                                       p.Description, p.Specs, p.Photo, p.IsActive
                                                FROM dbo.Products p LEFT JOIN dbo.Categories c ON c.Id = p.CategoryId";

        public static List<Product> GetProducts(string search = "", int categoryId = 0, string sort = "name")
        {
            var sql = ProductSelect + " WHERE p.IsActive = 1";
            var ps = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (p.Name LIKE @q OR p.Article LIKE @q OR p.Description LIKE @q OR p.Specs LIKE @q)";
                ps.Add(Db.P("q", "%" + search.Trim() + "%"));
            }
            if (categoryId > 0)
            {
                sql += " AND p.CategoryId = @c";
                ps.Add(Db.P("c", categoryId));
            }
            switch (sort)
            {
                case "price_asc": sql += " ORDER BY p.Price ASC, p.Name"; break;
                case "price_desc": sql += " ORDER BY p.Price DESC, p.Name"; break;
                case "stock": sql += " ORDER BY p.Stock ASC, p.Name"; break;
                default: sql += " ORDER BY p.Name"; break;
            }
            var dt = Db.Query(sql, ps.ToArray());
            return dt.Rows.Cast<DataRow>().Select(MapProduct).ToList();
        }

        public static Product GetProduct(int id)
        {
            var dt = Db.Query(ProductSelect + " WHERE p.Id = @id", Db.P("id", id));
            return dt.Rows.Count > 0 ? MapProduct(dt.Rows[0]) : null;
        }

        public static List<ReviewRow> GetReviews(int productId)
        {
            var dt = Db.Query(@"SELECT r.Id, r.ProductId, r.ClientId, c.FullName AS ClientName, r.Rating, r.Text, r.CreatedAt
                                FROM dbo.Reviews r JOIN dbo.Clients c ON c.Id = r.ClientId
                                WHERE r.ProductId = @p AND r.IsApproved = 1
                                ORDER BY r.CreatedAt DESC", Db.P("p", productId));
            return dt.Rows.Cast<DataRow>().Select(r => new ReviewRow
            {
                Id = Db.Int(r, "Id"), ProductId = Db.Int(r, "ProductId"), ClientId = Db.Int(r, "ClientId"),
                ClientName = Db.Str(r, "ClientName"), Rating = Db.Int(r, "Rating"),
                Text = Db.Str(r, "Text"), CreatedAt = Db.Date(r, "CreatedAt")
            }).ToList();
        }

        public static double GetAverageRating(int productId)
        {
            var o = Db.Scalar("SELECT AVG(CAST(Rating AS FLOAT)) FROM dbo.Reviews WHERE ProductId = @p AND IsApproved = 1", Db.P("p", productId));
            return o == null || o == DBNull.Value ? 0 : Convert.ToDouble(o);
        }

        public static List<ClientRow> GetClients(string search = "")
        {
            var sql = @"SELECT c.Id, c.FullName, c.Login, c.Phone, c.Email, c.Address, c.RegisteredAt, c.IsActive,
                               (SELECT COUNT(*) FROM dbo.Orders o WHERE o.ClientId = c.Id) AS OrdersCount,
                               ISNULL((SELECT SUM(o.Total) FROM dbo.Orders o WHERE o.ClientId = c.Id AND o.Status <> N'cancelled'), 0) AS TotalSpent
                        FROM dbo.Clients c WHERE 1 = 1";
            var ps = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (c.FullName LIKE @q OR c.Login LIKE @q OR c.Phone LIKE @q OR c.Email LIKE @q)";
                ps.Add(Db.P("q", "%" + search.Trim() + "%"));
            }
            sql += " ORDER BY c.FullName";
            var dt = Db.Query(sql, ps.ToArray());
            return dt.Rows.Cast<DataRow>().Select(r => new ClientRow
            {
                Id = Db.Int(r, "Id"), FullName = Db.Str(r, "FullName"), Login = Db.Str(r, "Login"),
                Phone = Db.Str(r, "Phone"), Email = Db.Str(r, "Email"), Address = Db.Str(r, "Address"),
                RegisteredAt = Db.Date(r, "RegisteredAt"), IsActive = Db.Bool(r, "IsActive"),
                OrdersCount = Db.Int(r, "OrdersCount"), TotalSpent = Db.Dec(r, "TotalSpent")
            }).ToList();
        }

        public static ClientRow GetClient(int id)
        {
            return GetClients("").FirstOrDefault(c => c.Id == id);
        }

        public static List<EmployeeRow> GetEmployees(string search = "")
        {
            var sql = @"SELECT e.Id, e.FullName, e.Login, e.RoleId, r.Name AS RoleName, r.Code AS RoleCode,
                               e.Phone, e.Email, e.HireDate, e.IsActive, e.Photo
                        FROM dbo.Employees e JOIN dbo.Roles r ON r.Id = e.RoleId WHERE 1 = 1";
            var ps = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (e.FullName LIKE @q OR e.Login LIKE @q OR e.Phone LIKE @q OR e.Email LIKE @q OR r.Name LIKE @q)";
                ps.Add(Db.P("q", "%" + search.Trim() + "%"));
            }
            sql += " ORDER BY e.FullName";
            var dt = Db.Query(sql, ps.ToArray());
            return dt.Rows.Cast<DataRow>().Select(r => new EmployeeRow
            {
                Id = Db.Int(r, "Id"), FullName = Db.Str(r, "FullName"), Login = Db.Str(r, "Login"),
                RoleId = Db.Int(r, "RoleId"), RoleName = Db.Str(r, "RoleName"), RoleCode = Db.Str(r, "RoleCode"),
                Phone = Db.Str(r, "Phone"), Email = Db.Str(r, "Email"), HireDate = Db.Date(r, "HireDate"),
                IsActive = Db.Bool(r, "IsActive"), Photo = Db.Bytes(r, "Photo")
            }).ToList();
        }

        public static List<OrderRow> GetOrders(string status = "", string search = "", int clientId = 0)
        {
            var sql = @"SELECT o.Id, o.ClientId, o.CreatedAt, c.FullName AS ClientName, e.FullName AS EmployeeName,
                               o.Status, o.Total, o.Comment,
                               (SELECT COUNT(*) FROM dbo.OrderItems oi WHERE oi.OrderId = o.Id) AS ItemsCount
                        FROM dbo.Orders o
                        JOIN dbo.Clients c ON c.Id = o.ClientId
                        LEFT JOIN dbo.Employees e ON e.Id = o.EmployeeId
                        WHERE 1 = 1";
            var ps = new List<SqlParameter>();
            if (clientId > 0)
            {
                sql += " AND o.ClientId = @cid";
                ps.Add(Db.P("cid", clientId));
            }
            if (!string.IsNullOrEmpty(status))
            {
                sql += " AND o.Status = @st";
                ps.Add(Db.P("st", status));
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (c.FullName LIKE @q OR CAST(o.Id AS NVARCHAR(20)) LIKE @q OR (N'З-' + RIGHT(N'00000' + CAST(o.Id AS NVARCHAR(10)), 5)) LIKE @q OR o.Comment LIKE @q OR e.FullName LIKE @q)";
                ps.Add(Db.P("q", "%" + search.Trim() + "%"));
            }
            sql += " ORDER BY o.CreatedAt DESC, o.Id DESC";
            var dt = Db.Query(sql, ps.ToArray());
            return dt.Rows.Cast<DataRow>().Select(r => new OrderRow
            {
                Id = Db.Int(r, "Id"), ClientId = Db.Int(r, "ClientId"), CreatedAt = Db.Date(r, "CreatedAt"),
                ClientName = Db.Str(r, "ClientName"), EmployeeName = Db.Str(r, "EmployeeName"),
                Status = Db.Str(r, "Status"), Total = Db.Dec(r, "Total"), Comment = Db.Str(r, "Comment"),
                ItemsCount = Db.Int(r, "ItemsCount")
            }).ToList();
        }

        public static OrderRow GetOrder(int id)
        {
            return GetOrders("", "", 0).FirstOrDefault(o => o.Id == id);
        }

        public static List<OrderItemRow> GetOrderItems(int orderId)
        {
            var dt = Db.Query(@"SELECT oi.Id, oi.ProductId, p.Name AS ProductName, p.Article, oi.Quantity, oi.Price, oi.LineTotal
                                FROM dbo.OrderItems oi JOIN dbo.Products p ON p.Id = oi.ProductId
                                WHERE oi.OrderId = @o ORDER BY oi.Id", Db.P("o", orderId));
            return dt.Rows.Cast<DataRow>().Select(r => new OrderItemRow
            {
                Id = Db.Int(r, "Id"), ProductId = Db.Int(r, "ProductId"), ProductName = Db.Str(r, "ProductName"),
                Article = Db.Str(r, "Article"), Quantity = Db.Int(r, "Quantity"),
                Price = Db.Dec(r, "Price"), LineTotal = Db.Dec(r, "LineTotal")
            }).ToList();
        }

        /// <summary>Оформляет заказ из корзины: проверяет остатки, списывает товар и создаёт позиции в одной транзакции.</summary>
        public static int Checkout(int clientId, string comment)
        {
            if (AppSession.Cart.Count == 0) throw new InvalidOperationException("Корзина пуста.");
            int orderId = 0;
            decimal total = AppSession.Cart.Sum(i => i.Total);
            Db.InTransaction((cn, tx) =>
            {
                foreach (var item in AppSession.Cart)
                {
                    using (var check = new SqlCommand("SELECT Stock FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id", cn, tx))
                    {
                        check.Parameters.AddWithValue("@id", item.Product.Id);
                        var stockObj = check.ExecuteScalar();
                        int stock = stockObj == null || stockObj == DBNull.Value ? 0 : Convert.ToInt32(stockObj);
                        if (stock < item.Quantity)
                            throw new InvalidOperationException("Недостаточно товара «" + item.Product.Name + "» на складе (осталось " + stock + " шт).");
                    }
                }
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.Orders (ClientId, EmployeeId, Status, Total, Comment)
                                                  VALUES (@c, @e, N'new', @t, @cm); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@c", clientId);
                    cmd.Parameters.AddWithValue("@e", AppSession.CurrentUser != null && AppSession.CurrentUser.IsEmployee ? (object)AppSession.CurrentUser.Id : DBNull.Value);
                    cmd.Parameters.AddWithValue("@t", total);
                    cmd.Parameters.AddWithValue("@cm", (object)(comment ?? "").Trim() ?? DBNull.Value);
                    orderId = Convert.ToInt32(cmd.ExecuteScalar());
                }
                foreach (var item in AppSession.Cart)
                {
                    using (var cmd = new SqlCommand(@"INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, Price, LineTotal)
                                                      VALUES (@o, @p, @q, @pr, @lt)", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@o", orderId);
                        cmd.Parameters.AddWithValue("@p", item.Product.Id);
                        cmd.Parameters.AddWithValue("@q", item.Quantity);
                        cmd.Parameters.AddWithValue("@pr", item.Product.Price);
                        cmd.Parameters.AddWithValue("@lt", item.Total);
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmd = new SqlCommand("UPDATE dbo.Products SET Stock = Stock - @q WHERE Id = @p", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@q", item.Quantity);
                        cmd.Parameters.AddWithValue("@p", item.Product.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
            });
            return orderId;
        }

        /// <summary>Меняет статус заказа; при отмене возвращает остатки товаров на склад.</summary>
        public static void ChangeOrderStatus(int orderId, string newStatus)
        {
            Db.InTransaction((cn, tx) =>
            {
                string oldStatus;
                using (var cmd = new SqlCommand("SELECT Status FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    oldStatus = Convert.ToString(cmd.ExecuteScalar());
                }
                if (oldStatus == newStatus) return;
                if (oldStatus == StatusHelper.Cancelled)
                    throw new InvalidOperationException("Отменённый заказ нельзя изменить.");
                if (newStatus == StatusHelper.Cancelled)
                {
                    using (var cmd = new SqlCommand(@"UPDATE p SET p.Stock = p.Stock + oi.Quantity
                                                      FROM dbo.Products p JOIN dbo.OrderItems oi ON oi.ProductId = p.Id
                                                      WHERE oi.OrderId = @o", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@o", orderId);
                        cmd.ExecuteNonQuery();
                    }
                }
                using (var cmd = new SqlCommand("UPDATE dbo.Orders SET Status = @s WHERE Id = @id", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@s", newStatus);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.ExecuteNonQuery();
                }
            });
        }

        public static List<AuditRow> GetAudit(string search = "")
        {
            var sql = @"SELECT a.Id, a.CreatedAt, e.FullName AS EmployeeName, a.Action, a.Entity, a.Details
                        FROM dbo.AuditLog a LEFT JOIN dbo.Employees e ON e.Id = a.EmployeeId WHERE 1 = 1";
            var ps = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (a.Action LIKE @q OR a.Entity LIKE @q OR a.Details LIKE @q OR e.FullName LIKE @q)";
                ps.Add(Db.P("q", "%" + search.Trim() + "%"));
            }
            sql += " ORDER BY a.CreatedAt DESC, a.Id DESC";
            var dt = Db.Query(sql, ps.ToArray());
            return dt.Rows.Cast<DataRow>().Select(r => new AuditRow
            {
                Id = Db.Int(r, "Id"), CreatedAt = Db.Date(r, "CreatedAt"), EmployeeName = Db.Str(r, "EmployeeName"),
                Action = Db.Str(r, "Action"), Entity = Db.Str(r, "Entity"), Details = Db.Str(r, "Details")
            }).ToList();
        }

        public static List<LowStockRow> GetLowStock(int limit = 6)
        {
            var dt = Db.Query(@"SELECT TOP (@n) p.Id, p.Name, c.Name AS CategoryName, p.Stock
                                FROM dbo.Products p LEFT JOIN dbo.Categories c ON c.Id = p.CategoryId
                                WHERE p.IsActive = 1 AND p.Stock <= 10 ORDER BY p.Stock ASC, p.Name", Db.P("n", limit));
            return dt.Rows.Cast<DataRow>().Select(r => new LowStockRow
            {
                Id = Db.Int(r, "Id"), Name = Db.Str(r, "Name"), Category = Db.Str(r, "CategoryName"), Stock = Db.Int(r, "Stock")
            }).ToList();
        }
    }
}
