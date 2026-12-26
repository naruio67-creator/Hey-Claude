// The themes: colours, metalwork and emblems for forces of the Imperium. All of it is drawn here, in code.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMeter
{
    enum Corner { Cut, Round, Scoop, Ogee, Step, Hewn, Armour, Soft }
    enum Emblem { Skull, Omega, BloodDrop, WingedSword, Wolf, Machine, Lily, GasMask,
        Fist, Cross, Drake, Eagle, Ankh, Ork, EightPoints,
        Leaf, StarOrb, StrawHat, CrossedWings, FoxMask, Eye, HornedHelm, Bars, Sign }
    enum Rim { Cog, Laurel, Gems, Points, Fangs, HeavyCog, Halo, Bolts,
        Bastion, Chain, Flames, Sunburst, Glyphs, Scrap, Arrows,
        Blades, Aura, ShipWheel, Bricks, SwordGuard, Beads, Segments, None }
    enum Finish { Plain, Fluted, Drips, Scales, Knotwork, Circuits, Lattice, Camouflage,
        Hazard, Crosses, Embers, Filigree, Runes, Dags, Cracks,
        Swirls, Lightning, Waves, Wall, Checks, Smoke, Hexes }
    enum Token { Wax, Fang, Cog, DogTags,
        Hammer, Plume, Scarab, Tusks, Pendant,
        Kunai, Orb, Anchor, Key, Earring, Talisman, Plug, Gear }

    partial class Theme
    {
        public string Name, About;
        public string Set = "Imperium";         // its page in the theme window
        public bool Modern;                     // plain lettering instead of carved capitals
        public Corner Corner;
        public Emblem Emblem;
        public Rim Rim;
        public Finish Finish;
        public Token Token;
        public Motion Motion;
        public Color TrimLight, Trim, TrimDark; // edges, rivets, dial
        public Color PlateTop, PlateBottom;     // the bar
        public Color Metal, Button;             // windows and menu
        public Color Accent, AccentDark;        // what is pointed at, and pressed
        public Color Ink, Faded, Good;
        public Color Arc, Well;                 // the dial's week, and what it lies in
        public Color Wax = Rgb(226, 48, 40), WaxDark = Rgb(104, 8, 14);
        public Color Warn = Rgb(255, 184, 48), Bad = Rgb(255, 88, 66), Asleep = Rgb(128, 138, 122);
        // Hey Claude's own look: no metal and no carving, only soft shapes and plain letters.
        public bool Clean;
        public Color Digits, Wave, Mark, Track, Field; // the numbers, the ribbon, the three bars, the ring's bed, and what is typed or ticked in

        static Color Rgb(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }

        public static readonly List<Theme> All = new List<Theme>
        {
            new Theme
            {
                Name = "Imperium", About = "Black iron, brass and bone", Motion = Motion.Sparks,
                Corner = Corner.Cut, Emblem = Emblem.Skull, Rim = Rim.Cog, Finish = Finish.Plain, Token = Token.Wax,
                TrimLight = Rgb(240, 207, 122), Trim = Rgb(184, 138, 58), TrimDark = Rgb(92, 62, 22),
                PlateTop = Rgb(58, 55, 54), PlateBottom = Rgb(20, 18, 19), Metal = Rgb(32, 29, 30), Button = Rgb(54, 49, 48),
                Accent = Rgb(122, 16, 18), AccentDark = Rgb(84, 8, 12),
                Ink = Rgb(236, 221, 184), Faded = Rgb(181, 164, 128), Good = Rgb(92, 240, 122),
                Arc = Rgb(226, 40, 32), Well = Rgb(14, 11, 12)
            },
            new Theme
            {
                Name = "Ultramarines", About = "Cobalt, gold and laurels", Motion = Motion.Gleam,
                Corner = Corner.Round, Emblem = Emblem.Omega, Rim = Rim.Laurel, Finish = Finish.Fluted, Token = Token.Wax,
                TrimLight = Rgb(255, 226, 138), Trim = Rgb(208, 162, 62), TrimDark = Rgb(108, 72, 18),
                PlateTop = Rgb(44, 92, 200), PlateBottom = Rgb(12, 30, 92), Metal = Rgb(14, 26, 64), Button = Rgb(28, 50, 112),
                Accent = Rgb(34, 92, 206), AccentDark = Rgb(16, 54, 136),
                Ink = Rgb(244, 242, 232), Faded = Rgb(178, 196, 232), Good = Rgb(112, 228, 255),
                Arc = Rgb(84, 176, 255), Well = Rgb(8, 16, 44)
            },
            new Theme
            {
                Name = "Blood Angels", About = "Crimson, gold and spilled blood", Motion = Motion.Drops,
                Corner = Corner.Scoop, Emblem = Emblem.BloodDrop, Rim = Rim.Gems, Finish = Finish.Drips, Token = Token.Wax,
                TrimLight = Rgb(255, 224, 140), Trim = Rgb(212, 158, 58), TrimDark = Rgb(112, 64, 16),
                PlateTop = Rgb(178, 26, 28), PlateBottom = Rgb(70, 6, 12), Metal = Rgb(44, 10, 14), Button = Rgb(88, 18, 22),
                Accent = Rgb(182, 26, 30), AccentDark = Rgb(120, 12, 16),
                Ink = Rgb(252, 236, 208), Faded = Rgb(230, 184, 156), Good = Rgb(126, 240, 136),
                Arc = Rgb(255, 58, 46), Well = Rgb(24, 4, 6), Wax = Rgb(250, 206, 104), WaxDark = Rgb(138, 82, 18)
            },
            new Theme
            {
                Name = "Dark Angels", About = "Forest green, bone and secrets", Motion = Motion.Feathers,
                Corner = Corner.Ogee, Emblem = Emblem.WingedSword, Rim = Rim.Points, Finish = Finish.Scales, Token = Token.Wax,
                TrimLight = Rgb(244, 234, 206), Trim = Rgb(190, 172, 130), TrimDark = Rgb(94, 82, 54),
                PlateTop = Rgb(26, 92, 60), PlateBottom = Rgb(6, 34, 22), Metal = Rgb(12, 32, 24), Button = Rgb(24, 60, 44),
                Accent = Rgb(128, 24, 28), AccentDark = Rgb(86, 12, 16),
                Ink = Rgb(242, 234, 210), Faded = Rgb(176, 188, 160), Good = Rgb(126, 244, 160),
                Arc = Rgb(228, 52, 44), Well = Rgb(6, 18, 13)
            },
            new Theme
            {
                Name = "Space Wolves", About = "Fenrisian ice, steel and fangs", Motion = Motion.Snow,
                Corner = Corner.Hewn, Emblem = Emblem.Wolf, Rim = Rim.Fangs, Finish = Finish.Knotwork, Token = Token.Fang,
                TrimLight = Rgb(232, 240, 246), Trim = Rgb(148, 164, 178), TrimDark = Rgb(62, 74, 86),
                PlateTop = Rgb(104, 128, 148), PlateBottom = Rgb(38, 52, 68), Metal = Rgb(30, 40, 51), Button = Rgb(54, 70, 86),
                Accent = Rgb(52, 104, 146), AccentDark = Rgb(30, 68, 100),
                Ink = Rgb(246, 250, 252), Faded = Rgb(198, 212, 224), Good = Rgb(156, 232, 255),
                Arc = Rgb(255, 190, 60), Well = Rgb(16, 23, 31)
            },
            new Theme
            {
                Name = "Adeptus Mechanicus", About = "Martian rust, copper and code", Motion = Motion.Code,
                Corner = Corner.Step, Emblem = Emblem.Machine, Rim = Rim.HeavyCog, Finish = Finish.Circuits, Token = Token.Cog,
                TrimLight = Rgb(248, 178, 122), Trim = Rgb(180, 102, 58), TrimDark = Rgb(84, 40, 20),
                PlateTop = Rgb(84, 34, 24), PlateBottom = Rgb(22, 13, 13), Metal = Rgb(28, 19, 18), Button = Rgb(58, 34, 28),
                Accent = Rgb(148, 48, 22), AccentDark = Rgb(98, 28, 12),
                Ink = Rgb(244, 224, 204), Faded = Rgb(196, 160, 138), Good = Rgb(74, 255, 150),
                Arc = Rgb(74, 255, 150), Well = Rgb(11, 15, 14)
            },
            new Theme
            {
                Name = "Adepta Sororitas", About = "Black lacquer, ivory and roses", Motion = Motion.Petals,
                Corner = Corner.Ogee, Emblem = Emblem.Lily, Rim = Rim.Halo, Finish = Finish.Lattice, Token = Token.Wax,
                TrimLight = Rgb(255, 250, 240), Trim = Rgb(206, 192, 176), TrimDark = Rgb(108, 94, 88),
                PlateTop = Rgb(52, 44, 54), PlateBottom = Rgb(12, 8, 14), Metal = Rgb(24, 19, 26), Button = Rgb(52, 40, 50),
                Accent = Rgb(164, 16, 46), AccentDark = Rgb(108, 6, 28),
                Ink = Rgb(250, 242, 230), Faded = Rgb(204, 184, 184), Good = Rgb(150, 244, 184),
                Arc = Rgb(236, 30, 68), Well = Rgb(14, 8, 14), Wax = Rgb(224, 24, 62), WaxDark = Rgb(98, 2, 26)
            },
            new Theme
            {
                Name = "Astra Militarum", About = "Olive drab, steel and lasguns", Motion = Motion.Tracers,
                Corner = Corner.Armour, Emblem = Emblem.GasMask, Rim = Rim.Bolts, Finish = Finish.Camouflage, Token = Token.DogTags,
                TrimLight = Rgb(230, 226, 192), Trim = Rgb(134, 130, 96), TrimDark = Rgb(58, 57, 38),
                PlateTop = Rgb(98, 106, 66), PlateBottom = Rgb(46, 52, 30), Metal = Rgb(35, 39, 26), Button = Rgb(62, 68, 44),
                Accent = Rgb(142, 78, 22), AccentDark = Rgb(98, 50, 12),
                Ink = Rgb(242, 238, 214), Faded = Rgb(200, 198, 162), Good = Rgb(186, 248, 96),
                Arc = Rgb(255, 146, 44), Well = Rgb(17, 19, 12)
            }
        };

        // The app's own two looks, with its own colours.
        static IEnumerable<Theme> Own()
        {
            yield return new Theme
            {
                Name = "Hey Claude", About = "Calm purple, like the app", Motion = Motion.Ribbon, Set = "Hey Claude", Modern = true, Clean = true,
                Corner = Corner.Soft, Emblem = Emblem.Bars, Rim = Rim.None, Finish = Finish.Plain, Token = Token.Gear,
                TrimLight = Rgb(255, 255, 255), Trim = Rgb(95, 74, 124), TrimDark = Rgb(77, 56, 104),
                PlateTop = Rgb(38, 23, 58), PlateBottom = Rgb(38, 23, 58), Metal = Rgb(38, 23, 58), Button = Rgb(76, 55, 105),
                Accent = Rgb(118, 88, 154), AccentDark = Rgb(95, 74, 124),
                Ink = Rgb(255, 255, 255), Faded = Rgb(194, 177, 211), Good = Rgb(205, 163, 245),
                Arc = Rgb(205, 163, 245), Well = Rgb(56, 38, 80), Warn = Rgb(255, 196, 92), Bad = Rgb(255, 122, 118), Asleep = Rgb(160, 142, 178),
                Digits = Rgb(255, 255, 255), Wave = Rgb(205, 163, 245), Mark = Rgb(205, 163, 245), Track = Rgb(84, 64, 112), Field = Rgb(56, 38, 80)
            };
            yield return new Theme
            {
                Name = "Hey Claude Light", About = "The same calm look, by day", Motion = Motion.RibbonByDay, Set = "Hey Claude", Modern = true, Clean = true,
                Corner = Corner.Soft, Emblem = Emblem.Bars, Rim = Rim.None, Finish = Finish.Plain, Token = Token.Gear,
                TrimLight = Rgb(42, 24, 51), Trim = Rgb(205, 187, 213), TrimDark = Rgb(229, 218, 234),
                PlateTop = Rgb(252, 249, 253), PlateBottom = Rgb(252, 249, 253), Metal = Rgb(245, 239, 248), Button = Rgb(236, 225, 241),
                Accent = Rgb(220, 200, 230), AccentDark = Rgb(204, 186, 214),
                Ink = Rgb(42, 24, 51), Faded = Rgb(111, 90, 121), Good = Rgb(122, 63, 168),
                Arc = Rgb(122, 63, 168), Well = Rgb(236, 225, 241), Warn = Rgb(158, 88, 0), Bad = Rgb(196, 40, 52), Asleep = Rgb(140, 124, 150),
                Digits = Rgb(42, 24, 51), Wave = Rgb(122, 63, 168), Mark = Rgb(122, 63, 168), Track = Rgb(220, 206, 228), Field = Rgb(255, 255, 255)
            };
        }

        static Theme()
        {
            All.InsertRange(0, Own());
            All.AddRange(MoreWarhammer());
            All.AddRange(Anime());
            foreach (Theme t in All) if (!t.Clean) { t.Tones = new[] { t.Ink, t.Arc, t.TrimLight, t.Good }; ThemeMore.All.TryGetValue(t.Name, out t.Scene); }
            All.AddRange(New());
            Now = All[0];
        }

        public static Theme Now;

        public static Theme Named(string name)
        {
            foreach (Theme t in All) if (t.Name == name) return t;
            return All[0];
        }

        // Draws something in this theme, whichever one is in use.
        public void Wear(Action draw)
        {
            Theme was = Now;
            Now = this;
            try { draw(); }
            finally { Now = was; }
        }
    }

    // The shapes that make the themes more than colours.
    static partial class Forge
    {
        static readonly Color Bone = Color.FromArgb(255, 250, 238, 208), BoneDark = Color.FromArgb(255, 158, 132, 92);

        static PointF Turn(float cx, float cy, float r, double angle)
        {
            return new PointF(cx + (float)Math.Cos(angle) * r, cy + (float)Math.Sin(angle) * r);
        }

        // While this is set, metal is drawn in one tone: the light is added afterwards, so that a rim can turn under it.
        public static bool OneTone;

        static LinearGradientBrush Shine(float cx, float cy, float r, Color light, Color dark)
        {
            if (OneTone) light = dark = Painter.Blend(light, dark, 0.5f);
            return new LinearGradientBrush(new RectangleF(cx - r - 1, cy - r - 1, 2 * r + 2, 2 * r + 2), light, dark, 65f);
        }

        // Every box in the app has this outline; c is the size of its corners.
        public static GraphicsPath Outline(RectangleF r, float c)
        {
            var p = new GraphicsPath();
            Corner kind = Theme.Now.Corner;
            c = Math.Min(kind == Corner.Soft ? c * 1.7f : c, Math.Min(r.Width, r.Height) / (kind == Corner.Soft ? 2.001f : 2.2f));
            if (kind == Corner.Round || kind == Corner.Scoop || kind == Corner.Soft)
            {
                bool round = kind != Corner.Scoop;
                float d = 2 * c;
                if (round)
                {
                    p.AddArc(r.X, r.Y, d, d, 180, 90);
                    p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                    p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                }
                else
                {
                    p.AddArc(r.X - c, r.Y - c, d, d, 90, -90);
                    p.AddArc(r.Right - c, r.Y - c, d, d, 180, -90);
                    p.AddArc(r.Right - c, r.Bottom - c, d, d, 270, -90);
                    p.AddArc(r.X - c, r.Bottom - c, d, d, 0, -90);
                }
                p.CloseFigure();
                return p;
            }
            if (kind == Corner.Ogee)
            {
                // A scooped corner between two small steps, like a gothic cartouche.
                float n = c * 0.28f, k = c - n, d = 2 * k;
                p.AddArc(r.X + n - k, r.Y + n - k, d, d, 90, -90);
                p.AddLine(r.X + c, r.Y, r.Right - c, r.Y);
                p.AddArc(r.Right - n - k, r.Y + n - k, d, d, 180, -90);
                p.AddLine(r.Right, r.Y + c, r.Right, r.Bottom - c);
                p.AddArc(r.Right - n - k, r.Bottom - n - k, d, d, 270, -90);
                p.AddLine(r.Right - c, r.Bottom, r.X + c, r.Bottom);
                p.AddArc(r.X + n - k, r.Bottom - n - k, d, d, 0, -90);
                p.AddLine(r.X, r.Bottom - c, r.X, r.Y + c);
                p.CloseFigure();
                return p;
            }
            var pts = new List<PointF>();
            for (int i = 0; i < 4; i++) // top left, top right, bottom right, bottom left
            {
                bool right = i == 1 || i == 2, bottom = i > 1;
                float x = right ? r.Right : r.X, y = bottom ? r.Bottom : r.Y, sx = right ? -1 : 1, sy = bottom ? -1 : 1;
                float a = c, b = c;
                if (kind == Corner.Hewn) { bool wide = i % 2 == 0; a = c * (wide ? 1.5f : 0.6f); b = c * (wide ? 0.8f : 0.5f); }
                if (kind == Corner.Armour) { a = c * 0.9f; b = c * 0.5f; }
                var side = new PointF(x, y + sy * b);
                var flat = new PointF(x + sx * a, y);
                var corner = new List<PointF> { side };
                if (kind == Corner.Step)
                {
                    corner.Add(new PointF(x + sx * c * 0.5f, y + sy * b));
                    corner.Add(new PointF(x + sx * c * 0.5f, y + sy * b * 0.5f));
                    corner.Add(new PointF(x + sx * a, y + sy * b * 0.5f));
                }
                corner.Add(flat);
                if (i % 2 == 1) corner.Reverse();
                pts.AddRange(corner);
            }
            p.AddPolygon(pts.ToArray());
            return p;
        }

        // What the plate is made of. Kept faint, so that the text on it stays easy to read.
        public static void Finish(Graphics g, GraphicsPath plate, RectangleF r)
        {
            Theme t = Theme.Now;
            if (t.Finish == ClaudeMeter.Finish.Plain) return;
            GraphicsState state = g.Save();
            g.SetClip(plate, CombineMode.Intersect);
            var dice = new Random(40); // the same marks every time
            Color light = t.TrimLight;
            switch (t.Finish)
            {
                case ClaudeMeter.Finish.Fluted:
                    for (float x = r.X + 6; x < r.Right; x += 9)
                        using (var b = new LinearGradientBrush(new RectangleF(x - 1, r.Y, 6, r.Height), Color.FromArgb(34, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0f))
                            g.FillRectangle(b, x, r.Y, 4, r.Height);
                    Gloss(g, r);
                    using (var pen = new Pen(Color.FromArgb(150, 244, 242, 232), 1.2f))
                    {
                        g.DrawLine(pen, r.X, r.Y + 4.2f, r.Right, r.Y + 4.2f);
                        g.DrawLine(pen, r.X, r.Bottom - 4.2f, r.Right, r.Bottom - 4.2f);
                    }
                    break;
                case ClaudeMeter.Finish.Drips:
                    Gloss(g, r);
                    using (var blood = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, 34), Color.FromArgb(235, 62, 0, 6), Color.FromArgb(120, 96, 0, 8), 90f))
                    using (var path = new GraphicsPath())
                    {
                        path.FillMode = FillMode.Winding;
                        path.AddRectangle(new RectangleF(r.X, r.Y, r.Width, 3.5f));
                        for (float x = r.X + 5; x < r.Right; x += 6 + dice.Next(12))
                        {
                            float w = 2 + (float)dice.NextDouble() * 2.4f, h = 6 + (float)dice.NextDouble() * dice.Next(6, 24);
                            path.AddBezier(x - w * 1.8f, r.Y + 3, x - w * 0.6f, r.Y + 4, x - w * 0.5f, r.Y + 5, x - w * 0.5f, r.Y + h - w);
                            path.AddArc(x - w * 0.72f, r.Y + h - w, w * 1.44f, w * 1.6f, 180, -180);
                            path.AddBezier(x + w * 0.5f, r.Y + h - w, x + w * 0.5f, r.Y + 5, x + w * 0.6f, r.Y + 4, x + w * 1.8f, r.Y + 3);
                            path.CloseFigure();
                        }
                        g.FillPath(blood, path);
                    }
                    break;
                case ClaudeMeter.Finish.Scales:
                    using (var pen = new Pen(Color.FromArgb(38, light), 0.9f))
                        for (int row = 0; r.Y + row * 5 < r.Bottom + 5; row++)
                            for (float x = r.X - 10 + row % 2 * 5; x < r.Right; x += 10) g.DrawArc(pen, x, r.Y + row * 5 - 6, 10, 10, 0, 180);
                    Gloss(g, r);
                    break;
                case ClaudeMeter.Finish.Knotwork:
                    using (var frost = new Pen(Color.FromArgb(60, 255, 255, 255), 0.9f))
                        for (int i = 0; i < r.Width / 38 + 1; i++)
                        {
                            float x = r.X + dice.Next((int)r.Width), y = r.Y;
                            for (int k = 0; k < 4; k++)
                            {
                                float nx = x + dice.Next(-7, 8), ny = y + dice.Next(3, 9);
                                g.DrawLine(frost, x, y, nx, ny);
                                if (k == 1) g.DrawLine(frost, nx, ny, nx + dice.Next(-9, 10), ny + 4);
                                x = nx; y = ny;
                            }
                        }
                    Braid(g, r.X, r.Right, r.Bottom - 4.6f, t);
                    break;
                case ClaudeMeter.Finish.Circuits:
                    using (var trace = new Pen(Color.FromArgb(95, t.Good), 0.9f))
                    using (var node = new SolidBrush(Color.FromArgb(150, t.Good)))
                        for (float x = r.X + 8; x < r.Right; x += 13 + dice.Next(9))
                        {
                            bool down = dice.Next(2) == 0;
                            float y0 = down ? r.Y : r.Bottom - 5, dir = down ? 1 : -1, len = 2 + dice.Next(3), slant = 2 + dice.Next(4), run = 6 + dice.Next(16);
                            var end = new PointF(x + slant + run, y0 + dir * (len + slant));
                            g.DrawLines(trace, new[] { new PointF(x, y0), new PointF(x, y0 + dir * len), new PointF(x + slant, end.Y), end });
                            g.FillEllipse(node, end.X - 1.5f, end.Y - 1.5f, 3, 3);
                        }
                    using (var dark = new SolidBrush(Color.FromArgb(220, 16, 12, 10))) g.FillRectangle(dark, r.X, r.Bottom - 5, r.Width, 5);
                    using (var stripe = new SolidBrush(Color.FromArgb(215, 226, 160, 40)))
                        for (float x = r.X; x < r.Right + 6; x += 9)
                            g.FillPolygon(stripe, new[] { new PointF(x, r.Bottom), new PointF(x + 4.5f, r.Bottom), new PointF(x + 8.5f, r.Bottom - 4.6f), new PointF(x + 4, r.Bottom - 4.6f) });
                    break;
                case ClaudeMeter.Finish.Lattice:
                    using (var pen = new Pen(Color.FromArgb(105, 190, 20, 56), 0.9f))
                        for (float x = r.X - r.Height; x < r.Right + r.Height; x += 13)
                        {
                            g.DrawLine(pen, x, r.Y, x + r.Height, r.Bottom);
                            g.DrawLine(pen, x, r.Bottom, x + r.Height, r.Y);
                        }
                    Gloss(g, r);
                    break;
                case ClaudeMeter.Finish.Camouflage:
                    var paints = new[] { Color.FromArgb(120, 44, 50, 26), Color.FromArgb(110, 98, 76, 44), Color.FromArgb(85, 142, 148, 96) };
                    for (int i = 0; i < r.Width * r.Height / 330 + 3; i++)
                    {
                        float x = r.X + (float)dice.NextDouble() * r.Width, y = r.Y + (float)dice.NextDouble() * r.Height;
                        var blob = new PointF[7];
                        for (int k = 0; k < blob.Length; k++)
                        {
                            double a = k * 2 * Math.PI / blob.Length;
                            float reach = 5 + dice.Next(9);
                            blob[k] = new PointF(x + (float)Math.Cos(a) * reach * 1.7f, y + (float)Math.Sin(a) * reach * 0.7f);
                        }
                        using (var b = new SolidBrush(paints[i % 3])) g.FillClosedCurve(b, blob);
                    }
                    using (var scratch = new Pen(Color.FromArgb(120, 214, 212, 190), 0.7f))
                        for (int i = 0; i < r.Width / 30 + 2; i++)
                        {
                            float x = r.X + dice.Next((int)r.Width), y = r.Y + dice.Next((int)r.Height);
                            g.DrawLine(scratch, x, y, x + 3 + dice.Next(7), y - 1 - dice.Next(3));
                        }
                    break;
                default: MoreFinishes(g, r, dice); break;
            }
            g.Restore(state);
        }

        static void Gloss(Graphics g, RectangleF r)
        {
            var top = new RectangleF(r.X, r.Y, r.Width, r.Height * 0.46f);
            using (var b = new LinearGradientBrush(RectangleF.Inflate(top, 1, 1), Color.FromArgb(62, 255, 255, 255), Color.FromArgb(6, 255, 255, 255), 90f))
                g.FillRectangle(b, top);
        }

        static void Braid(Graphics g, float from, float to, float y, Theme t)
        {
            foreach (int strand in new[] { 0, 1 })
            {
                var pts = new List<PointF>();
                for (float x = from; x <= to + 3; x += 1.5f) pts.Add(new PointF(x, y + (float)Math.Sin((x - from) * 0.42 + strand * Math.PI) * 2.3f));
                if (pts.Count < 2) return;
                using (var shade = new Pen(Color.FromArgb(170, 18, 26, 36), 2.6f)) g.DrawLines(shade, pts.ToArray());
                using (var pen = new Pen(Color.FromArgb(230, t.Trim), 1.2f)) g.DrawLines(pen, pts.ToArray());
            }
        }

        // The metalwork around the dial, out to r. What is inside 0.82 r is covered afterwards.
        public static void DrawRim(Graphics g, float cx, float cy, float r)
        {
            Theme t = Theme.Now;
            if (t.Rim == Rim.None) return;
            using (var metal = Shine(cx, cy, r, t.TrimLight, t.TrimDark))
            using (var line = new Pen(Color.FromArgb(255, t.TrimDark.R / 3, t.TrimDark.G / 3, t.TrimDark.B / 3), Math.Max(0.5f, r * 0.03f)) { LineJoin = LineJoin.Round })
            {
                switch (t.Rim)
                {
                    case Rim.Cog: Teeth(g, cx, cy, r, 16, 0.90f, metal, line); break;
                    case Rim.HeavyCog:
                        Teeth(g, cx, cy, r, 10, 0.86f, metal, line);
                        break;
                    case Rim.Laurel:
                        Disc(g, cx, cy, r * 0.87f, metal, line);
                        using (var leaf = Shine(cx, cy, r, t.TrimLight, t.Trim))
                            for (int i = 0; i < 9; i++)
                                foreach (int side in new[] { -1, 1 })
                                {
                                    // From the bottom up both sides, leaving the top open.
                                    double a = Math.PI / 2 + side * (0.16 + i * 0.315);
                                    PointF root = Turn(cx, cy, r * 0.86f, a), tip = Turn(cx, cy, r * 1.0f, a + side * 0.30);
                                    PointF outer = Turn(cx, cy, r * 1.03f, a + side * 0.10), inner = Turn(cx, cy, r * 0.84f, a + side * 0.22);
                                    using (var p = new GraphicsPath())
                                    {
                                        p.AddBezier(root, outer, outer, tip);
                                        p.AddBezier(tip, inner, inner, root);
                                        g.FillPath(leaf, p);
                                        g.DrawPath(line, p);
                                    }
                                }
                        break;
                    case Rim.Gems:
                        Disc(g, cx, cy, r * 0.94f, metal, line);
                        for (int i = 0; i < 8; i++)
                        {
                            PointF at = Turn(cx, cy, r * 0.90f, i * Math.PI / 4 + Math.PI / 8);
                            float k = r * 0.10f;
                            using (var setting = Shine(at.X, at.Y, k, t.TrimLight, t.Trim)) g.FillEllipse(setting, at.X - k, at.Y - k, 2 * k, 2 * k);
                            g.DrawEllipse(line, at.X - k, at.Y - k, 2 * k, 2 * k);
                            float q = k * 0.62f;
                            using (var gem = Shine(at.X, at.Y, q, Color.FromArgb(255, 255, 110, 96), Color.FromArgb(255, 130, 0, 10))) g.FillEllipse(gem, at.X - q, at.Y - q, 2 * q, 2 * q);
                        }
                        break;
                    case Rim.Points:
                        // Four gothic points with smaller ones between.
                        Star(g, cx, cy, r, r * 0.86f, 4, 0.13, metal, line);
                        Star(g, cx, cy, r * 0.96f, r * 0.86f, 4, 0.10, metal, line, Math.PI / 4);
                        Disc(g, cx, cy, r * 0.89f, metal, line);
                        break;
                    case Rim.Halo:
                        Star(g, cx, cy, r, r * 0.82f, 12, 0.10, metal, line);
                        Star(g, cx, cy, r * 0.94f, r * 0.82f, 12, 0.07, metal, line, Math.PI / 12);
                        Disc(g, cx, cy, r * 0.86f, metal, line);
                        break;
                    case Rim.Fangs:
                        using (var tooth = Shine(cx, cy, r, Bone, BoneDark))
                            for (int i = 0; i < 12; i++)
                            {
                                double a = i * Math.PI / 6 + 0.26;
                                var fang = new[] { Turn(cx, cy, r * 0.84f, a - 0.13), Turn(cx, cy, r * 0.95f, a - 0.03), Turn(cx, cy, r * 1.02f, a + 0.06), Turn(cx, cy, r * 0.94f, a + 0.09), Turn(cx, cy, r * 0.84f, a + 0.13) };
                                g.FillPolygon(tooth, fang);
                                g.DrawPolygon(line, fang);
                            }
                        Disc(g, cx, cy, r * 0.87f, metal, line);
                        break;
                    case Rim.Bolts:
                        var eight = new PointF[8];
                        for (int i = 0; i < 8; i++) eight[i] = Turn(cx, cy, r, i * Math.PI / 4 + Math.PI / 8);
                        g.FillPolygon(metal, eight);
                        g.DrawPolygon(line, eight);
                        for (int i = 0; i < 8; i++)
                        {
                            PointF at = Turn(cx, cy, r * 0.905f, i * Math.PI / 4 + Math.PI / 8);
                            float k = r * 0.062f;
                            using (var b = new SolidBrush(Color.FromArgb(255, 40, 40, 28))) g.FillEllipse(b, at.X - k, at.Y - k, 2 * k, 2 * k);
                            using (var b = new SolidBrush(t.TrimLight)) g.FillEllipse(b, at.X - k * 0.7f, at.Y - k * 0.9f, k * 1.2f, k * 1.2f);
                        }
                        break;
                    default: MoreRims(g, cx, cy, r, metal, line); break;
                }
            }
        }

        static void Disc(Graphics g, float cx, float cy, float r, Brush fill, Pen line)
        {
            g.FillEllipse(fill, cx - r, cy - r, 2 * r, 2 * r);
            g.DrawEllipse(line, cx - r, cy - r, 2 * r, 2 * r);
        }

        static void Teeth(Graphics g, float cx, float cy, float r, int n, float root, Brush fill, Pen line)
        {
            var pts = new List<PointF>();
            for (int i = 0; i < n; i++)
                foreach (var k in new[] { new PointF(-0.30f, root), new PointF(-0.22f, 1f), new PointF(0.22f, 1f), new PointF(0.30f, root) })
                    pts.Add(Turn(cx, cy, r * k.Y, (i + k.X) * 2 * Math.PI / n));
            g.FillPolygon(fill, pts.ToArray());
            g.DrawPolygon(line, pts.ToArray());
        }

        static void Star(Graphics g, float cx, float cy, float r, float root, int n, double half, Brush fill, Pen line, double turn = 0)
        {
            for (int i = 0; i < n; i++)
            {
                double a = i * 2 * Math.PI / n + turn;
                var ray = new[] { Turn(cx, cy, root * 0.9f, a - half * 1.5), Turn(cx, cy, r, a), Turn(cx, cy, root * 0.9f, a + half * 1.5) };
                g.FillPolygon(fill, ray);
                g.DrawPolygon(line, ray);
            }
        }

        // The emblem, inside a circle of radius u.
        public static void DrawEmblem(Graphics g, float cx, float cy, float u)
        {
            switch (Theme.Now.Emblem)
            {
                case Emblem.Omega: Omega(g, cx, cy, u); break;
                case Emblem.BloodDrop: BloodDrop(g, cx, cy, u); break;
                case Emblem.WingedSword: WingedSword(g, cx, cy, u); break;
                case Emblem.Wolf: Wolf(g, cx, cy, u); break;
                case Emblem.Machine: Machine(g, cx, cy, u); break;
                case Emblem.Lily: Lily(g, cx, cy, u); break;
                case Emblem.GasMask: GasMask(g, cx, cy, u); break;
                case Emblem.Skull: Painter.Skull(g, cx, cy, u); break;
                case Emblem.Bars: Bars(g, cx, cy, u); break;
                case Emblem.Sign: Sign(g, cx, cy, u); break;
                default: MoreEmblems(g, cx, cy, u); break;
            }
        }

        // The app's mark: two tall bars with a short one between them.
        static void Bars(Graphics g, float cx, float cy, float u)
        {
            using (var pen = new Pen(Theme.Now.Mark, 0.30f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (int i in new[] { -1, 0, 1 }) { float tall = (i == 0 ? 0.15f : 0.54f) * u; g.DrawLine(pen, cx + i * 0.55f * u, cy - tall, cx + i * 0.55f * u, cy + tall); }
        }

        static void Fill(Graphics g, GraphicsPath p, Color light, Color dark, float cx, float cy, float u)
        {
            using (var b = new LinearGradientBrush(new RectangleF(cx - 1.2f * u, cy - 1.2f * u, 2.4f * u, 2.4f * u), light, dark, 90f)) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(210, dark.R / 4, dark.G / 4, dark.B / 4), Math.Max(0.4f, u * 0.05f)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
        }

        static void Glow(Graphics g, float x, float y, float r, Color c)
        {
            using (var b = new SolidBrush(Color.FromArgb(80, c))) g.FillEllipse(b, x - 1.9f * r, y - 1.9f * r, 3.8f * r, 3.8f * r);
            using (var b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
            using (var b = new SolidBrush(Color.FromArgb(190, 255, 255, 255))) g.FillEllipse(b, x - r * 0.55f, y - r * 0.6f, r * 0.7f, r * 0.7f);
        }

        static void Omega(Graphics g, float cx, float cy, float u)
        {
            using (var p = new GraphicsPath())
            {
                // The last letter turned over, cut like a carved capital.
                p.AddArc(cx - 0.88f * u, cy - 0.78f * u, 1.76f * u, 1.72f * u, -50, 280);
                p.AddLine(cx - 0.95f * u, cy - 0.58f * u, cx - 0.95f * u, cy - 0.92f * u);
                p.AddLine(cx - 0.14f * u, cy - 0.92f * u, cx - 0.14f * u, cy - 0.60f * u);
                p.AddArc(cx - 0.52f * u, cy - 0.46f * u, 1.04f * u, 1.06f * u, 236, -292);
                p.AddLine(cx + 0.14f * u, cy - 0.60f * u, cx + 0.14f * u, cy - 0.92f * u);
                p.AddLine(cx + 0.95f * u, cy - 0.92f * u, cx + 0.95f * u, cy - 0.58f * u);
                p.CloseFigure();
                Fill(g, p, Color.White, Color.FromArgb(255, 176, 196, 226), cx, cy, u);
            }
        }

        // One wing of long feathers. side is -1 for the left one.
        static void Wing(Graphics g, float cx, float cy, float u, int side, float lift, Color light, Color dark)
        {
            for (int i = 0; i < 4; i++)
            {
                float k = i / 3f;
                PointF root = new PointF(cx + side * 0.16f * u, cy + (0.02f + 0.16f * i) * u);
                PointF tip = new PointF(cx + side * (1.06f - 0.17f * i) * u, cy + (-lift + (lift + 0.40f) * k) * u);
                PointF bend = new PointF(cx + side * (0.42f + 0.05f * i) * u, cy + (-lift * 0.72f + (lift * 0.72f + 0.14f) * k) * u);
                using (var p = new GraphicsPath())
                {
                    p.AddBezier(root, bend, new PointF(bend.X + side * 0.2f * u, bend.Y - 0.10f * u), tip);
                    p.AddBezier(tip, new PointF(tip.X - side * 0.02f * u, tip.Y + 0.26f * u), new PointF(bend.X + side * 0.1f * u, bend.Y + 0.42f * u), new PointF(root.X, root.Y + 0.2f * u));
                    p.CloseFigure();
                    Fill(g, p, light, dark, cx, cy, u);
                }
            }
        }

        static void BloodDrop(Graphics g, float cx, float cy, float u)
        {
            Theme t = Theme.Now;
            foreach (int side in new[] { -1, 1 }) Wing(g, cx, cy, u, side, 0.72f, t.TrimLight, t.Trim);
            using (var p = new GraphicsPath())
            {
                p.AddBezier(cx, cy - 0.98f * u, cx + 0.10f * u, cy - 0.45f * u, cx + 0.52f * u, cy - 0.02f * u, cx + 0.50f * u, cy + 0.42f * u);
                p.AddArc(cx - 0.50f * u, cy - 0.10f * u, 1.0f * u, 1.04f * u, 0, 180);
                p.AddBezier(cx - 0.50f * u, cy + 0.42f * u, cx - 0.52f * u, cy - 0.02f * u, cx - 0.10f * u, cy - 0.45f * u, cx, cy - 0.98f * u);
                p.CloseFigure();
                Fill(g, p, Color.FromArgb(255, 255, 92, 78), Color.FromArgb(255, 136, 0, 12), cx, cy, u);
            }
            using (var b = new SolidBrush(Color.FromArgb(190, 255, 236, 226)))
                g.FillEllipse(b, cx - 0.28f * u, cy + 0.12f * u, 0.17f * u, 0.36f * u);
        }

        static void WingedSword(Graphics g, float cx, float cy, float u)
        {
            foreach (int side in new[] { -1, 1 }) Wing(g, cx, cy - 0.12f * u, u, side, 0.50f, Color.FromArgb(255, 255, 250, 236), Color.FromArgb(255, 184, 166, 128));
            using (var p = new GraphicsPath())
            {
                p.AddPolygon(new[]
                {
                    new PointF(cx - 0.15f * u, cy - 0.42f * u), new PointF(cx + 0.15f * u, cy - 0.42f * u), new PointF(cx + 0.13f * u, cy + 0.72f * u),
                    new PointF(cx, cy + 1.06f * u), new PointF(cx - 0.13f * u, cy + 0.72f * u)
                });
                Fill(g, p, Color.White, Color.FromArgb(255, 150, 164, 168), cx, cy, u);
            }
            using (var pen = new Pen(Color.FromArgb(170, 60, 80, 78), Math.Max(0.4f, 0.05f * u))) g.DrawLine(pen, cx, cy - 0.36f * u, cx, cy + 0.8f * u);
            using (var p = new GraphicsPath { FillMode = FillMode.Winding })
            {
                p.AddRectangle(new RectangleF(cx - 0.42f * u, cy - 0.54f * u, 0.84f * u, 0.17f * u));
                p.AddRectangle(new RectangleF(cx - 0.07f * u, cy - 0.92f * u, 0.14f * u, 0.40f * u));
                Fill(g, p, Color.FromArgb(255, 236, 84, 70), Color.FromArgb(255, 120, 12, 16), cx, cy, u);
            }
            Glow(g, cx, cy - 0.94f * u, 0.11f * u, Color.FromArgb(255, 240, 64, 52));
        }

        static void Wolf(Graphics g, float cx, float cy, float u)
        {
            Func<float, float, PointF> at = (x, y) => new PointF(cx + x * u, cy + y * u);
            Func<int, PointF[], PointF[]> flip = (side, pts) => Array.ConvertAll(pts, q => new PointF(cx + (q.X - cx) * side, q.Y));
            using (var p = new GraphicsPath())
            {
                var half = new[]
                {
                    at(0, -0.46f), at(0.26f, -0.56f), at(0.66f, -1.02f), at(0.76f, -0.40f), at(1.0f, 0.02f), at(0.78f, 0.08f),
                    at(0.88f, 0.38f), at(0.58f, 0.36f), at(0.54f, 0.62f), at(0.30f, 0.62f), at(0.20f, 0.96f), at(0, 1.04f)
                };
                var all = new List<PointF>(half);
                PointF[] left = flip(-1, half);
                for (int i = left.Length - 2; i > 0; i--) all.Add(left[i]);
                p.AddPolygon(all.ToArray());
                Fill(g, p, Color.FromArgb(255, 244, 250, 254), Color.FromArgb(255, 112, 132, 152), cx, cy, u);
            }
            using (var ear = new SolidBrush(Color.FromArgb(255, 74, 90, 108)))
            using (var brow = new SolidBrush(Color.FromArgb(255, 96, 116, 136)))
            using (var muzzle = new SolidBrush(Color.FromArgb(255, 250, 252, 253)))
            using (var dark = new SolidBrush(Color.FromArgb(255, 20, 26, 34)))
            {
                foreach (int side in new[] { -1, 1 })
                {
                    g.FillPolygon(ear, flip(side, new[] { at(0.40f, -0.58f), at(0.62f, -0.84f), at(0.65f, -0.46f) }));
                    g.FillPolygon(brow, flip(side, new[] { at(0.06f, -0.34f), at(0.70f, -0.36f), at(0.60f, -0.06f), at(0.16f, 0.10f) }));
                    g.FillPolygon(dark, flip(side, new[] { at(0.18f, 0.02f), at(0.60f, -0.24f), at(0.54f, 0.06f), at(0.30f, 0.14f) }));
                }
                g.FillPolygon(muzzle, new[] { at(-0.16f, 0.06f), at(0.16f, 0.06f), at(0.30f, 0.60f), at(0, 0.98f), at(-0.30f, 0.60f) });
                g.FillPolygon(dark, new[] { at(-0.20f, 0.46f), at(0.20f, 0.46f), at(0.08f, 0.68f), at(-0.08f, 0.68f) });
                using (var pen = new Pen(dark, Math.Max(0.5f, 0.06f * u))) g.DrawLine(pen, at(0, 0.66f), at(0, 0.88f));
            }
            foreach (int side in new[] { -1, 1 }) Glow(g, cx + side * 0.41f * u, cy - 0.01f * u, 0.095f * u, Color.FromArgb(255, 255, 196, 40));
        }

        // Half skull, half engine.
        static void Machine(Graphics g, float cx, float cy, float u)
        {
            Theme t = Theme.Now;
            Painter.Skull(g, cx, cy, u);
            GraphicsState state = g.Save();
            g.SetClip(new RectangleF(cx, cy - 1.2f * u, 1.3f * u, 2.4f * u), CombineMode.Intersect);
            using (var metal = Shine(cx + 0.35f * u, cy, u, Color.FromArgb(255, 150, 152, 150), Color.FromArgb(255, 34, 38, 40)))
            using (var line = new Pen(Color.FromArgb(255, 14, 14, 14), Math.Max(0.4f, 0.05f * u)))
            {
                var plate = new[]
                {
                    new PointF(cx, cy - 0.98f * u), new PointF(cx + 0.50f * u, cy - 0.86f * u), new PointF(cx + 0.90f * u, cy - 0.40f * u), new PointF(cx + 0.90f * u, cy + 0.24f * u),
                    new PointF(cx + 0.52f * u, cy + 0.50f * u), new PointF(cx + 0.46f * u, cy + 0.90f * u), new PointF(cx, cy + 0.98f * u)
                };
                g.FillPolygon(metal, plate);
                g.DrawPolygon(line, plate);
                g.DrawLine(line, cx + 0.06f * u, cy - 0.44f * u, cx + 0.86f * u, cy - 0.44f * u);
                for (int i = 0; i < 4; i++) g.DrawLine(line, cx + 0.08f * u, cy + (0.52f + i * 0.12f) * u, cx + 0.44f * u, cy + (0.52f + i * 0.12f) * u);
                using (var b = new SolidBrush(Color.FromArgb(255, 12, 16, 15))) g.FillEllipse(b, cx + 0.10f * u, cy - 0.28f * u, 0.64f * u, 0.64f * u);
                using (var ring = new Pen(t.Trim, Math.Max(0.5f, 0.10f * u))) g.DrawEllipse(ring, cx + 0.12f * u, cy - 0.26f * u, 0.60f * u, 0.60f * u);
            }
            using (var seam = new Pen(t.TrimLight, Math.Max(0.5f, 0.08f * u))) g.DrawLine(seam, cx, cy - 0.96f * u, cx, cy + 0.96f * u);
            g.Restore(state);
            using (var b = new SolidBrush(Color.FromArgb(255, 24, 14, 12))) g.FillEllipse(b, cx - 0.62f * u, cy - 0.22f * u, 0.48f * u, 0.50f * u);
            Glow(g, cx + 0.42f * u, cy + 0.04f * u, 0.15f * u, t.Good);
        }

        static void Lily(Graphics g, float cx, float cy, float u)
        {
            Theme t = Theme.Now;
            Color dark = Color.FromArgb(255, 176, 152, 142);
            foreach (int side in new[] { -1, 1 })
                using (var p = new GraphicsPath())
                {
                    Func<float, float, PointF> at = (x, y) => new PointF(cx + side * x * u, cy + y * u);
                    p.AddBezier(at(0.05f, 0.30f), at(0.14f, -0.20f), at(0.36f, -0.66f), at(0.70f, -0.60f));
                    p.AddBezier(at(0.70f, -0.60f), at(1.08f, -0.52f), at(1.12f, 0.06f), at(0.68f, 0.14f));
                    p.AddBezier(at(0.68f, 0.14f), at(0.82f, -0.02f), at(0.78f, -0.24f), at(0.60f, -0.22f));
                    p.AddBezier(at(0.60f, -0.22f), at(0.40f, -0.20f), at(0.32f, 0.06f), at(0.26f, 0.32f));
                    p.CloseFigure();
                    Fill(g, p, t.TrimLight, dark, cx, cy, u);
                    p.Reset();
                    p.AddBezier(at(0.04f, 0.44f), at(0.16f, 0.62f), at(0.34f, 0.76f), at(0.58f, 0.66f));
                    p.AddBezier(at(0.58f, 0.66f), at(0.46f, 0.98f), at(0.14f, 0.92f), at(0, 0.72f));
                    p.CloseFigure();
                    Fill(g, p, t.TrimLight, dark, cx, cy, u);
                }
            using (var p = new GraphicsPath())
            {
                p.AddBezier(cx, cy - 1.04f * u, cx + 0.10f * u, cy - 0.72f * u, cx + 0.44f * u, cy - 0.44f * u, cx + 0.12f * u, cy + 0.34f * u);
                p.AddLine(cx + 0.12f * u, cy + 0.44f * u, cx, cy + 1.06f * u);
                p.AddLine(cx - 0.12f * u, cy + 0.44f * u, cx - 0.12f * u, cy + 0.34f * u);
                p.AddBezier(cx - 0.12f * u, cy + 0.34f * u, cx - 0.44f * u, cy - 0.44f * u, cx - 0.10f * u, cy - 0.72f * u, cx, cy - 1.04f * u);
                p.CloseFigure();
                Fill(g, p, Color.White, dark, cx, cy, u);
            }
            using (var p = new GraphicsPath())
            {
                p.AddRectangle(new RectangleF(cx - 0.44f * u, cy + 0.28f * u, 0.88f * u, 0.18f * u));
                Fill(g, p, Color.FromArgb(255, 246, 60, 92), Color.FromArgb(255, 140, 4, 34), cx, cy, u);
            }
        }

        static void GasMask(Graphics g, float cx, float cy, float u)
        {
            Theme t = Theme.Now;
            using (var p = new GraphicsPath()) // the mask
            {
                p.AddClosedCurve(new[]
                {
                    new PointF(cx - 0.70f * u, cy - 0.30f * u), new PointF(cx + 0.70f * u, cy - 0.30f * u), new PointF(cx + 0.66f * u, cy + 0.30f * u),
                    new PointF(cx + 0.36f * u, cy + 0.72f * u), new PointF(cx - 0.36f * u, cy + 0.72f * u), new PointF(cx - 0.66f * u, cy + 0.30f * u)
                }, 0.3f);
                Fill(g, p, Color.FromArgb(255, 146, 136, 104), Color.FromArgb(255, 62, 56, 40), cx, cy, u);
            }
            using (var p = new GraphicsPath()) // the helmet
            {
                p.AddArc(cx - 0.80f * u, cy - 1.02f * u, 1.60f * u, 1.40f * u, 180, 180);
                p.AddLine(cx + 1.0f * u, cy - 0.22f * u, cx + 0.92f * u, cy - 0.06f * u);
                p.AddLine(cx - 0.92f * u, cy - 0.06f * u, cx - 1.0f * u, cy - 0.22f * u);
                p.CloseFigure();
                Fill(g, p, Color.FromArgb(255, 150, 158, 104), Color.FromArgb(255, 56, 62, 34), cx, cy, u);
            }
            using (var p = new GraphicsPath()) // its badge
            {
                p.AddPolygon(new[] { new PointF(cx, cy - 0.84f * u), new PointF(cx + 0.17f * u, cy - 0.58f * u), new PointF(cx, cy - 0.32f * u), new PointF(cx - 0.17f * u, cy - 0.58f * u) });
                Fill(g, p, t.TrimLight, t.Trim, cx, cy, u);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = cx + side * 0.36f * u, y = cy + 0.18f * u, r = 0.27f * u;
                using (var b = new SolidBrush(Color.FromArgb(255, 20, 20, 14))) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
                using (var pen = new Pen(t.TrimLight, Math.Max(0.5f, 0.07f * u))) g.DrawEllipse(pen, x - r, y - r, 2 * r, 2 * r);
                Glow(g, x, y, 0.13f * u, Color.FromArgb(255, 255, 140, 40));
            }
            using (var p = new GraphicsPath()) // the filter
            {
                p.AddEllipse(cx - 0.32f * u, cy + 0.44f * u, 0.64f * u, 0.62f * u);
                Fill(g, p, Color.FromArgb(255, 176, 176, 158), Color.FromArgb(255, 60, 60, 48), cx, cy, u);
            }
            using (var pen = new Pen(Color.FromArgb(255, 34, 34, 26), Math.Max(0.4f, 0.06f * u)))
                foreach (float x in new[] { -0.14f, 0f, 0.14f }) g.DrawLine(pen, cx + x * u, cy + 0.60f * u, cx + x * u, cy + 0.90f * u);
        }

        // What hangs from the bar as its settings button. cx, cy is the middle of its round top.
        public static void DrawToken(Graphics g, float cx, float cy)
        {
            Theme t = Theme.Now;
            switch (t.Token)
            {
                case Token.Fang:
                    using (var cord = new Pen(Color.FromArgb(255, 96, 62, 36), 2.2f))
                    {
                        g.DrawLine(cord, cx - 8, cy + 4, cx - 9, cy + 22);
                        g.DrawLine(cord, cx + 8, cy + 4, cx + 10, cy + 18);
                    }
                    foreach (var bead in new[] { new PointF(cx - 9, cy + 23), new PointF(cx + 10, cy + 19) }) Painter.Rivet(g, bead.X, bead.Y, 2.4f);
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(cx - 6, cy + 6, cx - 7, cy + 18, cx - 3, cy + 28, cx + 5, cy + 34);
                        p.AddBezier(cx + 5, cy + 34, cx + 3, cy + 26, cx + 7, cy + 16, cx + 6, cy + 6);
                        p.CloseFigure();
                        Fill(g, p, Color.White, BoneDark, cx, cy + 18, 16);
                    }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, Color.FromArgb(255, 24, 34, 44));
                    break;
                case Token.Cog:
                    foreach (int i in new[] { -1, 0, 1 })
                        using (var shade = new Pen(Color.FromArgb(255, 12, 10, 10), 4))
                        using (var cable = new Pen(i == 0 ? t.Trim : i < 0 ? Color.FromArgb(255, 176, 42, 24) : Color.FromArgb(255, 96, 100, 100), 2.4f))
                        {
                            var pts = new[] { new PointF(cx + i * 5, cy + 6), new PointF(cx + i * 6, cy + 16), new PointF(cx + i * 4, cy + 24), new PointF(cx + i * 6 + 1, cy + 30 + i * 2) };
                            g.DrawCurve(shade, pts);
                            g.DrawCurve(cable, pts);
                            Glow(g, pts[3].X, pts[3].Y, 1.5f, t.Good);
                        }
                    using (var metal = Shine(cx, cy, 12.5f, t.TrimLight, t.TrimDark))
                    using (var line = new Pen(Color.FromArgb(255, 28, 14, 8), 0.8f)) Teeth(g, cx, cy, 12.5f, 10, 0.80f, metal, line);
                    using (var b = new SolidBrush(Color.FromArgb(255, 20, 16, 16))) g.FillEllipse(b, cx - 7.5f, cy - 7.5f, 15, 15);
                    Painter.Gear(g, cx, cy, 5, t.TrimLight);
                    break;
                case Token.DogTags:
                    using (var chain = new Pen(t.TrimLight, 1.4f) { DashStyle = DashStyle.Dot })
                    {
                        g.DrawLine(chain, cx - 3, cy + 6, cx - 5, cy + 14);
                        g.DrawLine(chain, cx + 3, cy + 6, cx + 5, cy + 12);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        GraphicsState state = g.Save();
                        g.TranslateTransform(cx + (i == 0 ? 5 : -4), cy + (i == 0 ? 11 : 13));
                        g.RotateTransform(i == 0 ? -16 : 10);
                        using (var tag = new GraphicsPath())
                        {
                            tag.AddArc(-5.5f, 0, 11, 11, 180, 180);
                            tag.AddArc(-5.5f, 10, 11, 11, 0, 180);
                            tag.CloseFigure();
                            Fill(g, tag, Color.FromArgb(255, 226, 228, 214), Color.FromArgb(255, 118, 122, 106), 0, 10, 10);
                        }
                        using (var ink = new Pen(Color.FromArgb(200, 56, 58, 46), 0.9f))
                            for (int k = 0; k < 4; k++) g.DrawLine(ink, -3.2f, 7 + k * 2.8f, k == 3 ? 1 : 3.2f, 7 + k * 2.8f);
                        g.Restore(state);
                    }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, Color.FromArgb(255, 34, 38, 24));
                    break;
                case Token.Wax: Painter.PuritySeal(g, cx, cy); break;
                case Token.Gear: Painter.Gear(g, cx, cy, 6.4f, t.Faded); break;
                default: MoreTokens(g, cx, cy); break;
            }
        }

        static void Boss(Graphics g, float cx, float cy, float r, Color light, Color dark, Color middle)
        {
            using (var metal = Shine(cx, cy, r, light, dark))
            using (var line = new Pen(Color.FromArgb(255, 14, 16, 18), 0.8f)) Disc(g, cx, cy, r, metal, line);
            using (var b = new SolidBrush(middle)) g.FillEllipse(b, cx - r * 0.72f, cy - r * 0.72f, r * 1.44f, r * 1.44f);
            Painter.Gear(g, cx, cy, r * 0.44f, light);
        }
    }
}
