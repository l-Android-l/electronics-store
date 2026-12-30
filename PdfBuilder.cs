using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Media;

namespace ElectroShop
{
    /// <summary>
    /// Минимальный генератор PDF с встраиванием TrueType-шрифтов (Type0 / Identity-H),
    /// поддержкой кириллицы и корректным ToUnicode-отображением для копирования текста.
    /// </summary>
    public class PdfBuilder
    {
        public const double PageWidth = 595.28;
        public const double PageHeight = 841.89;

        private readonly List<StringBuilder> _pages = new List<StringBuilder>();
        private readonly List<FontRes> _fonts = new List<FontRes>();

        private class FontRes
        {
            public string ResName;
            public string BaseName;
            public GlyphTypeface Gt;
            public byte[] Data;
            public bool Bold;
            public readonly Dictionary<int, string> GidToUnicode = new Dictionary<int, string>();
            public readonly Dictionary<int, double> GidWidth = new Dictionary<int, double>();
            public int ObjFont, ObjCid, ObjDesc, ObjFile, ObjTu;

            public string Encode(string text, double size, out double width)
            {
                var sb = new StringBuilder();
                width = 0;
                foreach (var ch in text ?? "")
                {
                    int cp = ch == '\u00A0' ? ' ' : ch;
                    if (cp < 32) cp = ' ';
                    if (cp > 0xFFFF) cp = '?';
                    ushort gid;
                    if (!Gt.CharacterToGlyphMap.TryGetValue(cp, out gid) || gid == 0)
                    {
                        if (!Gt.CharacterToGlyphMap.TryGetValue('?', out gid)) gid = 0;
                    }
                    double w;
                    if (!Gt.AdvanceWidths.TryGetValue(gid, out w)) w = 0.5;
                    width += w * size;
                    int gi = gid;
                    if (!GidWidth.ContainsKey(gi)) GidWidth[gi] = Math.Round(w * 1000);
                    if (!GidToUnicode.ContainsKey(gi)) GidToUnicode[gi] = ((char)cp).ToString();
                    sb.Append(gi.ToString("X4"));
                }
                return sb.ToString();
            }
        }

        public PdfBuilder()
        {
            var fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            AddFont("F1", "Arial", Path.Combine(fontsDir, "arial.ttf"), false);
            AddFont("F2", "Arial-Bold", Path.Combine(fontsDir, "arialbd.ttf"), true);
            if (Font(true) == null && _fonts.Count > 0) _fonts[0].Bold = true;
        }

        private void AddFont(string resName, string baseName, string path, bool bold)
        {
            if (!File.Exists(path)) return;
            try
            {
                var gt = new GlyphTypeface(new Uri(path));
                _fonts.Add(new FontRes
                {
                    ResName = resName, BaseName = baseName, Gt = gt, Data = File.ReadAllBytes(path), Bold = bold
                });
            }
            catch { }
        }

        private FontRes Font(bool bold)
        {
            FontRes best = null;
            foreach (var f in _fonts)
            {
                if (f.Bold == bold) return f;
                if (best == null) best = f;
            }
            return best;
        }

        public int AddPage()
        {
            _pages.Add(new StringBuilder());
            return _pages.Count - 1;
        }

        public int PageCount { get { return _pages.Count; } }

        private static string N(double v)
        {
            return Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
        }

        public double Measure(string text, double size, bool bold = false)
        {
            var f = Font(bold);
            if (f == null) return 0;
            double w;
            f.Encode(text, size, out w);
            return w;
        }

        /// <summary>Рисует текст; yTop — верхняя координата базовой линии (от верхнего края страницы).</summary>
        public double Text(int page, double x, double yTop, string text, double size, bool bold, double r, double g, double b)
        {
            var f = Font(bold);
            if (f == null || string.IsNullOrEmpty(text)) return 0;
            double w;
            var hex = f.Encode(text, size, out w);
            var sb = _pages[page];
            sb.Append("BT /").Append(f.ResName).Append(' ').Append(N(size)).Append(" Tf ")
              .Append(N(r)).Append(' ').Append(N(g)).Append(' ').Append(N(b)).Append(" rg 1 0 0 1 ")
              .Append(N(x)).Append(' ').Append(N(PageHeight - yTop)).Append(" Tm <").Append(hex).Append("> Tj ET\n");
            return w;
        }

        public double TextRight(int page, double rightX, double yTop, string text, double size, bool bold, double r, double g, double b)
        {
            double w = Measure(text, size, bold);
            Text(page, rightX - w, yTop, text, size, bold, r, g, b);
            return w;
        }

        public double TextCenter(int page, double centerX, double yTop, string text, double size, bool bold, double r, double g, double b)
        {
            double w = Measure(text, size, bold);
            Text(page, centerX - w / 2, yTop, text, size, bold, r, g, b);
            return w;
        }

        public void Rect(int page, double x, double yTop, double w, double h, double r, double g, double b)
        {
            _pages[page].Append(N(r)).Append(' ').Append(N(g)).Append(' ').Append(N(b)).Append(" rg ")
                .Append(N(x)).Append(' ').Append(N(PageHeight - yTop - h)).Append(' ').Append(N(w)).Append(' ').Append(N(h)).Append(" re f\n");
        }

        public void Line(int page, double x1, double y1Top, double x2, double y2Top, double width, double r, double g, double b)
        {
            _pages[page].Append(N(r)).Append(' ').Append(N(g)).Append(' ').Append(N(b)).Append(" RG ")
                .Append(N(width)).Append(" w ").Append(N(x1)).Append(' ').Append(N(PageHeight - y1Top)).Append(" m ")
                .Append(N(x2)).Append(' ').Append(N(PageHeight - y2Top)).Append(" l S\n");
        }

        public void Save(string path)
        {
            if (_pages.Count == 0) AddPage();
            var objects = new Dictionary<int, byte[]>();
            int nextId = 3;

            foreach (var f in _fonts)
            {
                f.ObjFont = nextId++; f.ObjCid = nextId++; f.ObjDesc = nextId++; f.ObjFile = nextId++; f.ObjTu = nextId++;
            }

            var kids = new List<string>();
            int[] pageIds = new int[_pages.Count];
            int[] contentIds = new int[_pages.Count];
            for (int i = 0; i < _pages.Count; i++) { pageIds[i] = nextId++; contentIds[i] = nextId++; kids.Add(pageIds[i] + " 0 R"); }

            objects[1] = Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            objects[2] = Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [" + string.Join(" ", kids) + "] /Count " + _pages.Count + " >>");

            var fontRefs = new StringBuilder();
            foreach (var f in _fonts)
            {
                // FontFile2
                using (var ms = new MemoryStream())
                {
                    WriteAscii(ms, "<< /Length " + f.Data.Length + " /Length1 " + f.Data.Length + " >>\nstream\n");
                    ms.Write(f.Data, 0, f.Data.Length);
                    WriteAscii(ms, "\nendstream");
                    objects[f.ObjFile] = ms.ToArray();
                }

                // FontDescriptor
                string desc = "<< /Type /FontDescriptor /FontName /" + f.BaseName + " /Flags " + (f.Bold ? 262176 : 32) +
                              " /FontBBox [-665 -325 2000 1006] /ItalicAngle 0 /Ascent 905 /Descent -212 /CapHeight 716 /StemV " +
                              (f.Bold ? 140 : 80) + " /FontFile2 " + f.ObjFile + " 0 R >>";
                objects[f.ObjDesc] = Encoding.ASCII.GetBytes(desc);

                // CIDFont with W widths
                var ws = new StringBuilder();
                var gids = new List<int>(f.GidWidth.Keys);
                gids.Sort();
                foreach (var gid in gids) ws.Append(gid).Append(" [").Append(N(f.GidWidth[gid])).Append("] ");
                string cid = "<< /Type /Font /Subtype /CIDFontType2 /BaseFont /" + f.BaseName +
                             " /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor " + f.ObjDesc +
                             " 0 R /DW 1000 /W [" + ws + "] /CIDToGIDMap /Identity >>";
                objects[f.ObjCid] = Encoding.ASCII.GetBytes(cid);

                // ToUnicode CMap
                var cm = new StringBuilder();
                cm.Append("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n");
                cm.Append("/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n");
                cm.Append("/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
                var pairs = new List<KeyValuePair<int, string>>(f.GidToUnicode);
                pairs.Sort((a, b) => a.Key.CompareTo(b.Key));
                for (int start = 0; start < pairs.Count; start += 100)
                {
                    int count = Math.Min(100, pairs.Count - start);
                    cm.Append(count).Append(" beginbfchar\n");
                    for (int i = start; i < start + count; i++)
                    {
                        var s = pairs[i].Value;
                        var hex = new StringBuilder();
                        foreach (char ch in s) hex.Append(((int)ch).ToString("X4"));
                        cm.Append('<').Append(pairs[i].Key.ToString("X4")).Append("> <").Append(hex).Append(">\n");
                    }
                    cm.Append("endbfchar\n");
                }
                cm.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
                var cmBytes = Encoding.ASCII.GetBytes(cm.ToString());
                objects[f.ObjTu] = Combine(Encoding.ASCII.GetBytes("<< /Length " + cmBytes.Length + " >>\nstream\n"), cmBytes, Encoding.ASCII.GetBytes("\nendstream"));

                // Type0 font
                objects[f.ObjFont] = Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type0 /BaseFont /" + f.BaseName +
                    " /Encoding /Identity-H /DescendantFonts [" + f.ObjCid + " 0 R] /ToUnicode " + f.ObjTu + " 0 R >>");
                fontRefs.Append(" /").Append(f.ResName).Append(' ').Append(f.ObjFont).Append(" 0 R");
            }

            for (int i = 0; i < _pages.Count; i++)
            {
                string pageObj = "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + N(PageWidth) + " " + N(PageHeight) + "]" +
                                 " /Resources << /Font <<" + fontRefs + " >> >> /Contents " + contentIds[i] + " 0 R >>";
                objects[pageIds[i]] = Encoding.ASCII.GetBytes(pageObj);
                var content = Encoding.ASCII.GetBytes(_pages[i].ToString());
                objects[contentIds[i]] = Combine(Encoding.ASCII.GetBytes("<< /Length " + content.Length + " >>\nstream\n"), content, Encoding.ASCII.GetBytes("\nendstream"));
            }

            int maxId = nextId - 1;
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                WriteAscii(fs, "%PDF-1.4\n");
                fs.Write(new byte[] { 0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A }, 0, 6);
                var offsets = new long[maxId + 1];
                for (int id = 1; id <= maxId; id++)
                {
                    byte[] body;
                    if (!objects.TryGetValue(id, out body)) body = new byte[0];
                    offsets[id] = fs.Position;
                    WriteAscii(fs, id + " 0 obj\n");
                    fs.Write(body, 0, body.Length);
                    WriteAscii(fs, "\nendobj\n");
                }
                long xref = fs.Position;
                var x = new StringBuilder();
                x.Append("xref\n0 ").Append(maxId + 1).Append('\n');
                x.Append("0000000000 65535 f \n");
                for (int id = 1; id <= maxId; id++) x.Append(offsets[id].ToString("D10")).Append(" 00000 n \n");
                x.Append("trailer\n<< /Size ").Append(maxId + 1).Append(" /Root 1 0 R >>\nstartxref\n").Append(xref).Append("\n%%EOF\n");
                WriteAscii(fs, x.ToString());
            }
        }

        private static byte[] Combine(params byte[][] parts)
        {
            int len = 0;
            foreach (var p in parts) len += p.Length;
            var res = new byte[len];
            int pos = 0;
            foreach (var p in parts) { Buffer.BlockCopy(p, 0, res, pos, p.Length); pos += p.Length; }
            return res;
        }

        private static void WriteAscii(Stream s, string text)
        {
            var bytes = Encoding.GetEncoding(1252).GetBytes(text);
            s.Write(bytes, 0, bytes.Length);
        }
    }
}
