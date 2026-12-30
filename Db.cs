using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Windows;

namespace ElectroShop
{
    public static class Db
    {
        public const string DatabaseName = "Магазин электротехники";
        private static string _cs;

        public static string ConnectionString
        {
            get
            {
                if (_cs == null)
                {
                    var cs = ConfigurationManager.ConnectionStrings["Shop"];
                    _cs = cs != null ? cs.ConnectionString : "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=Магазин электротехники;Integrated Security=True;Encrypt=False;MultipleActiveResultSets=True";
                }
                return _cs;
            }
        }

        public static SqlConnection Open()
        {
            var cn = new SqlConnection(ConnectionString);
            cn.Open();
            return cn;
        }

        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static DataTable Query(string sql, params SqlParameter[] ps)
        {
            using (var cn = Open())
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public static int Execute(string sql, params SqlParameter[] ps)
        {
            using (var cn = Open())
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                return cmd.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params SqlParameter[] ps)
        {
            using (var cn = Open())
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                return cmd.ExecuteScalar();
            }
        }

        public static int Insert(string sql, params SqlParameter[] ps)
        {
            return Convert.ToInt32(Scalar(sql + "; SELECT CAST(SCOPE_IDENTITY() AS INT);", ps));
        }

        public static void InTransaction(Action<SqlConnection, SqlTransaction> body)
        {
            using (var cn = Open())
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    body(cn, tx);
                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
        }

        public static string Str(DataRow r, string col)
        {
            if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return "";
            return Convert.ToString(r[col]);
        }

        public static int Int(DataRow r, string col)
        {
            if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
            return Convert.ToInt32(r[col]);
        }

        public static decimal Dec(DataRow r, string col)
        {
            if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0m;
            return Convert.ToDecimal(r[col]);
        }

        public static DateTime Date(DataRow r, string col)
        {
            if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return DateTime.MinValue;
            return Convert.ToDateTime(r[col]);
        }

        public static bool Bool(DataRow r, string col)
        {
            if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return false;
            return Convert.ToBoolean(r[col]);
        }

        public static byte[] Bytes(DataRow r, string col)
        {
            if (r == null || !r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return null;
            return (byte[])r[col];
        }
    }

    public static class Ui
    {
        public static Brush Brush(string key)
        {
            var app = Application.Current;
            if (app != null)
            {
                var b = app.TryFindResource(key) as Brush;
                if (b != null) return b;
            }
            return Brushes.Gray;
        }

        public static string Initials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            var parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpper();
            return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpper();
        }

        public static BitmapImage BytesToImage(byte[] bytes, int decodeWidth = 0)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try
            {
                using (var ms = new MemoryStream(bytes))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch { return null; }
        }

        public static ImageBrush PhotoBrush(byte[] bytes, int decodeWidth = 128)
        {
            var img = BytesToImage(bytes, decodeWidth);
            if (img == null) return null;
            var brush = new ImageBrush(img) { Stretch = Stretch.UniformToFill };
            brush.Freeze();
            return brush;
        }

        public static bool Confirm(Window owner, string text, string title = "Подтверждение")
        {
            return MessageDialog.Confirm(owner, text, title);
        }

        public static void Error(Window owner, string text, string title = "Ошибка")
        {
            MessageDialog.Error(owner, text, title);
        }

        public static void Info(Window owner, string text, string title = "Магазин электротехники")
        {
            MessageDialog.Info(owner, text, title);
        }
    }

    public static class Audit
    {
        public static void Write(string action, string entity, string details)
        {
            try
            {
                int? empId = (AppSession.CurrentUser != null && AppSession.CurrentUser.IsEmployee)
                    ? (int?)AppSession.CurrentUser.Id : null;
                Db.Execute("INSERT INTO dbo.AuditLog (EmployeeId, Action, Entity, Details) VALUES (@e, @a, @en, @d)",
                    Db.P("e", empId), Db.P("a", action ?? ""), Db.P("en", entity ?? ""), Db.P("d", details ?? ""));
            }
            catch { }
        }
    }
}
