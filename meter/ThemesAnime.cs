// Seven themes inspired by anime. Every shape is drawn here, none is taken from a show.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMeter
{
    partial class Theme
    {
        static IEnumerable<Theme> Anime()
        {
            const string set = "Anime";
            yield return new Theme
            {
                Name = "Hidden Leaf", About = "Naruto: orange, steel and wind", Motion = Motion.Leaves, Set = set, Modern = true,
                Corner = Corner.Cut, Emblem = Emblem.Leaf, Rim = Rim.Blades, Finish = Finish.Swirls, Token = Token.Kunai,
                TrimLight = Rgb(232, 238, 244), Trim = Rgb(140, 154, 170), TrimDark = Rgb(50, 60, 78),
                PlateTop = Rgb(242, 122, 26), PlateBottom = Rgb(158, 58, 6), Metal = Rgb(20, 27, 44), Button = Rgb(40, 52, 80),
                Accent = Rgb(214, 98, 18), AccentDark = Rgb(150, 62, 8),
                Ink = Rgb(255, 250, 240), Faded = Rgb(255, 220, 184), Good = Rgb(112, 214, 255),
                Arc = Rgb(70, 190, 255), Well = Rgb(16, 22, 38)
            };
            yield return new Theme
            {
                Name = "Super Saiyan", About = "Dragon Ball: golden aura, star orb", Motion = Motion.Lightning, Set = set, Modern = true,
                Corner = Corner.Round, Emblem = Emblem.StarOrb, Rim = Rim.Aura, Finish = Finish.Lightning, Token = Token.Orb,
                TrimLight = Rgb(255, 246, 170), Trim = Rgb(250, 196, 46), TrimDark = Rgb(158, 92, 8),
                PlateTop = Rgb(38, 78, 176), PlateBottom = Rgb(12, 24, 78), Metal = Rgb(14, 22, 54), Button = Rgb(30, 48, 104),
                Accent = Rgb(230, 106, 18), AccentDark = Rgb(168, 68, 8),
                Ink = Rgb(255, 252, 234), Faded = Rgb(190, 208, 250), Good = Rgb(255, 236, 90),
                Arc = Rgb(255, 216, 50), Well = Rgb(12, 18, 48)
            };
            yield return new Theme
            {
                Name = "Straw Hat", About = "One Piece: open sea and a grin", Motion = Motion.Sea, Set = set, Modern = true,
                Corner = Corner.Scoop, Emblem = Emblem.StrawHat, Rim = Rim.ShipWheel, Finish = Finish.Waves, Token = Token.Anchor,
                TrimLight = Rgb(255, 224, 150), Trim = Rgb(200, 138, 64), TrimDark = Rgb(98, 54, 20),
                PlateTop = Rgb(204, 38, 34), PlateBottom = Rgb(106, 12, 18), Metal = Rgb(14, 34, 54), Button = Rgb(28, 64, 94),
                Accent = Rgb(204, 42, 36), AccentDark = Rgb(142, 20, 20),
                Ink = Rgb(255, 250, 236), Faded = Rgb(255, 208, 188), Good = Rgb(110, 232, 255),
                Arc = Rgb(255, 206, 60), Well = Rgb(10, 28, 46)
            };
            yield return new Theme
            {
                Name = "Survey Corps", About = "Attack on Titan: walls and wings", Motion = Motion.Birds, Set = set, Modern = true,
                Corner = Corner.Armour, Emblem = Emblem.CrossedWings, Rim = Rim.Bricks, Finish = Finish.Wall, Token = Token.Key,
                TrimLight = Rgb(234, 220, 188), Trim = Rgb(164, 140, 100), TrimDark = Rgb(74, 58, 36),
                PlateTop = Rgb(74, 88, 66), PlateBottom = Rgb(28, 36, 28), Metal = Rgb(27, 30, 25), Button = Rgb(54, 62, 48),
                Accent = Rgb(128, 82, 40), AccentDark = Rgb(88, 54, 24),
                Ink = Rgb(248, 242, 226), Faded = Rgb(198, 202, 178), Good = Rgb(150, 232, 186),
                Arc = Rgb(104, 176, 240), Well = Rgb(14, 20, 18)
            };
            yield return new Theme
            {
                Name = "Demon Slayer", About = "Checked haori and a fox mask", Motion = Motion.Wisteria, Set = set, Modern = true,
                Corner = Corner.Ogee, Emblem = Emblem.FoxMask, Rim = Rim.SwordGuard, Finish = Finish.Checks, Token = Token.Earring,
                TrimLight = Rgb(240, 236, 226), Trim = Rgb(150, 148, 144), TrimDark = Rgb(46, 46, 50),
                PlateTop = Rgb(20, 128, 100), PlateBottom = Rgb(8, 66, 52), Metal = Rgb(17, 25, 24), Button = Rgb(30, 60, 52),
                Accent = Rgb(186, 32, 36), AccentDark = Rgb(126, 14, 20),
                Ink = Rgb(252, 252, 246), Faded = Rgb(184, 226, 210), Good = Rgb(120, 224, 255),
                Arc = Rgb(255, 78, 50), Well = Rgb(12, 14, 16)
            };
            yield return new Theme
            {
                Name = "Cursed Energy", About = "Jujutsu Kaisen: ink and a blue eye", Motion = Motion.Wisps, Set = set, Modern = true,
                Corner = Corner.Hewn, Emblem = Emblem.Eye, Rim = Rim.Beads, Finish = Finish.Smoke, Token = Token.Talisman,
                TrimLight = Rgb(208, 198, 250), Trim = Rgb(116, 98, 184), TrimDark = Rgb(44, 34, 86),
                PlateTop = Rgb(44, 38, 82), PlateBottom = Rgb(13, 10, 30), Metal = Rgb(19, 16, 37), Button = Rgb(44, 38, 78),
                Accent = Rgb(116, 38, 168), AccentDark = Rgb(76, 20, 116),
                Ink = Rgb(246, 244, 255), Faded = Rgb(184, 176, 226), Good = Rgb(96, 224, 255),
                Arc = Rgb(255, 48, 92), Well = Rgb(9, 7, 22)
            };
            yield return new Theme
            {
                Name = "Unit-01", About = "Evangelion: violet armour, neon green", Motion = Motion.Hexes, Set = set, Modern = true,
                Corner = Corner.Step, Emblem = Emblem.HornedHelm, Rim = Rim.Segments, Finish = Finish.Hexes, Token = Token.Plug,
                TrimLight = Rgb(196, 255, 130), Trim = Rgb(116, 204, 54), TrimDark = Rgb(36, 82, 24),
                PlateTop = Rgb(104, 62, 168), PlateBottom = Rgb(40, 18, 78), Metal = Rgb(24, 16, 40), Button = Rgb(56, 36, 92),
                Accent = Rgb(222, 98, 16), AccentDark = Rgb(158, 62, 6),
                Ink = Rgb(248, 246, 255), Faded = Rgb(210, 190, 240), Good = Rgb(156, 255, 76),
                Arc = Rgb(255, 142, 30), Well = Rgb(14, 8, 26)
            };
        }
    }

    static partial class Forge
    {
        static void AnimeEmblems(Graphics g, float cx, float cy, float u)
        {
            switch (Theme.Now.Emblem)
            {
                case Emblem.Leaf: Leaf(g, cx, cy, u); break;
                case Emblem.StarOrb: StarOrb(g, cx, cy, u); break;
                case Emblem.StrawHat: StrawHat(g, cx, cy, u); break;
                case Emblem.CrossedWings: CrossedWings(g, cx, cy, u); break;
                case Emblem.FoxMask: FoxMask(g, cx, cy, u); break;
                case Emblem.Eye: Eye(g, cx, cy, u); break;
                case Emblem.HornedHelm: HornedHelm(g, cx, cy, u); break;
            }
        }

        static PointF[] Spiral(float cx, float cy, float from, float to, double start, double turns)
        {
            var pts = new PointF[(int)(Math.Abs(turns) * 28) + 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float k = i / (float)(pts.Length - 1);
                pts[i] = Turn(cx, cy, from + (to - from) * k, start + turns * 2 * Math.PI * k);
            }
            return pts;
        }

        // A leaf with the wind in it.
        static void Leaf(Graphics g, float cx, float cy, float u)
        {
            Stroke(g, cx, cy, u, 1, C(255, 196, 120), 0.13f, -0.92f, 0.94f, -0.60f, 0.58f);
            using (var p = new GraphicsPath())
            {
                PointF[] q = Points(cx, cy, u, 1, -0.68f, 0.68f, -1.16f, -0.10f, -0.62f, -0.92f, 0.98f, -0.98f, 1.00f, 0.52f, 0.34f, 1.16f, -0.68f, 0.68f);
                p.AddBezier(q[0], q[1], q[2], q[3]);
                p.AddBezier(q[3], q[4], q[5], q[6]);
                p.CloseFigure();
                Fill(g, p, C(255, 190, 84), C(226, 86, 10), cx, cy, u);
            }
            using (var pen = new Pen(C(66, 24, 6), 0.13f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawCurve(pen, Spiral(cx, cy + 0.02f * u, 0.05f * u, 0.50f * u, -0.6, 1.75));
                g.DrawLine(pen, cx + 0.44f * u, cy - 0.44f * u, cx + 0.72f * u, cy - 0.72f * u);
            }
        }

        static void FiveStar(Graphics g, float x, float y, float r, Brush b)
        {
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++) pts[i] = Turn(x, y, i % 2 == 0 ? r : r * 0.44f, -Math.PI / 2 + i * Math.PI / 5);
            g.FillPolygon(b, pts);
        }

        static void StarOrb(Graphics g, float cx, float cy, float u)
        {
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - 0.98f * u, cy - 0.98f * u, 1.96f * u, 1.96f * u);
                using (var b = new PathGradientBrush(p) { CenterPoint = new PointF(cx - 0.30f * u, cy - 0.36f * u), CenterColor = C(255, 230, 120), SurroundColors = new[] { C(226, 92, 0) } }) g.FillPath(b, p);
                using (var pen = new Pen(C(92, 34, 0), Math.Max(0.4f, 0.06f * u))) g.DrawPath(pen, p);
            }
            using (var red = new SolidBrush(C(206, 22, 14)))
                foreach (var k in new[] { new PointF(-0.32f, -0.30f), new PointF(0.36f, -0.24f), new PointF(-0.30f, 0.38f), new PointF(0.34f, 0.42f) })
                    FiveStar(g, cx + k.X * u, cy + k.Y * u, 0.31f * u, red);
            using (var pen = new Pen(Color.FromArgb(230, 255, 255, 240), 0.11f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pen, cx - 0.80f * u, cy - 0.80f * u, 1.6f * u, 1.6f * u, 196, 52);
        }

        static void StrawHat(Graphics g, float cx, float cy, float u)
        {
            foreach (int side in new[] { -1, 1 }) // crossed bones
            {
                Stroke(g, cx, cy, u, side, C(120, 104, 80), 0.27f, -0.80f, 0.90f, 0.86f, 0.18f);
                Stroke(g, cx, cy, u, side, Bone, 0.17f, -0.80f, 0.90f, 0.86f, 0.18f);
            }
            Rounded(g, cx, cy, u, 1, Color.White, C(196, 182, 160), 0.45f, 0, -0.62f, 0.60f, -0.34f, 0.62f, 0.26f, 0.38f, 0.52f, 0.30f, 0.86f, -0.30f, 0.86f, -0.38f, 0.52f, -0.62f, 0.26f, -0.60f, -0.34f);
            using (var dark = new SolidBrush(C(26, 18, 18)))
            {
                foreach (int side in new[] { -1, 1 }) g.FillEllipse(dark, cx + (side * 0.28f - 0.17f) * u, cy - 0.12f * u, 0.34f * u, 0.38f * u);
                g.FillPolygon(dark, Points(cx, cy, u, 1, 0, 0.26f, 0.08f, 0.40f, -0.08f, 0.40f));
            }
            using (var pen = new Pen(C(26, 18, 18), Math.Max(0.4f, 0.06f * u)))
            {
                g.DrawArc(pen, cx - 0.38f * u, cy + 0.24f * u, 0.76f * u, 0.44f * u, 15, 150);
                foreach (float x in new[] { -0.14f, 0, 0.14f }) g.DrawLine(pen, cx + x * u, cy + 0.54f * u, cx + x * u, cy + 0.80f * u);
            }
            using (var p = new GraphicsPath()) // the crown of the hat
            {
                p.AddArc(cx - 0.56f * u, cy - 1.06f * u, 1.12f * u, 1.10f * u, 180, 180);
                p.CloseFigure();
                Fill(g, p, C(255, 228, 120), C(206, 140, 34), cx, cy, u);
            }
            Flat(g, cx, cy, u, 1, C(214, 26, 28), -0.57f, -0.64f, 0.57f, -0.64f, 0.58f, -0.36f, -0.58f, -0.36f);
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - 1.06f * u, cy - 0.50f * u, 2.12f * u, 0.34f * u);
                Fill(g, p, C(255, 228, 120), C(200, 130, 30), cx, cy, u);
            }
        }

        static void CrossedWings(Graphics g, float cx, float cy, float u)
        {
            Plate(g, cx, cy, u, 1, C(110, 122, 104), C(40, 48, 40), -0.80f, -0.92f, 0, -1.04f, 0.80f, -0.92f, 0.78f, 0.24f, 0, 1.08f, -0.78f, 0.24f);
            foreach (int side in new[] { 1, -1 }) // the blue wing lies behind the white one
            {
                Color light = side > 0 ? C(120, 186, 246) : Color.White, dark = side > 0 ? C(24, 70, 140) : C(178, 186, 190);
                for (int i = 0; i < 4; i++)
                    using (var p = new GraphicsPath())
                    {
                        Func<float, float, PointF> at = (x, y) => new PointF(cx + side * x * u, cy + y * u);
                        float d = i * 0.24f;
                        PointF root = at(-0.34f + i * 0.05f, 0.74f - i * 0.07f), tip = at(0.86f - i * 0.11f, -0.84f + d * 1.35f);
                        p.AddBezier(root, at(-0.20f, 0.02f + d * 0.5f), at(0.20f, -0.50f + d), tip);
                        p.AddBezier(tip, at(0.80f - i * 0.10f, -0.42f + d * 1.2f), at(0.36f, 0.12f + d * 0.8f), root);
                        p.CloseFigure();
                        Fill(g, p, light, dark, cx, cy, u);
                    }
            }
        }

        static void FoxMask(Graphics g, float cx, float cy, float u)
        {
            Color red = C(214, 34, 34);
            foreach (int side in new[] { -1, 1 })
            {
                Plate(g, cx, cy, u, side, Color.White, C(206, 200, 194), 0.12f, -0.50f, 0.66f, -1.06f, 0.84f, -0.10f);
                Flat(g, cx, cy, u, side, red, 0.36f, -0.52f, 0.61f, -0.80f, 0.68f, -0.32f);
            }
            Rounded(g, cx, cy, u, 1, Color.White, C(198, 190, 184), 0.3f, 0, -0.58f, 0.50f, -0.48f, 0.84f, -0.06f, 0.62f, 0.40f, 0.26f, 0.72f, 0, 1.02f, -0.26f, 0.72f, -0.62f, 0.40f, -0.84f, -0.06f, -0.50f, -0.48f);
            foreach (int side in new[] { -1, 1 })
            {
                using (var p = new GraphicsPath()) // the smiling eyes
                {
                    PointF[] q = Points(cx, cy, u, side, 0.14f, 0.14f, 0.24f, -0.14f, 0.50f, -0.22f, 0.68f, -0.16f, 0.52f, -0.04f, 0.34f, 0.02f, 0.14f, 0.14f);
                    p.AddBezier(q[0], q[1], q[2], q[3]);
                    p.AddBezier(q[3], q[4], q[5], q[6]);
                    using (var b = new SolidBrush(C(24, 16, 18))) g.FillPath(b, p);
                }
                Stroke(g, cx, cy, u, side, red, 0.075f, 0.36f, 0.32f, 0.66f, 0.18f);
                Stroke(g, cx, cy, u, side, red, 0.075f, 0.32f, 0.48f, 0.56f, 0.40f);
            }
            Flat(g, cx, cy, u, 1, red, 0, -0.50f, 0.11f, -0.28f, 0, -0.06f, -0.11f, -0.28f);
            Flat(g, cx, cy, u, 1, C(24, 16, 18), -0.13f, 0.60f, 0.13f, 0.60f, 0, 0.76f);
        }

        static void Eye(Graphics g, float cx, float cy, float u)
        {
            foreach (int side in new[] { -1, 1 }) // white lashes
                for (int i = 0; i < 4; i++)
                {
                    float x = 0.10f + i * 0.25f, y = -0.56f + i * i * 0.045f;
                    Flat(g, cx, cy, u, side, C(240, 240, 255), x - 0.07f, y + 0.12f, x + 0.12f + i * 0.05f, y - 0.40f + i * 0.05f, x + 0.12f, y + 0.18f);
                }
            using (var p = new GraphicsPath())
            {
                PointF[] q = Points(cx, cy, u, 1, -1.08f, 0.08f, -0.50f, -0.76f, 0.50f, -0.76f, 1.08f, 0.08f, 0.50f, 0.86f, -0.50f, 0.86f, -1.08f, 0.08f);
                p.AddBezier(q[0], q[1], q[2], q[3]);
                p.AddBezier(q[3], q[4], q[5], q[6]);
                p.CloseFigure();
                Fill(g, p, Color.White, C(186, 196, 232), cx, cy, u);
                GraphicsState state = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                float r = 0.56f * u;
                using (var iris = new GraphicsPath())
                {
                    iris.AddEllipse(cx - r, cy + 0.04f * u - r, 2 * r, 2 * r);
                    using (var b = new PathGradientBrush(iris) { CenterColor = C(190, 252, 255), SurroundColors = new[] { C(8, 88, 226) } }) g.FillPath(b, iris);
                    using (var pen = new Pen(C(10, 24, 92), Math.Max(0.5f, 0.09f * u))) g.DrawPath(pen, iris);
                }
                using (var ray = new Pen(Color.FromArgb(190, 230, 255, 255), Math.Max(0.4f, 0.045f * u)))
                    for (int i = 0; i < 12; i++) g.DrawLine(ray, Turn(cx, cy + 0.04f * u, 0.24f * u, i * Math.PI / 6), Turn(cx, cy + 0.04f * u, 0.46f * u, i * Math.PI / 6));
                using (var b = new SolidBrush(C(6, 8, 34))) g.FillEllipse(b, cx - 0.19f * u, cy - 0.15f * u, 0.38f * u, 0.38f * u);
                using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, cx + 0.10f * u, cy - 0.30f * u, 0.20f * u, 0.20f * u);
                g.Restore(state);
                using (var lid = new Pen(C(12, 8, 30), Math.Max(0.6f, 0.13f * u))) g.DrawBezier(lid, q[0], q[1], q[2], q[3]);
            }
        }

        static void HornedHelm(Graphics g, float cx, float cy, float u)
        {
            Color light = C(176, 126, 244), dark = C(62, 28, 118), green = C(150, 255, 70);
            Plate(g, cx, cy, u, 1, C(222, 190, 255), C(98, 54, 170), -0.10f, -0.36f, -0.05f, -1.12f, 0.05f, -1.12f, 0.10f, -0.36f); // the horn
            foreach (int side in new[] { -1, 1 })
            {
                Plate(g, cx, cy, u, side, light, dark, 0.42f, -0.52f, 0.98f, -0.86f, 0.90f, -0.10f, 0.66f, 0.26f); // side fins
                Stroke(g, cx, cy, u, side, green, 0.07f, 0.64f, -0.50f, 0.82f, -0.60f, 0.78f, -0.18f);
            }
            Plate(g, cx, cy, u, 1, light, dark, 0, -0.62f, 0.44f, -0.52f, 0.68f, -0.10f, 0.60f, 0.38f, 0.30f, 0.94f, 0.12f, 1.04f, -0.12f, 1.04f, -0.30f, 0.94f, -0.60f, 0.38f, -0.68f, -0.10f, -0.44f, -0.52f);
            Plate(g, cx, cy, u, 1, C(78, 70, 98), C(24, 18, 38), 0, 0.22f, 0.48f, 0.34f, 0.26f, 0.90f, -0.26f, 0.90f, -0.48f, 0.34f); // jaw
            foreach (int side in new[] { -1, 1 })
            {
                Flat(g, cx, cy, u, side, C(16, 8, 28), 0.08f, 0.14f, 0.62f, -0.20f, 0.60f, 0.10f, 0.32f, 0.24f);
                Flat(g, cx, cy, u, side, Color.FromArgb(90, green), 0.12f, 0.16f, 0.66f, -0.18f, 0.60f, 0.16f, 0.30f, 0.30f);
                Flat(g, cx, cy, u, side, C(255, 244, 150), 0.18f, 0.12f, 0.56f, -0.10f, 0.50f, 0.08f, 0.32f, 0.17f);
                Stroke(g, cx, cy, u, side, green, 0.07f, 0.10f, 0.52f, 0.30f, 0.56f);
                Stroke(g, cx, cy, u, side, green, 0.07f, 0.08f, 0.70f, 0.24f, 0.73f);
            }
            Plate(g, cx, cy, u, 1, C(214, 255, 150), C(80, 170, 30), 0, -0.46f, 0.12f, -0.26f, 0, 0.02f, -0.12f, -0.26f);
        }

        static void AnimeRims(Graphics g, float cx, float cy, float r, Brush metal, Pen line)
        {
            Theme t = Theme.Now;
            switch (t.Rim)
            {
                case Rim.Blades: // thrown steel, spinning
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        using (var p = new GraphicsPath())
                        {
                            PointF root = Turn(cx, cy, r * 0.82f, a - 0.36), tip = Turn(cx, cy, r * 1.03f, a + 0.28), back = Turn(cx, cy, r * 0.82f, a + 0.30);
                            p.AddBezier(root, Turn(cx, cy, r * 0.93f, a - 0.22), Turn(cx, cy, r * 0.97f, a + 0.04), tip);
                            p.AddLine(tip, back);
                            p.CloseFigure();
                            g.FillPath(metal, p);
                            g.DrawPath(line, p);
                        }
                    }
                    Disc(g, cx, cy, r * 0.87f, metal, line);
                    break;
                case Rim.Aura:
                    Tongues(g, cx, cy, r * 0.80f, r * 1.04f, 18, 0.0, C(255, 250, 180), C(255, 176, 20), line);
                    Disc(g, cx, cy, r * 0.86f, metal, line);
                    break;
                case Rim.ShipWheel:
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4 + Math.PI / 8;
                        var spoke = new[] { Turn(cx, cy, r * 0.80f, a - 0.07), Turn(cx, cy, r * 0.93f, a - 0.045), Turn(cx, cy, r * 0.93f, a + 0.045), Turn(cx, cy, r * 0.80f, a + 0.07) };
                        g.FillPolygon(metal, spoke);
                        g.DrawPolygon(line, spoke);
                        PointF at = Turn(cx, cy, r * 0.955f, a);
                        Disc(g, at.X, at.Y, r * 0.065f, metal, line);
                    }
                    Disc(g, cx, cy, r * 0.90f, metal, line);
                    using (var groove = new Pen(Color.FromArgb(150, line.Color), r * 0.02f)) g.DrawEllipse(groove, cx - r * 0.86f, cy - r * 0.86f, r * 1.72f, r * 1.72f);
                    break;
                case Rim.Bricks:
                    for (int i = 0; i < 14; i++)
                    {
                        double a = i * Math.PI / 7;
                        float outer = r * (i % 2 == 0 ? 0.995f : 0.955f);
                        using (var p = new GraphicsPath())
                        {
                            float deg = (float)(a * 180 / Math.PI);
                            p.AddArc(cx - outer, cy - outer, 2 * outer, 2 * outer, deg - 12, 24);
                            p.AddArc(cx - r * 0.80f, cy - r * 0.80f, r * 1.60f, r * 1.60f, deg + 12, -24);
                            p.CloseFigure();
                            using (var stone = Shine(cx, cy, r, i % 2 == 0 ? t.TrimLight : C(206, 190, 158), i % 2 == 0 ? t.TrimDark : C(60, 48, 32))) g.FillPath(stone, p);
                            g.DrawPath(line, p);
                        }
                    }
                    break;
                case Rim.SwordGuard: // four lobes, like the guard of a katana
                    var lobes = new PointF[48];
                    for (int i = 0; i < lobes.Length; i++)
                    {
                        double a = i * 2 * Math.PI / lobes.Length;
                        lobes[i] = Turn(cx, cy, r * (0.90f + 0.10f * (float)Math.Pow(Math.Abs(Math.Cos(2 * a)), 0.6)), a);
                    }
                    g.FillPolygon(metal, lobes);
                    g.DrawPolygon(line, lobes);
                    using (var hole = new SolidBrush(line.Color))
                    using (var red = new SolidBrush(C(206, 36, 34)))
                        for (int i = 0; i < 4; i++)
                        {
                            PointF at = Turn(cx, cy, r * 0.905f, i * Math.PI / 2);
                            g.FillEllipse(hole, at.X - r * 0.06f, at.Y - r * 0.06f, r * 0.12f, r * 0.12f);
                            g.FillEllipse(red, at.X - r * 0.038f, at.Y - r * 0.038f, r * 0.076f, r * 0.076f);
                        }
                    break;
                case Rim.Beads:
                    using (var cord = new Pen(line.Color, r * 0.06f)) g.DrawEllipse(cord, cx - r * 0.89f, cy - r * 0.89f, r * 1.78f, r * 1.78f);
                    for (int i = 0; i < 18; i++)
                    {
                        PointF at = Turn(cx, cy, r * 0.90f, i * Math.PI / 9 - Math.PI / 2);
                        float k = r * (i % 6 == 0 ? 0.105f : 0.082f);
                        using (var bead = Shine(at.X, at.Y, k, i % 6 == 0 ? C(255, 130, 150) : t.TrimLight, i % 6 == 0 ? C(150, 0, 40) : C(58, 44, 120))) Disc(g, at.X, at.Y, k, bead, line);
                    }
                    break;
                case Rim.Segments:
                    Disc(g, cx, cy, r * 0.985f, metal, line);
                    using (var dark = new Pen(C(22, 12, 40), r * 0.10f))
                    using (var orange = new Pen(C(255, 142, 30), r * 0.05f))
                        for (int i = 0; i < 6; i++)
                        {
                            g.DrawArc(dark, cx - r * 0.915f, cy - r * 0.915f, r * 1.83f, r * 1.83f, i * 60 - 82, 44);
                            g.DrawArc(orange, cx - r * 0.915f, cy - r * 0.915f, r * 1.83f, r * 1.83f, i * 60 - 78, i % 2 == 0 ? 36 : 12);
                        }
                    break;
            }
        }

        static void AnimeFinishes(Graphics g, RectangleF r, Random dice)
        {
            Theme t = Theme.Now;
            switch (t.Finish)
            {
                case ClaudeMeter.Finish.Swirls:
                    Gloss(g, r);
                    using (var pen = new Pen(Color.FromArgb(70, 255, 236, 200), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (float x = r.X + 14; x < r.Right; x += 44)
                        {
                            float y = r.Y + r.Height * (0.28f + (float)dice.NextDouble() * 0.44f);
                            g.DrawCurve(pen, Spiral(x, y, 1, 9, dice.NextDouble() * 6, 2));
                            g.DrawBezier(pen, x + 11, y + 3, x + 18, y - 5, x + 26, y + 5, x + 34, y - 1);
                        }
                    using (var b = new SolidBrush(Color.FromArgb(235, 26, 36, 62))) g.FillRectangle(b, r.X, r.Bottom - 5, r.Width, 5);
                    using (var b = new SolidBrush(Color.FromArgb(220, 206, 216, 226)))
                        for (float x = r.X + 5; x < r.Right; x += 14) g.FillEllipse(b, x, r.Bottom - 3.6f, 2, 2);
                    break;
                case ClaudeMeter.Finish.Lightning:
                    using (var streak = new SolidBrush(Color.FromArgb(34, 150, 200, 255)))
                        for (float x = r.X - 10; x < r.Right; x += 13 + dice.Next(18))
                        {
                            float w = 2 + dice.Next(6);
                            g.FillPolygon(streak, new[] { new PointF(x, r.Bottom), new PointF(x + w, r.Bottom), new PointF(x + w + 22, r.Y), new PointF(x + 21, r.Y) });
                        }
                    Gloss(g, r);
                    foreach (int pass in new[] { 0, 1 })
                    {
                        var same = new Random(5);
                        using (var pen = new Pen(pass == 0 ? Color.FromArgb(70, 255, 210, 40) : Color.FromArgb(215, 255, 246, 160), pass == 0 ? 3 : 0.9f) { LineJoin = LineJoin.Round })
                            for (float x = r.X + 8; x < r.Right; x += 34 + same.Next(20))
                            {
                                bool top = same.Next(2) == 0;
                                float y = top ? r.Y + 1.5f : r.Bottom - 1.5f, d = top ? 1 : -1;
                                var pts = new List<PointF> { new PointF(x, y) };
                                for (int k = 1; k < 6; k++) pts.Add(new PointF(x + k * 4.5f, y + d * (k % 2 == 0 ? 0 : 1) * same.Next(3, 7)));
                                g.DrawLines(pen, pts.ToArray());
                            }
                    }
                    break;
                case ClaudeMeter.Finish.Waves:
                    Gloss(g, r);
                    foreach (int row in new[] { 0, 1 })
                    {
                        float baseY = r.Bottom - (row == 0 ? 8 : 4), step = 16, shift = row * 8;
                        using (var p = new GraphicsPath())
                        using (var sea = new SolidBrush(row == 0 ? Color.FromArgb(215, 16, 74, 128) : Color.FromArgb(235, 34, 128, 190)))
                        using (var foam = new Pen(Color.FromArgb(225, 226, 246, 255), 1.1f))
                        {
                            for (float x = r.X - step - shift; x < r.Right + step; x += step)
                                p.AddBezier(x, baseY + 2, x + step * 0.35f, baseY + 2, x + step * 0.45f, baseY - 5, x + step * 0.82f, baseY - 3);
                            p.AddLine(r.Right + step, r.Bottom + 2, r.X - step, r.Bottom + 2);
                            p.CloseFigure();
                            g.FillPath(sea, p);
                            for (float x = r.X - step - shift; x < r.Right + step; x += step)
                                g.DrawBezier(foam, x, baseY + 2, x + step * 0.35f, baseY + 2, x + step * 0.45f, baseY - 5, x + step * 0.82f, baseY - 3);
                        }
                    }
                    break;
                case ClaudeMeter.Finish.Wall:
                    using (var joint = new Pen(Color.FromArgb(80, 8, 12, 8), 1))
                    using (var edge = new Pen(Color.FromArgb(26, 255, 255, 236), 1))
                    using (var stone = new SolidBrush(Color.FromArgb(24, 236, 230, 200)))
                        for (int row = 0; r.Y + row * 9 < r.Bottom; row++)
                        {
                            float y = r.Y + row * 9;
                            g.DrawLine(joint, r.X, y, r.Right, y);
                            g.DrawLine(edge, r.X, y + 1, r.Right, y + 1);
                            for (float x = r.X + row % 2 * 11 - 11; x < r.Right; x += 22)
                            {
                                g.DrawLine(joint, x, y, x, y + 9);
                                if (dice.Next(4) == 0) g.FillRectangle(stone, x + 1, y + 1, 20, 7);
                            }
                        }
                    Gloss(g, r);
                    break;
                case ClaudeMeter.Finish.Checks:
                    using (var fade = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.Black, Color.Black, 90f))
                    {
                        // Strong along the edges, faint where the text is.
                        fade.InterpolationColors = new ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(215, 8, 20, 18), Color.FromArgb(70, 8, 20, 18), Color.FromArgb(70, 8, 20, 18), Color.FromArgb(215, 8, 20, 18) },
                            Positions = new[] { 0, 0.32f, 0.68f, 1 }
                        };
                        float k = r.Height / Math.Max(2, (float)Math.Round(r.Height / 9));
                        for (int row = 0; row * k < r.Height; row++)
                            for (int i = row % 2; r.X + i * k < r.Right; i += 2) g.FillRectangle(fade, r.X + i * k, r.Y + row * k, k, k);
                    }
                    Gloss(g, r);
                    break;
                case ClaudeMeter.Finish.Smoke:
                    Fire(g, r, dice, r.Height * 0.62f, Color.FromArgb(150, 6, 4, 18));
                    Fire(g, r, dice, 14, Color.FromArgb(120, 40, 110, 255));
                    Fire(g, r, dice, 8, Color.FromArgb(170, 220, 40, 110));
                    using (var pen = new Pen(Color.FromArgb(60, 190, 170, 255), 1))
                        for (float x = r.X + 10; x < r.Right; x += 38) g.DrawCurve(pen, Spiral(x, r.Y + 7, 1, 6, x, 1.4));
                    break;
                case ClaudeMeter.Finish.Hexes:
                    using (var pen = new Pen(Color.FromArgb(70, 255, 160, 60), 0.9f))
                    using (var lit = new SolidBrush(Color.FromArgb(60, 255, 150, 40)))
                        for (int row = 0; r.Y + row * 10.4f < r.Bottom + 7; row++)
                            for (float x = r.X + row % 2 * 6; x < r.Right + 6; x += 12)
                            {
                                var six = new PointF[6];
                                for (int k = 0; k < 6; k++) six[k] = Turn(x, r.Y + row * 10.4f, 6.93f, k * Math.PI / 3 + Math.PI / 6);
                                if (dice.Next(9) == 0) g.FillPolygon(lit, six);
                                g.DrawPolygon(pen, six);
                            }
                    Gloss(g, r);
                    using (var b = new SolidBrush(Color.FromArgb(235, 130, 236, 60))) g.FillRectangle(b, r.X, r.Bottom - 3.2f, r.Width, 1.4f);
                    break;
            }
        }

        static void AnimeTokens(Graphics g, float cx, float cy)
        {
            Theme t = Theme.Now;
            switch (t.Token)
            {
                case Token.Kunai:
                    Plate(g, cx, cy, 1, 1, C(196, 60, 40), C(100, 20, 14), -2, 8, 2, 8, 2, 17, -2, 17);
                    Plate(g, cx, cy + 24, 11, 1, C(238, 244, 250), C(84, 98, 118), 0, -0.72f, 0.44f, -0.30f, 0, 1.0f, -0.44f, -0.30f);
                    using (var ridge = new Pen(Color.FromArgb(170, 50, 60, 80), 0.8f)) g.DrawLine(ridge, cx, cy + 17, cx, cy + 34);
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(24, 34, 58));
                    break;
                case Token.Orb:
                    using (var cord = new Pen(C(226, 60, 30), 2)) g.DrawLine(cord, cx, cy + 8, cx, cy + 16);
                    StarOrb(g, cx, cy + 24, 9.5f);
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(16, 30, 84));
                    break;
                case Token.Anchor:
                    foreach (int pass in new[] { 0, 1 })
                        using (var pen = new Pen(pass == 0 ? C(40, 22, 10) : t.TrimLight, pass == 0 ? 4.6f : 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        {
                            g.DrawLine(pen, cx, cy + 9, cx, cy + 32);
                            g.DrawLine(pen, cx - 5, cy + 15, cx + 5, cy + 15);
                            g.DrawArc(pen, cx - 9, cy + 15, 18, 17, 15, 150);
                            foreach (int side in new[] { -1, 1 }) g.DrawLines(pen, Points(cx, cy, 1, side, 6, 26, 9, 23, 10.5f, 27.5f));
                        }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(12, 40, 64));
                    break;
                case Token.Key:
                    foreach (int pass in new[] { 0, 1 })
                        using (var pen = new Pen(pass == 0 ? C(48, 34, 16) : C(240, 206, 124), pass == 0 ? 4.4f : 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            g.DrawEllipse(pen, cx - 4, cy + 11, 8, 7);
                            g.DrawLine(pen, cx, cy + 18, cx, cy + 33);
                            g.DrawLine(pen, cx, cy + 32, cx + 5, cy + 32);
                            g.DrawLine(pen, cx, cy + 27, cx + 4, cy + 27);
                        }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(28, 36, 28));
                    break;
                case Token.Earring:
                    Plate(g, cx, cy, 1, 1, C(255, 252, 244), C(206, 198, 184), -6.5f, 11, 6.5f, 11, 6.5f, 34, -6.5f, 34);
                    using (var red = new SolidBrush(C(212, 32, 32))) g.FillEllipse(red, cx - 4.4f, cy + 14, 8.8f, 8.8f);
                    using (var pen = new Pen(C(212, 32, 32), 1.2f))
                        for (int i = 0; i < 5; i++) { PointF a = Turn(cx, cy + 34, 4, Math.PI + 0.5 + i * 0.54), b = Turn(cx, cy + 34, 8.5f, Math.PI + 0.5 + i * 0.54); g.DrawLine(pen, a, b); }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(24, 26, 28));
                    break;
                case Token.Talisman:
                    Plate(g, cx, cy, 1, 1, C(255, 246, 214), C(214, 190, 140), -6, 8, 6, 8, 6.5f, 33, 2, 31, -2, 34, -6, 32);
                    using (var ink = new Pen(C(190, 24, 40), 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(ink, cx - 3.4f, cy + 15, cx + 3.4f, cy + 15);
                        g.DrawLine(ink, cx, cy + 12.5f, cx, cy + 28);
                        g.DrawBezier(ink, cx - 3.6f, cy + 19, cx + 5, cy + 18, cx + 4, cy + 24, cx - 3.4f, cy + 25);
                    }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(20, 14, 44));
                    break;
                case Token.Plug: // the pilot's capsule
                    Rounded(g, cx, cy + 21, 13, 1, C(250, 250, 255), C(150, 146, 172), 0.35f, -0.38f, -0.94f, 0.38f, -0.94f, 0.42f, 0.70f, 0, 1.02f, -0.42f, 0.70f);
                    using (var red = new SolidBrush(C(222, 40, 40))) g.FillRectangle(red, cx - 5.1f, cy + 15, 10.2f, 3);
                    using (var pen = new Pen(C(66, 56, 92), 1)) for (int i = 0; i < 3; i++) g.DrawLine(pen, cx - 3, cy + 22 + i * 3, cx + 3, cy + 22 + i * 3);
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(36, 20, 66));
                    break;
            }
        }
    }
}
