// The movement of the newer themes. A theme says it in a line of text ("fall s=petal n=12 ..."), and each of the movements below reads its own numbers from it.
// The app's window does the same with the same lines (app/web/scene.js), so the bar and the window belong together.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace ClaudeMeter
{
    partial class Theme
    {
        public bool Fresh;                 // one of the newer ones: a plain bar with its own sign, walls and movement
        public bool Day;                   // dark letters on something light
        public Color[] Tones;              // the letters, and the first, second and third colour
        public string[] Sign;              // its pieces: the number of a colour, then the outline, in a square of 100
        public string Walls = "", Scene = ""; // what the plate is made of, and how things move on it
        static Color Hex(string h) { int n = int.Parse(h, NumberStyles.HexNumber); return Rgb(n >> 16, n >> 8 & 255, n & 255); }
    }

    // One movement, with its numbers.
    sealed class Layer
    {
        public string Kind, S = "", X;
        public float N = 1, Z0, Z1, L0, L1, D0, D1, V0, V1, W, H = 0.2f, R, A = 0.5f, P = 5, G, T = 1, K, M, Y = 0.5f, E;
        public bool Flips, Body;
        public int[] C = { 1 };
        static readonly Dictionary<string, Layer[]> read = new Dictionary<string, Layer[]>();

        static float Num(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static void Span(string s, out float a, out float b) { int i = s.IndexOf('-', 1); a = Num(i < 0 ? s : s.Substring(0, i)); b = i < 0 ? a : Num(s.Substring(i + 1)); }

        public static Layer[] Read(string text)
        {
            Layer[] done;
            if (read.TryGetValue(text, out done)) return done;
            var list = new List<Layer>();
            foreach (string part in text.Split(';'))
            {
                string[] p = part.Trim().Split(' ');
                if (p[0] == "") continue;
                var o = new Layer { Kind = p[0] };
                for (int i = 1; i < p.Length; i++)
                {
                    string v = p[i].Substring(2);
                    switch (p[i][0])
                    {
                        case 's': o.S = v; break;
                        case 'n': o.N = Num(v); break;
                        case 'z': Span(v, out o.Z0, out o.Z1); break;
                        case 'l': Span(v, out o.L0, out o.L1); break;
                        case 'd': Span(v, out o.D0, out o.D1); break;
                        case 'v': string[] q = v.Split(','); o.V0 = Num(q[0]); if (q.Length > 1) o.V1 = Num(q[1]); break;
                        case 'c': o.C = Array.ConvertAll(v.ToCharArray(), c => c - '0'); break;
                        case 'x': o.X = v; break;
                        case 'w': o.W = Num(v); break;
                        case 'h': o.H = Num(v); break;
                        case 'r': o.R = Num(v); break;
                        case 'a': o.A = Num(v); break;
                        case 'p': o.P = Num(v); break;
                        case 'g': o.G = Num(v); break;
                        case 't': o.T = Num(v); break;
                        case 'k': o.K = Num(v); break;
                        case 'm': o.M = Num(v); break;
                        case 'y': o.Y = Num(v); break;
                        case 'e': o.E = Num(v); break;
                        case 'f': o.Flips = true; break;
                        case 'b': o.Body = true; break;
                    }
                }
                list.Add(o);
            }
            return read[text] = list.ToArray();
        }
    }

    static partial class Forge
    {
        // Outlines as the app's window has them: M, L, C and Z with plain numbers.
        public static GraphicsPath Outline(string d)
        {
            var p = new GraphicsPath(FillMode.Winding);
            float x = 0, y = 0;
            int i = 0;
            while (i < d.Length)
            {
                char c = d[i++];
                int from = i;
                while (i < d.Length && !char.IsLetter(d[i])) i++;
                string s = d.Substring(from, i - from).Trim();
                float[] n = s == "" ? new float[0] : Array.ConvertAll(s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), q => float.Parse(q, CultureInfo.InvariantCulture));
                if (c == 'M') { p.StartFigure(); x = n[0]; y = n[1]; }
                else if (c == 'L') { p.AddLine(x, y, n[0], n[1]); x = n[0]; y = n[1]; }
                else if (c == 'C') { p.AddBezier(x, y, n[0], n[1], n[2], n[3], n[4], n[5]); x = n[4]; y = n[5]; }
                else if (c == 'Z') p.CloseFigure();
            }
            return p;
        }

        // The sign of a newer theme. u: how far it reaches from its middle.
        static void Sign(Graphics g, float cx, float cy, float u)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(u / 46, u / 46);
            g.TranslateTransform(-50, -50);
            foreach (string piece in Theme.Now.Sign)
                using (GraphicsPath p = Outline(piece.Substring(1)))
                using (var b = new SolidBrush(piece[0] == '0' ? Theme.Now.PlateTop : Theme.Now.Tones[piece[0] - '0'])) g.FillPath(b, p);
            g.Restore(state);
        }

        // What the plate of a newer theme is made of: very faint, so that it is felt more than seen.
        static void Walls(Graphics g, RectangleF r)
        {
            Theme now = Theme.Now;
            Color c = Color.FromArgb(now.Day ? 20 : 15, now.Day ? now.Tones[2] : now.Tones[0]);
            var dice = new Random(7);
            using (var pen = new Pen(c, 0.8f))
            using (var b = new SolidBrush(c))
                switch (now.Walls)
                {
                    case "waves":
                        for (int row = 0; row * 6 < r.Height + 12; row++)
                            for (float x = r.X + row % 2 * 12 - 12; x < r.Right + 12; x += 24)
                                foreach (float q in new[] { 11f, 7, 3 }) g.DrawArc(pen, x - q, r.Y + row * 6 + 6 - q, 2 * q, 2 * q, 180, 180);
                        break;
                    case "grid":
                        for (float x = r.X + 6; x < r.Right; x += 12) g.DrawLine(pen, x, r.Y, x, r.Bottom);
                        for (float y = r.Y + 5; y < r.Bottom; y += 12) g.DrawLine(pen, r.X, y, r.Right, y);
                        break;
                    case "lines": for (float y = r.Y + 1; y < r.Bottom; y += 3) g.DrawLine(pen, r.X, y, r.Right, y); break;
                    case "dots": for (int row = 0; row * 6 < r.Height; row++) for (float x = r.X + row % 2 * 5 + 3; x < r.Right; x += 10) g.FillEllipse(b, x - 0.9f, r.Y + row * 6 + 3, 1.8f, 1.8f); break;
                    case "stars": using (var s = new SolidBrush(Color.FromArgb(46, now.Tones[0]))) for (int i = 0; i < r.Width * r.Height / 160; i++) { float q = 0.3f + 0.5f * (float)dice.NextDouble(); g.FillEllipse(s, r.X + r.Width * (float)dice.NextDouble(), r.Y + r.Height * (float)dice.NextDouble(), 2 * q, 2 * q); } break;
                    case "planks":
                        for (int row = 0; row * 14 < r.Height; row++)
                        {
                            float y = r.Y + row * 14 + 4;
                            g.DrawLine(pen, r.X, y, r.Right, y);
                            for (float x = r.X + row % 2 * 40 + 20; x < r.Right; x += 80) g.DrawLine(pen, x, y, x, y + 14);
                        }
                        break;
                    case "fibre":
                        for (int i = 0; i < r.Width * r.Height / 220; i++)
                        {
                            float x = r.X + r.Width * (float)dice.NextDouble(), y = r.Y + r.Height * (float)dice.NextDouble(), l = 3 + 7 * (float)dice.NextDouble();
                            double a = dice.NextDouble() * 6.28;
                            g.DrawBezier(pen, x, y, x + l * (float)Math.Cos(a), y + l * (float)Math.Sin(a), x + l * (float)Math.Cos(a), y + l * (float)Math.Sin(a), x + l * 1.6f * (float)Math.Cos(a + 0.6), y + l * 1.6f * (float)Math.Sin(a + 0.6));
                        }
                        break;
                }
        }

        // The bar of a newer theme: two colours that run into each other, its walls, a thin edge and a sharp line of light under the upper one.
        public static void FreshPlate(Graphics g, RectangleF r, float c, float line)
        {
            Theme now = Theme.Now;
            using (var edge = Outline(r, c))
            using (var b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Painter.Blend(now.Trim, now.Arc, 0.25f), now.TrimDark, 90f)) g.FillPath(b, edge);
            RectangleF inner = RectangleF.Inflate(r, -line, -line);
            using (var face = Outline(inner, c == 99 ? 99 : c - line / 1.7f))
            using (var b = new LinearGradientBrush(RectangleF.Inflate(inner, 1, 1), now.PlateTop, now.PlateBottom, 90f))
            {
                g.FillPath(b, face);
                GraphicsState state = g.Save();
                g.SetClip(face, CombineMode.Intersect);
                Walls(g, inner);
                using (var light = new LinearGradientBrush(new RectangleF(inner.X, inner.Y - 1, inner.Width, 9), Color.FromArgb(now.Day ? 150 : 34, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f)) g.FillRectangle(light, inner.X, inner.Y, inner.Width, 7);
                g.Restore(state);
            }
        }
    }


    static partial class Mover
    {
        // Always the same chance for the same two numbers.
        static float Luck2(int a, int b) { double x = Math.Sin(a * 127.1 + b * 311.7 + 17.31) * 43758.5453; return (float)(x - Math.Floor(x)); }
        static float Fr(double a) { return (float)(a - Math.Floor(a)); }
        const float Tau = (float)(2 * Math.PI);

        static readonly Dictionary<string, Sprite> flying = new Dictionary<string, Sprite>(); // the shapes of the theme in use, each in its colours
        static string flyingFor;
        static short[] angle; static byte[] fade; // for each pixel of the bar: in which of 4096 directions from the middle it lies, and how much of a ray is left there
        static readonly int[] fan = new int[4096];
        static string anglesFor;
        static bool day;

        static Color ColourOf(Layer o, int i) { Color[] t = Theme.Now.Tones; return t[Math.Min(t.Length - 1, o.C[i % o.C.Length])]; }
        static int Lit(Color c) { return Tone(c.R, c.G, c.B); }

        static Sprite Flyer(string name, Color c, float size)
        {
            string key = name + c.ToArgb() + "," + size;
            Sprite s;
            if (flying.TryGetValue(key, out s)) return s;
            Color light = Painter.Blend(c, Color.White, day ? 0.35f : 0.5f), dark = day ? Painter.Blend(c, Color.White, 0.45f) : Painter.Blend(c, Theme.Now.PlateTop, 0.5f);
            return flying[key] = Sprite.Make(size, k, 2, g =>
            {
                g.ScaleTransform(size / 10, size / 10);
                foreach (string piece in name[0] == '#' ? new[] { "0" + ThemeShapes.Glyphs[name[1] - '0'] } : ThemeShapes.All[name])
                    using (GraphicsPath p = Forge.Outline(piece.Substring(1)))
                    using (var b = new SolidBrush(piece[0] == '1' ? light : piece[0] == '2' ? dark : c)) g.FillPath(b, p);
            });
        }

        static void Put(Layer o, string name, Color c, float x, float y, float size, double turn, float wide, float shown)
        {
            if (shown <= 0.01f || x < -60 * k || x > sheet.W + 60 * k) return;
            if (name == "dot" || name == "spark")
            {
                if (day) { sheet.Spot(x, y, size * 1.25f * k, Sheet.Pre(c), shown, 0.7f, false); return; }
                sheet.Spot(x, y, size * 2.7f * k, Lit(c), 0.4f * shown);
                sheet.Spot(x, y, size * 1.05f * k, Lit(Painter.Blend(c, Color.White, 0.5f)), shown, 0.4f);
                return;
            }
            float most = Math.Max(o.Z1, 1);
            sheet.Stamp(Flyer(name, c, most), x, y, turn, wide * size / most, size / most, shown);
        }

        // A line from one place to another, in pixels. a and b: how strong it is at its two ends.
        static void Stroke(float x0, float y0, float x1, float y1, float wide, Color colour, float a, float b, bool glow)
        {
            int c = glow ? Lit(colour) : Sheet.Pre(colour);
            float dx = x1 - x0, dy = y1 - y0, half = wide / 2 + 0.5f, thin = 1;
            if (wide < 1) { thin = wide; half = 1; }
            bool flat = Math.Abs(dx) >= Math.Abs(dy);
            if (flat ? Math.Abs(dx) < 0.01f : Math.Abs(dy) < 0.01f) return;
            if (flat ? dx < 0 : dy < 0) { float q = x0; x0 = x1; x1 = q; q = y0; y0 = y1; y1 = q; q = a; a = b; b = q; dx = -dx; dy = -dy; }
            float slope = flat ? dy / dx : dx / dy, lean = 1 / (float)Math.Sqrt(1 + slope * slope), reach = half / lean, from = flat ? x0 : y0, length = flat ? dx : dy;
            int p0 = Math.Max(flat ? sheet.Left : sheet.Top, (int)Math.Floor(from)), p1 = Math.Min(flat ? sheet.Right : sheet.Bottom, (int)Math.Ceiling(from + length)), lo = flat ? sheet.Top : sheet.Left, hi = flat ? sheet.Bottom : sheet.Right;
            for (int p = p0; p < p1; p++)
            {
                float on = p + 0.5f - from, share = on / length, end = Math.Min(1, Math.Min(on + 0.5f, length - on + 0.5f)), mid = (flat ? y0 : x0) + on * slope, strong = (a + (b - a) * Math.Max(0, Math.Min(1, share))) * end * thin * 256;
                if (strong < 1) continue;
                for (int q = Math.Max(lo, (int)(mid - reach)), to = Math.Min(hi, (int)(mid + reach) + 1); q < to; q++)
                {
                    float cover = half - Math.Abs(q + 0.5f - mid) * lean;
                    if (cover <= 0) continue;
                    int at = flat ? q * sheet.W + p : p * sheet.W + q, much = (int)(strong * Math.Min(1, cover));
                    if (glow) sheet.Shine(at, c, much); else sheet.Lay(at, c, much);
                }
            }
        }

        // A line whose height is known for each place along the bar, with a body under it when asked.
        static void Curve(Func<float, float> height, float wide, Color colour, float shown, float body, bool glow)
        {
            int c = Sheet.Pre(colour), lit = Lit(colour);
            float half = wide * k / 2 + 0.5f, was = height((sheet.Left - 1) / k) * k;
            for (int x = sheet.Left; x < sheet.Right; x++)
            {
                float y = height(x / k) * k, slope = y - was, lean = 1 / (float)Math.Sqrt(1 + slope * slope), reach = half / lean;
                was = y;
                for (int q = Math.Max(sheet.Top, (int)(y - reach)), to = Math.Min(sheet.Bottom, (int)(y + reach) + 1); q < to; q++)
                {
                    float cover = half - Math.Abs(q + 0.5f - y) * lean;
                    if (cover <= 0) continue;
                    int much = (int)(256 * shown * Math.Min(1, cover));
                    if (glow) sheet.Shine(q * sheet.W + x, lit, much); else sheet.Lay(q * sheet.W + x, c, much);
                }
                if (body > 0) for (int q = Math.Max(sheet.Top, (int)(y + reach)); q < sheet.Bottom; q++) sheet.Lay(q * sheet.W + x, c, (int)(256 * body * (1 - 0.7f * (q - y) / Math.Max(1, sheet.Bottom - y))));
            }
        }

        static void Angles(float cx, float cy, float far)
        {
            string key = sheet.W + "," + sheet.H + "," + cx + "," + cy + "," + far;
            if (key == anglesFor) return;
            anglesFor = key;
            angle = new short[sheet.W * sheet.H]; fade = new byte[sheet.W * sheet.H];
            for (int y = 0; y < sheet.H; y++)
                for (int x = 0; x < sheet.W; x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                    angle[y * sheet.W + x] = (short)((int)(Fr(Math.Atan2(dy, dx) / (2 * Math.PI)) * 4096) & 4095);
                    fade[y * sheet.W + x] = (byte)(255 * Math.Max(0, 1 - Math.Sqrt(dx * dx + dy * dy) / far));
                }
        }

        // One picture of all its movements, on the plate that is there already.
        static void Scenery(string lines, double t)
        {
            Theme now = Theme.Now;
            string who = now.Name + "|" + k;
            if (who != flyingFor) { flying.Clear(); flyingFor = who; }
            day = now.Day;
            float W = r.Width / k, H = r.Height / k, ox = r.X / k, oy = r.Y / k, cx = scene.Dial.X, cy = scene.Dial.Y; // in units; ox and oy: where the plate begins
            Layer[] all = Layer.Read(lines);
            for (int j = 0; j < all.Length; j++)
            {
                Layer o = all[j];
                int n = (int)Math.Round(o.N);
                switch (o.Kind)
                {
                    case "fall": case "rise":
                    {
                        float m = o.Z1 * 2 + o.W, X = W + 2 * m, Y = H + 2 * m;
                        for (int i = 0; i < n; i++)
                        {
                            float a = Luck2(i, j), b = Luck2(i, j + 9), c = Luck2(i, j + 18), d = Luck2(i, j + 27), s = 0.7f + 0.6f * c, along = Mod(b * Y + o.V1 * s * t, Y);
                            float x = Mod(a * X + o.V0 * s * t, X) - m + (o.W > 0 ? o.W * 0.5f * (float)Math.Cos(t * o.H * Tau * 0.7 + d * 9) : 0), y = along - m + (o.W > 0 ? o.W * Sin(t * o.H * Tau + d * Tau) : 0), size = o.Z0 + (o.Z1 - o.Z0) * d;
                            float wide = o.Flips ? (float)Math.Cos(t * (1.1 + 1.3 * c) + a * Tau) : 1, near = o.E > 0 ? (float)Math.Pow(Math.Max(0, Math.Sin(Math.PI * along / Y)), 0.7) * (0.75f + 0.25f * Sin(t * 5 * s + a * 40)) : 1;
                            if (Math.Abs(wide) < 0.12f) wide = wide < 0 ? -0.12f : 0.12f;
                            double turn = o.R > 0 ? t * o.R * (c > 0.5f ? 1 : -1) * s + a * Tau : o.S == "fish" || o.S == "bird" ? 0.12 * Math.Sin(t * 3 * s + a * 9) : o.S == "feather" || o.S == "page" || o.S == "note" ? (a - 0.5f) * 1.2f : o.S == "bubble" || o.S == "wisp" || o.S == "lantern" || o.S == "heart" || o.S == "cloud" || o.S == "ring" || o.S == "drop" ? 0 : a * Tau;
                            Put(o, o.S, ColourOf(o, i), (ox + x) * k, (oy + y) * k, size, turn, wide, o.A * near * (0.6f + 0.4f * b));
                        }
                        break;
                    }
                    case "streak":
                    {
                        double lean = o.G * Math.PI / 180;
                        float dx = (float)Math.Cos(lean), dy = (float)Math.Sin(lean);
                        for (int i = 0; i < n; i++)
                        {
                            float a = Luck2(i, j), b = Luck2(i, j + 9), c = Luck2(i, j + 18), len = o.L0 + (o.L1 - o.L0) * c, v = o.V0 * (0.7f + 0.6f * c), x, y;
                            if (Math.Abs(dx) > 0.7f) { float R = (W + 2 * len) * (o.K > 0 ? 1.6f : 1); x = Mod(a * R + v * t, R) - len; y = b * H + (x - W / 2) * dy / dx * (o.K > 0 ? 0.35f : 1); }
                            else { float R = H + 2 * len; y = Mod(a * R + v * t, R) - len; x = b * (W + H * 0.3f) - H * 0.15f + (y - H / 2) * dx / dy; }
                            Color col = ColourOf(o, i);
                            Stroke((ox + x) * k, (oy + y) * k, (ox + x - dx * len) * k, (oy + y - dy * len) * k, o.T * k * (0.7f + 0.5f * c), o.K > 0 ? Painter.Blend(col, Color.White, 0.5f) : col, o.A * (0.6f + 0.4f * b), 0, !day);
                            if (o.K > 0) Put(o, "spark", col, (ox + x) * k, (oy + y) * k, o.T * 1.4f, 0, 1, o.A);
                        }
                        break;
                    }
                    case "twinkle":
                        n = (int)Math.Round(o.N * 1.15f);
                        for (int i = 0; i < n; i++)
                        {
                            float a = Luck2(i, j), b = Luck2(i, j + 9), c = Luck2(i, j + 18), lit = Sin(Math.PI * Fr(t / (o.P * (0.7 + 0.6 * c)) + a * 7));
                            lit *= lit;
                            bool dot = o.S == "dot", still = o.S == "star4" || o.S == "cross" || o.S == "gem" || o.S == "hex";
                            Put(o, o.S, ColourOf(o, i), (ox + a * W + o.W * Sin(t * 0.5 + b * 9)) * k, (oy + b * H + o.W * 0.6f * (float)Math.Cos(t * 0.4 + a * 9)) * k, (o.Z0 + (o.Z1 - o.Z0) * c) * (dot || o.S == "spark" ? 1 : 0.55f + 0.45f * lit), still ? 0 : (a - 0.5f) * 0.9f, 1, o.A * (dot ? 0.25f + 0.75f * lit : lit));
                        }
                        break;
                    case "orbit":
                        for (int i = 0; i < n; i++)
                        {
                            float c = Luck2(i, j + 18), d = o.D0 + (o.D1 - o.D0) * (n > 1 ? i / (n - 1f) : 0.5f), px = 0, py = 0;
                            double q = t / (o.P * (0.6 + 0.8 * i / n)) * Tau + c * Tau;
                            Color col = ColourOf(o, i);
                            for (int s = 0; s <= 48; s++)
                            {
                                float ax = (cx + d * (float)Math.Cos(s * Tau / 48)) * k, ay = (cy + d * o.E * (float)Math.Sin(s * Tau / 48)) * k;
                                if (s > 0) Stroke(px, py, ax, ay, Math.Max(0.6f, 0.5f * k), col, 0.24f, 0.24f, false);
                                px = ax; py = ay;
                            }
                            Put(o, o.S, col, (cx + d * (float)Math.Cos(q)) * k, (cy + d * o.E * (float)Math.Sin(q)) * k, o.Z0 + (o.Z1 - o.Z0) * c, 0, 1, o.A);
                        }
                        break;
                    case "rings":
                        for (int i = 0; i < n; i++)
                        {
                            double q = t / o.P + i / o.N;
                            int c = (int)Math.Floor(q);
                            float f = (float)(q - c), x = o.X != null ? cx * k : (ox + Luck2(i, c) * W) * k, y = o.X != null ? cy * k : (oy + Luck2(i + 40, c) * H) * k, R = o.D0 * f * k, half = Math.Max(0.6f, o.T * k / 2) + 0.5f, shown = o.A * (float)Math.Pow(1 - f, 1.5) * Math.Min(1, f * 8) * 256;
                            int col = day ? Sheet.Pre(ColourOf(o, i)) : Lit(ColourOf(o, i));
                            int x0 = Math.Max(sheet.Left, (int)(x - R - half)), x1 = Math.Min(sheet.Right, (int)(x + R + half) + 1);
                            for (int py = Math.Max(sheet.Top, (int)(y - R - half)); py < Math.Min(sheet.Bottom, y + R + half); py++)
                                for (int px = x0; px < x1; px++)
                                {
                                    float ax = px + 0.5f - x, ay = py + 0.5f - y, far = ax * ax + ay * ay, inner = Math.Max(0, R - half);
                                    if (far < inner * inner || far > (R + half) * (R + half)) continue;
                                    float cover = half - Math.Abs((float)Math.Sqrt(far) - R);
                                    if (cover > 0) { int at = py * sheet.W + px, much = (int)(shown * Math.Min(1, cover)); if (day) sheet.Lay(at, col, much); else sheet.Shine(at, col, much); }
                                }
                        }
                        break;
                    case "bolt":
                        for (int i = 0; i < 2; i++)
                        {
                            double q = t / o.P + i * 0.37;
                            int c = (int)Math.Floor(q);
                            float s = (float)(q - c) * o.P;
                            if (s > 0.45f) continue;
                            float lit = s < 0.06f ? 1 : s < 0.11f ? 0.25f : s < 0.2f ? 0.95f : Math.Max(0, 1 - (s - 0.2f) / 0.25f), x = (0.12f + 0.8f * Luck2(c, i)) * W, y = -3;
                            Color col = ColourOf(o, i), core = Painter.Blend(col, Color.White, 0.6f);
                            int flash = Lit(col), much = (int)(18 * lit);
                            for (int py = sheet.Top; py < sheet.Bottom; py++) for (int px = sheet.Left, at = py * sheet.W + px; px < sheet.Right; px++, at++) sheet.Shine(at, flash, much);
                            for (int p = 0; p < 7; p++)
                            {
                                float nx = x + (Luck2(c * 3 + p, i + 5) - 0.5f) * 12, ny = -3 + (H + 6) * (p + 1) / 7;
                                foreach (float w in new[] { 5f, 2.2f, 0.9f }) Stroke((ox + x) * k, (oy + y) * k, (ox + nx) * k, (oy + ny) * k, w * k, w < 1 ? core : col, lit * (w > 4 ? 0.16f : w > 1 ? 0.4f : o.A), lit * (w > 4 ? 0.16f : w > 1 ? 0.4f : o.A), true);
                                if (p == 3)
                                {
                                    float bx = nx, by = ny;
                                    for (int b = 0; b < 3; b++) { float zx = bx + (Luck2(c, i) > 0.5f ? 1 : -1) * 6 * (0.5f + Luck2(c + b, i + 9)), zy = by + H / 9; Stroke((ox + bx) * k, (oy + by) * k, (ox + zx) * k, (oy + zy) * k, 0.7f * k, core, 0.7f * lit, 0.5f * lit, true); bx = zx; by = zy; }
                                }
                                x = nx; y = ny;
                            }
                        }
                        break;
                    case "wave":
                        for (int i = 0; i < n; i++)
                        {
                            int line = i;
                            float y0 = o.Y * H + (i - (o.N - 1) / 2) * (o.G > 0 ? o.G : 5);
                            Curve(x => oy + y0 + o.M * (0.7f * Sin((x - ox) / o.L0 * Tau - t * o.V0 * 2 + line * 0.8) + 0.3f * Sin((x - ox) / (o.L0 * 0.53f) * Tau + t * o.V0 * 1.3 + line * 1.7)), o.T, ColourOf(o, i), o.A * (1 - 0.12f * i), o.Body ? o.A * 0.5f : 0, false);
                        }
                        break;
                    case "fog":
                        for (int i = 0; i < n; i++)
                        {
                            float a = Luck2(i, j), b = Luck2(i, j + 9), c = Luck2(i, j + 18), R = o.Z0 + (o.Z1 - o.Z0) * c, X = W + 2 * R, x = Mod(a * X + o.V0 * (0.6f + 0.8f * c) * t, X) - R;
                            sheet.Spot((ox + x) * k, (oy + b * H) * k, R * k, day ? Sheet.Pre(ColourOf(o, i)) : Lit(ColourOf(o, i)), o.A * (0.65f + 0.35f * Sin(t * 0.5 + a * 9)), 0, !day);
                        }
                        break;
                    case "sweep":
                    {
                        float s = Mod(t, o.P);
                        if (s > o.D0) break;
                        float w = o.W * k, tilt = o.K * H * k, x = r.X - w - tilt + (r.Width + 2 * w + 2 * tilt) * s / o.D0;
                        int c = day ? Sheet.Pre(ColourOf(o, 0)) : Lit(ColourOf(o, 0));
                        for (int py = sheet.Top; py < sheet.Bottom; py++)
                        {
                            float mid = x + tilt * (0.5f - (py - r.Y) / r.Height);
                            for (int px = Math.Max(sheet.Left, (int)(mid - w)), to = Math.Min(sheet.Right, (int)(mid + w)); px < to; px++) { float bell = 1 - Math.Abs(px + 0.5f - mid) / w; int much = (int)(256 * o.A * bell); if (day) sheet.Lay(py * sheet.W + px, c, much); else sheet.Shine(py * sheet.W + px, c, much); }
                        }
                        break;
                    }
                    case "roll":
                    {
                        float w = o.W * k, y = r.Y + Fr(t / o.P) * (r.Height + 2 * w) - w;
                        int c = Lit(ColourOf(o, 0));
                        for (int py = Math.Max(sheet.Top, (int)(y - w)), to = Math.Min(sheet.Bottom, (int)(y + w)); py < to; py++)
                        {
                            float q = (py + 0.5f - y + w) / (2 * w);
                            int much = (int)(256 * o.A * (q < 0.7f ? q / 0.7f : (1 - q) / 0.3f));
                            for (int px = sheet.Left, at = py * sheet.W + px; px < sheet.Right; px++, at++) sheet.Shine(at, c, much);
                        }
                        break;
                    }
                    case "radar": case "rays":
                    {
                        bool ray = o.Kind == "rays";
                        float mx = ray && o.X != "dial" ? r.X + float.Parse(o.X, CultureInfo.InvariantCulture) * r.Width : cx * k, my = ray && o.X != "dial" ? r.Y + o.Y * r.Height : cy * k, far = ray ? (float)Math.Sqrt(r.Width * r.Width + r.Height * r.Height) * 0.9f : r.Width, turned = Fr(t / o.P);
                        Angles(mx, my, far);
                        // how strong it is in each direction, worked out once for a picture
                        for (int q = 0; q < 4096; q++)
                        {
                            float share = q / 4096f, much;
                            if (ray) { share *= o.N; int which = (int)share; share = Math.Abs(share - which - 0.5f); much = Math.Max(0, Math.Min(1, (0.18f + 0.1f * Sin(t * 0.4 + which * 2) - share) * 26 / o.N)); }
                            else much = share < 0.72f ? 0 : (share - 0.72f) / 0.28f;
                            fan[q] = (int)(256 * o.A * much);
                        }
                        int c = Lit(ColourOf(o, 0)), shift = (int)(turned * 4096);
                        for (int py = sheet.Top; py < sheet.Bottom; py++)
                            for (int px = sheet.Left, at = py * sheet.W + px; px < sheet.Right; px++, at++)
                            {
                                int much = fan[angle[at] - shift & 4095];
                                if (much > 0) sheet.Shine(at, c, ray ? much * fade[at] >> 8 : much);
                            }
                        break;
                    }
                    case "grid":
                    {
                        float y0 = o.Y * H;
                        Color c = ColourOf(o, 0);
                        for (int i = 0; i < 9; i++) { float q = Fr(i / 9f + t / (o.P * 9)), y = (oy + y0 + (H - y0) * (float)Math.Pow(q, 2.3)) * k; Stroke(r.X, y, r.Right, y, (0.4f + 0.8f * q) * k, c, o.A * Math.Min(1, q * 1.6f), o.A * Math.Min(1, q * 1.6f), true); }
                        int m = (int)(W / 22);
                        for (int i = -m; i <= m; i++) Stroke((ox + W / 2 + i * 14) * k, (oy + y0) * k, (ox + W / 2 + i * 44) * k, (oy + H) * k, 0.7f * k, c, o.A * 0.1f, o.A, true);
                        break;
                    }
                    case "glyph":
                        for (int i = 0; i < n; i++)
                        {
                            double q = t / (o.P * (0.7 + 0.6 * Luck2(i, j))) + Luck2(i, j + 9) * 5;
                            int c = (int)Math.Floor(q);
                            Put(o, "#" + (int)(Luck2(i + 9, c) * 8), ColourOf(o, i), (ox + Luck2(i, c + 3) * W) * k, (oy + (0.08f + 0.84f * Luck2(i + 50, c)) * H) * k, o.Z0 + (o.Z1 - o.Z0) * Luck2(i, j + 18), 0, 1, o.A * (float)Math.Pow(Math.Sin(Math.PI * (q - c)), 0.8));
                        }
                        break;
                    case "pulse":
                    {
                        float L = 110, tail = L * 1.5f, X = W + tail, head = Mod(t / o.P * L, X), y0 = H / 2, was = 0;
                        Color c = ColourOf(o, 0);
                        for (float x = Math.Max(0, head - tail); x < Math.Min(W, head); x += 1.2f)
                        {
                            float y = y0 - o.M * Beat(Fr(x / L)), f = 1 - (head - x) / tail;
                            if (x > Math.Max(0, head - tail)) Stroke((ox + x - 1.2f) * k, (oy + was) * k, (ox + x) * k, (oy + y) * k, o.T * k, c, o.A * f * f, o.A * f * f, !day);
                            was = y;
                        }
                        if (head < W) Put(o, "spark", c, (ox + head) * k, (oy + y0 - o.M * Beat(Fr(head / L))) * k, 2.2f, 0, 1, 1);
                        break;
                    }
                    case "bars":
                        if (o.K == 2)
                        {
                            float w = 15 * k, move = Mod(t * r.Width / o.P / 4, w * 2);
                            int c = Lit(ColourOf(o, 0));
                            var stripe = new int[sheet.W + sheet.H];
                            for (int q = 0; q < stripe.Length; q++) { float on = Mod(q - move, 2 * w); stripe[q] = (int)(256 * o.A * Math.Max(0, Math.Min(1, Math.Min(on, w - on) + 0.5f))); }
                            for (int py = sheet.Top; py < sheet.Bottom; py++)
                                for (int px = sheet.Left, at = py * sheet.W + px; px < sheet.Right; px++, at++) sheet.Shine(at, c, stripe[px + py]);
                        }
                        else if (o.K == 3)
                            for (int i = 0; i < 2; i++)
                            {
                                Color c = ColourOf(o, i);
                                float q = Mod(t + i * 1.7, o.P), on = q < 0.08f ? 0.3f : q < 0.14f ? 1 : q < 0.2f ? 0.45f : 1, y = (i > 0 ? oy + H - 2.4f : oy + 2.4f) * k;
                                Stroke(r.X, y, r.Right, y, 4.4f * k, c, 0.2f * on, 0.2f * on, true);
                                Stroke(r.X, y, r.Right, y, 1.3f * k, Painter.Blend(c, Color.White, 0.45f), o.A * on, o.A * on, true);
                            }
                        else
                        {
                            double q = t / o.P;
                            if ((q - Math.Floor(q)) * o.P > 0.38) break;
                            int tick = (int)Math.Floor(t * 16);
                            for (int i = 0; i < n; i++)
                            {
                                float a = Luck2(tick, i), b = Luck2(tick + 7, i);
                                if (a >= 0.35f) Fill((ox + (b - 0.2f) * W) * k, (oy + Luck2(tick + 3, i) * H) * k, W * (0.1f + 0.4f * a) * k, (1 + 2.6f * b) * k, ColourOf(o, i), o.A * a);
                            }
                        }
                        break;
                    case "noise":
                    {
                        int tick = (int)Math.Floor(t * 11);
                        for (int i = 0; i < n; i++) Fill((ox + Luck2(i, tick) * W) * k, (oy + Luck2(i + 90, tick) * H) * k, (1 + 6 * Luck2(i + 7, tick)) * 0.8f * k, 0.9f * k, ColourOf(o, i), o.A * Luck2(i, tick + 5));
                        break;
                    }
                    case "trace":
                        n = (int)Math.Round(o.N * 1.3f);
                        for (int i = 0; i < n; i++)
                        {
                            float a = Luck2(i, j), b = Luck2(i, j + 9), c = Luck2(i, j + 18), x = a * W - 20, y = (0.08f + 0.84f * b) * H, e = 6 + 12 * c, dir = b > 0.5f ? -1 : 1, l = 22 + 40 * c, whole = l * 2 + e * 1.414f, head = Fr(t / (o.P * (0.7 + 0.6 * c)) + a) * (whole + 49);
                            Color col = ColourOf(o, i), core = Painter.Blend(col, Color.White, 0.5f);
                            var p = new[] { new PointF(x, y), new PointF(x + l, y), new PointF(x + l + e, y + dir * e), new PointF(x + l * 2 + e, y + dir * e) };
                            float done = 0;
                            for (int s = 0; s < 3; s++)
                            {
                                float sx = p[s + 1].X - p[s].X, sy = p[s + 1].Y - p[s].Y, len = (float)Math.Sqrt(sx * sx + sy * sy), f = Math.Max(0, (head - 9 - done) / len), to = Math.Min(1, (head - done) / len);
                                Stroke((ox + p[s].X) * k, (oy + p[s].Y) * k, (ox + p[s + 1].X) * k, (oy + p[s + 1].Y) * k, 0.7f * k, col, o.A * 0.28f, o.A * 0.28f, true);
                                if (to > f) Stroke((ox + p[s].X + sx * f) * k, (oy + p[s].Y + sy * f) * k, (ox + p[s].X + sx * to) * k, (oy + p[s].Y + sy * to) * k, 1.4f * k, core, o.A * 0.7f, o.A, true);
                                done += len;
                            }
                            sheet.Spot((ox + p[3].X) * k, (oy + p[3].Y) * k, 1.6f * k, Lit(col), o.A * 0.6f, 0.6f);
                        }
                        break;
                    case "laser":
                        for (int i = 0; i < n; i++)
                        {
                            float a = Luck2(i, j), b = Luck2(i, j + 9);
                            double s = t / o.P * Tau;
                            float x = W * (0.5f + 0.55f * Sin(s * (0.6 + 0.5 * a) + a * 9)), y = W * (0.5f + 0.55f * Sin(s * (0.5 + 0.5 * b) + b * 9 + 2)), strong = o.A * (0.7f + 0.3f * Sin(t * 3 + i));
                            y = x + (y - x) * 0.4f; // on a bar this narrow they would lie almost flat
                            Stroke((ox + x) * k, r.Y - 2, (ox + y) * k, r.Bottom + 2, 4.6f * k, ColourOf(o, i), 0.14f, 0.14f, true);
                            Stroke((ox + x) * k, r.Y - 2, (ox + y) * k, r.Bottom + 2, k, Painter.Blend(ColourOf(o, i), Color.White, 0.5f), strong, strong, true);
                        }
                        break;
                }
            }
        }

        static void Fill(float x, float y, float wide, float tall, Color colour, float shown)
        {
            int c = Sheet.Pre(colour), much = (int)(256 * shown);
            for (int py = Math.Max(sheet.Top, (int)y), down = Math.Min(sheet.Bottom, (int)Math.Ceiling(y + tall)); py < down; py++)
                for (int px = Math.Max(sheet.Left, (int)x), to = Math.Min(sheet.Right, (int)Math.Ceiling(x + wide)); px < to; px++) sheet.Lay(py * sheet.W + px, c, much);
        }

        // A heartbeat: how high the line is at each place of one beat.
        static float Beat(float q)
        {
            return q < 0.4f ? 0 : q < 0.44f ? (q - 0.4f) / 0.04f * 0.14f : q < 0.47f ? 0.14f - (q - 0.44f) / 0.03f * 0.34f : q < 0.5f ? -0.2f + (q - 0.47f) / 0.03f * 1.2f
                : q < 0.54f ? 1 - (q - 0.5f) / 0.04f * 1.4f : q < 0.57f ? -0.4f + (q - 0.54f) / 0.03f * 0.4f : q < 0.68f ? 0 : q < 0.78f ? 0.2f * Sin((q - 0.68f) / 0.1f * Math.PI) : 0;
        }

        // Something in it rushes past: that needs twice as many pictures.
        static bool Swift(string lines, double t)
        {
            foreach (Layer o in Layer.Read(lines))
            {
                if (o.Kind == "streak" && (o.K > 0 || o.V0 > 135) || o.Kind == "laser" || o.Kind == "pulse" || (o.Kind == "fall" || o.Kind == "rise") && Math.Abs(o.V0) + Math.Abs(o.V1) > 60) return true;
                if (o.Kind == "sweep" && Mod(t, o.P) < o.D0 && o.D0 < 1.2f) return true;
                if (o.Kind == "bolt") for (int i = 0; i < 2; i++) { double q = t / o.P + i * 0.37; if ((q - Math.Floor(q)) * o.P < 0.5) return true; }
            }
            return false;
        }
    }
}
