// Draws the bar, the plate for the taskbar, the notices and the icon. Everything is drawn in code, in the colours of the theme.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClaudeMeter
{
    class View
    {
        public State State = State.Loading;
        public Report Report;
        public bool Stale;
        public DateTime Now = DateTime.UtcNow;
        public bool ShowUsed, Compact;
        public List<Project> Projects = new List<Project>(); // one is shown at a time
        public int ProjectAt;
        public float Fade = 1; // how far the shown project has appeared
        public float Clear;    // how far the plate has faded away, 0 to 1
        public Dictionary<string, double> Shown; // while a number runs to its new value: what it shows now, by kind and name

        public double Used(Limit l) { double u; return Shown != null && Shown.TryGetValue(l.Kind + l.Name, out u) ? u : l.Used; }
    }

    // The fonts are built into the program, so the bar looks the same on every PC.
    static class Fonts
    {
        static readonly PrivateFontCollection loaded = new PrivateFontCollection();
        static readonly FontFamily carved = Load("MeterCinzel.ttf", "Palatino Linotype");
        static readonly FontFamily modern = Load("ChakraPetch-SemiBold.ttf", "Segoe UI Semibold");
        static readonly FontFamily machine = Load("ShareTechMono-Regular.ttf", "Consolas");
        static readonly FontFamily clear = Find("Segoe UI Semibold", "Inter SemiBold", "Segoe UI", "Arial"), light = Find("Segoe UI", "Inter Medium", "Arial"); // from Windows itself
        public static FontFamily Gothic { get { return Theme.Now.Clean ? clear : Theme.Now.Modern ? modern : carved; } } // the theme's lettering
        public static FontFamily Quiet { get { return Theme.Now.Clean ? light : Gothic; } }
        public static FontFamily Machine { get { return Theme.Now.Clean ? clear : machine; } }

        static FontFamily Find(params string[] names)
        {
            foreach (string name in names)
                try { var f = new FontFamily(name); if (f.Name == name) return f; }
                catch (ArgumentException) { }
            return FontFamily.GenericSansSerif;
        }

        static FontFamily Load(string resource, string fallback)
        {
            try
            {
                int before = loaded.Families.Length;
                var known = new List<string>();
                foreach (FontFamily f in loaded.Families) known.Add(f.Name);
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                {
                    var data = new byte[s.Length];
                    int n = 0;
                    while (n < data.Length) n += s.Read(data, n, data.Length - n);
                    IntPtr memory = Marshal.AllocCoTaskMem(data.Length); // must live as long as the font
                    Marshal.Copy(data, 0, memory, data.Length);
                    loaded.AddMemoryFont(memory, data.Length);
                }
                if (loaded.Families.Length > before)
                    foreach (FontFamily f in loaded.Families) if (!known.Contains(f.Name)) return f;
            }
            catch (Exception) { }
            try { return new FontFamily(fallback); }
            catch (ArgumentException) { return FontFamily.GenericSerif; }
        }

        public static Font Make(FontFamily family, float pixels)
        {
            FontStyle style = family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
            return new Font(family, pixels, style, GraphicsUnit.Pixel);
        }
    }

    static class Painter
    {
        public static Color Parchment { get { return Theme.Now.Ink; } }
        public static Color Faded { get { return Theme.Now.Faded; } }
        public static Color BrassLight { get { return Theme.Now.TrimLight; } }
        public static Color Brass { get { return Theme.Now.Trim; } }
        public static Color BrassDark { get { return Theme.Now.TrimDark; } }
        public static Color Good { get { return Theme.Now.Good; } }
        static Color Warn { get { return Theme.Now.Warn; } }
        static Color Bad { get { return Theme.Now.Bad; } }
        static Color Asleep { get { return Theme.Now.Asleep; } }

        public static Color ColorFor(Limit l)
        {
            if (l.Severity == "critical" || l.Used >= 85) return Bad;
            if (l.Severity == "warning" || l.Used >= 60) return Warn;
            return Good;
        }

        public static string Percent(Limit l, bool used)
        {
            // Round towards the worse number, so the bar never promises more than there is.
            double u = Math.Ceiling(l.Used - 1e-9);
            return (used ? u : 100 - u).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        public static string Countdown(DateTime resets, DateTime now)
        {
            var t = resets - now;
            if (t.TotalMinutes < 1) return "1m";
            if (t.TotalDays >= 1) return t.Days + "d " + t.Hours + "h";
            if (t.TotalHours >= 1) return (int)t.TotalHours + "h " + t.Minutes + "m";
            return t.Minutes + "m";
        }

        public static string Money(double amount, string currency)
        {
            string n = amount.ToString(amount == Math.Floor(amount) ? "#,0" : "#,0.00", CultureInfo.InvariantCulture);
            return currency == "USD" ? "$" + n : n + " " + currency;
        }

        enum Look { Label, Quiet, Screen, Rivet }

        class Piece
        {
            public string Text = "";
            public Look Look;
            public Color Color;
            public float Gap; // space after it
            public float X, W;
            public string[] Same; // texts that take turns here, so that the bar keeps its width
            public float Alpha = 1, Shift;
        }

        static List<Piece> Pieces(View v)
        {
            var list = new List<Piece>();
            Action<Look, string, Color, float> add = delegate(Look k, string t, Color c, float gap)
            {
                list.Add(new Piece { Look = k, Text = t, Color = c, Gap = gap });
            };

            if (v.Report == null)
            {
                string t = "Waking the cogitator...";
                if (v.State == State.NotInstalled || v.State == State.SignedOut) t = "Click to set up";
                else if (v.State == State.NoPlanData) t = "No usage data. Click to retry";
                else if (v.State == State.Failed) t = "Can't read usage. Click to retry";
                add(Look.Label, t, Parchment, 10);
                return list;
            }

            foreach (Limit l in v.Report.Limits)
            {
                bool main = l.Kind == "session" || l.Kind == "weekly_all";
                if (v.Compact && !main) continue;
                bool known = !l.Expired(v.Now);
                if (list.Count > 0 && !v.Compact) add(Look.Rivet, "", Brass, 10);
                add(Look.Label, v.Compact ? l.Name.Substring(0, 1) : l.Name, Parchment, 6);
                add(Look.Screen, known ? Percent(l, v.ShowUsed) : "...", !known || v.Stale ? Asleep : ColorFor(l),
                    v.Compact || !main ? 10 : 6);
                if (v.Compact || !main) continue;
                bool reset = known && l.ResetsAt.HasValue;
                add(Look.Quiet, v.ShowUsed ? "used" : "left", Faded, 10);
                if (reset) add(Look.Quiet, "Resets in " + Countdown(l.ResetsAt.Value, v.Now), Parchment, 10);
            }
            if (!v.Compact && v.Report.HasExtra)
            {
                add(Look.Rivet, "", Brass, 10);
                add(Look.Label, "Extra", Parchment, 6);
                add(Look.Screen, Money(v.Report.ExtraUsed, v.Report.Currency), v.Stale ? Asleep : Good, 6);
                add(Look.Quiet, v.Report.ExtraLimit.HasValue
                    ? "of " + Money(v.Report.ExtraLimit.Value, v.Report.Currency) : "spent", Faded, 10);
            }
            if (v.Projects.Count > 0)
            {
                Project now = v.Projects[v.ProjectAt % v.Projects.Count];
                int most = v.Compact ? 12 : 20;
                if (!v.Compact) add(Look.Rivet, "", Brass, 10);
                add(Look.Label, Short(now.Name, most), Parchment, 6);
                list[list.Count - 1].Same = v.Projects.ConvertAll(q => Short(q.Name, most)).ToArray();
                list[list.Count - 1].Alpha = v.Fade;
                add(Look.Screen, now.Reading, ProjectColor(now), v.Compact ? 10 : 6);
                list[list.Count - 1].Same = v.Projects.ConvertAll(q => q.Reading).ToArray();
                list[list.Count - 1].Alpha = v.Fade;
                if (!v.Compact) { add(Look.Quiet, now.State == null ? "done" : "", Faded, 10); list[list.Count - 1].Same = v.Projects.ConvertAll(q => q.State == null ? "done" : "").ToArray(); }
            }
            if (v.Stale && !v.Compact) { add(Look.Rivet, "", Brass, 10); add(Look.Label, "Not updated", Warn, 10); }
            return list;
        }

        // Progress is no warning, so it keeps to the theme's metal until it is finished.
        static Color ProjectColor(Project p)
        {
            if (p.State == ChatWatch.Waiting) return Warn;
            if (p.State == ChatWatch.Failed) return Bad;
            return p.Percent >= 100 || p.State == ChatWatch.Finished ? Good : BrassLight;
        }

        public static string Short(string text, int most) { return text.Length <= most ? text : text.Substring(0, most - 1).TrimEnd() + "\u2026"; }

        // Draws the bar and reports where its two buttons are. s is the display scale.
        public static Bitmap Draw(View v, float s, out Rectangle seal, out Rectangle close)
        {
            using (Scene scene = Build(v, s, out seal, out close)) return scene.Render(-1);
        }

        // The same in layers, for when the theme moves.
        public static Scene Build(View v, float s, out Rectangle seal, out Rectangle close)
        {
            const float Height = 62, Top = 10, Plate = 40, Start = 66;
            var fmt = StringFormat.GenericTypographic;
            var pieces = Pieces(v);
            grid = s;
            using (var label = Fonts.Make(Fonts.Gothic, Snap(13.6f)))
            using (var quiet = Fonts.Make(Fonts.Gothic, Snap(12.4f)))
            using (var screen = Fonts.Make(Fonts.Machine, Snap(18.6f)))
            {
                Func<Piece, Font> fontOf = p => p.Look == Look.Screen ? screen : p.Look == Look.Label ? label : quiet;
                float x = Start;
                using (var probe = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(probe))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    foreach (Piece p in pieces)
                    {
                        p.X = x = Snap(x);
                        p.W = p.Look == Look.Rivet ? 5 : g.MeasureString(p.Text, fontOf(p), 4000, fmt).Width;
                        float own = p.W;
                        if (p.Same != null) foreach (string t in p.Same) p.W = Math.Max(p.W, g.MeasureString(t, fontOf(p), 4000, fmt).Width);
                        p.Shift = p.W - own;
                        if (p.Look == Look.Screen) p.W = Snap(p.W + 14);
                        x += p.W + p.Gap;
                    }
                }
                float width = x + 64, mid = Top + Plate / 2;
                seal = Rectangle.Round(new RectangleF((x - 2) * s, 6 * s, 32 * s, (Height - 6) * s));
                close = Rectangle.Round(new RectangleF((x + 30) * s, Top * s, 30 * s, Plate * s));

                double left = WeekLeft(v);
                var key = new StringBuilder(left + "|");
                foreach (Piece p in pieces) if (p.Look == Look.Screen || p.Look == Look.Rivet) key.Append(p.X + "," + p.W + "," + p.Color.ToArgb() + ";");
                var plate = new RectangleF(Snap(26), Snap(Top), Snap(width - 28), Snap(Plate));
                Scene scene = Backdrop(key.ToString(), (int)Math.Ceiling(width * s), (int)Math.Ceiling(Height * s), s, v.Clear, plate,
                    g =>
                    {
                        foreach (Piece p in pieces) if (p.Look == Look.Screen) Screen(g, new RectangleF(p.X, Snap(mid - 13), p.W, Snap(26)), p.Color);
                    },
                    g =>
                    {
                        foreach (Piece p in pieces) if (p.Look == Look.Rivet) Rivet(g, p.X + 2.5f, mid, 2.8f);
                        Dial(g, 31, 31, 29, left);
                        Forge.DrawToken(g, x + 14, mid - 4);
                        float cx = x + 45, r = 4;
                        foreach (bool shade in new[] { true, false })
                            using (var pen = new Pen(shade ? Color.FromArgb(150, 0, 0, 0) : BrassLight, shade ? 3.6f : 2) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            {
                                g.DrawLine(pen, cx - r, mid - r, cx + r, mid + r);
                                g.DrawLine(pen, cx - r, mid + r, cx + r, mid - r);
                            }
                    });
                using (var g = Graphics.FromImage(scene.Front))
                {
                    Lettering(g, s);
                    foreach (Piece p in pieces)
                    {
                        if (p.Look == Look.Rivet) continue;
                        Color c = Color.FromArgb((int)(255 * p.Alpha), p.Color);
                        if (p.Look == Look.Screen)
                        {
                            Halo(g, p.Text, fontOf(p), c.A * v.Clear, p.X + p.W / 2, mid, true);
                            Glow(g, p.Text, fontOf(p), c, p.X + p.W / 2, mid);
                            continue;
                        }
                        Halo(g, p.Text, fontOf(p), c.A * v.Clear, p.X + p.Shift, mid);
                        Write(g, p.Text, fontOf(p), c, p.X + p.Shift, mid, false);
                    }
                }
                foreach (Piece p in pieces) if (p.Look == Look.Screen) scene.Glass.Add(new RectangleF(p.X, Snap(mid - 13), p.W, Snap(26)));
                grid = 0;
                return scene;
            }
        }

        // While this is set, edges and letters are moved onto whole pixels of the screen, which keeps them sharp.
        // It is the number of real pixels in one unit of the drawing.
        static float grid;

        static float Snap(float n) { return grid <= 0 ? n : (float)Math.Round(n * grid) / grid; }

        static void Lettering(Graphics g, float scale)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(scale, scale);
        }

        static string backdropKey;
        static Bitmap below, metalwork;

        // Everything behind the letters. It is kept, because it changes far less often than they do.
        static Scene Backdrop(string key, int w, int h, float scale, float clear, RectangleF plate, Action<Graphics> screens, Action<Graphics> metal)
        {
            key = Theme.Now.Name + "|" + w + "|" + h + "|" + scale + "|" + clear + "|" + key;
            if (key != backdropKey)
            {
                if (below != null) { below.Dispose(); metalwork.Dispose(); }
                below = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(below))
                {
                    var whole = new Rectangle(0, 0, w, h);
                    using (var b = Layer(w, h, scale, 1 - clear, 0, q => IronPlate(q, plate))) g.DrawImage(b, whole);
                    using (var b = Layer(w, h, scale, 1 - 0.45f * clear, 0, screens)) g.DrawImage(b, whole);
                }
                metalwork = Layer(w, h, scale, 1, scale < 1.6f ? 0.45f : 0.2f, metal);
                backdropKey = key;
            }
            var all = new Rectangle(0, 0, w, h);
            return new Scene
            {
                Below = below.Clone(all, PixelFormat.Format32bppArgb), Front = metalwork.Clone(all, PixelFormat.Format32bppArgb),
                Scale = scale, Clear = clear, Plate = plate, Theme = Theme.Now
            };
        }

        // Draws several times larger and shrinks the result, so that small shapes keep their detail.
        static Bitmap Layer(int w, int h, float scale, float opacity, float sharpen, Action<Graphics> draw)
        {
            int k = w * h > 200000 ? 2 : scale < 1.6f ? 4 : 3, wide = w * k, n = w * h * 4;
            var big = new byte[wide * h * k * 4];
            using (var bmp = new Bitmap(wide, h * k, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    Smooth(g);
                    g.ScaleTransform(scale * k, scale * k);
                    draw(g);
                }
                BitmapData d = bmp.LockBits(new Rectangle(0, 0, wide, h * k), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                Marshal.Copy(d.Scan0, big, 0, big.Length);
                bmp.UnlockBits(d);
            }
            var small = new byte[n];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int blue = 0, green = 0, red = 0, alpha = 0;
                    for (int j = 0; j < k; j++)
                    {
                        int at = ((y * k + j) * wide + x * k) * 4;
                        for (int i = 0; i < k; i++, at += 4) { blue += big[at]; green += big[at + 1]; red += big[at + 2]; alpha += big[at + 3]; }
                    }
                    int to = (y * w + x) * 4, all = k * k;
                    small[to] = (byte)(blue / all); small[to + 1] = (byte)(green / all); small[to + 2] = (byte)(red / all); small[to + 3] = (byte)(alpha / all);
                }
            byte[] done = sharpen > 0 ? (byte[])small.Clone() : small;
            if (sharpen > 0)
                for (int y = 1; y < h - 1; y++)
                    for (int x = 1; x < w - 1; x++)
                    {
                        int at = (y * w + x) * 4;
                        if (small[at + 3] == 0) continue;
                        for (int c = 0; c < 3; c++)
                        {
                            float around = (small[at + c - 4] + small[at + c + 4] + small[at + c - w * 4] + small[at + c + w * 4]) / 4f;
                            done[at + c] = (byte)Math.Max(0, Math.Min(small[at + 3], small[at + c] + sharpen * (small[at + c] - around)));
                        }
                    }
            if (opacity < 1)
                for (int at = 0; at < n; at += 4)
                {
                    bool there = done[at + 3] > 60;
                    for (int c = 0; c < 4; c++) done[at + c] = (byte)(done[at + c] * opacity);
                    // Windows sends clicks through what can't be seen at all.
                    if (there && done[at + 3] < 3) done[at + 3] = 3;
                }
            var result = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            BitmapData o = result.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(done, 0, o.Scan0, n);
            result.UnlockBits(o);
            return result;
        }

        // The tray version: a small plate that sits on the taskbar. h is the height to fill, in real pixels.
        public static Bitmap DrawStrip(View v, float s, int h)
        {
            using (Scene scene = BuildStrip(v, h)) return scene.Render(-1);
        }

        public static Scene BuildStrip(View v, int h)
        {
            float u = h / 40f; // drawn on a 40-high canvas
            var shown = new List<Limit>();
            if (v.Report != null)
                foreach (Limit l in v.Report.Limits)
                    if (l.Kind == "session" || l.Kind == "weekly_all") shown.Add(l);
            const float Cell = 60, Wide = 94, Start = 43;
            string message = v.State == State.Loading ? "Waking..." : v.State == State.NotInstalled || v.State == State.SignedOut ? "Set up" : "No data";
            float width = Start + (shown.Count == 0 ? 74 : shown.Count * (Cell + 5)) + (v.Projects.Count > 0 ? Wide + 5 : 0) + 6;
            grid = u;
            Project project = v.Projects.Count == 0 ? null : v.Projects[v.ProjectAt % v.Projects.Count];
            // The glass boxes: where they are, their colour and how full their bar is.
            var glass = new List<RectangleF>();
            var colors = new List<Color>();
            var shares = new List<float>();
            for (int i = 0; i < shown.Count; i++)
            {
                Limit l = shown[i];
                bool known = !l.Expired(v.Now);
                glass.Add(new RectangleF(Snap(Start + i * (Cell + 5)), Snap(5), Snap(Cell), Snap(30)));
                colors.Add(!known || v.Stale ? Asleep : ColorFor(l));
                shares.Add(known ? (float)(v.ShowUsed ? l.Used : 100 - l.Used) / 100 : 0);
            }
            if (project != null)
            {
                glass.Add(new RectangleF(Snap(width - Wide - 11), Snap(5), Snap(Wide), Snap(30)));
                colors.Add(ProjectColor(project));
                shares.Add(project.State == ChatWatch.Finished ? 1 : project.Percent / 100f);
            }
            double left = WeekLeft(v);
            var key = new StringBuilder(left + "|" + v.ProjectAt + "|" + v.Projects.Count + "|");
            for (int i = 0; i < glass.Count; i++) key.Append(colors[i].ToArgb() + "," + shares[i] + ";");
            Scene scene = Backdrop(key.ToString(), (int)Math.Ceiling(width * u), h, u, v.Clear, new RectangleF(Snap(16), Snap(1), Snap(width - 17), Snap(38)),
                g => { for (int i = 0; i < glass.Count; i++) Screen(g, glass[i], colors[i]); },
                g =>
                {
                    for (int i = 0; i < glass.Count; i++)
                    {
                        // How much of the limit the number stands for.
                        var track = new RectangleF(glass[i].X + Snap(5), Snap(30.5f), glass[i].Width - 2 * Snap(5), Snap(2.4f));
                        using (var b = new SolidBrush(Blend(Color.Black, Brass, 0.32f))) g.FillRectangle(b, track);
                        track.Width = Snap(track.Width * Math.Max(0, Math.Min(1, shares[i])));
                        using (var b = new SolidBrush(colors[i])) g.FillRectangle(b, track);
                    }
                    // One dot for each project, with the shown one lit.
                    int n = v.Projects.Count;
                    if (n > 1 && n <= 6)
                        for (int i = 0; i < n; i++)
                            using (var dot = new SolidBrush(i == v.ProjectAt % n ? colors[colors.Count - 1] : Blend(Color.Black, Brass, 0.55f)))
                                g.FillEllipse(dot, glass[glass.Count - 1].Right - 8, 22.5f - (n - 1) * 1.8f + i * 3.6f - 1.2f, 2.4f, 2.4f);
                    Dial(g, 20, 20, 19.6f, left);
                });
            using (var g = Graphics.FromImage(scene.Front))
            using (var tiny = Fonts.Make(Fonts.Gothic, Snap(10.4f)))
            using (var big = Fonts.Make(Fonts.Machine, Snap(18.6f)))
            using (var label = Fonts.Make(Fonts.Gothic, Snap(13)))
            {
                Lettering(g, u);
                Action<string, string, Color, float, float> cell = (name, number, c, middle, solid) =>
                {
                    int ink = (int)(255 * solid);
                    Halo(g, name, tiny, ink * v.Clear, middle, 10.7f, true);
                    Write(g, name, tiny, Color.FromArgb(ink, Parchment), middle, 10.7f, true);
                    Halo(g, number, big, ink * v.Clear, middle, 22.3f, true);
                    Glow(g, number, big, Color.FromArgb(ink, c), middle, 22.3f);
                };
                if (shown.Count == 0) { Halo(g, message, label, 255 * v.Clear, Start + 2, 20); Write(g, message, label, Parchment, Start + 2, 20, false); }
                for (int i = 0; i < shown.Count; i++)
                    cell(shown[i].Name, !shown[i].Expired(v.Now) ? Percent(shown[i], v.ShowUsed) : "...", colors[i], glass[i].X + Cell / 2, 1);
                if (project != null)
                {
                    string name = project.Name;
                    for (int most = 18; most > 3 && g.MeasureString(name, tiny, 4000, StringFormat.GenericTypographic).Width > Wide - 10; most--) name = Short(project.Name, most);
                    cell(name, project.Reading, colors[shown.Count], glass[shown.Count].X + Wide / 2, v.Fade);
                }
            }
            scene.Glass = glass;
            grid = 0;
            return scene;
        }

        // A theme's own plate in the theme window.
        public static void Card(Graphics g, float w, float h, bool chosen)
        {
            IronPlate(g, new RectangleF(5, 5, w - 10, h - 10));
            Dial(g, 42, h / 2, 31, 0.66);
            using (var name = Fonts.Make(Fonts.Gothic, 14.5f)) Write(g, Theme.Now.Name, name, BrassLight, 82, h / 2 - 10, false);
            using (var about = Fonts.Make(Fonts.Gothic, 11)) Write(g, Theme.Now.About, about, Parchment, 82, h / 2 + 10, false);
            if (chosen) Tick(g, w - 26, h / 2, 7);
        }

        // A small notice in the same style: alerts, updates, and the details shown when pointing at the strip.
        public static Bitmap DrawNotice(string title, string[] lines, float s)
        {
            var fmt = StringFormat.GenericTypographic;
            using (var head = Fonts.Make(Fonts.Gothic, 15))
            using (var body = Fonts.Make(Fonts.Gothic, 13))
            {
                const float Left = 84, MaxText = 330;
                float text = 200, bodyHeight = 0;
                var heights = new List<float>();
                using (var probe = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(probe))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    text = Math.Max(text, g.MeasureString(title, head, 4000, fmt).Width);
                    foreach (string line in lines)
                    {
                        SizeF size = g.MeasureString(line, body, (int)MaxText, fmt);
                        text = Math.Max(text, size.Width);
                        heights.Add(size.Height + 3);
                        bodyHeight += size.Height + 3;
                    }
                }
                float width = Left + text + 24, height = Math.Max(82, 54 + bodyHeight);
                var bmp = new Bitmap((int)Math.Ceiling(width * s), (int)Math.Ceiling(height * s), PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    Smooth(g);
                    g.ScaleTransform(s, s);
                    IronPlate(g, new RectangleF(1, 1, width - 2, height - 2));
                    foreach (float y in new[] { 12f, height - 12 }) Rivet(g, width - 13, y, 2.4f);
                    Write(g, title, head, BrassLight, Left, 23, false);
                    using (var pen = new Pen(Brass, 1)) g.DrawLine(pen, Left, 36, width - 26, 36);
                    float at = 43;
                    using (var ink = new SolidBrush(Parchment))
                        for (int i = 0; i < lines.Length; i++)
                        {
                            g.DrawString(lines[i], body, ink, new RectangleF(Left, at, text + 4, heights[i] + 4), fmt);
                            at += heights[i];
                        }
                    Dial(g, 42, height / 2, 30, 1);
                }
                return bmp;
            }
        }

        public static Color Blend(Color a, Color b, float share)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * share), (int)(a.G + (b.G - a.G) * share), (int)(a.B + (b.B - a.B) * share));
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
        }

        static double WeekLeft(View v)
        {
            if (v.Report != null)
                foreach (Limit l in v.Report.Limits)
                    if (l.Kind == "weekly_all" && !l.Expired(v.Now)) return 1 - l.Used / 100;
            return -1;
        }

        // Text with a shadow, centred on y, and on x too when asked.
        public static void Write(Graphics g, string text, Font f, Color c, float x, float y, bool centre)
        {
            SizeF size = g.MeasureString(text, f, 4000, StringFormat.GenericTypographic);
            if (centre) x -= size.Width / 2;
            x = Snap(x);
            y = Snap(y - size.Height / 2) + size.Height / 2;
            using (var shade = new SolidBrush(Color.FromArgb(200 * c.A / 255, 0, 0, 0))) g.DrawString(text, f, shade, x, y - size.Height / 2 + 1, StringFormat.GenericTypographic);
            using (var b = new SolidBrush(c)) g.DrawString(text, f, b, x, y - size.Height / 2, StringFormat.GenericTypographic);
        }

        // A dark edge around the text, for when the plate behind it has faded. strength is 0 to 255.
        static void Halo(Graphics g, string text, Font f, float strength, float x, float y, bool centre = false)
        {
            if (strength < 1) return;
            SizeF size = g.MeasureString(text, f, 4000, StringFormat.GenericTypographic);
            x = Snap(centre ? x - size.Width / 2 : x);
            y = Snap(y - size.Height / 2);
            float one = grid > 0 ? Math.Max(1, (float)Math.Round(grid)) / grid : 1;
            using (var b = new SolidBrush(Color.FromArgb((int)(strength * 0.62f), 0, 0, 0)))
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        if (i != 0 || j != 0) g.DrawString(text, f, b, x + i * one, y + j * one, StringFormat.GenericTypographic);
        }

        // Cogitator text, centred on x and y.
        static void Glow(Graphics g, string text, Font f, Color c, float x, float y)
        {
            SizeF size = g.MeasureString(text, f, 4000, StringFormat.GenericTypographic);
            x = Snap(x - size.Width / 2);
            y = Snap(y - size.Height / 2);
            // On few pixels the glow only blurs the number.
            if (grid <= 0 || grid >= 1.6f) using (var glow = new SolidBrush(Color.FromArgb(45 * c.A / 255, c)))
                foreach (var o in new[] { new PointF(-1, 0), new PointF(1, 0), new PointF(0, -1), new PointF(0, 1) })
                    g.DrawString(text, f, glow, x + o.X, y + o.Y, StringFormat.GenericTypographic);
            using (var b = new SolidBrush(c)) g.DrawString(text, f, b, x, y, StringFormat.GenericTypographic);
        }

        // Too small for the toothed dial: a skull that fills the icon, ringed by the week that is left.
        static void SmallIcon(Graphics g, float size, double left)
        {
            float c = size / 2, w = size * 0.13f;
            using (var b = new SolidBrush(Theme.Now.Well)) g.FillEllipse(b, 0, 0, size, size);
            var ring = new RectangleF(w / 2, w / 2, size - w, size - w);
            using (var pen = new Pen(Brass, w)) g.DrawEllipse(pen, ring);
            float f = (float)Math.Max(0, Math.Min(1, left));
            if (f > 0) using (var pen = new Pen(Theme.Now.Arc, w)) g.DrawArc(pen, ring, -90, 359.9f * f);
            Forge.DrawEmblem(g, c, c + size * 0.01f, size * 0.36f);
        }

        static void IronPlate(Graphics g, RectangleF r)
        {
            using (var trim = Forge.Outline(r, 8))
            using (var b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), BrassLight, BrassDark, 90f)) g.FillPath(b, trim);
            var inner = RectangleF.Inflate(r, -Snap(2.4f), -Snap(2.4f));
            using (var iron = Forge.Outline(inner, 7))
            using (var b = new LinearGradientBrush(RectangleF.Inflate(inner, 1, 1), Theme.Now.PlateTop, Theme.Now.PlateBottom, 90f))
            using (var line = new Pen(Color.FromArgb(255, 10, 8, 8), 1))
            {
                g.FillPath(b, iron);
                Forge.Finish(g, iron, inner);
                g.DrawPath(line, iron);
            }
            using (var groove = Forge.Outline(RectangleF.Inflate(inner, -2.5f, -2.5f), 5.5f))
            using (var pen = new Pen(Color.FromArgb(70, BrassLight), 0.8f)) g.DrawPath(pen, groove);
        }

        public static void Rivet(Graphics g, float x, float y, float r)
        {
            using (var b = new SolidBrush(Color.FromArgb(255, 8, 6, 6))) g.FillEllipse(b, x - r - 1, y - r - 0.5f, 2 * r + 2, 2 * r + 2);
            using (var b = new LinearGradientBrush(new RectangleF(x - r - 1, y - r - 1, 2 * r + 2, 2 * r + 2), BrassLight, BrassDark, 60f))
                g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
        }

        static void Screen(Graphics g, RectangleF r, Color c)
        {
            using (var frame = Forge.Outline(r, 3.5f))
            using (var glass = new SolidBrush(Color.FromArgb(255, c.R / 16, c.G / 14, c.B / 16)))
            using (var pen = new Pen(Brass, grid > 0 ? 2 * Math.Max(1, (float)Math.Round(grid * 1.1f)) / grid : 1.2f) { Alignment = PenAlignment.Center })
            {
                g.FillPath(glass, frame);
                using (var scan = new Pen(Color.FromArgb(20, c), 1))
                    for (float y = r.Y + 3; y < r.Bottom - 2; y += 3) g.DrawLine(scan, r.X + 2, y, r.Right - 2, y);
                if (grid <= 0) { g.DrawPath(pen, frame); return; }
                // Only the inner half of a line twice as wide, so that its edges lie on whole pixels.
                GraphicsState state = g.Save();
                g.SetClip(frame, CombineMode.Intersect);
                g.DrawPath(pen, frame);
                g.Restore(state);
            }
        }

        // A dial around the emblem. The coloured arc is the share of the week that is left; -1 means unknown.
        public static void Dial(Graphics g, float cx, float cy, float r, double left)
        {
            Forge.DrawRim(g, cx, cy, r);
            bool small = grid > 0 && r * grid < 32; // a thinner ring leaves more room for the emblem
            float well = r * 0.82f, track = r * (small ? 0.115f : 0.13f), mid = r * (small ? 0.757f : 0.73f);
            using (var b = new SolidBrush(Theme.Now.Well)) g.FillEllipse(b, cx - well, cy - well, 2 * well, 2 * well);
            var arc = new RectangleF(cx - mid, cy - mid, 2 * mid, 2 * mid);
            using (var pen = new Pen(Blend(Theme.Now.Well, Faded, 0.28f), track)) g.DrawEllipse(pen, arc);
            float f = (float)Math.Max(0, Math.Min(1, left));
            if (f > 0) using (var pen = new Pen(Theme.Now.Arc, track)) g.DrawArc(pen, arc, -90, 359.9f * f);
            Forge.DrawEmblem(g, cx, cy + r * 0.02f, r * (small ? 0.645f : 0.58f));
        }

        public static void Skull(Graphics g, float cx, float cy, float u)
        {
            Func<float, float, PointF> at = (x, y) => new PointF(cx + x * u, cy + y * u);
            using (var bone = new GraphicsPath())
            {
                bone.AddClosedCurve(new[]
                {
                    at(0, -0.95f), at(0.55f, -0.80f), at(0.82f, -0.30f), at(0.74f, 0.18f), at(0.46f, 0.42f), at(0.42f, 0.86f),
                    at(0, 0.95f), at(-0.42f, 0.86f), at(-0.46f, 0.42f), at(-0.74f, 0.18f), at(-0.82f, -0.30f), at(-0.55f, -0.80f)
                }, 0.35f);
                using (var b = new LinearGradientBrush(new RectangleF(cx - u, cy - u * 1.1f, 2 * u, 2.2f * u),
                    Color.FromArgb(255, 250, 238, 208), Color.FromArgb(255, 158, 132, 92), 90f)) g.FillPath(b, bone);
            }
            using (var dark = new SolidBrush(Color.FromArgb(255, 24, 14, 12)))
            {
                g.FillPolygon(dark, new[] { at(-0.64f, -0.20f), at(-0.16f, -0.06f), at(-0.20f, 0.20f), at(-0.46f, 0.28f), at(-0.62f, 0.10f) });
                g.FillPolygon(dark, new[] { at(0.64f, -0.20f), at(0.16f, -0.06f), at(0.20f, 0.20f), at(0.46f, 0.28f), at(0.62f, 0.10f) });
                g.FillPolygon(dark, new[] { at(0, 0.20f), at(0.12f, 0.46f), at(-0.12f, 0.46f) });
            }
            using (var pen = new Pen(Color.FromArgb(255, 40, 24, 18), u * 0.07f))
                foreach (float x in new[] { -0.24f, -0.08f, 0.08f, 0.24f }) g.DrawLine(pen, at(x, 0.62f), at(x, 0.90f));
            using (var glow = new SolidBrush(Color.FromArgb(90, 255, 40, 30))) g.FillEllipse(glow, cx + 0.18f * u, cy - 0.13f * u, 0.44f * u, 0.44f * u);
            using (var eye = new SolidBrush(Color.FromArgb(255, 255, 70, 50))) g.FillEllipse(eye, cx + 0.29f * u, cy - 0.02f * u, 0.22f * u, 0.22f * u);
        }

        // Red wax with parchment strips. It is the settings button.
        public static void PuritySeal(Graphics g, float cx, float cy)
        {
            var strips = new[]
            {
                new[] { new PointF(cx - 7, cy + 4), new PointF(cx + 1, cy + 4), new PointF(cx - 1, cy + 33), new PointF(cx - 5, cy + 30), new PointF(cx - 10, cy + 32) },
                new[] { new PointF(cx - 1, cy + 4), new PointF(cx + 7, cy + 4), new PointF(cx + 11, cy + 27), new PointF(cx + 6, cy + 26), new PointF(cx + 3, cy + 30) }
            };
            using (var paper = new LinearGradientBrush(new RectangleF(cx - 12, cy, 26, 36), Parchment, Color.FromArgb(255, 176, 146, 92), 90f))
            using (var edge = new Pen(Color.FromArgb(255, 74, 50, 24), 0.8f))
                foreach (var strip in strips) { g.FillPolygon(paper, strip); g.DrawPolygon(edge, strip); }
            using (var ink = new Pen(Color.FromArgb(190, 70, 40, 24), 0.8f))
                for (int i = 0; i < 4; i++)
                {
                    float y = cy + 14 + i * 3.6f;
                    g.DrawLine(ink, cx - 6.5f, y, cx - 1.5f, y);
                    if (i < 3) g.DrawLine(ink, cx + 3, y, cx + 7, y - 0.6f);
                }
            var blob = new PointF[14];
            for (int i = 0; i < blob.Length; i++)
            {
                double a = i * 2 * Math.PI / blob.Length;
                float k = i % 2 == 0 ? 11.2f : 9.8f;
                blob[i] = new PointF(cx + (float)Math.Cos(a) * k, cy + (float)Math.Sin(a) * k);
            }
            using (var wax = new LinearGradientBrush(new RectangleF(cx - 13, cy - 13, 26, 26), Theme.Now.Wax, Theme.Now.WaxDark, 60f))
                g.FillClosedCurve(wax, blob);
            using (var ring = new Pen(Blend(Color.Black, Theme.Now.WaxDark, 0.85f), 1.2f)) g.DrawEllipse(ring, cx - 7, cy - 7, 14, 14);
            Gear(g, cx, cy, 4.6f, Blend(Theme.Now.Wax, Color.White, 0.7f));
        }

        public static void Gear(Graphics g, float cx, float cy, float r, Color c)
        {
            using (var pen = new Pen(c, r * 0.34f))
            {
                float inner = r * 0.62f;
                g.DrawEllipse(pen, cx - inner, cy - inner, inner * 2, inner * 2);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    float m = (float)Math.Cos(a), n = (float)Math.Sin(a);
                    g.DrawLine(pen, cx + m * inner, cy + n * inner, cx + m * r * 1.15f, cy + n * r * 1.15f);
                }
            }
        }

        public static void Tick(Graphics g, float x, float y, float r)
        {
            using (var pen = new Pen(Good, r * 0.55f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(x - r, y), new PointF(x - r * 0.25f, y + r * 0.75f), new PointF(x + r, y - r * 0.8f) });
        }

        public static Bitmap IconImage(int size, double left)
        {
            return Layer(size, size, 1, 1, size <= 64 ? 0.4f : 0, g =>
            {
                if (size <= 24) SmallIcon(g, size, left);
                else Dial(g, size / 2f, size / 2f, size / 2f - 0.5f, left);
            });
        }
    }
}
