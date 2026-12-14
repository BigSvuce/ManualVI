// ManualVI custom window stickers: the user's pictures and texts made ready for manual6.dll.
// The garage's Decals list has two rows of the mod's, "Front Window Custom" and "Rear Window Custom"; their
// stickers show what is in %LOCALAPPDATA%\ManualVI\stickers\front (one) and ...\rear (up to six), taken in
// name order: pictures (.png .jpg .jpeg .bmp .gif) or texts (.txt, any language, Arabic too: each line of the
// file is a line on the sticker; a first line "#RRGGBB" sets its colour). Each becomes a 256x64 picture (4:1,
// fitted inside, the rest clear) in ...\stickers\cache\<slot>.rgba, with its name (the file's) in labels.txt;
// the mod reads them from there. Copyright (c) 2026 Lqpv, see LICENSE.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Manual6
{
    public static class Stickers
    {
        public const int W = 256, H = 64;
        public const int Front = 1, Rear = 6;
        static readonly string[] Kinds = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".txt" };

        public static string Root
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ManualVI", "stickers"); }
        }

        static Thread worker;
        static readonly Dictionary<string, string> made = new Dictionary<string, string>();

        // Looks at the folders every two seconds while the overlay runs.
        public static void Start()
        {
            if (worker != null) return;
            worker = new Thread(delegate ()
            {
                while (true)
                {
                    try { Refresh(); } catch { }
                    Thread.Sleep(2000);
                }
            }) { IsBackground = true, Name = "stickers" };
            worker.Start();
        }

        // The files of one folder that become stickers, in name order.
        public static List<string> Files(string folder, int most)
        {
            var dir = Path.Combine(Root, folder);
            Directory.CreateDirectory(dir);
            return Directory.GetFiles(dir)
                .Where(f => Kinds.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                .Take(most).ToList();
        }

        // Makes every slot's picture whose file is new or changed; a slot with no file any more loses its own.
        public static void Refresh()
        {
            var cache = Path.Combine(Root, "cache");
            Directory.CreateDirectory(cache);
            var slots = new List<KeyValuePair<string, string>>();
            var front = Files("front", Front);
            var rear = Files("rear", Rear);
            for (int i = 0; i < Front; i++) slots.Add(new KeyValuePair<string, string>("f" + (i + 1), i < front.Count ? front[i] : null));
            for (int i = 0; i < Rear; i++) slots.Add(new KeyValuePair<string, string>("r" + (i + 1), i < rear.Count ? rear[i] : null));
            var labels = new StringBuilder();
            foreach (var s in slots)
            {
                string rgba = Path.Combine(cache, s.Key + ".rgba");
                if (s.Value == null)
                {
                    if (File.Exists(rgba)) File.Delete(rgba);
                    made.Remove(s.Key);
                    continue;
                }
                var info = new FileInfo(s.Value);
                string sign = info.FullName + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
                string had;
                if (!(made.TryGetValue(s.Key, out had) && had == sign && File.Exists(rgba)))
                {
                    byte[] px = Render(s.Value);
                    if (px == null) continue;
                    string tmp = rgba + ".tmp";
                    File.WriteAllBytes(tmp, px);
                    if (File.Exists(rgba)) File.Delete(rgba);
                    File.Move(tmp, rgba);
                    made[s.Key] = sign;
                }
                labels.Append(s.Key).Append('=').Append(Label(s.Value, s.Key)).Append('\n');
                // Its own name too (Arabic as typed): the mod shows it when the menu's "garage in Arabic" is on.
                labels.Append(s.Key).Append("@=").Append(Name(s.Value)).Append('\n');
            }
            string labelFile = Path.Combine(cache, "labels.txt");
            string text = labels.ToString();
            if (!File.Exists(labelFile) || File.ReadAllText(labelFile, Encoding.UTF8) != text)
                File.WriteAllText(labelFile, text, new UTF8Encoding(false));
        }

        // The sticker's own name: the file's, without the number that only orders the files ("1 MYWAYS" -> "MYWAYS").
        public static string Name(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file).Trim();
            string rest = System.Text.RegularExpressions.Regex.Replace(name, @"^\d+[\s._-]+", "").Trim();
            return rest.Length > 0 ? rest : name;
        }

        // The name the garage shows: the sticker's, in the letters the game's font has; else "Custom" and the slot.
        public static string Label(string file, string slot)
        {
            return Shown(Name(file), slot);
        }

        // A name as the garage shows it (the game's font has Latin letters only).
        public static string Shown(string name, string slot)
        {
            name = name.Trim();
            if (name.Length == 0 || name.Any(c => c > 0x24f || c < 0x20)) return "Custom " + slot.ToUpperInvariant();
            return name.Length > 40 ? name.Substring(0, 40) : name;
        }

        public static bool IsText(string file) { return Path.GetExtension(file).ToLowerInvariant() == ".txt"; }

        // The file as a 256x64 RGBA picture (rows top to bottom), or null.
        public static byte[] Render(string file)
        {
            using (var bmp = Picture(file))
                return bmp == null ? null : Pixels(bmp);
        }

        // The file as a 256x64 picture (clear where the sticker is not), or null.
        public static Bitmap Picture(string file)
        {
            if (IsText(file))
            {
                string text;
                try { text = File.ReadAllText(file, Encoding.UTF8); } catch { return null; }
                return TextPicture(text);
            }
            Image img;
            try { img = LoadImage(file); } catch { return null; }
            using (img) return ImagePicture(img);
        }

        // A picture fitted inside the strip, centred.
        public static Bitmap ImagePicture(Image img)
        {
            var bmp = Blank();
            using (var g = Painter(bmp))
            {
                float k = Math.Min((float)W / img.Width, (float)H / img.Height);
                float w = img.Width * k, h = img.Height * k;
                using (var attr = new ImageAttributes())
                {
                    attr.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(img, new Rectangle((int)Math.Round((W - w) / 2), (int)Math.Round((H - h) / 2), (int)Math.Round(w), (int)Math.Round(h)),
                        0, 0, img.Width, img.Height, GraphicsUnit.Pixel, attr);
                }
            }
            return bmp;
        }

        // A text sticker (as its .txt file holds it: an optional "#RRGGBB" line, then up to three lines).
        public static Bitmap TextPicture(string text)
        {
            var bmp = Blank();
            using (var g = Painter(bmp)) DrawText(g, text);
            return bmp;
        }

        static Bitmap Blank()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.Clear(Color.Transparent);
            return bmp;
        }

        static Graphics Painter(Bitmap bmp)
        {
            var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            return g;
        }

        // An image read without keeping its file open.
        public static Image LoadImage(string file)
        {
            var bytes = File.ReadAllBytes(file);
            using (var ms = new MemoryStream(bytes))
            using (var img = Image.FromStream(ms))
                return new Bitmap(img);
        }

        // A text sticker's look, from the lines at the top of its file: "#RRGGBB" (colour), "@font=Name",
        // "@bold=0|1", "@edge=0|1" (the dark outline). The rest: up to three lines of text.
        public class TextLook
        {
            public Color Colour = Color.White;
            public string Font = "";
            public bool Bold = true, Edge = true;
            public List<string> Lines = new List<string>();

            public static TextLook Parse(string text)
            {
                var look = new TextLook();
                var lines = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).ToList();
                while (lines.Count > 0)
                {
                    string l = lines[0];
                    if (l.Length == 7 && l.StartsWith("#")) { try { look.Colour = ColorTranslator.FromHtml(l); } catch { } }
                    else if (l.StartsWith("@font=")) look.Font = l.Substring(6).Trim();
                    else if (l.StartsWith("@bold=")) look.Bold = l.Substring(6).Trim() != "0";
                    else if (l.StartsWith("@edge=")) look.Edge = l.Substring(6).Trim() != "0";
                    else if (l.Length > 0) break;
                    lines.RemoveAt(0);
                }
                look.Lines = lines.Where(l => l.Length > 0).Take(3).ToList();
                return look;
            }

            public string Write()
            {
                var sb = new StringBuilder();
                sb.Append('#').Append(Colour.R.ToString("X2")).Append(Colour.G.ToString("X2")).Append(Colour.B.ToString("X2")).Append("\r\n");
                if (Font.Length > 0) sb.Append("@font=").Append(Font).Append("\r\n");
                if (!Bold) sb.Append("@bold=0\r\n");
                if (!Edge) sb.Append("@edge=0\r\n");
                sb.Append(string.Join("\r\n", Lines));
                return sb.ToString();
            }
        }

        // A text: its lines, as large as fit, in its colour and font, with a dark edge unless asked not to.
        static void DrawText(Graphics g, string text)
        {
            var look = TextLook.Parse(text);
            if (look.Lines.Count == 0) return;
            string body = string.Join("\n", look.Lines);
            bool rtl = IsRtl(body);
            var family = (look.Font.Length > 0 ? FindFamily(look.Font) : null) ?? PickFamily(rtl);
            var style = look.Bold && family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold
                : family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular
                : family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Italic;
            using (var fmt = new StringFormat(StringFormat.GenericTypographic))
            {
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                fmt.FormatFlags |= StringFormatFlags.NoWrap;
                if (rtl) fmt.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
                var box = new RectangleF(4, 2, W - 8, H - 4);
                // The largest size that fits: measured by the outline itself (some fonts reach past their box).
                float size = 64;
                for (; size > 8; size -= 1)
                {
                    using (var path = new GraphicsPath(FillMode.Winding))
                    {
                        path.AddString(body, family, (int)style, size, new PointF(0, 0), fmt);
                        var b = path.GetBounds();
                        float edge = look.Edge ? Math.Max(2f, size / 9f) : 0;
                        if (b.Width + edge <= box.Width && b.Height + edge <= box.Height) break;
                    }
                }
                using (var path = new GraphicsPath(FillMode.Winding))
                {
                    path.AddString(body, family, (int)style, size, new PointF(0, 0), fmt);
                    var b = path.GetBounds();
                    using (var m = new Matrix())
                    {
                        m.Translate(box.X + (box.Width - b.Width) / 2 - b.X, box.Y + (box.Height - b.Height) / 2 - b.Y);
                        path.Transform(m);
                    }
                    if (look.Edge)
                        using (var edge = new Pen(Color.FromArgb(230, 0, 0, 0), Math.Max(2f, size / 9f)) { LineJoin = LineJoin.Round })
                            g.DrawPath(edge, path);
                    using (var fill = new SolidBrush(look.Colour))
                        g.FillPath(fill, path);
                }
            }
        }

        public static bool IsRtl(string text) { return text.Any(c => c >= 0x0590 && c <= 0x08ff || c >= 0xfb1d && c <= 0xfefc); }

        static FontFamily PickFamily(bool rtl)
        {
            string[] wanted = rtl ? new[] { "Segoe UI", "Tahoma", "Arial" } : new[] { "Segoe UI", "Arial", "Tahoma" };
            foreach (var name in wanted)
            {
                var f = FindFamily(name);
                if (f != null) return f;
            }
            return FontFamily.GenericSansSerif;
        }

        // ---- Fonts: the ones Windows has, and the user's own in ...\stickers\fonts (.ttf, .otf with TrueType outlines).
        public static string FontsDir { get { return Path.Combine(Root, "fonts"); } }
        static System.Drawing.Text.PrivateFontCollection own;
        static string ownSign = "";
        static readonly object fontLock = new object();

        // The user's fonts, read again when the folder changed.
        public static FontFamily[] OwnFamilies()
        {
            lock (fontLock)
            {
                string[] files = Directory.Exists(FontsDir)
                    ? Directory.GetFiles(FontsDir).Where(f => { var e = Path.GetExtension(f).ToLowerInvariant(); return e == ".ttf" || e == ".otf"; }).OrderBy(f => f).ToArray()
                    : new string[0];
                string sign = string.Join("|", files.Select(f => f + ":" + new FileInfo(f).Length));
                if (own == null || sign != ownSign)
                {
                    // (The old collection stays alive: bitmaps already drawn may still use it.)
                    own = new System.Drawing.Text.PrivateFontCollection();
                    foreach (var f in files) { try { own.AddFontFile(f); } catch { } }
                    ownSign = sign;
                }
                return own.Families;
            }
        }

        // Adds a font file to the user's fonts; the family it brings, or null if Windows' drawing cannot use it.
        public static string AddFont(string file)
        {
            var test = new System.Drawing.Text.PrivateFontCollection();
            try { test.AddFontFile(file); } catch { return null; }
            if (test.Families.Length == 0) return null;
            Directory.CreateDirectory(FontsDir);
            string to = Path.Combine(FontsDir, Path.GetFileName(file));
            if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) File.Copy(file, to, true);
            return test.Families[0].Name;
        }

        public static FontFamily FindFamily(string name)
        {
            foreach (var f in OwnFamilies()) if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) return f;
            foreach (var f in FontFamily.Families) if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) return f;
            return null;
        }

        // The bitmap's pixels as R, G, B, A bytes.
        static byte[] Pixels(Bitmap bmp)
        {
            var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var raw = new byte[W * H * 4];
            try
            {
                for (int y = 0; y < H; y++)
                    Marshal.Copy(data.Scan0 + y * data.Stride, raw, y * W * 4, W * 4);
            }
            finally { bmp.UnlockBits(data); }
            for (int i = 0; i < raw.Length; i += 4)
            {
                byte b = raw[i];
                raw[i] = raw[i + 2];
                raw[i + 2] = b;
            }
            return raw;
        }
    }
}
