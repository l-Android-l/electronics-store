using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

namespace ElectroShop
{
    /// <summary>Экспорт отчёта о продажах в CSV, Excel (SpreadsheetML 2003) и PDF.</summary>
    public static class ReportExport
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string Money(decimal v)
        {
            return v.ToString("N2", Inv).Replace(",", " ").Replace(".", ",");
        }

        private static string Int(int v) { return v.ToString("N0", Inv).Replace(",", " "); }

        // ===================== CSV =====================
        private static string Csv(string s)
        {
            s = s ?? "";
            if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private static void CsvRow(StringBuilder sb, params string[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(Csv(cells[i]));
            }
            sb.Append("\r\n");
        }

        public static void ExportCsv(string path, ReportData d)
        {
            var sb = new StringBuilder();
            CsvRow(sb, "Отчёт о продажах — Магазин электротехники");
            CsvRow(sb, "Период", d.PeriodText);
            CsvRow(sb, "Сформирован", DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            CsvRow(sb);
            CsvRow(sb, "Показатель", "Значение");
            CsvRow(sb, "Заказов (без отменённых)", d.OrdersCount.ToString());
            CsvRow(sb, "Отменённых заказов", d.CancelledCount.ToString());
            CsvRow(sb, "Выручка, руб.", Money(d.Revenue));
            CsvRow(sb, "Средний чек, руб.", Money(d.AvgCheck));
            CsvRow(sb, "Продано единиц товара", d.UnitsSold.ToString());
            CsvRow(sb);
            CsvRow(sb, "Топ товаров");
            CsvRow(sb, "Товар", "Продано, шт", "Выручка, руб.");
            foreach (var t in d.TopProducts) CsvRow(sb, t.Name, t.Quantity.ToString(), Money(t.Revenue));
            if (d.TopProducts.Count == 0) CsvRow(sb, "Нет данных за период");
            CsvRow(sb);
            CsvRow(sb, "Продажи по заказам");
            CsvRow(sb, "Номер", "Дата", "Клиент", "Позиций", "Статус", "Сумма, руб.");
            foreach (var o in d.Orders)
                CsvRow(sb, o.Number, o.CreatedText, o.ClientName, o.ItemsCount.ToString(), o.StatusText, Money(o.Total));
            if (d.Orders.Count == 0) CsvRow(sb, "Нет данных за период");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        // ===================== Excel (SpreadsheetML) =====================
        private static string X(string s) { return SecurityElement.Escape(s ?? "") ?? ""; }

        private static void XCell(StringBuilder sb, string value, string style = null, string type = "String")
        {
            sb.Append("<Cell");
            if (!string.IsNullOrEmpty(style)) sb.Append(" ss:StyleID=\"").Append(style).Append('"');
            sb.Append("><Data ss:Type=\"").Append(type).Append("\">").Append(type == "Number" ? value : X(value)).Append("</Data></Cell>");
        }

        private static void XRow(StringBuilder sb, params string[] cells)
        {
            sb.Append("<Row>");
            foreach (var c in cells) XCell(sb, c);
            sb.Append("</Row>");
        }

        public static void ExportExcel(string path, ReportData d)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n<?mso-application progid=\"Excel.Sheet\"?>\r\n");
            sb.Append("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:o=\"urn:schemas-microsoft-com:office:office\" ");
            sb.Append("xmlns:x=\"urn:schemas-microsoft-com:office:excel\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
            sb.Append("<Styles>");
            sb.Append("<Style ss:ID=\"Default\" ss:Name=\"Normal\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\"/></Style>");
            sb.Append("<Style ss:ID=\"Title\"><Font ss:Bold=\"1\" ss:Size=\"16\"/></Style>");
            sb.Append("<Style ss:ID=\"Sub\"><Font ss:Color=\"#667085\" ss:Size=\"10\"/></Style>");
            sb.Append("<Style ss:ID=\"Head\"><Font ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#12A150\" ss:Pattern=\"Solid\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.Append("<Style ss:ID=\"Bold\"><Font ss:Bold=\"1\"/></Style>");
            sb.Append("<Style ss:ID=\"Card\"><Interior ss:Color=\"#F2F4F8\" ss:Pattern=\"Solid\"/><Font ss:Bold=\"1\"/></Style>");
            sb.Append("<Style ss:ID=\"Money\"><NumberFormat ss:Format=\"#,##0.00\"/></Style>");
            sb.Append("<Style ss:ID=\"Int\"><NumberFormat ss:Format=\"#,##0\"/></Style>");
            sb.Append("</Styles>");

            // Сводка
            sb.Append("<Worksheet ss:Name=\"Сводка\"><Table>");
            sb.Append("<Column ss:Width=\"220\"/><Column ss:Width=\"160\"/>");
            sb.Append("<Row>"); XCell(sb, "Отчёт о продажах — Магазин электротехники", "Title"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Период: " + d.PeriodText, "Sub"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Сформирован: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), "Sub"); sb.Append("</Row>");
            sb.Append("<Row/>");
            sb.Append("<Row>"); XCell(sb, "Показатель", "Head"); XCell(sb, "Значение", "Head"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Заказов (без отменённых)", "Bold"); XCell(sb, d.OrdersCount.ToString(), "Int", "Number"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Отменённых заказов", "Bold"); XCell(sb, d.CancelledCount.ToString(), "Int", "Number"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Выручка, руб.", "Bold"); XCell(sb, d.Revenue.ToString("0.00", Inv), "Money", "Number"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Средний чек, руб.", "Bold"); XCell(sb, d.AvgCheck.ToString("0.00", Inv), "Money", "Number"); sb.Append("</Row>");
            sb.Append("<Row>"); XCell(sb, "Продано единиц товара", "Bold"); XCell(sb, d.UnitsSold.ToString(), "Int", "Number"); sb.Append("</Row>");
            sb.Append("</Table></Worksheet>");

            // Топ товаров
            sb.Append("<Worksheet ss:Name=\"Топ товаров\"><Table>");
            sb.Append("<Column ss:Width=\"300\"/><Column ss:Width=\"120\"/><Column ss:Width=\"150\"/>");
            sb.Append("<Row>"); XCell(sb, "Топ товаров за период " + d.PeriodText, "Title"); sb.Append("</Row>");
            sb.Append("<Row/>");
            sb.Append("<Row>"); XCell(sb, "Товар", "Head"); XCell(sb, "Продано, шт", "Head"); XCell(sb, "Выручка, руб.", "Head"); sb.Append("</Row>");
            foreach (var t in d.TopProducts)
            {
                sb.Append("<Row>"); XCell(sb, t.Name); XCell(sb, t.Quantity.ToString(), "Int", "Number"); XCell(sb, t.Revenue.ToString("0.00", Inv), "Money", "Number"); sb.Append("</Row>");
            }
            if (d.TopProducts.Count == 0) { sb.Append("<Row>"); XCell(sb, "Нет данных за период", "Sub"); sb.Append("</Row>"); }
            sb.Append("</Table></Worksheet>");

            // Продажи
            sb.Append("<Worksheet ss:Name=\"Продажи\"><Table>");
            sb.Append("<Column ss:Width=\"85\"/><Column ss:Width=\"120\"/><Column ss:Width=\"230\"/><Column ss:Width=\"80\"/><Column ss:Width=\"110\"/><Column ss:Width=\"120\"/>");
            sb.Append("<Row>"); XCell(sb, "Продажи по заказам за период " + d.PeriodText, "Title"); sb.Append("</Row>");
            sb.Append("<Row/>");
            sb.Append("<Row>");
            XCell(sb, "Номер", "Head"); XCell(sb, "Дата", "Head"); XCell(sb, "Клиент", "Head");
            XCell(sb, "Позиций", "Head"); XCell(sb, "Статус", "Head"); XCell(sb, "Сумма, руб.", "Head");
            sb.Append("</Row>");
            foreach (var o in d.Orders)
            {
                sb.Append("<Row>");
                XCell(sb, o.Number); XCell(sb, o.CreatedText); XCell(sb, o.ClientName);
                XCell(sb, o.ItemsCount.ToString(), "Int", "Number"); XCell(sb, o.StatusText);
                XCell(sb, o.Total.ToString("0.00", Inv), "Money", "Number");
                sb.Append("</Row>");
            }
            if (d.Orders.Count == 0) { sb.Append("<Row>"); XCell(sb, "Нет данных за период", "Sub"); sb.Append("</Row>"); }
            sb.Append("</Table></Worksheet>");

            sb.Append("</Workbook>");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        // ===================== PDF =====================
        private static string Fit(PdfBuilder pdf, string text, double size, bool bold, double maxWidth)
        {
            text = text ?? "";
            if (pdf.Measure(text, size, bold) <= maxWidth) return text;
            while (text.Length > 1 && pdf.Measure(text + "…", size, bold) > maxWidth) text = text.Substring(0, text.Length - 1);
            return text.TrimEnd() + "…";
        }

        public static void ExportPdf(string path, ReportData d)
        {
            var pdf = new PdfBuilder();
            const double L = 40, R = 555.28, CW = 515.28;
            // цвета
            const double dr = 0.059, dg = 0.09, db = 0.165;      // тёмный
            const double ar = 0.07, ag = 0.63, ab = 0.31;        // зелёный акцент
            const double tr = 0.06, tg = 0.09, tb = 0.16;        // текст
            const double mr = 0.40, mg = 0.44, mb = 0.52;        // приглушённый
            const double cr = 0.953, cg = 0.957, cb = 0.969;     // фон карточек
            const double br = 0.87, bgc = 0.89, bb = 0.92;       // границы
            const double wr = 1, wg = 1, wb = 1;
            const double lr = 0.8, lg = 0.85, lb = 0.92;         // светлый текст на тёмном

            int page = pdf.AddPage();

            // ---- шапка первой страницы ----
            pdf.Rect(page, 0, 0, PdfBuilder.PageWidth, 100, dr, dg, db);
            pdf.Rect(page, L, 80, 46, 4, ar, ag, ab);
            pdf.Text(page, L, 44, "Магазин электротехники", 18, true, wr, wg, wb);
            pdf.Text(page, L, 64, "Отчёт о продажах за период: " + d.PeriodText, 10, false, lr, lg, lb);
            pdf.TextRight(page, R, 64, "Сформирован: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), 8.5, false, lr, lg, lb);

            double y = 122;
            // ---- KPI ----
            double gap = 10, cw = (CW - gap * 3) / 4, ch = 62;
            string[] caps = { "ЗАКАЗОВ", "ВЫРУЧКА", "СРЕДНИЙ ЧЕК", "ПРОДАНО" };
            string[] vals = { Int(d.OrdersCount), Money(d.Revenue) + " ₽", Money(d.AvgCheck) + " ₽", Int(d.UnitsSold) + " шт" };
            string[] subs = { "без отменённых", "за период", "на один заказ", "единиц товара" };
            for (int i = 0; i < 4; i++)
            {
                double x = L + i * (cw + gap);
                pdf.Rect(page, x, y, cw, ch, cr, cg, cb);
                pdf.Rect(page, x, y, 3, ch, ar, ag, ab);
                pdf.Text(page, x + 12, y + 17, caps[i], 7.2, true, mr, mg, mb);
                pdf.Text(page, x + 12, y + 39, Fit(pdf, vals[i], 13.5, true, cw - 20), 13.5, true, tr, tg, tb);
                pdf.Text(page, x + 12, y + 53, subs[i], 7.2, false, mr, mg, mb);
            }
            y += ch + 28;

            // ---- график ----
            pdf.Text(page, L, y, "Выручка по интервалам", 11.5, true, tr, tg, tb);
            pdf.TextRight(page, R, y, "максимум: " + Money(d.ChartMax) + " ₽", 8, false, mr, mg, mb);
            y += 14;
            double chartTop = y, chartH = 110, chartBottom = chartTop + chartH;
            pdf.Rect(page, L, chartTop, CW, chartH, 0.985, 0.988, 0.993);
            for (int i = 0; i <= 3; i++)
            {
                double ly = chartTop + chartH * i / 3.0;
                pdf.Line(page, L, ly, L + CW, ly, 0.5, br, bgc, bb);
            }
            int n = d.Chart.Count;
            if (n > 0 && d.ChartMax > 0)
            {
                double slot = CW / n;
                double barW = Math.Max(1.8, Math.Min(22, slot * 0.62));
                for (int i = 0; i < n; i++)
                {
                    double v = (double)d.Chart[i].Total;
                    if (v <= 0) continue;
                    double bh = Math.Max(1.5, chartH * v / (double)d.ChartMax);
                    double bx = L + i * slot + (slot - barW) / 2;
                    pdf.Rect(page, bx, chartBottom - bh, barW, bh, ar, ag, ab);
                }
                int step = Math.Max(1, (int)Math.Ceiling(n / 10.0));
                for (int i = 0; i < n; i += step)
                {
                    double cx = L + i * slot + slot / 2;
                    pdf.TextCenter(page, cx, chartBottom + 12, d.Chart[i].Label, 7, false, mr, mg, mb);
                }
            }
            else
            {
                pdf.TextCenter(page, L + CW / 2, chartTop + chartH / 2 + 3, "Продаж за период нет", 9, false, mr, mg, mb);
            }
            y = chartBottom + 30;

            // ---- топ товаров ----
            pdf.Text(page, L, y, "Топ-5 товаров по выручке", 11.5, true, tr, tg, tb);
            y += 10;
            pdf.Rect(page, L, y, CW, 18, cr, cg, cb);
            pdf.Text(page, L + 8, y + 12, "№", 7.5, true, mr, mg, mb);
            pdf.Text(page, L + 30, y + 12, "ТОВАР", 7.5, true, mr, mg, mb);
            pdf.TextRight(page, L + 420, y + 12, "ПРОДАНО, ШТ", 7.5, true, mr, mg, mb);
            pdf.TextRight(page, R - 6, y + 12, "ВЫРУЧКА, ₽", 7.5, true, mr, mg, mb);
            y += 18;
            if (d.TopProducts.Count == 0)
            {
                pdf.Text(page, L + 8, y + 13, "Нет продаж за выбранный период", 8.5, false, mr, mg, mb);
                y += 22;
            }
            else
            {
                for (int i = 0; i < d.TopProducts.Count; i++)
                {
                    var t = d.TopProducts[i];
                    pdf.Line(page, L, y, R, y, 0.5, br, bgc, bb);
                    pdf.Text(page, L + 8, y + 12.5, (i + 1).ToString(), 8.5, true, mr, mg, mb);
                    pdf.Text(page, L + 30, y + 12.5, Fit(pdf, t.Name, 8.7, false, 270), 8.7, false, tr, tg, tb);
                    pdf.TextRight(page, L + 420, y + 12.5, t.Quantity.ToString(), 8.7, true, tr, tg, tb);
                    pdf.TextRight(page, R - 6, y + 12.5, Money(t.Revenue), 8.7, true, tr, tg, tb);
                    y += 18;
                }
            }
            y += 24;

            // ---- таблица продаж ----
            pdf.Text(page, L, y, "Продажи по заказам", 11.5, true, tr, tg, tb);
            pdf.TextRight(page, R, y, "записей: " + d.Orders.Count, 8, false, mr, mg, mb);
            y += 10;

            Action<double, bool> tableHead = (yy, compact) =>
            {
                pdf.Rect(page, L, yy, CW, 18, cr, cg, cb);
                pdf.Text(page, L + 8, yy + 12, "ЗАКАЗ", 7.5, true, mr, mg, mb);
                pdf.Text(page, L + 62, yy + 12, "ДАТА", 7.5, true, mr, mg, mb);
                pdf.Text(page, L + 148, yy + 12, "КЛИЕНТ", 7.5, true, mr, mg, mb);
                pdf.TextRight(page, L + 352, yy + 12, "ПОЗ.", 7.5, true, mr, mg, mb);
                pdf.Text(page, L + 368, yy + 12, "СТАТУС", 7.5, true, mr, mg, mb);
                pdf.TextRight(page, R - 6, yy + 12, "СУММА, ₽", 7.5, true, mr, mg, mb);
            };

            if (d.Orders.Count == 0)
            {
                pdf.Text(page, L + 8, y + 28, "За выбранный период заказов нет", 9, false, mr, mg, mb);
            }
            else
            {
                tableHead(y, false);
                y += 18;
                foreach (var o in d.Orders)
                {
                    if (y > 782)
                    {
                        page = pdf.AddPage();
                        pdf.Rect(page, 0, 0, PdfBuilder.PageWidth, 34, dr, dg, db);
                        pdf.Text(page, L, 21, "Магазин электротехники · отчёт о продажах за " + d.PeriodText, 8.5, false, lr, lg, lb);
                        pdf.TextRight(page, R, 21, "продолжение", 8, false, lr, lg, lb);
                        y = 52;
                        tableHead(y, true);
                        y += 18;
                    }
                    pdf.Line(page, L, y, R, y, 0.5, br, bgc, bb);
                    pdf.Text(page, L + 8, y + 12, o.Number, 8.3, true, tr, tg, tb);
                    pdf.Text(page, L + 62, y + 12, o.CreatedText, 8.3, false, tr, tg, tb);
                    pdf.Text(page, L + 148, y + 12, Fit(pdf, o.ClientName, 8.3, false, 138), 8.3, false, tr, tg, tb);
                    pdf.TextRight(page, L + 352, y + 12, o.ItemsCount.ToString(), 8.3, false, mr, mg, mb);
                    pdf.Text(page, L + 368, y + 12, Fit(pdf, o.StatusText, 8.3, true, 70), 8.3, true, tr, tg, tb);
                    pdf.TextRight(page, R - 6, y + 12, Money(o.Total), 8.3, true, tr, tg, tb);
                    y += 16.5;
                }
            }

            // ---- колонтитулы ----
            for (int p = 0; p < pdf.PageCount; p++)
            {
                pdf.Line(p, L, 806, R, 806, 0.5, br, bgc, bb);
                pdf.Text(p, L, 819, "Магазин электротехники · отчёт сформирован автоматически", 7.2, false, mr, mg, mb);
                pdf.TextRight(p, R, 819, "Страница " + (p + 1) + " из " + pdf.PageCount, 7.2, false, mr, mg, mb);
            }

            pdf.Save(path);
        }
    }
}
