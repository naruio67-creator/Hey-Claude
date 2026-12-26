// What moves on the bar in each theme: leaves, snow, embers, lightning. A picture depends only on the time,
// so nothing has to be remembered from one frame to the next.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ClaudeMeter
{
    enum Motion
    {
        Sparks, Gleam, Drops, Feathers, Snow, Code, Petals, Tracers,
        Forge, Parchment, Embers, GoldDust, Gauss, Scrap, Warp,
        Leaves, Lightning, Sea, Birds, Wisteria, Wisps, Hexes,
        Ribbon, RibbonByDay, Scenery
    }

    // What stays the same while the numbers change: the plate, and the metal and the dial's face that lie in front of the moving shapes.
    class Stage
    {
        public string Key;
        public Sheet Below, Metal;
        public int Users;
        public int[] EdgeFrom, EdgeAt; // the bright metal around the plate, column by column
        public byte[] EdgeShine;
        public byte[] Inside;          // where things may move, before the words are there
        static readonly List<Stage> kept = new List<Stage>();

        public void FindEdge(RectangleF plate, float s)
        {
            int left = Math.Max(0, (int)(plate.X * s)), right = Math.Min(Below.W, (int)(plate.Right * s) + 1), top = Math.Max(0, (int)(plate.Y * s)), bottom = Math.Min(Below.H, (int)(plate.Bottom * s) + 1);
            float deep = 5.4f * s;
            var at = new List<int>(); var shine = new List<byte>();
            EdgeFrom = new int[Below.W + 1];
            for (int x = 0; x < Below.W; x++)
            {
                EdgeFrom[x] = at.Count;
                if (x < left || x >= right) continue;
                for (int y = top; y < bottom; y++)
                {
                    if (y - top > deep && bottom - y > deep && right - x > deep) continue;
                    int c = Below.P[y * Below.W + x];
                    if ((uint)c >> 24 < 90) continue;
                    int light = ((c >> 16 & 255) * 3 + (c >> 8 & 255) * 5 + (c & 255) * 2) / 10;
                    if (light > 60) { at.Add(y * Below.W + x); shine.Add((byte)light); }
                }
            }
            EdgeFrom[Below.W] = at.Count;
            EdgeAt = at.ToArray();
            EdgeShine = shine.ToArray();
        }

        public static Stage Find(string key, Func<Stage> make)
        {
            Stage found = kept.Find(q => q.Key == key);
            if (found == null) { found = make(); found.Key = key; }
            kept.Remove(found);
            kept.Add(found); // the newest at the end
            found.Users++;
            for (int i = 0; i < kept.Count && kept.Count > 4; i++)
                if (kept[i].Users == 0) { kept[i].Below.Dispose(); kept[i].Metal.Dispose(); kept.RemoveAt(i--); }
            return found;
        }
    }

    // What a theme needs to move, made once for each size: its rim, its token and its shapes.
    class Props
    {
        public string Key;
        public Sprite Rim, Token;
        public Sprite[] Cast;
        public int[] Lamp;        // the light on a turning rim
        public byte[] Map;        // where frost grows first
        public Ring Ring;
        static readonly List<Props> kept = new List<Props>();

        public static Props Find(string key, Func<Props> make)
        {
            Props found = kept.Find(q => q.Key == key);
            if (found == null) { found = make(); found.Key = key; }
            kept.Remove(found);
            kept.Add(found);
            if (kept.Count > 6) kept.RemoveAt(0);
            return found;
        }
    }

    // The ring on the dial. The place and the angle of each of its pixels are known, so it can follow a number smoothly at no cost.
    class Ring
    {
        readonly int[] at, left, top;
        readonly float[] cover, turn; // turn: 0 to 1, from the top and around with the clock
        readonly float cx, cy, mid, half;
        readonly bool round;

        public Ring(int w, int h, float cx, float cy, float mid, float thick, bool round)
        {
            this.cx = cx; this.cy = cy; this.mid = mid; this.round = round; half = thick / 2;
            var a = new List<int>(); var l = new List<int>(); var t = new List<int>(); var c = new List<float>(); var o = new List<float>();
            for (int y = Math.Max(0, (int)(cy - mid - half - 1)); y < Math.Min(h, cy + mid + half + 1); y++)
                for (int x = Math.Max(0, (int)(cx - mid - half - 1)); x < Math.Min(w, cx + mid + half + 1); x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy, in0 = half + 0.5 - Math.Abs(Math.Sqrt(dx * dx + dy * dy) - mid);
                    if (in0 <= 0) continue;
                    double angle = Math.Atan2(dx, -dy) / (2 * Math.PI);
                    a.Add(y * w + x); l.Add(x); t.Add(y); c.Add((float)Math.Min(1, in0)); o.Add((float)(angle < 0 ? angle + 1 : angle));
                }
            at = a.ToArray(); left = l.ToArray(); top = t.ToArray(); cover = c.ToArray(); turn = o.ToArray();
        }

        // Where the emblem reaches over the ring, it stays in front of it.
        public void Behind(Bitmap emblem, int x, int y)
        {
            BitmapData d = emblem.LockBits(new Rectangle(0, 0, emblem.Width, emblem.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            var p = new int[emblem.Width * emblem.Height];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, p, 0, p.Length);
            emblem.UnlockBits(d);
            for (int i = 0; i < at.Length; i++)
            {
                int u = left[i] - x, v = top[i] - y;
                if (u >= 0 && v >= 0 && u < emblem.Width && v < emblem.Height) cover[i] *= 1 - ((uint)p[v * emblem.Width + u] >> 24) / 255f;
            }
        }

        public void Tip(Sheet s, float share, int colour, float strong) { s.Spot(cx + mid * (float)Math.Sin(share * 2 * Math.PI), cy - mid * (float)Math.Cos(share * 2 * Math.PI), half * 2.1f, colour, strong); }

        // glint: where on the ring a light passes, 0 to 1, or below 0 for none.
        public void Draw(Sheet s, float share, int colour, float glint, float strong)
        {
            if (share <= 0) return;
            float one = 1 / (2 * (float)Math.PI * mid), ex = cx + mid * (float)Math.Sin(share * 2 * Math.PI), ey = cy - mid * (float)Math.Cos(share * 2 * Math.PI);
            for (int i = 0; i < at.Length; i++)
            {
                float k = share >= 1 ? 1 : (share - turn[i]) / one + 0.5f;
                if (k > 1) k = 1;
                if (round && k < 1)
                {
                    float dx = left[i] + 0.5f - cx, dy = top[i] + 0.5f - cy + mid, fx = left[i] + 0.5f - ex, fy = top[i] + 0.5f - ey;
                    float near = Math.Min(dx * dx + dy * dy, fx * fx + fy * fy);
                    if (near < (half + 0.5f) * (half + 0.5f)) k = Math.Max(k, Math.Min(1, half + 0.5f - (float)Math.Sqrt(near)));
                }
                if (k <= 0) continue;
                s.Dot(at[i], colour, k * cover[i]);
                if (glint < 0) continue;
                float far = Math.Abs(turn[i] - glint);
                if (far > 0.5f) far = 1 - far;
                if (far < 0.09f) { far = 1 - far / 0.09f; s.Shine(at[i], -1, (int)(far * far * strong * k * cover[i] * 200)); }
            }
        }
    }

    // The bar in layers. The moving shapes go between them, behind the letters and the dial.
    class Scene : IDisposable
    {
        public Stage Stage;
        public Props Props;
        public Sheet Front;       // the words, the metal and the dial's face
        public byte[] Room;       // how much a moving thing may show at each pixel: nothing outside the plate, little behind the words
        public float Scale, Clear;
        public RectangleF Plate;
        public List<RectangleF> Glass = new List<RectangleF>();
        public Theme Theme;
        public double Left = -1;  // what the ring shows, 0 to 1
        public double Moved = -9; // when it last began to move
        public PointF Dial, Token; // their middles
        public float Reach;       // how large the dial is
        public bool Hangs;        // there is a token
        public List<Low> Lows = new List<Low>();
        Sheet paper;

        public class Low { public RectangleF Box; public Sprite Glow; } // a number that is almost used up

        public Size Size { get { return new Size(Front.W, Front.H); } }

        // time is in seconds; below 0 nothing moves. The picture is used again for the next one.
        public Sheet Paint(double time)
        {
            if (paper == null) paper = Sheet.Get(Front.W, Front.H);
            paper.Take(Stage.Below);
            Theme.Wear(delegate { Mover.Draw(paper, this, time); });
            return paper;
        }

        public Bitmap Render(double time) { return Paint(time).Copy(); }

        public void Dispose()
        {
            if (Front == null) return;
            if (paper != null) paper.Dispose();
            Front.Dispose();
            Stage.Users--;
            Front = paper = null;
        }
    }

    // Lets nothing jump: numbers run to their new value, the ring follows, and one theme melts into the next.
    class Flow : IDisposable
    {
        const double Run = 0.9, Melting = 0.7; // in seconds
        class Number { public double From, To, Now; public string Text; }
        readonly Dictionary<string, Number> numbers = new Dictionary<string, Number>();
        double since = -9, melt = -9;
        bool runs;
        Sheet old, wide;

        // The same view with the numbers as they look at this moment. still: they are there at once.
        public View At(View v, double time, bool still)
        {
            if (v.Report == null) { numbers.Clear(); runs = false; return v; }
            v.Shown = new Dictionary<string, double>();
            v.Moved = since;
            bool news = false;
            foreach (Limit l in v.Report.Limits)
            {
                string key = l.Kind + l.Name;
                Number n;
                if (!numbers.TryGetValue(key, out n)) numbers[key] = n = new Number { From = l.Used, To = l.Used, Now = l.Used };
                if (Math.Abs(n.To - l.Used) > 0.001) { n.From = n.Now; n.To = l.Used; news = true; }
                if (still) n.From = n.Now = n.To;
            }
            if (news) v.Moved = since = time;
            runs = !still && time - since < Run;
            Move(time);
            foreach (Limit l in v.Report.Limits) v.Shown[l.Kind + l.Name] = numbers[l.Kind + l.Name].Now;
            return v;
        }

        // Brings the numbers to where they are now. True when one of them reads differently, so that the letters have to be drawn again.
        bool Move(double time)
        {
            double k = Math.Max(0, Math.Min(1, (time - since) / Run));
            k = 1 - (1 - k) * (1 - k) * (1 - k); // quick at first, then slower
            bool other = false;
            foreach (Number n in numbers.Values)
            {
                n.Now = k >= 1 ? n.To : n.From + (n.To - n.From) * k;
                string text = Math.Ceiling(n.Now - 1e-9).ToString();
                if (text != n.Text) other = n.Text != null;
                n.Text = text;
            }
            return other;
        }

        // Before every picture. True: build the scene again, because a number changed.
        public bool Step(Scene scene, double time)
        {
            if (!runs) return false;
            if (time - since >= Run) { runs = false; Move(time); return true; }
            if (Move(time)) return true;
            Number week = null;
            foreach (KeyValuePair<string, Number> n in numbers) if (n.Key.StartsWith("weekly_all")) week = n.Value;
            if (week != null && scene.Left >= 0) scene.Left = 1 - week.Now / 100;
            return false;
        }

        // Something moves on its own account, so the next picture should not wait long.
        public bool Busy { get { return runs || old != null; } }

        // The theme changes: its last picture stays for a moment and melts into the new one.
        public void Leave(Scene scene, double time)
        {
            if (old != null) old.Dispose();
            Sheet last = scene.Paint(time);
            old = Sheet.Get(last.W, last.H);
            old.Take(last);
            melt = time;
        }

        public void Stop() { if (old != null) old.Dispose(); old = null; }

        // The picture for now. While two themes melt it can be wider than the scene; their right edges stay together.
        public Sheet Paint(Scene scene, double time)
        {
            Sheet now = scene.Paint(time);
            if (old == null) return now;
            float k = (float)((time - melt) / Melting);
            if (time < 0 || k >= 1 || k < 0 || old.H != now.H) { Stop(); return now; }
            k = 1 - k * k * (3 - 2 * k);
            if (old.W <= now.W) { now.Melt(old, k); return now; }
            if (wide == null || wide.W != old.W || wide.H != old.H) { if (wide != null) wide.Dispose(); wide = Sheet.Get(old.W, old.H); }
            Array.Clear(wide.P, 0, wide.P.Length);
            for (int y = 0; y < now.H; y++) Array.Copy(now.P, y * now.W, wide.P, y * wide.W + wide.W - now.W, now.W);
            wide.Melt(old, k);
            return wide;
        }

        public void Dispose() { Stop(); if (wide != null) wide.Dispose(); wide = null; }
    }

    static partial class Mover
    {
        // How loud the owner or Claude is right now, 0 to 1. The app sets it about ten times a second, the ribbon follows it softly.
        public static volatile float Level;
        static float loud, force;                            // smoothed twice, so that ten values a second look like one flow
        static readonly float[] past = new float[128];       // the last second and a half, so that the sound runs outwards from the dial
        static int head;
        static double rest, flow, still = 9; // still: seconds without any sound
        static bool hush { get { return still > 1.7; } }

        // To be called before every picture, with the seconds since the last one.
        public static void Listen(double seconds)
        {
            float s = (float)Math.Max(0, Math.Min(0.1, seconds)), now = Math.Max(0, Math.Min(1, Level)), was = force;
            loud += (now - loud) * (1 - (float)Math.Exp(-s / (now > loud ? 0.04 : 0.14)));
            force += (loud - force) * (1 - (float)Math.Exp(-s / (loud > force ? 0.04 : 0.18)));
            if (force < 0.002f && now <= 0) force = loud = 0;
            still = force > 0 ? 0 : still + s;
            flow = (flow + s * 1.9 * force) % 1e4;
            rest += s * 80;
            int n = (int)rest;
            rest -= n;
            for (int i = 1; i <= n; i++) { head = head + 1 & 127; past[head] = was + (force - was) * i / n; }
        }

        // The voice is heard, so the ribbon wants more pictures.
        public static bool Loud { get { return force > 0.01f || Level > 0.02f; } }

        static float Ago(float seconds)
        {
            float i = Math.Min(125, seconds * 80);
            int n = (int)i;
            return past[head - n & 127] * (1 - i + n) + past[head - n - 1 & 127] * (i - n);
        }

        // ---- one picture. These hold while it is made.
        static Sheet sheet;
        static Scene scene;
        static float k;          // pixels in one unit
        static RectangleF r;     // where things move, in pixels
        static byte[] room;
        static Sprite[] cast;    // this theme's shapes

        public static void Draw(Sheet on, Scene what, double time)
        {
            Theme now = Theme.Now;
            Props p = what.Props;
            sheet = on; scene = what; k = what.Scale; room = what.Room; cast = p.Cast;
            r = new RectangleF((what.Plate.X + 3) * k, (what.Plate.Y + 3) * k, (what.Plate.Width - 6) * k, (what.Plate.Height - 6) * k);
            double t = Math.Max(0, time);
            float cx = what.Dial.X * k, cy = what.Dial.Y * k, reach = what.Reach * k;
            bool moves = time >= 0;
            if (now.Fresh)
            {
                if (moves)
                {
                    sheet.Within((int)r.X - 1, (int)r.Y - 1, (int)r.Right + 2, (int)r.Bottom + 2);
                    Scenery(now.Scene, t);
                    if (force > 0.01f) sheet.Spot(cx, cy, reach * (1.5f + 0.9f * force), now.Day ? Sheet.Pre(now.Arc) : Tone(now.Arc.R, now.Arc.G, now.Arc.B), 0.6f * force, 0, !now.Day); // somebody talks
                    sheet.Keep(what.Stage.Below, room);
                    sheet.Within(0, 0, sheet.W, sheet.H);
                }
            }
            else if (now.Clean) Voice(t);
            else if (moves)
            {
                sheet.Within((int)r.X - 1, (int)r.Y - 1, (int)r.Right + 2, (int)r.Bottom + 2);
                if (!string.IsNullOrEmpty(now.Scene)) Scenery(now.Scene, t);
                Play(now, t);
                sheet.Keep(what.Stage.Below, room);
                sheet.Within(0, 0, sheet.W, sheet.H);
                Trims(now, t);
            }
            if (p.Rim != null) sheet.Turned(p.Rim, cx, cy, moves ? Angle(now.Rim, t) : 0, p.Lamp, moves ? Gleam(now.Rim, t) : 1, reach * 0.78f);
            sheet.Over(what.Front);
            foreach (Scene.Low low in what.Lows) // a number that is almost used up glows and fades, slowly
                if (moves) sheet.Stamp(low.Glow, (low.Box.X + low.Box.Width / 2) * k, (low.Box.Y + low.Box.Height / 2) * k, 0, 1, 1, 0.42f + 0.42f * Sin(t * 2.7), !now.Clean || now.PlateTop.R < 128);
            // The ring glints now and then, and whenever it moves.
            float glint = -1, since = (float)(t - what.Moved);
            if (since < 0 || since >= Glint) since = (float)(t % Every(now));
            if (moves && since < Glint) glint = Soft(since / Glint);
            p.Ring.Draw(sheet, (float)Math.Max(0, Math.Min(1, what.Left)), Sheet.Pre(now.Arc), glint, now.Clean ? 0.35f : 0.8f);
            if (moves && !now.Clean && what.Left > 0.02 && what.Left < 0.99) p.Ring.Tip(sheet, (float)what.Left, Sheet.Pre(Painter.Blend(now.Arc, Color.White, 0.55f)), 0.42f + 0.16f * Sin(t * 1.9)); // its end glows
            if (now.Clean && !now.Fresh) Mark(cx, cy, reach);
            else if (moves && !now.Clean) Rims(now, t);
            if (what.Hangs && p.Token == null) p.Token = Sprite.Make(15, 15, 15, 40, k, 2, g => Forge.DrawToken(g, 0, 0)).Sharpen(k < 1.6f ? 0.7f : 0.4f);
            if (what.Hangs) sheet.Stamp(p.Token, what.Token.X * k, what.Token.Y * k, moves ? Swing(now, t) : 0, 1, 1, 1);
        }

        // How long to wait for the next picture, in milliseconds. Windows itself waits in steps of 15.6.
        public static int Pause(Scene scene, double t)
        {
            if (!scene.Theme.Clean) return Quick(scene.Theme.Motion, t) || !string.IsNullOrEmpty(scene.Theme.Scene) && Swift(scene.Theme.Scene, t) ? 15 : 31;
            if (Loud) return 15;
            if (scene.Theme.Fresh) return Swift(scene.Theme.Scene, t) ? 15 : 31;
            return scene.Lows.Count > 0 ? 46 : t % Every(scene.Theme) < Glint + 0.1 ? 31 : 93; // at rest the ribbon is so slow that a few pictures are enough
        }

        // Something flies, strikes or rushes past: that needs twice as many pictures. The times are those of the shapes further down.
        static bool Quick(Motion motion, double t)
        {
            switch (motion)
            {
                case Motion.Tracers: return t % 2.9 < 1.9 || t % 4.25 < 1.9 || t % 5.6 < 1.9;
                case Motion.Forge: return t % 3.1 < 1.6 || (t + 1.1) % 4.7 < 1.6;
                case Motion.Lightning: return t % 2.3 < 0.55 || t % 3.4 < 0.55 || t % 4.5 < 0.55;
                case Motion.Scrap: return true;
                case Motion.Hexes: return t % 3.6 < 1.5 || t % 4.9 < 1.5;
                case Motion.Wisteria: return t % 7.5 < 5.2 || (t + 4.1) % 7.5 < 5.2;
                case Motion.Leaves: return Gust(t) > 1.1f;
            }
            return false;
        }

        const float Glint = 1.6f; // seconds the light on the ring takes
        static float Every(Theme theme) { return theme.Clean ? 14 : 8.5f; }

        // ---- Hey Claude: the app's own ribbon of sound

        // For each of its four strands: where it runs, how much later than the one above, how high it swings, how strong and how thick it is.
        static readonly float[] height = { -0.27f, -0.09f, 0.09f, 0.27f }, late = { -0.75f, -0.25f, 0.25f, 0.75f }, swing = { 0.8f, 1, 0.95f, 0.75f }, strength = { 0.42f, 0.9f, 0.7f, 0.38f }, thick = { 1.1f, 1.6f, 1.4f, 1 };
        static readonly float[][] knots = { new float[1200], new float[1200], new float[1200], new float[1200] };
        static readonly float[] power = new float[1200], heard = new float[1200];
        static readonly int[] tint = new int[257], place = new int[4], drop = new int[4], reach = new int[4], flat = new int[4];
        static int[] cover = new int[128];
        static int plateNow, waveNow;

        // They are one and the same wave, each a little later than the one above it. So they flow side by side and never become a tangle.
        static void Voice(double t)
        {
            float half = r.Height / 2, mid = r.Y + half, from = scene.Dial.X * k, length = r.Right - from, step = Math.Max(length / 1100, hush ? 5 : 2.5f), all = scene.Plate.Height < 40 ? 180 : 256; // fainter on the small plate, where the numbers fill it
            double clock = t * 0.22 + flow;
            int n = (int)(length / step) + 1, w = sheet.W, h = sheet.H;
            for (int j = 0; j <= n; j++)
            {
                float x = j * step, u = Math.Min(1, x / length), wide = (float)Math.Sqrt(Math.Max(0, 1 - u * u * u)), e = hush ? 0 : Ago(x / k / 900) * (1 - 0.3f * u);
                double a = x / half * 2 * Math.PI;
                heard[j] = e;
                power[j] = all * Math.Min(1, Math.Min(u * 14, (1 - u) * 5)) * (0.34f + 0.60f * e);
                for (int i = 0; i < 4; i++)
                    knots[i][j] = mid + half * (height[i] * (0.5f + 0.5f * wide) + wide * (0.20f * Sin(a / 6.6 - clock * 0.9 + late[i] * 1.5 + 1) + 0.05f * Sin(a / 3.1 + clock * 0.6 + late[i])
                        + (e > 0.004f ? e * swing[i] * (0.46f * Sin(a / 2.6 - clock * 2.6 + late[i]) + 0.15f * Sin(a / 1.35 - clock * 3.7 + late[i] * 1.5 + 2)) : 0)));
            }
            // The plate has one colour, so what a pixel becomes only depends on how much of the ribbon covers it.
            int plate = sheet.P[Math.Max(0, Math.Min(sheet.P.Length - 1, (int)mid * w + (int)(r.X + r.Width * 0.6f)))], wave = Theme.Now.Wave.ToArgb();
            if (plate != plateNow || wave != waveNow) { plateNow = plate; waveNow = wave; for (int i = 0; i <= 256; i++) tint[i] = Sheet.Blend(plate, wave, i); }
            if (cover.Length < h) cover = new int[h];
            // From point to point in straight steps. All in whole numbers: 256 stands for one pixel, and for all of the colour.
            for (int j = 0; j < n; j++)
            {
                float xa = from + j * step;
                int px = Math.Max(0, (int)Math.Ceiling(xa - 0.5f)), last = Math.Min(Math.Min(w, (int)r.Right), (int)Math.Ceiling(xa + step - 0.5f)), strong = (int)((power[j] + power[j + 1]) / 2);
                if (strong < 3) continue;
                for (int i = 0; i < 4; i++)
                {
                    float slope = (knots[i][j + 1] - knots[i][j]) / step, lean = (float)Math.Sqrt(1 + slope * slope);
                    place[i] = (int)((knots[i][j] + (px + 0.5f - xa) * slope) * 65536);
                    drop[i] = (int)(slope * 65536);
                    flat[i] = (int)(256 / lean);
                    reach[i] = (int)((thick[i] * k * (1 + 0.25f * heard[j]) / 2 + 0.5f) * 256);
                }
                int body = strong * 51 >> 8, most = 256;
                for (int i = 0; i < 4; i++) most = Math.Max(most, reach[i] * 256 / flat[i] + 256);
                for (; px < last; px++)
                {
                    int top = place[0], bottom = place[0];
                    for (int i = 1; i < 4; i++) { int at = place[i]; if (at < top) top = at; if (at > bottom) bottom = at; }
                    int over = place[0] >> 8, under = place[3] >> 8;
                    if (over > under) { int swap = over; over = under; under = swap; }
                    top = (top >> 8) - most >> 8; bottom = (bottom >> 8) + most >> 8;
                    if (top < 0) top = 0;
                    if (bottom > h) bottom = h;
                    for (int py = top; py < bottom; py++) // the see-through body between the first strand and the last
                    {
                        int low = (py << 8) - over, high = under - (py << 8), part = low < 0 ? low + 256 : high < 256 ? high : 256;
                        cover[py] = part <= 0 ? 0 : body * part >> 8;
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        int at = place[i] >> 8, much = reach[i], slack = flat[i], far = much * 256 / slack, full = (int)(strength[i] * strong), py = at - far >> 8, to = at + far >> 8;
                        if (py < top) py = top;
                        if (to >= bottom) to = bottom - 1;
                        for (; py <= to; py++)
                        {
                            int off = (py << 8) + 128 - at, part = much - ((off < 0 ? -off : off) * slack >> 8);
                            if (part > 0) cover[py] += part >= 256 ? full : part * full >> 8;
                        }
                        place[i] += drop[i];
                    }
                    for (int py = top, spot = top * w + px; py < bottom; py++, spot += w)
                    {
                        int much = cover[py] * room[spot] >> 8;
                        if (much > 0) sheet.P[spot] = tint[much > 256 ? 256 : much];
                    }
                }
            }
        }

        // The app's mark: two tall bars with a short one between them. They rise with the voice, like the ones in the app.
        static void Mark(float cx, float cy, float reach)
        {
            float wide = reach * 1.5f, thick = Math.Max(2, (float)Math.Round(wide * 0.105f)), gap = Math.Max(1, (float)Math.Round(wide * 0.075f)), loudly = 0.83f * (float)Math.Pow(force, 0.75);
            float left = (float)Math.Round(cx - thick * 1.5f - gap);
            for (int i = 0; i < 3; i++)
            {
                float tall = wide * (i == 1 ? 0.21f + loudly * 0.28f : 0.44f + loudly * 0.14f) / 2;
                if (force <= 0) tall = (float)Math.Round(tall * 2) / 2;
                sheet.Bar(left + thick / 2 + i * (thick + gap), cy - tall + thick / 2, cy + tall - thick / 2, thick / 2, Sheet.Pre(Theme.Now.Mark));
            }
        }

        // ---- small helpers

        // A number from 0 to 1 that is always the same for the same i and k.
        static float Luck(int i, int n)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + n * 668265263 + 97);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static Color Ink(int a, int r, int g, int b) { return Color.FromArgb(Math.Max(0, Math.Min(255, a)), r, g, b); }
        static int Solid(int r, int g, int b) { return -1 << 24 | r << 16 | g << 8 | b; }                                   // a colour that covers
        static int Tone(int r, int g, int b) { return Math.Max(r, Math.Max(g, b)) << 24 | r << 16 | g << 8 | b; }              // one that shines: no more solid than it is bright, for a plate that is see-through
        static float Sin(double a) { return (float)Math.Sin(a); }
        static float Soft(float x) { return x <= 0 ? 0 : x >= 1 ? 1 : x * x * (3 - 2 * x); }

        // Wanders softly between 0 and 1.
        static float Noise(double x, int seed)
        {
            double at = Math.Floor(x);
            int i = (int)((long)at & 0xffffff);
            float f = Soft((float)(x - at)), a = Luck(i, seed);
            return a + (Luck(i + 1 & 0xffffff, seed) - a) * f;
        }

        // The light of a candle: mostly steady, with small shivers and now and then a dip.
        static float Candle(double t, int seed) { float dip = Noise(t * 1.3, seed + 1); return 0.78f + 0.22f * Noise(t * 7, seed) - (dip > 0.8f ? (dip - 0.8f) * 1.6f : 0); }

        // Time as the wind feels it: it blows in gusts, but never backwards.
        static double Wind(double t) { return t + 1.5 * Math.Sin(t * 0.31) + 0.8 * Math.Sin(t * 0.53 + 2); }
        static float Gust(double t) { return 1 + 0.465f * (float)Math.Cos(t * 0.31) + 0.424f * (float)Math.Cos(t * 0.53 + 2); }

        // Where things cross the bar: along its upper and lower edge rather than through the words.
        static float Lane(float luck) { return luck < 0.5f ? luck * 0.66f : 1 - (1 - luck) * 0.66f; }

        // ---- the rim, the token and the metal edge

        public static bool Turns(Rim rim)
        {
            return rim == Rim.Cog || rim == Rim.HeavyCog || rim == Rim.Bastion || rim == Rim.Chain || rim == Rim.Sunburst || rim == Rim.Glyphs || rim == Rim.Arrows || rim == Rim.Blades
                || rim == Rim.ShipWheel || rim == Rim.Beads || rim == Rim.Segments || rim == Rim.Halo || rim == Rim.Flames || rim == Rim.Aura || rim == Rim.Scrap;
        }

        static double Angle(Rim rim, double t)
        {
            double one = Math.PI / 180;
            switch (rim)
            {
                case Rim.Cog: return t * 2.6 * one;
                case Rim.HeavyCog: return Step(t, 1.8, 0.45f, 0.10f) * 9 * one;       // like the wheel of a clock
                case Rim.Bastion: return t * 1.8 * one;
                case Rim.Chain: return Step(t, 5.2, 1.7f, 0) * 45 * one;              // pulled on, link by link
                case Rim.Sunburst: return t * 2.4 * one;
                case Rim.Halo: return t * 1.5 * one;
                case Rim.Glyphs: return -t * 5 * one;
                case Rim.Arrows: return -t * 2.6 * one;
                case Rim.Blades: return Wind(t) * 26 * one;                           // the wind turns it
                case Rim.ShipWheel: return (24 * Sin(t * 0.42) + 9 * Sin(t * 0.93 + 1)) * one;
                case Rim.Beads: return t * 3.4 * one;
                case Rim.Segments: return (Step(t, 6.4, 1.3f, 0.04f) * 60 - Step(t + 3.2, 6.4, 0.8f, 0.04f) * 20) * one;
                case Rim.Flames: return (5 * Noise(t * 1.7, 3) + 2 * Noise(t * 5, 4) - 3) * one;
                case Rim.Aura: return (6 * Noise(t * 3, 5) + 3 * Noise(t * 9, 6) - 4) * one;
                case Rim.Scrap: return 2.4 * one * Rattle(t);
            }
            return 0;
        }

        // Rests, then moves on by one: every so many seconds, quick seconds long, and a little too far at first.
        static double Step(double t, double every, float quick, float over)
        {
            double n = Math.Floor(t / every);
            float at = (float)(t - n * every) / quick;
            if (at >= 1) return n + 1;
            float e = Soft(at);
            return n + e + over * Sin(at * Math.PI) * at * 2;
        }

        // An engine that coughs now and then: -1 to 1.
        static float Rattle(double t) { float on = Math.Max(0, Noise(t * 0.45, 31) - 0.62f) * 2.6f; return on * Sin(t * 47) * (0.6f + 0.4f * Sin(t * 13)); }

        // How bright the rim is.
        static float Gleam(Rim rim, double t)
        {
            switch (rim)
            {
                case Rim.Flames: return 0.92f + 0.40f * Noise(t * 4.5, 7);
                case Rim.Aura: return 0.95f + 0.35f * Noise(t * 6, 8);
                case Rim.Glyphs: return 1 + 0.18f * Sin(t * 1.6);
                case Rim.Halo: return 0.94f + 0.20f * Candle(t, 9);
                case Rim.Arrows: return 0.94f + 0.22f * Noise(t * 1.4, 10);
            }
            return 1;
        }

        // The token swings a little on its cord. Wind and engines make it swing more.
        static double Swing(Theme now, double t)
        {
            float a = 2.6f * Sin(t * 1.25) + 1.1f * Sin(t * 2.05 + 1);
            if (now.Motion == Motion.Leaves || now.Motion == Motion.Petals || now.Motion == Motion.Snow) a = a * 0.7f + 3.6f * (Gust(t) - 1) + 1.5f * Sin(t * 2.7);
            else if (now.Motion == Motion.Sea) a = 5 * Sin(t * 0.8) + 1.4f * Sin(t * 1.9);
            else if (now.Motion == Motion.Scrap) a = a * 0.6f + 3 * Rattle(t);
            return a * Math.PI / 180;
        }

        // Light that runs along the metal edge of the plate.
        static void Trims(Theme now, double t)
        {
            int warm = Sheet.Pre(Painter.Blend(now.TrimLight, Color.White, 0.45f));
            switch (now.Motion)
            {
                case Motion.Gleam: case Motion.GoldDust: Runs(t, 5.5, 2.6f, 120, warm, 1.0f); break;
                case Motion.Gauss: Runs(t, 3.6, 2.2f, 70, Sheet.Pre(now.Good), 1.2f); break;
                case Motion.Lightning: Runs(t, 4.2, 0.9f, 110, warm, 1.0f); break;
                case Motion.Warp: Runs(t, 7, 3.4f, 90, Tone(255, 90, 30), 1.1f); break;
                case Motion.Embers: Runs(t, 6, 3, 100, Tone(255, 150, 60), 0.9f); break;
                case Motion.Wisps: Runs(t, 6.5, 2.4f, 90, Tone(150, 150, 255), 1.0f); break;
                case Motion.Hexes: Runs(t, 3.2, 1.8f, 70, Sheet.Pre(now.Good), 1.0f); break;
                default: Runs(t, 8.5, 2.8f, 90, warm, 0.85f); break;
            }
        }

        // every: seconds from one light to the next. takes: seconds to cross the bar. wide: in units.
        static void Runs(double t, double every, float takes, float wide, int colour, float strong)
        {
            float at = (float)(t % every) / takes;
            if (at >= 1) return;
            wide *= k;
            at = at * (1.4f - 0.4f * at) ; // quick at first, then slower
            float x = r.X - wide + at * (r.Width + 2 * wide);
            Stage s = scene.Stage;
            if (s.EdgeFrom == null) return;
            for (int px = Math.Max(0, (int)(x - wide)), to = Math.Min(sheet.W, (int)(x + wide)); px < to; px++)
            {
                float bell = 1 - Math.Abs(px - x) / wide;
                if (bell <= 0) continue;
                int much = (int)(bell * bell * strong * 256);
                for (int i = s.EdgeFrom[px]; i < s.EdgeFrom[px + 1]; i++) sheet.Shine(s.EdgeAt[i], colour, much * s.EdgeShine[i] >> 8);
            }
        }

        // ---- things that several themes share

        // A point of light with a soft edge.
        static void Mote(float x, float y, float size, int colour, int core, float shown)
        {
            sheet.Spot(x, y, size * 3, colour, 0.42f * shown);
            sheet.Spot(x, y, size, core, shown, 0.35f);
        }

        // Soft light on the plate, for example around a flame. Sizes in units, the place in shares of the plate.
        static void Glow(float x, float y, float size, int colour, float shown) { sheet.Spot(r.X + x * r.Width, r.Y + y * r.Height, size * k, colour, shown * Veil); }
        static float Veil { get { return 1 - 0.65f * scene.Clear; } } // large lights grow fainter as the plate does

        // Points of light that rise (speed above 0) or sink, far ones small and slow, near ones large and quick. heat: they cool down on their way.
        static void Motes(double t, float gap, float speed, float slant, float size, int colour, int core, float twinkle, bool heat = false)
        {
            int n = Math.Max(4, (int)(r.Width / k / gap));
            float path = r.Height + 16 * k;
            for (int i = 0; i < n; i++)
            {
                float near = (i + 0.5f) / n;
                double way = Luck(i, 1) + t * Math.Abs(speed) * k * (0.45 + 1.0 * near) / path;
                double lap = Math.Floor(way);
                int turn = (int)((long)lap & 0xffff);
                float up = (float)(way - lap), shown = Soft(up * 5) * Soft((1 - up) * 2.6f) * (0.40f + 0.60f * near);
                float x = r.X + r.Width * Luck(i * 7 + turn, 50) + (Sin(t * (0.7 + Luck(i, 3)) + i) * 4 + slant * (up - 0.5f) + 3 * Sin(t * 1.9 + i * 1.7)) * k;
                float y = speed > 0 ? r.Bottom + 8 * k - up * path : r.Y - 8 * k + up * path;
                if (twinkle > 0) shown *= 1 - twinkle * Noise(t * (3 + 4 * Luck(i, 6)), i + 60);
                float big = size * k * (0.55f + 0.75f * near) * (heat ? 1.15f - 0.5f * up : 1);
                Mote(x, y, big, heat && up > 0.55f ? Tone(226, 70, 20) : colour, heat && up > 0.7f ? Tone(255, 150, 70) : core, shown);
            }
        }

        // Things carried along by the wind. They tumble, and far ones are small, pale and slow.
        static void Blow(double t, float gap, float speed, float fall, float spin, float tumble, float shown)
        {
            int n = Math.Max(4, (int)(r.Width / k / gap)), kinds = cast.Length / 2;
            float length = r.Width + 60 * k;
            double wind = Wind(t);
            for (int i = 0; i < n; i++)
            {
                float near = (i + 0.5f) / n;
                double way = Luck(i, 1) + wind * speed * k * (0.55 + 0.85 * near + 0.25 * Luck(i, 2)) / length, lap = Math.Floor(way);
                int turn = (int)((long)lap & 0xffff);
                float along = (float)(way - lap), sway = Sin(t * (0.8 + 0.7 * Luck(i, 3)) + i * 2.1);
                float x = r.X - 30 * k + along * length, y = r.Y + r.Height * Lane(Luck(i, 100 + turn)) + (sway * 4.5f + (along - 0.5f) * fall * (Luck(i, 9) - 0.2f)) * k;
                double roll = t * tumble * (0.7 + 0.6 * Luck(i, 6)) + i * 1.3;
                float flat = (float)Math.Cos(roll), big = 0.62f + 0.62f * near;
                if (Math.Abs(flat) < 0.28f) flat = flat < 0 ? -0.28f : 0.28f;
                int which = i % kinds + (near < 0.38f ? kinds : 0);
                if (near > 0.5f) sheet.Shadow(cast[i % kinds + kinds], x + 1.6f * k * big, y + 2.6f * k * big, Luck(i, 4) * 6.28 + t * spin * (Luck(i, 5) - 0.35) + sway * 0.5, big, big * flat, 0.34f * shown);
                sheet.Stamp(cast[which], x, y, Luck(i, 4) * 6.28 + t * spin * (Luck(i, 5) - 0.35) + sway * 0.5, big, big * flat, shown * (0.62f + 0.38f * near) * (flat < 0 ? 0.85f : 1));
            }
        }

        // A band of light that crosses the plate, then waits. Positions in units.
        static void Sweep(double t, double every, float takes, float wide, int colour, float strong)
        {
            float at = (float)(t % every) / takes;
            if (at >= 1) return;
            wide *= k;
            strong *= Veil;
            float lean = r.Height * 0.5f, x = r.X - wide - lean + Soft(at) * (r.Width + 2 * (wide + lean));
            for (int y = (int)r.Y, bottom = Math.Min(sheet.H, (int)r.Bottom + 1); y < bottom; y++)
            {
                float mid = x + lean * (0.5f - (y - r.Y) / r.Height);
                for (int px = Math.Max(0, (int)(mid - wide)), to = Math.Min(sheet.W, (int)(mid + wide)), i = y * sheet.W + px; px < to; px++, i++)
                {
                    if (room[i] == 0) continue;
                    float bell = 1 - Math.Abs(px - mid) / wide;
                    sheet.Shine(i, colour, (int)(bell * bell * (3 - 2 * bell) * strong * 256));
                }
            }
        }

        // Fire or light that stands on the lower edge, its height wandering along the bar.
        static void Fire(double t, float high, float rough, float speed, int colour, float strong, int seed, bool light = true)
        {
            int bottom = Math.Min(sheet.H, (int)r.Bottom + 1);
            strong *= Veil;
            float step = 5 * k;
            for (float from = r.X; from < r.Right; from += step)
            {
                float a = Flame(from, t, rough, speed, seed) * high * k, b = Flame(from + step, t, rough, speed, seed) * high * k;
                for (int px = (int)from, to = Math.Min(sheet.W, (int)(from + step)); px < to; px++)
                {
                    float h = a + (b - a) * (px - from) / step;
                    if (h < 1) continue;
                    for (int y = Math.Max(0, (int)(r.Bottom - h)); y < bottom; y++)
                    {
                        float deep = 1 - (r.Bottom - y) / h;
                        if (light) sheet.Shine(y * sheet.W + px, colour, (int)(deep * deep * strong * 256)); else sheet.Lay(y * sheet.W + px, colour, (int)(deep * deep * strong * 256));
                    }
                }
            }
        }

        static float Flame(float x, double t, float rough, float speed, int seed)
        {
            double u = x / k / rough;
            return 0.25f + 0.75f * Noise(u - t * speed * 0.35, seed) * (0.45f + 0.55f * Noise(u * 2.3 + t * speed, seed + 1));
        }

        // Smoke, mist or steam: large soft clouds that drift.
        static void Mist(double t, float gap, float speed, float size, int colour, float strong, int seed)
        {
            int n = Math.Max(3, (int)(r.Width / k / gap));
            float length = r.Width + 4 * size * k;
            for (int i = 0; i < n; i++)
            {
                double way = Luck(i, seed) + t * speed * k * (0.6 + 0.8 * Luck(i, seed + 1)) / length;
                float along = (float)(way - Math.Floor(way)), big = size * k * (0.7f + 0.6f * Luck(i, seed + 2));
                sheet.Spot(r.X - 2 * size * k + along * length, r.Y + r.Height * (0.1f + 0.8f * Luck(i, seed + 3)) + 3 * k * Sin(t * 0.3 + i), big, colour, strong * Veil * (0.6f + 0.4f * Sin(t * 0.21 + i * 2.4)), 0, false);
            }
        }

        // A line with soft ends, from one point to another.
        static void Line(float x0, float y0, float x1, float y1, float thick, int colour, float shown, bool light = true)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.5f || shown <= 0) return;
            float reach = thick / 2 + 0.5f, ux = dx / length, uy = dy / length;
            bool steep = Math.Abs(dy) > Math.Abs(dx);
            // Walks along the longer side and covers the few pixels across it.
            float from = steep ? Math.Min(y0, y1) : Math.Min(x0, x1), to = steep ? Math.Max(y0, y1) : Math.Max(x0, x1), across = reach / Math.Max(0.1f, Math.Abs(steep ? uy : ux));
            int w = sheet.W, first = steep ? sheet.Top : sheet.Left, last = (steep ? sheet.Bottom : sheet.Right) - 1, least = steep ? sheet.Left : sheet.Top, most = (steep ? sheet.Right : sheet.Bottom) - 1;
            for (int a = Math.Max(first, (int)(from - reach)); a <= Math.Min(last, (int)(to + reach)); a++)
            {
                float mid = steep ? x0 + (a + 0.5f - y0) * dx / dy : y0 + (a + 0.5f - x0) * dy / dx;
                for (int b = Math.Max(least, (int)(mid - across)); b <= Math.Min(most, (int)(mid + across)); b++)
                {
                    float px = (steep ? b : a) + 0.5f - x0, py = (steep ? a : b) + 0.5f - y0, along = px * ux + py * uy, off = Math.Abs(py * ux - px * uy);
                    if (along < 0) off = (float)Math.Sqrt(px * px + py * py); else if (along > length) off = (float)Math.Sqrt((px - dx) * (px - dx) + (py - dy) * (py - dy));
                    float part = reach - off;
                    if (part <= 0) continue;
                    int i = steep ? a * w + b : b * w + a;
                    if (light) sheet.Shine(i, colour, (int)((part > 1 ? 1 : part) * shown * 256)); else sheet.Dot(i, colour, (part > 1 ? 1 : part) * shown);
                }
            }
        }

        // ---- the shapes, all pointing right around 0, 0

        delegate void Shape(Graphics g, float u, int i);

        // Each kind of shape twice: sharp, and soft for far away.
        static Sprite[] Both(int kinds, float scale, float u, float reach, Shape draw)
        {
            var all = new Sprite[kinds * 2];
            for (int i = 0; i < kinds; i++)
            {
                int n = i;
                all[i] = Sprite.Make(u * reach, scale, 2, g => draw(g, u, n));
                all[i + kinds] = Sprite.Make(u * reach, scale, 1.5f, g => draw(g, u, n), 0.45f);
            }
            return all;
        }

        public static Sprite[] Cast(Theme theme, float s)
        {
            switch (theme.Motion)
            {
                case Motion.Drops: return new[] { Sprite.Make(3, scale: s, grain: 2, draw: g => DropShape(g, 1)) };
                case Motion.Feathers: return Both(2, s, 8, 1.5f, FeatherShape);
                case Motion.Snow: return Both(3, s, 2.2f, 1.8f, Flake);
                case Motion.Code: return new[] { Digit("0", theme.Good, s, 9), Digit("1", theme.Good, s, 9), Digit("0", theme.Good, s, 6.5f), Digit("1", theme.Good, s, 6.5f) };
                case Motion.Petals: return Both(4, s, 5.2f, 1.2f, Petal(Ink(255, 255, 60, 98), Ink(255, 214, 20, 62)));
                case Motion.Parchment: return Both(2, s, 4.6f, 1.8f, Paper);
                case Motion.Scrap: return Both(3, s, 4.4f, 1.5f, ScrapShape);
                case Motion.Leaves: return Both(3, s, 6.6f, 1.6f, LeafShape);
                case Motion.Sea: return new[] { Sprite.Make(3, s, 2, g => Bubble(g, 2.4f)) };
                case Motion.Wisteria: return Both(4, s, 3.8f, 1.2f, Petal(Ink(255, 220, 184, 255), Ink(255, 176, 126, 240)));
                case Motion.Hexes:
                    return new[] { Sprite.Make(8, s, 1, g =>
                    {
                        var six = new PointF[6];
                        for (int i = 0; i < 6; i++) six[i] = new PointF((float)Math.Cos(i * Math.PI / 3 + Math.PI / 6) * 6.4f, Sin(i * Math.PI / 3 + Math.PI / 6) * 6.4f);
                        using (var b = new SolidBrush(Ink(120, 255, 140, 30))) g.FillPolygon(b, six);
                        using (var pen = new Pen(Ink(245, 255, 200, 110), 1)) g.DrawPolygon(pen, six);
                    }) };
                case Motion.Birds:
                    var birds = new Sprite[42]; // the wings from down to up, for a white and for a blue bird
                    for (int i = 0; i < birds.Length; i++) { int n = i; birds[i] = Sprite.Make(9, 7, 9, 7, s, 2, g => Bird(g, 5, n % 21 / 10f - 1, n < 21)); }
                    return birds;
            }
            return null;
        }

        static Sprite Digit(string text, Color c, float s, float size)
        {
            return Sprite.Make(size, s, 1.5f, g => { using (var f = Fonts.Make(Fonts.Machine, size)) using (var b = new SolidBrush(c)) g.DrawString(text, f, b, -size * 0.27f, -size * 0.55f, StringFormat.GenericTypographic); });
        }

        static void LeafShape(Graphics g, float u, int i)
        {
            var light = new[] { Ink(255, 132, 214, 82), Ink(255, 176, 232, 96), Ink(255, 88, 180, 78) };
            var dark = new[] { Ink(255, 52, 134, 40), Ink(255, 96, 164, 44), Ink(255, 30, 104, 44) };
            using (var p = new GraphicsPath())
            {
                p.AddBezier(-u, 0, -u * 0.4f, -u * 0.8f, u * 0.5f, -u * 0.6f, u, 0);
                p.AddBezier(u, 0, u * 0.5f, u * 0.6f, -u * 0.4f, u * 0.8f, -u, 0);
                using (var b = new LinearGradientBrush(new RectangleF(-u, -u, 2 * u, 2 * u), light[i % 3], dark[i % 3], 90f)) g.FillPath(b, p);
                using (var edge = new Pen(Ink(190, 20, 62, 22), 0.6f)) { g.DrawPath(edge, p); g.DrawLine(edge, -u * 1.35f, 0, u * 0.7f, 0); }
                using (var vein = new Pen(Ink(110, 230, 255, 190), 0.4f))
                    foreach (int side in new[] { -1, 1 }) for (int n = 0; n < 3; n++) g.DrawLine(vein, -u * 0.45f + n * u * 0.4f, 0, -u * 0.2f + n * u * 0.4f, side * u * (0.36f - n * 0.05f));
            }
        }

        static Shape Petal(Color light, Color dark)
        {
            return (g, u, i) =>
            {
                Color a = i % 2 == 0 ? light : dark;
                using (var p = new GraphicsPath())
                using (var b = new LinearGradientBrush(new RectangleF(-u * 1.1f, -u * 1.1f, 2.2f * u, 2.2f * u), Painter.Blend(a, Color.White, 0.28f), Painter.Blend(a, Color.Black, 0.22f), i < 2 ? 80f : 20f))
                {
                    p.AddBezier(-u, 0, -u * 0.5f, -u, u * 0.8f, -u * 0.8f, u * 0.65f, -u * 0.1f);
                    p.AddBezier(u * 0.65f, -u * 0.1f, u * 0.9f, u * 0.7f, -u * 0.5f, u * 0.8f, -u, 0);
                    g.FillPath(b, p);
                    using (var vein = new Pen(Color.FromArgb(90, 255, 255, 255), 0.5f)) g.DrawBezier(vein, -u * 0.75f, 0, -u * 0.3f, -u * 0.12f, 0, -u * 0.1f, u * 0.35f, -u * 0.05f);
                }
            };
        }

        static void FeatherShape(Graphics g, float u, int i)
        {
            using (var p = new GraphicsPath())
            using (var b = new LinearGradientBrush(new RectangleF(-u, -u * 0.6f, 2 * u, 1.2f * u), i == 0 ? Ink(245, 252, 246, 228) : Ink(245, 226, 220, 196), i == 0 ? Ink(235, 196, 186, 158) : Ink(235, 168, 162, 134), 90f))
            using (var quill = new Pen(Ink(230, 116, 100, 70), 0.6f))
            using (var cut = new Pen(Ink(120, 120, 108, 80), 0.45f))
            {
                p.AddBezier(-u * 0.8f, 0, -u * 0.3f, -u * 0.55f, u * 0.6f, -u * 0.45f, u, -u * 0.1f);
                p.AddBezier(u, -u * 0.1f, u * 0.6f, u * 0.25f, -u * 0.3f, u * 0.35f, -u * 0.8f, 0);
                g.FillPath(b, p);
                g.DrawLine(quill, -u * 1.3f, u * 0.1f, u * 0.8f, -u * 0.1f);
                for (int n = 0; n < 4; n++) { float x = -u * 0.35f + n * u * 0.3f; g.DrawLine(cut, x, 0, x + u * 0.2f, -u * 0.26f); g.DrawLine(cut, x, 0, x + u * 0.18f, u * 0.18f); }
            }
        }

        static void Flake(Graphics g, float u, int i)
        {
            using (var pen = new Pen(Ink(240, 246, 251, 255), 0.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var b = new SolidBrush(Ink(240, 246, 251, 255)))
                if (i == 0)
                    for (int n = 0; n < 6; n++)
                    {
                        float x = (float)Math.Cos(n * Math.PI / 3), y = Sin(n * Math.PI / 3);
                        g.DrawLine(pen, 0, 0, x * u * 1.5f, y * u * 1.5f);
                        foreach (int side in new[] { -1, 1 }) g.DrawLine(pen, x * u * 0.9f, y * u * 0.9f, x * u * 1.25f - side * y * u * 0.4f, y * u * 1.25f + side * x * u * 0.4f);
                    }
                else g.FillEllipse(b, -u * 0.55f, -u * (i == 1 ? 0.55f : 0.45f), u * 1.1f, u * (i == 1 ? 1.1f : 0.9f));
        }

        static void DropShape(Graphics g, float u)
        {
            using (var p = new GraphicsPath())
            using (var b = new LinearGradientBrush(new RectangleF(-u * 1.1f, -u * 2.1f, 2.2f * u, 3.6f * u), Ink(250, 214, 26, 30), Ink(250, 104, 0, 8), 90f))
            using (var light = new SolidBrush(Ink(215, 255, 176, 166)))
            {
                p.AddBezier(0, -u * 2, u * 0.2f, -u, u, -u * 0.3f, u, u * 0.3f);
                p.AddArc(-u, -u * 0.7f, u * 2, u * 2, 0, 180);
                p.AddBezier(-u, u * 0.3f, -u, -u * 0.3f, -u * 0.2f, -u, 0, -u * 2);
                g.FillPath(b, p);
                g.FillEllipse(light, -u * 0.55f, -u * 0.1f, u * 0.42f, u * 0.66f);
            }
        }

        static void Paper(Graphics g, float u, int i)
        {
            using (var b = new LinearGradientBrush(new RectangleF(-u * 1.7f, -u * 0.8f, u * 3.4f, u * 1.6f), Ink(245, 250, 238, 204), Ink(240, 206, 184, 138), 70f))
            using (var ink = new Pen(Ink(200, 92, 58, 36), 0.6f))
            using (var edge = new Pen(Ink(150, 120, 88, 48), 0.5f))
            {
                float bend = i == 0 ? 0.12f : -0.10f;
                using (var p = new GraphicsPath())
                {
                    p.AddBezier(-u * 1.5f, -u * 0.5f, -u * 0.5f, -u * (0.5f + bend), u * 0.5f, -u * (0.6f - bend), u * 1.4f, -u * 0.6f);
                    p.AddLine(u * 1.4f, -u * 0.6f, u * 1.6f, u * 0.5f);
                    p.AddBezier(u * 1.6f, u * 0.5f, u * 0.6f, u * (0.5f + bend), -u * 0.4f, u * (0.6f - bend), -u * 1.3f, u * 0.6f);
                    p.CloseFigure();
                    g.FillPath(b, p);
                    g.DrawPath(edge, p);
                }
                g.DrawLine(ink, -u, -u * 0.15f, u, -u * 0.2f);
                g.DrawLine(ink, -u, u * 0.2f, u * 0.6f, u * 0.15f);
            }
        }

        static void ScrapShape(Graphics g, float u, int i)
        {
            if (i == 0) { Painter.Gear(g, 0, 0, u, Ink(245, 224, 198, 154)); return; }
            using (var b = new SolidBrush(Ink(245, 158, 126, 88)))
            using (var top = new SolidBrush(Ink(245, 224, 200, 158)))
            using (var hole = new SolidBrush(Ink(255, 70, 34, 20)))
            {
                if (i == 2) // a nut
                {
                    var six = new PointF[6];
                    for (int n = 0; n < 6; n++) six[n] = new PointF((float)Math.Cos(n * Math.PI / 3) * u * 0.85f, Sin(n * Math.PI / 3) * u * 0.85f);
                    g.FillPolygon(top, six);
                    g.FillEllipse(hole, -u * 0.36f, -u * 0.36f, u * 0.72f, u * 0.72f);
                    return;
                }
                g.FillRectangle(b, -u, -u * 0.25f, u * 1.6f, u * 0.5f);
                g.FillRectangle(top, u * 0.5f, -u * 0.6f, u * 0.5f, u * 1.2f);
            }
        }

        static void Bubble(Graphics g, float u)
        {
            using (var b = new SolidBrush(Ink(50, 200, 240, 255))) g.FillEllipse(b, -u, -u, u * 2, u * 2);
            using (var pen = new Pen(Ink(225, 232, 250, 255), 0.6f)) g.DrawEllipse(pen, -u, -u, u * 2, u * 2);
            using (var b = new SolidBrush(Ink(230, 255, 255, 255))) g.FillEllipse(b, -u * 0.55f, -u * 0.6f, u * 0.5f, u * 0.42f);
        }

        static void Bird(Graphics g, float u, float flap, bool white)
        {
            float lift = flap * 3.2f;
            using (var pen = new Pen(white ? Ink(240, 250, 250, 244) : Ink(240, 132, 190, 246), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(pen, -u * 1.45f, -lift - 0.1f + 0.5f * flap, -u, -lift - 1.5f, -u * 0.5f, -1.3f - lift * 0.15f, 0, lift * 0.25f);
                g.DrawBezier(pen, 0, lift * 0.25f, u * 0.5f, -1.3f - lift * 0.15f, u, -lift - 1.5f, u * 1.45f, -lift - 0.1f + 0.5f * flap);
            }
        }

        // ---- the themes
        // Every theme's own movement. Only the plate behind the words is painted here; what lies outside it, or right behind a word, is taken back or dimmed afterwards.
        static void Play(Theme now, double t)
        {
            Glow(0, 0.5f, 64, Sheet.Pre(now.Arc), 0.13f + 0.05f * Sin(t * 0.9));
            switch (now.Motion)
            {
                case Motion.Sparks: // candles on both sides, and embers that rise
                    Glow(0.03f, 0.6f, 95, Tone(255, 140, 50), 0.22f * Candle(t, 1));
                    Glow(0.97f, 0.8f, 85, Tone(255, 120, 40), 0.18f * Candle(t + 40, 2));
                    Motes(t, 13, 9, 16, 1.25f, Tone(255, 140, 40), Tone(255, 226, 160), 0.35f, true);
                    break;
                case Motion.Gleam: // light on polished armour
                    Sweep(t, 6.5, 3.4f, 78, Tone(130, 180, 255), 0.34f);
                    Sweep(t + 6.25, 6.5, 3.4f, 12, Tone(230, 240, 255), 0.30f);
                    Motes(t, 22, 5, 6, 1.2f, Tone(255, 196, 80), Tone(255, 240, 190), 0.7f);
                    break;
                case Motion.Drops: Drops(t); break;
                case Motion.Feathers: // mist, a candle, and feathers that rock on their way down
                    Mist(t, 110, 5, 34, Solid(120, 190, 150), 0.13f, 70);
                    Glow(0.02f, 0.5f, 90, Tone(255, 200, 120), 0.14f * Candle(t, 3));
                    Feathers(t);
                    break;
                case Motion.Snow: Snow(t); break;
                case Motion.Code: Code(t, now); break;
                case Motion.Petals: // rose petals in the draught of candles
                    Glow(0.25f, 1.1f, 80, Tone(255, 150, 80), 0.20f * Candle(t, 4));
                    Glow(0.75f, 1.1f, 80, Tone(255, 150, 80), 0.20f * Candle(t + 70, 5));
                    Blow(t, 21, 16, 16, 0.5f, 1.4f, 1);
                    break;
                case Motion.Tracers: Tracers(t); break;
                case Motion.Forge: Hammer(t); break;
                case Motion.Parchment: // slips of paper over glowing coals
                    Glow(0.5f, 1.3f, 130, Tone(255, 110, 40), 0.16f * Candle(t, 6));
                    Motes(t, 34, 8, 10, 0.9f, Tone(255, 130, 50), Tone(255, 220, 160), 0.4f, true);
                    Blow(t, 62, 13, 12, 0.35f, 0.9f, 0.95f);
                    break;
                case Motion.Embers: // the forge burns along the lower edge
                    Fire(t, 19, 15, 0.75f, Tone(255, 84, 8), 0.60f, 11);
                    Fire(t, 11, 8, 1.25f, Tone(255, 190, 70), 0.55f, 13);
                    Motes(t, 14, 16, 18, 1.05f, Tone(255, 110, 20), Tone(255, 224, 140), 0.3f, true);
                    break;
                case Motion.GoldDust: // slow sunbeams, and dust that glitters in them
                    Sweep(t, 9, 6, 120, Tone(255, 236, 170), 0.26f);
                    Sweep(t + 5.2, 9, 6, 46, Tone(255, 246, 210), 0.24f);
                    Motes(t, 13, 4, 8, 1.2f, Tone(255, 214, 110), Tone(255, 252, 226), 0.95f);
                    break;
                case Motion.Gauss: Gauss(t, now); break;
                case Motion.Scrap: Scrap(t); break;
                case Motion.Warp: // two fires that chase each other, under a glow that never rests
                    Fire(t, 15, 13, 0.5f, Tone(200, 24, 60), 0.42f, 17);
                    Glow(Noise(t * 0.11, 21), 0.2f, 90, Tone(150, 30, 190), 0.24f * Noise(t * 0.6, 22));
                    Motes(t, 24, 11, 22, 1.0f, Tone(255, 60, 20), Tone(255, 200, 130), 0.4f, true);
                    Wisps(t, 112, Tone(190, 50, 230), Tone(255, 60, 24));
                    break;
                case Motion.Leaves:
                    Gusts(t);
                    Blow(t, 27, 27, 14, 0.7f, 1.9f, 1);
                    break;
                case Motion.Lightning: Lightning(t); break;
                case Motion.Sea: Sea(t); break;
                case Motion.Birds: Birds(t); break;
                case Motion.Wisteria:
                    Stroke(t);
                    Blow(t, 17, 11, 26, 0.6f, 1.3f, 1);
                    break;
                case Motion.Wisps:
                    Fire(t, 13, 12, 0.55f, Tone(40, 90, 255), 0.42f, 23);
                    Mist(t, 120, -7, 30, Solid(10, 6, 30), 0.30f, 80);
                    Motes(t, 34, 8, 12, 0.85f, Tone(120, 110, 255), Tone(220, 220, 255), 0.5f);
                    Wisps(t, 88, Tone(50, 130, 255), Tone(255, 44, 104));
                    break;
                case Motion.Hexes: Hexes(t, now); break;
            }
        }

        // Small lights on a rim that stands still. angle counts from the right, with the clock.
        static void Sparkle(double angle, float far, float size, int colour, float shown)
        {
            float reach = scene.Reach * k * far;
            sheet.Spot(scene.Dial.X * k + reach * (float)Math.Cos(angle), scene.Dial.Y * k + reach * Sin(angle), size * k * scene.Reach / 29, colour, shown);
        }

        static void Rims(Theme now, double t)
        {
            int warm = Sheet.Pre(Painter.Blend(now.TrimLight, Color.White, 0.5f));
            switch (now.Rim)
            {
                case Rim.Gems: // they beat like a heart
                    for (int i = 0; i < 8; i++) Sparkle(i * Math.PI / 4 + Math.PI / 8, 0.90f, 4.6f, Tone(255, 90, 70), 0.75f * Beat(t - i % 4 * 0.03));
                    break;
                case Rim.Laurel: // light climbs both branches
                {
                    float up = (float)(t % 6.5) / 2.2f;
                    if (up < 1) foreach (int side in new[] { -1, 1 }) Sparkle(Math.PI / 2 + side * (0.2 + 2.6 * Soft(up)), 0.92f, 6, warm, 0.8f * Sin(up * Math.PI));
                    break;
                }
                case Rim.Points: for (int i = 0; i < 4; i++) Sparkle(i * Math.PI / 2, 0.92f, 4, warm, 0.6f * Candle(t + i * 9, 40 + i) - 0.25f); break;
                case Rim.Bricks: case Rim.SwordGuard: case Rim.Bolts: case Rim.Fangs:
                {
                    float at = (float)(t % 7.5) / 2.6f;
                    if (at < 1) Sparkle(-Math.PI * 0.95 + Math.PI * 1.5 * Soft(at), 0.91f, 6.5f, warm, 0.75f * Sin(at * Math.PI));
                    break;
                }
            }
        }

        // Two beats and a rest.
        static float Beat(double t)
        {
            float at = (float)((t % 1.9 + 1.9) % 1.9), a = at / 0.42f, b = (at - 0.34f) / 0.5f;
            return Math.Max(a < 1 ? Sin(Math.Sqrt(a) * Math.PI) : 0, b > 0 && b < 1 ? 0.7f * Sin(Math.Sqrt(b) * Math.PI) : 0);
        }

        // Drops gather at the upper edge, let go, fall faster and faster, and splash.
        static void Drops(double t)
        {
            Glow(0, 0.5f, 130, Tone(255, 44, 30), 0.10f + 0.22f * Beat(t));
            int n = Math.Max(3, (int)(r.Width / k / 21));
            for (int i = 0; i < n; i++)
            {
                double every = 4.2 + 3.4 * Luck(i, 1), way = t / every + Luck(i, 2), lap = Math.Floor(way);
                float p = (float)((way - lap) * every), size = 2.4f + 1.2f * Luck(i, 8), x = r.X + r.Width * (i + 0.15f + 0.7f * Luck(i, 50 + (int)((long)lap & 0xffff))) / n, top = r.Y + 1.5f * k, floor = r.Bottom - 1.2f * k;
                const float hang = 2.1f;
                if (p < hang)
                {
                    float s = Soft(p / hang);
                    sheet.Stamp(cast[0], x, top + size * (0.4f + 1.3f * s) * k, 0, size * (0.35f + 0.65f * s), size * (0.35f + 0.85f * s), Math.Min(1, p * 2.5f));
                    continue;
                }
                p -= hang;
                float path = floor - top - size * 1.7f * k, full = (float)Math.Sqrt(2 * path / (150 * k)), y = top + size * 1.7f * k + 75 * k * p * p;
                if (p < full)
                {
                    Line(x, top, x, y - size * k, 0.8f * k, Solid(110, 4, 10), 0.55f * (1 - p / full), false);
                    sheet.Stamp(cast[0], x, y, 0, size * 0.86f, size * (1.15f + p * 0.9f), 1);
                }
                else if (p < full + 0.7f)
                {
                    float s = (p - full) / 0.7f;
                    sheet.Spot(x, floor, size * (1.5f + 4.5f * s) * k, Tone(255, 70, 60), 0.5f * (1 - s));
                    foreach (int side in new[] { -1, 1 })
                    {
                        float far = side * (3 + 7 * Luck(i, 12)) * s, high = (15 + 9 * Luck(i + side, 13)) * s * (1 - s) * 2;
                        sheet.Spot(x + far * size * 0.5f * k, floor - high * k, 1.1f * k, Solid(214, 26, 30), (1 - s) * 0.95f, 0.5f, false);
                    }
                }
            }
        }

        static void Feathers(double t)
        {
            int n = Math.Max(4, (int)(r.Width / k / 34)), kinds = cast.Length / 2;
            for (int i = 0; i < n; i++)
            {
                float near = (i + 0.5f) / n;
                double way = t / (13 - 4.5 * near) + Luck(i, 1), lap = Math.Floor(way), swing = t * (1.15 + 0.4 * Luck(i, 2)) + i * 1.9;
                float p = (float)(way - lap), s = Sin(swing), c = (float)Math.Cos(swing), big = 0.60f + 0.55f * near;
                float x = r.X + r.Width * Luck(i * 7 + (int)((long)lap & 0xffff), 50) + (19 * s + (p - 0.5f) * 70) * k * big, y = r.Y - 9 * k + p * (r.Height + 18 * k) - 4.5f * Math.Abs(s) * k;
                if (near > 0.5f) sheet.Shadow(cast[i % kinds + kinds], x + 1.8f * k, y + 3 * k, 0.2 + 0.62 * c, big * (Luck(i, 4) < 0.5f ? -1 : 1), big * (0.72f + 0.28f * Sin(swing * 0.6 + i)), 0.32f * Soft(p * 6) * Soft((1 - p) * 6));
                sheet.Stamp(cast[i % kinds + (near < 0.38f ? kinds : 0)], x, y, 0.2 + 0.62 * c, big * (Luck(i, 4) < 0.5f ? -1 : 1), big * (0.72f + 0.28f * Sin(swing * 0.6 + i)), Soft(p * 6) * Soft((1 - p) * 6) * (0.60f + 0.40f * near));
            }
        }

        static float Mod(double a, double b) { double c = a % b; return (float)(c < 0 ? c + b : c); }

        // Snow in the wind, and frost that creeps in from the edges and draws back again.
        static void Snow(double t)
        {
            Frost(0.36f + 0.50f * (0.5f - 0.5f * (float)Math.Cos(t * 0.24)));
            int n = Math.Max(8, (int)(r.Width / k / 8)), white = Solid(240, 248, 255);
            double wind = Wind(t);
            for (int i = 0; i < n; i++)
            {
                float near = (i + 0.5f) / n;
                near *= near; // many far ones, few near ones
                double way = Luck(i, 1) + t * (6 + 15 * near) * k / (r.Height + 12 * k), lap = Math.Floor(way);
                float down = (float)(way - lap), x = r.X + Mod(Luck(i * 7 + (int)((long)lap & 0xffff), 50) * r.Width + wind * (9 + 26 * near) * k, r.Width) + Sin(t * (0.9 + Luck(i, 3)) + i) * 3 * k, y = r.Y - 6 * k + down * (r.Height + 12 * k);
                float shown = Soft(down * 7) * Soft((1 - down) * 7) * (0.45f + 0.55f * near);
                if (near < 0.22f) sheet.Spot(x, y, (0.7f + near * 2) * k, white, shown, 0.3f, false);
                else sheet.Stamp(cast[near > 0.45f && i % 2 == 0 ? 0 : 1 + i % 2], x, y, t * (Luck(i, 5) - 0.5) * 1.6 + i, 0.42f + 0.66f * near, 0.42f + 0.66f * near, shown);
            }
        }

        static void Frost(float much)
        {
            Props p = scene.Props;
            int w = sheet.W, deep = (int)(11 * k), top = Math.Max(0, (int)r.Y), bottom = Math.Min(sheet.H, (int)r.Bottom + 1);
            if (p.Map == null || p.Map.Length != w * sheet.H)
            {
                // Each pixel's turn to freeze over: the edge first, along crooked needles.
                p.Map = new byte[w * sheet.H];
                for (int y = top; y < bottom; y++)
                    for (int x = (int)r.X; x < Math.Min(w, r.Right); x++)
                    {
                        float edge = Math.Min(y - r.Y, r.Bottom - y) / k, u = x / k, v = y / k;
                        float needle = 1 - Math.Abs(2 * Noise((u + v * 0.9f) * 0.34f, 91) - 1), other = 1 - Math.Abs(2 * Noise((u - v * 1.2f) * 0.27f + 50, 92) - 1), fine = Noise(u * 1.9f + v * 1.3f, 93);
                        float reach = 2.2f + 8 * needle * needle * Noise(u * 0.09f, 94) + 6 * other * other * other + 1.4f * fine;
                        p.Map[y * w + x] = (byte)Math.Max(0, Math.Min(255, 255 * edge / Math.Max(0.5f, reach) ));
                    }
            }
            int cold = Solid(236, 248, 255), limit = (int)(much * 255);
            for (int y = top; y < bottom; y++)
            {
                if (y - top > deep && bottom - y > deep) { y = bottom - deep; continue; }
                for (int x = (int)r.X, i = y * w + x; x < Math.Min(w, r.Right); x++, i++)
                {
                    int frozen = limit - p.Map[i];
                    if (frozen > 0) sheet.Dot(i, cold, Math.Min(0.52f, frozen / 110f));
                }
            }
        }

        // Ones and zeros in two depths, with a bright head that runs along each row and lights the ones it passes.
        static void Code(double t, Theme now)
        {
            int green = Sheet.Pre(now.Good);
            Glow(Mod(t * 0.07, 1.3) - 0.15f, 0.5f, 60, green, 0.10f);
            for (int row = 0; row < 4; row++)
            {
                bool far = row > 1;
                float speed = (far ? 7 : 15) + row * 3, step = (far ? 8 : 11) * k, length = r.Width + step * 2, y = r.Y + (row == 0 ? 0.13f : row == 1 ? 0.83f : row == 2 ? 0.34f : 0.64f) * r.Height, head = r.X + Mod(t * (52 + row * 13) * k + row * 300 * k, r.Width + 160 * k) - 60 * k;
                int n = (int)(length / step), back = row % 2 == 0 ? 1 : -1;
                for (int i = 0; i < n; i++)
                {
                    double way = i / (double)n + back * t * speed * k / length, lap = Math.Floor(way);
                    int turn = (int)((long)lap & 0xffff);
                    if (Luck(i + row * 100, turn) < 0.45f) continue; // gaps in the stream
                    float x = r.X - step + (float)(way - lap) * length, near = Math.Max(0, 1 - Math.Abs(x - head) / (38 * k)), blink = Noise(t * 0.8 + i * 5, row + 9);
                    int bit = blink < 0.5f ? 0 : 1; // they change now and then
                    sheet.Stamp(cast[bit + (far ? 2 : 0)], x, y, 0, 1, 1, Math.Min(1, (far ? 0.20f : 0.34f) + 0.7f * near * near), true);
                }
            }
            foreach (bool top in new[] { true, false }) Pulse(t + (top ? 0 : 1.7), top ? r.Y + 1.2f * k : r.Bottom - 6.2f * k, top ? 118 : 96, green);
        }

        // A spark that runs along a line and leaves a tail.
        static void Pulse(double t, float y, float speed, int colour)
        {
            float x = r.X - 40 * k + Mod(t * speed * k, r.Width + 130 * k), tail = 46 * k;
            for (int px = Math.Max(sheet.Left, (int)(x - tail)); px < Math.Min(sheet.Right, x); px++)
            {
                float much = 1 - (x - px) / tail;
                for (int py = (int)(y - 0.6f * k); py <= y + 0.6f * k; py++) if (py >= sheet.Top && py < sheet.Bottom) sheet.Shine(py * sheet.W + px, colour, (int)(much * much * 210));
            }
            Mote(x, y, 1.3f * k, colour, -1, 0.95f);
        }

        // Bursts of shots from both sides, their flashes, and the smoke of the battle.
        static void Tracers(double t)
        {
            Mist(t, 95, 6, 30, Solid(224, 222, 196), 0.15f, 60);
            for (int j = 0; j < 3; j++) // far away, over the horizon
            {
                double every = 3.7 + j * 1.9;
                int n = (int)((long)Math.Floor(t / every) & 0xffff);
                float p = (float)(t % every);
                if (p < 0.8f) Glow(Luck(n, j + 70), 1.1f, 42 + 30 * Luck(n, j + 75), Tone(255, 176, 90), 0.42f * (1 - p / 0.8f) * (0.6f + 0.4f * Sin(p * 38)));
            }
            for (int j = 0; j < 3; j++)
            {
                double every = 2.9 + j * 1.35;
                int n = (int)((long)Math.Floor(t / every) & 0xffff), shots = 2 + (int)(3 * Luck(n, j + 20));
                float p = (float)(t % every), y = r.Y + r.Height * Lane(Luck(n, j)), slant = (Luck(n, j + 5) - 0.5f) * 0.03f;
                bool right = Luck(n, j + 8) < 0.6f;
                for (int shot = 0; shot < shots; shot++)
                {
                    float q = p - shot * 0.11f, run = q * 640 * k;
                    if (q < 0 || run > r.Width + 60 * k) continue;
                    float x = right ? r.X + run - 20 * k : r.Right - run + 20 * k, tail = (right ? -1 : 1) * 40 * k, dy = slant * run;
                    Line(x + tail, y + dy, x, y + dy, 4.5f * k, Tone(255, 70, 20), 0.20f);
                    Line(x + tail * 0.8f, y + dy, x, y + dy, 1.5f * k, Tone(255, 176, 96), 0.75f);
                    Mote(x, y + dy, 1.5f * k, Tone(255, 130, 50), Tone(255, 250, 226), 1);
                }
                if (p < shots * 0.11f + 0.12f) Glow(right ? 0 : 1, 0.5f, 60, Tone(255, 170, 80), 0.34f * (0.5f + 0.5f * Sin(p * 57)));
            }
        }

        // A hammer falls: a flash, and sparks that fly up, drop and bounce.
        static void Hammer(double t)
        {
            Sweep(t + 1.5, 7, 3.6f, 80, Tone(255, 244, 200), 0.30f);
            for (int j = 0; j < 2; j++)
            {
                double every = 3.1 + j * 1.6, time = t + j * 1.1;
                int n = (int)((long)Math.Floor(time / every) & 0xffff);
                float p = (float)(time % every), at = 0.06f + 0.88f * Luck(n, j + 30), x0 = r.X + at * r.Width, floor = r.Bottom - 4 * k;
                Glow(at, 0.95f, 50, Tone(255, 246, 214), 0.66f * Soft(p / 0.07f) * (float)Math.Exp(-p * 4.5));
                if (p > 1.7f) continue;
                for (int i = 0; i < 16; i++)
                {
                    float life = 0.7f + 0.9f * Luck(i + n * 16, 31);
                    if (p > life) continue;
                    double angle = -Math.PI / 2 + (Luck(i + n * 16, 32) - 0.5) * 2.5;
                    float speed = 45 + 85 * Luck(i + n * 16, 33), vx = (float)Math.Cos(angle) * speed, vy = -Sin(angle) * speed;
                    float ax, ay, bx, by;
                    Hop(p, vx, vy, out ax, out ay); Hop(Math.Max(0, p - 0.035f), vx, vy, out bx, out by);
                    float hot = 1 - p / life;
                    Line(x0 + bx * k, floor - by * k, x0 + ax * k, floor - ay * k, 2.4f * k, Solid(214, 84, 0), 0.75f * hot, false);
                    Line(x0 + bx * k, floor - by * k, x0 + ax * k, floor - ay * k, 1.2f * k, Solid(255, 250, 220), Math.Min(1, 1.5f * hot), false);
                }
            }
        }

        // Where something thrown up is after p seconds, in units. It bounces, each time lower.
        static void Hop(float p, float vx, float vy, out float x, out float y)
        {
            const float g = 230;
            x = vx * p;
            for (int i = 0; i < 4; i++)
            {
                float air = 2 * vy / g;
                if (p < air || i == 3) break;
                p -= air; vy *= 0.45f;
            }
            y = Math.Max(0, vy * p - g / 2 * p * p);
        }

        // Light that climbs between the plates and turns along them, over a slow shimmer in the metal.
        static void Gauss(double t, Theme now)
        {
            int c = Sheet.Pre(now.Good);
            Glow(0, 0.5f, 120, c, 0.13f + 0.10f * Sin(t * 1.1));
            Sweep(t, 5.5, 3.6f, 46, c, 0.34f);
            for (int line = 0; line < 2; line++) // the living metal
            {
                float last = 0;
                for (int px = Math.Max(0, (int)r.X); px < Math.Min(sheet.W, (int)r.Right); px++)
                {
                    float u = px / k, y = r.Y + r.Height * (line == 0 ? 0.17f : 0.84f) + (2.6f * Sin(u * 0.045 + t * (line == 0 ? 0.8 : -0.7)) + 1.3f * Sin(u * 0.11 - t * 1.1)) * k, shown = 0.12f + 0.42f * Noise(u * 0.03 - t * 0.9, 41 + line) * Noise(u * 0.011 + t * 0.2, 43);
                    int at = (int)y;
                    float part = y - at;
                    if (at < 0 || at + 1 >= sheet.H) continue;
                    sheet.Shine(at * sheet.W + px, c, (int)((1 - part) * shown * 256));
                    sheet.Shine((at + 1) * sheet.W + px, c, (int)(part * shown * 256));
                    last = y;
                }
            }
            int n = Math.Max(2, (int)(r.Width / k / 80));
            for (int i = 0; i < n; i++)
            {
                double way = Luck(i, 1) + t * 0.20 * (0.7 + 0.6 * Luck(i, 2)), lap = Math.Floor(way);
                float along = (float)(way - lap), high = r.Height - 3 * k, run = Soft(along * 1.02f) * (high + 60 * k), x = r.X + (26 + 46 * (int)(Luck(i * 7 + (int)((long)lap & 0xffff), 3) * r.Width / k / 46)) * k, y = r.Bottom - 1.5f * k, shown = Soft(along * 9) * Soft((1 - along) * 5);
                float up = Math.Min(run, high), side = Math.Max(0, run - high), tail = 22 * k;
                if (up > side) Line(x, y - up + Math.Min(up, tail) * 0f, x, Math.Min(y, y - up + Math.Max(0, tail - side)), 1.2f * k, c, 0.62f * shown);
                if (side > 0) Line(x + Math.Max(0, side - tail), y - high, x + side, y - high, 1.2f * k, c, 0.62f * shown);
                Mote(x + side, y - up, 1.35f * k, c, Tone(226, 255, 236), shown);
            }
        }

        // Bolts, nuts and cogs hop across the bar, over sparks from a grinder and smoke from the exhaust.
        static void Scrap(double t)
        {
            Mist(t, 130, 9, 26, Solid(30, 18, 12), 0.34f, 50);
            Glow(0.02f, 0.9f, 80, Tone(255, 150, 40), 0.12f + 0.20f * Math.Abs(Rattle(t)));
            for (int j = 0; j < 2; j++)
            {
                double every = 2.6 + j * 1.5;
                int n = (int)((long)Math.Floor(t / every) & 0xffff);
                float p = (float)(t % every), x0 = r.X + r.Width * (0.05f + 0.9f * Luck(n, j + 36));
                for (int i = 0; i < 22; i++)
                {
                    float q = p - i * 0.045f, life = 0.35f + 0.35f * Luck(i + n * 22, 37);
                    if (q < 0 || q > life) continue;
                    float vx = -(60 + 90 * Luck(i + n * 22, 38)), vy = 30 + 60 * Luck(i + n * 22, 39), a = q, b = Math.Max(0, q - 0.03f);
                    Line(x0 + vx * b * k, r.Bottom - (3 + vy * b - 130 * b * b) * k, x0 + vx * a * k, r.Bottom - (3 + vy * a - 130 * a * a) * k, 1.1f * k, Tone(255, 214, 110), 1 - q / life);
                }
            }
            int count = Math.Max(3, (int)(r.Width / k / 52)), kinds = cast.Length / 2;
            for (int i = 0; i < count; i++)
            {
                float near = (i + 0.5f) / count, speed = (15 + 22 * near) * k, length = r.Width + 40 * k;
                double way = Luck(i, 1) + t * speed / length, hops = t * (0.95 + 0.4 * Luck(i, 2)) + Luck(i, 3);
                float along = (float)(way - Math.Floor(way)), p = (float)(hops - Math.Floor(hops)), high = (11 + 15 * Luck(i, 4)) * 4 * p * (1 - p), big = 0.75f + 0.55f * near;
                if (near > 0.4f) sheet.Shadow(cast[i % kinds + kinds], r.X - 18 * k + along * length, r.Bottom - (4 + high * 0.8f) * k, t * (2 + 2.6 * Luck(i, 5)) + i, big, big, 0.36f);
                sheet.Stamp(cast[i % kinds + (near < 0.35f ? kinds : 0)], r.X - 20 * k + along * length, r.Bottom - (6.5f + high) * k, t * (2 + 2.6 * Luck(i, 5)) + i, big, big * (p < 0.08f || p > 0.92f ? 0.86f : 1), 0.62f + 0.38f * near);
            }
        }

        // Thin lines of wind that draw themselves and are gone again, some with a curl at the end.
        static void Gusts(double t)
        {
            float hard = Gust(t);
            for (int i = 0; i < Math.Max(3, r.Width / k / 130); i++)
            {
                double every = 3.4 + 2.2 * Luck(i, 13), way = t / every + Luck(i, 11), lap = Math.Floor(way);
                int turn = (int)((long)lap & 0xffff);
                float p = (float)(way - lap), x0 = r.X + r.Width * (Luck(i * 7 + turn, 14) * 1.05f - 0.08f), y0 = r.Y + r.Height * Lane(Luck(i, 60 + turn)), long1 = (56 + 40 * Luck(i, 15)) * k, shown = 0.62f * Math.Min(1, 0.5f + 0.5f * hard);
                float head = Soft(p * 1.7f) * 1.35f, end = Math.Max(0, Soft(p * 1.7f - 0.62f) * 1.35f);
                float lastX = 0, lastY = 0;
                const int parts = 30;
                for (int j = 0; j <= parts; j++)
                {
                    float at = 1.35f * j / parts, x, y;
                    if (at <= 1) { x = x0 + at * long1; y = y0 + 2.6f * k * Sin(at * 7 + i); }
                    else // the curl
                    {
                        double a = (at - 1) / 0.35 * 5.2; float round = (5.2f - 0.55f * (float)a) * k;
                        x = x0 + long1 + round * Sin(a); y = y0 + 2.6f * k * Sin(7 + i) - 5.2f * k + round * (float)Math.Cos(a);
                    }
                    if (j > 0 && at <= head && at >= end) Line(lastX, lastY, x, y, 1.05f * k, Solid(255, 246, 224), shown * Math.Min(1, (at - end) * 5) * Math.Min(1, 0.25f + (head - at) * 6), false);
                    lastX = x; lastY = y;
                }
            }
        }

        // Energy that streams upwards, a golden glow, and lightning with side branches and an afterglow.
        static void Lightning(double t)
        {
            float pulse = 0.5f + 0.5f * Sin(t * 2.2);
            Fire(t, 25, 17, 1.0f, Solid(255, 176, 30), 0.55f + 0.18f * pulse, 27, false); // gold covers the blue: as mere light it would turn grey
            Fire(t, 14, 9, 1.6f, Solid(255, 232, 120), 0.50f + 0.15f * pulse, 29, false);
            int n = Math.Max(6, (int)(r.Width / k / 11));
            for (int i = 0; i < n; i++)
            {
                float near = (i % 7 + 0.5f) / 7;
                double way = Luck(i, 1) + t * (0.45 + 0.75 * near), lap = Math.Floor(way);
                float up = (float)(way - lap), x = r.X + r.Width * (i + Luck(i, 3 + (int)((long)lap & 0xffff))) / n, tall = (7 + 15 * near) * k, y = r.Bottom + tall - up * (r.Height + tall * 2);
                Line(x, y, x, y + tall, (0.9f + 1.1f * near) * k, Solid(255, 226, 96), Soft(up * 4) * (1 - up) * (0.5f + 0.5f * near), false);
            }
            for (int i = 0; i < 3; i++)
            {
                double every = 2.3 + i * 1.1;
                int strike = (int)((long)Math.Floor(t / every) & 0xffff);
                float since = (float)(t % every);
                if (since > 0.55f) continue;
                float shown = since < 0.05f ? 1 : (1 - since / 0.55f) * (0.62f + 0.38f * Sin(since * 90)), x = r.X + Luck(strike, i) * Math.Max(1, r.Width - 120 * k), step = 12 * k;
                Glow((x + 50 * k - r.X) / r.Width, 0.5f, 74, Tone(255, 226, 110), 0.30f * shown);
                float ax = x, ay = r.Y + r.Height * Lane(Luck(strike, i + 20));
                int leap = (int)(since * 14); // it jumps while it lasts
                for (int j = 1; j < 10; j++)
                {
                    float bx = x + j * step, by = r.Y + r.Height * Lane(Luck(strike * 11 + j + leap * 31, i + 21));
                    Line(ax, ay, bx, by, 5.5f * k, Tone(255, 190, 40), 0.22f * shown);
                    Line(ax, ay, bx, by, 1.5f * k, Tone(255, 250, 206), shown);
                    if (Luck(strike * 11 + j, i + 25) > 0.6f) Line(bx, by, bx + 7 * k, by + (Luck(strike + j, 26) - 0.5f) * 22 * k, 0.9f * k, Tone(255, 236, 140), 0.65f * shown);
                    ax = bx; ay = by;
                }
            }
        }

        // The sea in three depths, with glitter on the crests, bubbles and a little spray.
        static void Sea(double t)
        {
            Glow(0.70f + 0.12f * Sin(t * 0.05), 0.1f, 110, Tone(255, 190, 110), 0.13f);
            int n = Math.Max(3, (int)(r.Width / k / 34));
            for (int i = 0; i < n; i++)
            {
                double way = Luck(i, 1) + t * (0.10 + 0.13 * Luck(i, 2)), lap = Math.Floor(way);
                float up = (float)(way - lap), big = (0.45f + 0.65f * Luck(i, 7)) * (0.8f + 0.3f * up);
                float x = r.X + r.Width * Luck(i * 7 + (int)((long)lap & 0xffff), 50) + 4 * k * Sin(t * 2.1 + i * 2), y = r.Bottom - 4 * k - up * (r.Height + 4 * k);
                sheet.Stamp(cast[0], x, y, 0, big * (1 + 0.07f * Sin(t * 5 + i)), big * (1 - 0.07f * Sin(t * 5 + i)), Soft(up * 6) * Soft((1 - up) * 5) * 0.85f);
            }
            Water(t, 9.0f, 0.070, 0.7, 2.6f, Solid(12, 58, 108), 0.80f, 0.30f, 0);
            Water(t, 6.2f, 0.095, -1.1, 2.4f, Solid(20, 98, 160), 0.86f, 0.55f, 1);
            Water(t, 3.6f, 0.130, 1.7, 2.0f, Solid(52, 158, 216), 0.92f, 0.95f, 2);
        }

        static void Water(double t, float height, double bend, double speed, float swell, int colour, float solid, float foam, int row)
        {
            int w = sheet.W, bottom = Math.Min(sheet.H, (int)r.Bottom + 1), white = Solid(236, 250, 255);
            float step = 4 * k, a = 0, b = 0;
            int part = -1;
            for (int px = Math.Max(0, (int)r.X); px < Math.Min(w, r.Right); px++)
            {
                int now = (int)((px - r.X) / step);
                if (now != part) { part = now; a = Crest(now * step / k, t, bend, speed, swell); b = Crest((now + 1) * step / k, t, bend, speed, swell); }
                float f = (px - r.X - part * step) / step, y = r.Bottom - (height + a + (b - a) * f) * k, slope = Math.Min(1, Math.Abs(b - a) * 0.8f);
                for (int py = Math.Max(0, (int)y); py < bottom; py++) sheet.Dot(py * w + px, colour, Math.Min(1, py + 1 - y) * solid);
                float shine = foam * (0.45f + 0.55f * Noise(px / k * 0.12 + t * speed * 1.4, 100 + row)) * (1 - 0.35f * slope), thick = 0.75f * k;
                for (int py = Math.Max(0, (int)(y - thick)); py <= Math.Min(bottom - 1, (int)(y + thick)); py++) sheet.Dot(py * w + px, white, Math.Min(1, thick + 0.5f - Math.Abs(py + 0.5f - y)) * shine);
            }
            if (row < 2) return;
            for (int i = 0; i < r.Width / k / 44; i++) // glitter
            {
                double way = Luck(i, 110) + t * (0.5 + 0.5 * Luck(i, 111)), lap = Math.Floor(way);
                float p = (float)(way - lap), u = r.Width / k * Luck(i * 7 + (int)((long)lap & 0xffff), 112);
                sheet.Spot(r.X + u * k, r.Bottom - (height + Crest(u, t, bend, speed, swell) - 1) * k, 1.7f * k, white, 0.8f * Sin(p * Math.PI) * Sin(p * Math.PI), 0.2f);
            }
        }

        static float Crest(float u, double t, double bend, double speed, float swell)
        {
            double a = u * bend + t * speed;
            float s = Sin(a), high = 1 - Math.Abs(Sin(a / 2 + 0.4)); // sharper on top than below, like real waves
            return swell * (0.45f * s + 0.9f * high * high) + 1.1f * Sin(u * bend * 0.37 - t * speed * 0.55);
        }

        // Clouds far behind, and birds in small flocks that beat their wings, then glide.
        static void Birds(double t)
        {
            Mist(t, 90, 5, 30, Solid(236, 240, 226), 0.17f, 60);
            Sweep(t, 11, 7, 110, Tone(255, 246, 210), 0.20f);
            int flocks = Math.Max(2, (int)(r.Width / k / 190));
            for (int i = 0; i < flocks; i++)
            {
                float near = (i + 0.5f) / flocks, speed = (20 + 17 * near) * k, length = r.Width + 110 * k;
                double way = Luck(i, 6) + t * speed / length, lap = Math.Floor(way);
                int turn = (int)((long)lap & 0xffff), many = 2 + (int)(3 * Luck(i, 90 + turn));
                float x = r.X - 30 * k + (float)(way - lap) * length, y = r.Y + r.Height * Lane(Luck(i, 8 + turn)), big = 0.75f + 0.42f * near;
                for (int j = 0; j < many; j++)
                {
                    int side = j % 2 == 0 ? 1 : -1, row = (j + 1) / 2;
                    double beat = t * (1.5 + 0.3 * Luck(i * 5 + j, 9)) + j * 0.31 + i;
                    float glide = Soft((Noise(t * 0.55 + j * 0.2, 120 + i) - 0.42f) * 5); // 1: the wings rest
                    int frame = (int)Math.Round(10 + 10 * (Sin(beat * 2 * Math.PI) * (1 - glide) + 0.42f * glide));
                    float bx = x - row * 13 * k * big + 2 * k * Sin(t * 0.7 + j), by = y + side * row * 5.5f * k * big + 2.2f * k * Sin(t * 1.1 + i * 2 + j);
                    sheet.Stamp(cast[frame + (i % 2) * 21], bx, by, -0.05 * Math.Cos(t * 1.1 + i * 2 + j), big, big, 0.55f + 0.45f * near);
                }
            }
        }

        // A stroke of water that runs through the bar, swells and thins out, with drops along it.
        static void Stroke(double t)
        {
            double every = 7.5;
            for (int pass = 0; pass < 2; pass++)
            {
                double time = t + pass * 4.1;
                float p = (float)(time % every) / 5.2f;
                if (p >= 1) continue;
                int n = (int)((long)Math.Floor(time / every) & 0xffff);
                float length = (190 + 60 * Luck(n, 5)) * k, x0 = r.X - length + Soft(p) * (r.Width + length * 1.1f);
                double lean = Luck(n, 6) * 6;
                int w = sheet.W;
                for (int px = Math.Max(sheet.Left, (int)x0); px < Math.Min(sheet.Right, x0 + length); px++)
                {
                    float at = (px - x0) / length, body = Soft(at * 1.6f) * Soft((1 - at) * 7), mid = r.Y + r.Height / 2 + r.Height * 0.31f * Sin(at * 7.5 + lean - t * 1.5) * (0.35f + 0.65f * at);
                    for (int band = 0; band < 3; band++)
                    {
                        float half = (band == 0 ? 3.6f : band == 1 ? 1.7f : 0.7f) * k * body, y = mid + (band - 1) * 1.7f * k * body + 0.7f * k * Sin(at * 23 + t * 4 + band);
                        int colour = band == 0 ? Solid(24, 96, 206) : band == 1 ? Solid(74, 184, 248) : Solid(236, 250, 255);
                        for (int py = Math.Max(sheet.Top, (int)(y - half - 1)); py <= Math.Min(sheet.Bottom - 1, (int)(y + half + 1)); py++)
                        {
                            float part = Math.Min(1, half + 0.5f - Math.Abs(py + 0.5f - y));
                            if (part > 0) sheet.Dot(py * w + px, colour, part * (band == 0 ? 0.62f : 0.85f) * Math.Min(1, body * 1.5f));
                        }
                    }
                }
                for (int i = 0; i < 9; i++) // drops thrown off
                {
                    float at = 0.25f + 0.7f * Luck(i + n * 9, 7), life = Mod(t * (0.9 + 0.5 * Luck(i, 8)) + Luck(i, 9), 1), y = r.Y + r.Height / 2 + r.Height * 0.31f * Sin(at * 7.5 + lean - t * 1.5) * (0.35f + 0.65f * at) - (4 + 12 * life - 9 * life * life) * k * (i % 2 == 0 ? 1 : -1);
                    sheet.Spot(x0 + at * length - life * 9 * k, y, 1.25f * k, Solid(190, 234, 255), Sin(life * Math.PI) * 0.9f, 0.4f, false);
                }
            }
        }

        // Balls of energy with a tail, in two colours that pass each other.
        static void Wisps(double t, float gap, int one, int two)
        {
            for (int i = 0; i < Math.Max(2, r.Width / k / gap); i++)
            {
                bool right = i % 2 == 0;
                int c = right ? one : two;
                float length = r.Width + 110 * k, way = Mod(Luck(i, 1) * length + t * (17 + 17 * Luck(i, 2)) * k, length), beat = 0.85f + 0.15f * Sin(t * 6 + i);
                for (int j = 15; j >= 0; j--)
                {
                    float along = way - j * 3.1f * k, x = right ? r.X - 40 * k + along : r.Right + 40 * k - along;
                    float y = r.Y + r.Height / 2 + r.Height * 0.36f * Sin(along / k * 0.045 + i * 1.9 + 0.5 * Sin(t * 0.5 + i)), size = (6.2f - j * 0.33f) * k * beat;
                    sheet.Spot(x, y, size, c, 0.30f * (1 - j / 16f));
                    if (j == 0) { sheet.Spot(x, y, 9 * k, c, 0.35f * beat); sheet.Spot(x, y, 2.6f * k, Tone(255, 246, 255), 0.95f, 0.3f); }
                }
            }
        }

        // Something hits the barrier: a ring runs through its cells, and they fade one after the other.
        static void Hexes(double t, Theme now)
        {
            Glow(0.5f + 0.5f * Sin(t * 0.13), 1, 100, Tone(120, 60, 220), 0.22f);
            float left = (scene.Plate.X + 2.4f) * k, top = (scene.Plate.Y + 2.4f) * k;
            for (int j = 0; j < 2; j++)
            {
                double every = 3.6 + j * 1.3;
                int hit = (int)((long)Math.Floor(t / every) & 0xffff);
                float p = (float)(t % every), reach = 185 * k * (float)Math.Sqrt(p), cx = r.X + (0.06f + 0.88f * Luck(hit, j)) * r.Width, cy = r.Y + (0.2f + 0.6f * Luck(hit, j + 3)) * r.Height, fade = Math.Max(0, 1 - p / 2.6f);
                if (fade <= 0) continue;
                if (p < 0.6f) sheet.Spot(cx, cy, (24 + 22 * p) * k, Tone(255, 190, 90), 0.7f * Soft(p / 0.12f) * (1 - p / 0.6f));
                int from = Math.Max(0, (int)((cx - reach - left) / (12 * k)) - 1), to = (int)((Math.Min(r.Right, cx + reach) - left) / (12 * k)) + 1;
                for (int row = 0; top + row * 10.4f * k < r.Bottom + 7 * k; row++)
                    for (int i = from; i <= to; i++)
                    {
                        float x = left + (row % 2 * 6 + i * 12) * k, y = top + row * 10.4f * k, dx = x - cx, dy = y - cy, far = reach - (float)Math.Sqrt(dx * dx + dy * dy);
                        if (far < -10 * k || far > 62 * k) continue;
                        float shown = (far < 0 ? 1 + far / (10 * k) : 1 - far / (62 * k)) * fade;
                        if (shown > 0.03f) sheet.Stamp(cast[0], x, y, 0, 1, 1, shown * shown * 0.95f, true);
                    }
            }
            Pulse(t, r.Bottom - 0.6f * k, 150, Sheet.Pre(now.Good));
        }
    }
}
