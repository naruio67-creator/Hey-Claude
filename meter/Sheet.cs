// A picture kept as plain numbers. Copying it, and moving small shapes about in it, costs far less this way than asking Windows to draw each of them.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ClaudeMeter
{
    // Colours are premultiplied, the way Windows wants them for a window with soft edges.
    sealed class Sheet : IDisposable
    {
        public readonly int W, H;
        public readonly int[] P;
        public readonly Bitmap Face; // the same picture, to draw on with GDI+
        public int Left, Top, Right, Bottom; // shapes stay within these
        GCHandle pin;
        int[] runs; // where there is something to see: from, to, from, to
        static readonly List<Sheet> spare = new List<Sheet>(); // used again, because these are large

        Sheet(int w, int h)
        {
            W = w; H = h; P = new int[w * h];
            pin = GCHandle.Alloc(P, GCHandleType.Pinned);
            Face = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject());
            Within(0, 0, w, h);
        }

        public void Within(int left, int top, int right, int bottom) { Left = Math.Max(0, left); Top = Math.Max(0, top); Right = Math.Min(W, right); Bottom = Math.Min(H, bottom); }

        // An empty picture of this size.
        public static Sheet Get(int w, int h)
        {
            for (int i = spare.Count - 1; i >= 0; i--)
                if (spare[i].W == w && spare[i].H == h) { Sheet s = spare[i]; spare.RemoveAt(i); s.runs = null; s.Within(0, 0, w, h); Array.Clear(s.P, 0, s.P.Length); return s; }
            return new Sheet(w, h);
        }

        public void Dispose()
        {
            if (spare.Contains(this)) return;
            spare.Add(this);
            while (spare.Count > 6) { spare[0].Free(); spare.RemoveAt(0); }
        }

        void Free() { Face.Dispose(); pin.Free(); }

        public Bitmap Copy() { return Face.Clone(new Rectangle(0, 0, W, H), PixelFormat.Format32bppArgb); }

        public void Take(Sheet other) { Buffer.BlockCopy(other.P, 0, P, 0, P.Length * 4); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Mix(int below, int above)
        {
            uint a = (uint)above >> 24, d = (uint)below;
            a = 256 - a - (a >> 7);
            return (int)((uint)above + ((d & 0xff00ff) * a >> 8 & 0xff00ff) + ((d >> 8 & 0xff00ff) * a & 0xff00ff00));
        }

        // Adds light. No colour gets past full.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Add(int below, int light)
        {
            uint a = ((uint)below & 0xff00ff) + ((uint)light & 0xff00ff), b = ((uint)below >> 8 & 0xff00ff) + ((uint)light >> 8 & 0xff00ff);
            uint m = a & 0x1000100, n = b & 0x1000100;
            a |= m - (m >> 8); b |= n - (n >> 8);
            return (int)(a & 0xff00ff | (b & 0xff00ff) << 8);
        }

        // A colour, k 256ths of it.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Part(int c, int k) { uint u = (uint)c, n = (uint)k; return (int)((u & 0xff00ff) * n >> 8 & 0xff00ff | (u >> 8 & 0xff00ff) * n & 0xff00ff00); }

        // What a pixel becomes under so many 256ths of a colour.
        public static int Blend(int below, int colour, int k) { return Mix(below, Part(colour, k)); }

        public static int Pre(Color c) { int a = c.A; return a << 24 | c.R * a / 255 << 16 | c.G * a / 255 << 8 | c.B * a / 255; }

        // Lays another picture of the same size on this one. It must not change any more after the first time.
        public void Over(Sheet top)
        {
            int[] s = top.P, d = P;
            if (top.runs == null)
            {
                var list = new List<int>();
                for (int i = 0; i < s.Length; i++) { if (s[i] == 0) continue; list.Add(i); while (i < s.Length && s[i] != 0) i++; list.Add(i); }
                top.runs = list.ToArray();
            }
            int[] at = top.runs;
            for (int n = 0; n < at.Length; n += 2)
                for (int i = at[n], to = at[n + 1]; i < to; i++) { int c = s[i]; d[i] = (uint)c >= 0xff000000 ? c : Mix(d[i], c); }
        }

        // The same for a picture that is used only once.
        public void Lay(Sheet top)
        {
            int[] s = top.P, d = P;
            for (int i = 0; i < s.Length; i++) { int c = s[i]; if (c != 0) d[i] = (uint)c >= 0xff000000 ? c : Mix(d[i], c); }
        }

        public void Under(int at, int colour) { if (colour != 0) P[at] = Mix(P[at], colour); }

        // Takes back what was drawn since: room says for each pixel how much of it may stay, 0 to 255.
        public void Keep(Sheet before, byte[] room)
        {
            int[] d = P, b = before.P;
            for (int y = Top; y < Bottom; y++)
                for (int i = y * W + Left, to = y * W + Right; i < to; i++)
                {
                    int now = d[i], was = b[i];
                    if (now == was) continue;
                    int k = room[i];
                    if (k == 255) continue;
                    d[i] = k == 0 ? was : Lean(was, now, k);
                }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Lean(int from, int to, int k)
        {
            uint n = (uint)(k + (k >> 7)), m = 256 - n, a = (uint)from, b = (uint)to;
            return (int)(((a & 0xff00ff) * m + (b & 0xff00ff) * n) >> 8 & 0xff00ff | ((a >> 8 & 0xff00ff) * m + (b >> 8 & 0xff00ff) * n) & 0xff00ff00);
        }

        // Melts another picture into this one, both with their right edges together. share is how much of the other is still there, 0 to 1.
        public void Melt(Sheet other, float share)
        {
            int k = (int)(share * 255), shift = W - other.W;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int from = x - shift, i = y * W + x, o = from >= 0 && y < other.H ? other.P[y * other.W + from] : 0;
                    if (P[i] != o) P[i] = Lean(P[i], o, k);
                }
        }

        // The shadow of a small picture.
        public void Shadow(Sprite s, float x, float y, double turn, float wide, float tall, float shown) { Stamp(s, x, y, turn, wide, tall, shown, false, 0xff0000); }

        // Puts a small picture somewhere, turned (in radians) and stretched. light: it shines on what is there instead of covering it.
        public void Stamp(Sprite s, float x, float y, double turn, float wide, float tall, float shown, bool light = false, uint only = 0xff00ff)
        {
            int k = (int)(shown * 256);
            if (k <= 0) return;
            if (k > 256) k = 256;
            if (Math.Abs(tall) < 0.05f) tall = tall < 0 ? -0.05f : 0.05f;
            if (Math.Abs(wide) < 0.05f) wide = wide < 0 ? -0.05f : 0.05f;
            float c = (float)Math.Cos(turn), n = (float)Math.Sin(turn), gu = s.Grain / wide, gv = s.Grain / tall;
            float a = Math.Max(s.X, s.W - s.X) / Math.Abs(gu), b = Math.Max(s.Y, s.H - s.Y) / Math.Abs(gv);
            float ex = Math.Abs(c) * a + Math.Abs(n) * b, ey = Math.Abs(n) * a + Math.Abs(c) * b;
            int x0 = Math.Max(Left, (int)Math.Floor(x - ex)), x1 = Math.Min(Right, (int)Math.Ceiling(x + ex)), y0 = Math.Max(Top, (int)Math.Floor(y - ey)), y1 = Math.Min(Bottom, (int)Math.Ceiling(y + ey));
            if (x0 >= x1 || y0 >= y1) return;
            int du = (int)(c * gu * 65536), dv = (int)(-n * gv * 65536), sw = s.W, lastU = sw - 1, lastV = s.H - 1;
            int[] from = s.P, d = P;
            for (int py = y0; py < y1; py++)
            {
                float fx = x0 + 0.5f - x, fy = py + 0.5f - y;
                int u = (int)(((fx * c + fy * n) * gu + s.X - 0.5f) * 65536), v = (int)(((-fx * n + fy * c) * gv + s.Y - 0.5f) * 65536), i = py * W + x0;
                for (int px = x0; px < x1; px++, i++, u += du, v += dv)
                {
                    int iu = u >> 16, iv = v >> 16;
                    if ((uint)iu >= (uint)lastU || (uint)iv >= (uint)lastV) continue;
                    int at = iv * sw + iu;
                    uint p = (uint)from[at], q = (uint)from[at + 1], r = (uint)from[at + sw], t = (uint)from[at + sw + 1];
                    if ((p | q | r | t) == 0) continue;
                    uint fu = (uint)(u >> 8) & 255, fv = (uint)(v >> 8) & 255, w3 = fu * fv >> 8, w1 = fu - w3, w2 = fv - w3, w0 = 256 - fu - fv + w3;
                    uint rb = ((p & 0xff00ff) * w0 + (q & 0xff00ff) * w1 + (r & 0xff00ff) * w2 + (t & 0xff00ff) * w3) >> 8 & 0xff00ff;
                    uint ag = ((p >> 8 & 0xff00ff) * w0 + (q >> 8 & 0xff00ff) * w1 + (r >> 8 & 0xff00ff) * w2 + (t >> 8 & 0xff00ff) * w3) >> 8 & 0xff00ff;
                    if (k < 256) { rb = rb * (uint)k >> 8 & 0xff00ff; ag = ag * (uint)k >> 8 & 0xff00ff; }
                    int over = only == 0xff00ff ? (int)(rb | ag << 8) : (int)((ag & only) << 8);
                    d[i] = light ? Add(d[i], over) : Mix(d[i], over);
                }
            }
        }

        // Puts the dial's rim on, turned, while the light keeps falling on it from the same side. Nothing is drawn within hole of its middle.
        public void Turned(Sprite s, float x, float y, double turn, int[] lamp, float gain, float hole)
        {
            float c = (float)Math.Cos(turn) * s.Grain, n = (float)Math.Sin(turn) * s.Grain, reach = Math.Max(s.X, s.Y) / s.Grain, side = 64 / (2 * reach * 1.329f);
            int x0 = Math.Max(0, (int)(x - reach)), x1 = Math.Min(W, (int)(x + reach) + 1), y0 = Math.Max(0, (int)(y - reach)), y1 = Math.Min(H, (int)(y + reach) + 1), sw = s.W, lastU = sw - 1, lastV = s.H - 1;
            int[] from = s.P;
            uint bright = (uint)(gain * 256);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                {
                    float fx = px + 0.5f - x, fy = py + 0.5f - y;
                    if (fx * fx + fy * fy < hole * hole) continue;
                    int u = (int)((fx * c + fy * n + s.X - 0.5f) * 256), v = (int)((-fx * n + fy * c + s.Y - 0.5f) * 256), iu = u >> 8, iv = v >> 8;
                    if ((uint)iu >= (uint)lastU || (uint)iv >= (uint)lastV) continue;
                    int at = iv * sw + iu;
                    uint p = (uint)from[at], q = (uint)from[at + 1], r = (uint)from[at + sw], t = (uint)from[at + sw + 1];
                    if ((p | q | r | t) == 0) continue;
                    uint fu = (uint)u & 255, fv = (uint)v & 255, w3 = fu * fv >> 8, w1 = fu - w3, w2 = fv - w3, w0 = 256 - fu - fv + w3;
                    uint rb = ((p & 0xff00ff) * w0 + (q & 0xff00ff) * w1 + (r & 0xff00ff) * w2 + (t & 0xff00ff) * w3) >> 8 & 0xff00ff;
                    uint ag = ((p >> 8 & 0xff00ff) * w0 + (q >> 8 & 0xff00ff) * w1 + (r >> 8 & 0xff00ff) * w2 + (t >> 8 & 0xff00ff) * w3) >> 8 & 0xff00ff;
                    int lit = (int)((fx * 0.4226f + fy * 0.9063f) * side) + 32;
                    lit = (lit < 0 ? 0 : lit > 63 ? 63 : lit) * 3;
                    uint alpha = ag >> 16, red = (rb >> 16) * (uint)lamp[lit] >> 8, green = (ag & 255) * (uint)lamp[lit + 1] >> 8, blue = (rb & 255) * (uint)lamp[lit + 2] >> 8;
                    red = red * bright >> 8; green = green * bright >> 8; blue = blue * bright >> 8;
                    if (red > alpha) red = alpha; if (green > alpha) green = alpha; if (blue > alpha) blue = alpha;
                    int over = (int)(alpha << 24 | red << 16 | green << 8 | blue), i = py * W + px;
                    P[i] = alpha == 255 ? over : Mix(P[i], over);
                }
        }

        // The light for that: from one colour on the lit side to another in the shade, for a rim that was drawn in the mean of the two.
        public static int[] Lamp(Color light, Color dark)
        {
            var lamp = new int[64 * 3];
            for (int i = 0; i < 64; i++)
                for (int c = 0; c < 3; c++)
                {
                    float a = c == 0 ? light.R : c == 1 ? light.G : light.B, b = c == 0 ? dark.R : c == 1 ? dark.G : dark.B;
                    lamp[i * 3 + c] = (int)(256 * (a + (b - a) * i / 63f) / Math.Max(1, (a + b) / 2));
                }
            return lamp;
        }

        // A soft round spot. hard: how much of its middle is solid, 0 to 1.
        public void Spot(float x, float y, float r, int colour, float shown, float hard = 0, bool light = true)
        {
            if (shown <= 0.004f || r <= 0.2f) return;
            int x0 = Math.Max(Left, (int)(x - r)), x1 = Math.Min(Right, (int)(x + r) + 2), y0 = Math.Max(Top, (int)(y - r)), y1 = Math.Min(Bottom, (int)(y + r) + 2);
            float one = 1 / (r * r), k = shown * 256, open = 1 / Math.Max(0.02f, 1 - hard);
            for (int py = y0; py < y1; py++)
            {
                float dy = py + 0.5f - y, yy = 1 - dy * dy * one;
                if (yy <= 0) continue;
                for (int px = x0, i = py * W + x0; px < x1; px++, i++)
                {
                    float dx = px + 0.5f - x, far = yy - dx * dx * one;
                    if (far <= 0) continue;
                    far *= open;
                    int a = far >= 1 ? (int)k : (int)(far * far * k);
                    if (a > 0) P[i] = light ? Add(P[i], Part(colour, a)) : Mix(P[i], Part(colour, a));
                }
            }
        }

        // One pixel of a line or a surface; part is how much of the pixel it covers.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dot(int at, int colour, float part)
        {
            int k = part >= 1 ? 256 : (int)(part * 256);
            if (k > 0) P[at] = Mix(P[at], Part(colour, k));
        }

        // The same with k in 256ths.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Lay(int at, int colour, int k) { if (k > 0) P[at] = Mix(P[at], Part(colour, k)); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Shine(int at, int colour, int k) { if (k > 0) P[at] = Add(P[at], Part(colour, k > 256 ? 256 : k)); }

        // A bar with round ends, standing up. y0 and y1 are the middles of its ends.
        public void Bar(float x, float y0, float y1, float r, int colour)
        {
            int left = Math.Max(0, (int)(x - r - 1)), right = Math.Min(W, (int)(x + r) + 2), top = Math.Max(0, (int)(y0 - r - 1)), bottom = Math.Min(H, (int)(y1 + r) + 2);
            for (int py = top; py < bottom; py++)
                for (int px = left; px < right; px++)
                {
                    float dx = px + 0.5f - x, y = py + 0.5f, dy = y < y0 ? y - y0 : y > y1 ? y - y1 : 0;
                    Dot(py * W + px, colour, r + 0.5f - (float)Math.Sqrt(dx * dx + dy * dy));
                }
        }
    }

    // A small picture that can be put anywhere.
    sealed class Sprite
    {
        public int W, H;
        public int[] P;
        public float X, Y, Grain; // its middle, and how many of its pixels make one on the screen

        // draw paints around 0, 0; left, top, right and bottom say how far it reaches from there. scale: pixels of the screen in one unit. soft: how blurred, in units.
        public static Sprite Make(float left, float top, float right, float bottom, float scale, float grain, Action<Graphics> draw, float soft = 0)
        {
            float k = scale * grain;
            int edge = 2 + (int)Math.Ceiling(soft * k * 2);
            var s = new Sprite { W = (int)Math.Ceiling((left + right) * k) + edge * 2, H = (int)Math.Ceiling((top + bottom) * k) + edge * 2, X = left * k + edge, Y = top * k + edge, Grain = grain };
            using (var b = new Bitmap(s.W * 2, s.H * 2, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    Painter.Smooth(g);
                    g.ScaleTransform(2, 2);
                    g.TranslateTransform(s.X, s.Y);
                    g.ScaleTransform(k, k);
                    draw(g);
                }
                var big = new int[b.Width * b.Height];
                BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                Marshal.Copy(d.Scan0, big, 0, big.Length);
                b.UnlockBits(d);
                s.P = new int[s.W * s.H];
                for (int y = 0; y < s.H; y++)
                    for (int x = 0; x < s.W; x++)
                    {
                        int at = (y * 2 * s.W + x) * 2;
                        uint p = (uint)big[at], q = (uint)big[at + 1], r = (uint)big[at + s.W * 2], t = (uint)big[at + s.W * 2 + 1];
                        s.P[y * s.W + x] = (int)(((p & 0xff00ff) + (q & 0xff00ff) + (r & 0xff00ff) + (t & 0xff00ff)) >> 2 & 0xff00ff | ((p >> 8 & 0xff00ff) + (q >> 8 & 0xff00ff) + (r >> 8 & 0xff00ff) + (t >> 8 & 0xff00ff)) << 6 & 0xff00ff00);
                    }
            }
            if (soft > 0) for (int pass = 0; pass < 2; pass++) s.Blur(Math.Max(1, (int)Math.Round(soft * k)));
            return s;
        }

        // The same shape on both sides of its middle.
        public static Sprite Make(float reach, float scale, float grain, Action<Graphics> draw, float soft = 0) { return Make(reach, reach, reach, reach, scale, grain, draw, soft); }

        // Crisper edges, for what lies still or turns slowly.
        public Sprite Sharpen(float much)
        {
            var next = (int[])P.Clone();
            for (int y = 2; y < H - 2; y++)
                for (int x = 2; x < W - 2; x++)
                {
                    int at = y * W + x, a = P[at] >> 24 & 255, all = a << 24;
                    if (a == 0) continue;
                    for (int shift = 0; shift < 24; shift += 8)
                    {
                        int c = P[at] >> shift & 255;
                        float around = ((P[at - 2] >> shift & 255) + (P[at + 2] >> shift & 255) + (P[at - 2 * W] >> shift & 255) + (P[at + 2 * W] >> shift & 255)) / 4f;
                        all |= (int)Math.Max(0, Math.Min(a, c + much * (c - around))) << shift;
                    }
                    next[at] = all;
                }
            P = next;
            return this;
        }

        void Blur(int r)
        {
            var next = new int[P.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                int n = pass == 0 ? W : H, rows = pass == 0 ? H : W, step = pass == 0 ? 1 : W, jump = pass == 0 ? W : 1, all = 2 * r + 1;
                for (int row = 0; row < rows; row++)
                    for (int shift = 0; shift < 32; shift += 8)
                    {
                        int sum = 0, at = row * jump;
                        for (int i = 0; i < Math.Min(r, n); i++) sum += P[at + i * step] >> shift & 255;
                        for (int i = 0; i < n; i++)
                        {
                            if (i + r < n) sum += P[at + (i + r) * step] >> shift & 255;
                            if (i - r - 1 >= 0) sum -= P[at + (i - r - 1) * step] >> shift & 255;
                            if (shift == 0) next[at + i * step] = 0;
                            next[at + i * step] |= sum / all << shift;
                        }
                    }
                int[] old = P; P = next; next = old;
            }
        }
    }

    // Shows a sheet as a whole window with soft edges, through one lasting piece of Windows' own memory, so that a picture costs no more than copying it.
    sealed class Pane : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct Spot { public int X, Y; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)] struct Header { public int Size, Width, Height; public short Planes, Bits; public int Packing, Bytes, PerX, PerY, Used, Important, Colour; }

        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr what);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr what);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref Header info, int usage, out IntPtr bits, IntPtr section, int offset);
        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref Spot at, ref Spot size, IntPtr from, ref Spot start, int key, ref Blend blend, int flags);

        IntPtr dc, image, before, bits;
        int w, h;

        public void Show(IntPtr window, Sheet s, Point at, byte alpha)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            try
            {
                if (image == IntPtr.Zero || w != s.W || h != s.H)
                {
                    Dispose();
                    var info = new Header { Size = 40, Width = s.W, Height = -s.H /* from the top down */, Planes = 1, Bits = 32 };
                    dc = CreateCompatibleDC(screen);
                    image = CreateDIBSection(screen, ref info, 0, out bits, IntPtr.Zero, 0);
                    if (image == IntPtr.Zero) { Dispose(); Native.Paint(window, s.Face, at, alpha); return; } // the slower way
                    before = SelectObject(dc, image);
                    w = s.W; h = s.H;
                }
                Marshal.Copy(s.P, 0, bits, s.P.Length);
                var pos = new Spot { X = at.X, Y = at.Y };
                var size = new Spot { X = w, Y = h };
                var start = new Spot();
                var blend = new Blend { Alpha = alpha, Format = 1 };
                UpdateLayeredWindow(window, screen, ref pos, ref size, dc, ref start, 0, ref blend, 2);
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }

        public void Dispose()
        {
            if (image != IntPtr.Zero) { SelectObject(dc, before); DeleteObject(image); }
            if (dc != IntPtr.Zero) DeleteDC(dc);
            dc = image = before = bits = IntPtr.Zero;
        }
    }
}
