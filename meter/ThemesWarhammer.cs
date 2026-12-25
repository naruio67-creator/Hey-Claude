// More Warhammer 40,000 themes: further chapters of the Imperium, and three of its enemies.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ClaudeMeter
{
    partial class Theme
    {
        static IEnumerable<Theme> MoreWarhammer()
        {
            const string set = "More 40K";
            yield return new Theme
            {
                Name = "Imperial Fists", About = "Yellow plate and siege walls", Motion = Motion.Forge, Set = set,
                Corner = Corner.Armour, Emblem = Emblem.Fist, Rim = Rim.Bastion, Finish = Finish.Hazard, Token = Token.Wax,
                TrimLight = Rgb(236, 236, 228), Trim = Rgb(150, 150, 146), TrimDark = Rgb(58, 58, 60),
                PlateTop = Rgb(228, 166, 20), PlateBottom = Rgb(140, 84, 4), Metal = Rgb(40, 32, 16), Button = Rgb(82, 62, 20),
                Accent = Rgb(176, 112, 10), AccentDark = Rgb(122, 74, 4),
                Ink = Rgb(255, 250, 232), Faded = Rgb(250, 226, 170), Good = Rgb(255, 224, 92),
                Arc = Rgb(255, 196, 30), Well = Rgb(20, 16, 10)
            };
            yield return new Theme
            {
                Name = "Black Templars", About = "Black plate, white crosses, chains", Motion = Motion.Parchment, Set = set,
                Corner = Corner.Cut, Emblem = Emblem.Cross, Rim = Rim.Chain, Finish = Finish.Crosses, Token = Token.Wax,
                TrimLight = Rgb(246, 244, 238), Trim = Rgb(168, 166, 162), TrimDark = Rgb(66, 66, 70),
                PlateTop = Rgb(48, 49, 54), PlateBottom = Rgb(10, 10, 13), Metal = Rgb(22, 22, 26), Button = Rgb(48, 48, 54),
                Accent = Rgb(150, 18, 22), AccentDark = Rgb(98, 8, 12),
                Ink = Rgb(248, 246, 240), Faded = Rgb(182, 180, 176), Good = Rgb(236, 240, 246),
                Arc = Rgb(222, 34, 34), Well = Rgb(12, 12, 14)
            };
            yield return new Theme
            {
                Name = "Salamanders", About = "Drake scales and forge fire", Motion = Motion.Embers, Set = set,
                Corner = Corner.Hewn, Emblem = Emblem.Drake, Rim = Rim.Flames, Finish = Finish.Embers, Token = Token.Hammer,
                TrimLight = Rgb(255, 214, 120), Trim = Rgb(206, 128, 44), TrimDark = Rgb(92, 44, 14),
                PlateTop = Rgb(22, 112, 58), PlateBottom = Rgb(6, 36, 20), Metal = Rgb(14, 32, 20), Button = Rgb(26, 66, 40),
                Accent = Rgb(196, 84, 14), AccentDark = Rgb(136, 50, 6),
                Ink = Rgb(250, 244, 222), Faded = Rgb(186, 214, 178), Good = Rgb(130, 250, 130),
                Arc = Rgb(255, 128, 24), Well = Rgb(12, 14, 9)
            };
            yield return new Theme
            {
                Name = "Adeptus Custodes", About = "Auramite gold and crimson plumes", Motion = Motion.GoldDust, Set = set,
                Corner = Corner.Ogee, Emblem = Emblem.Eagle, Rim = Rim.Sunburst, Finish = Finish.Filigree, Token = Token.Plume,
                TrimLight = Rgb(255, 244, 186), Trim = Rgb(232, 182, 72), TrimDark = Rgb(126, 78, 16),
                PlateTop = Rgb(196, 138, 36), PlateBottom = Rgb(88, 48, 8), Metal = Rgb(44, 26, 14), Button = Rgb(92, 56, 22),
                Accent = Rgb(158, 20, 26), AccentDark = Rgb(106, 10, 16),
                Ink = Rgb(255, 250, 228), Faded = Rgb(250, 220, 156), Good = Rgb(255, 232, 128),
                Arc = Rgb(232, 36, 40), Well = Rgb(30, 10, 10)
            };
            yield return new Theme
            {
                Name = "Necrons", About = "Living metal and gauss light", Motion = Motion.Gauss, Set = set,
                Corner = Corner.Step, Emblem = Emblem.Ankh, Rim = Rim.Glyphs, Finish = Finish.Runes, Token = Token.Scarab,
                TrimLight = Rgb(198, 212, 206), Trim = Rgb(108, 124, 120), TrimDark = Rgb(38, 48, 46),
                PlateTop = Rgb(48, 58, 58), PlateBottom = Rgb(10, 15, 15), Metal = Rgb(18, 24, 24), Button = Rgb(38, 50, 48),
                Accent = Rgb(14, 122, 62), AccentDark = Rgb(6, 80, 38),
                Ink = Rgb(226, 244, 234), Faded = Rgb(146, 178, 164), Good = Rgb(64, 255, 130),
                Arc = Rgb(50, 255, 120), Well = Rgb(4, 14, 9)
            };
            yield return new Theme
            {
                Name = "Orks", About = "Scrap, dags and red paint", Motion = Motion.Scrap, Set = set,
                Corner = Corner.Hewn, Emblem = Emblem.Ork, Rim = Rim.Scrap, Finish = Finish.Dags, Token = Token.Tusks,
                TrimLight = Rgb(240, 214, 160), Trim = Rgb(158, 112, 66), TrimDark = Rgb(66, 38, 20),
                PlateTop = Rgb(168, 44, 22), PlateBottom = Rgb(72, 16, 10), Metal = Rgb(38, 24, 17), Button = Rgb(76, 42, 26),
                Accent = Rgb(66, 124, 28), AccentDark = Rgb(42, 84, 16),
                Ink = Rgb(255, 240, 206), Faded = Rgb(234, 190, 150), Good = Rgb(158, 246, 66),
                Arc = Rgb(255, 208, 40), Well = Rgb(18, 13, 9)
            };
            yield return new Theme
            {
                Name = "Chaos", About = "Black iron cracked by the warp", Motion = Motion.Warp, Set = set,
                Corner = Corner.Scoop, Emblem = Emblem.EightPoints, Rim = Rim.Arrows, Finish = Finish.Cracks, Token = Token.Pendant,
                TrimLight = Rgb(250, 196, 120), Trim = Rgb(170, 104, 44), TrimDark = Rgb(70, 32, 14),
                PlateTop = Rgb(50, 32, 36), PlateBottom = Rgb(14, 6, 9), Metal = Rgb(26, 14, 17), Button = Rgb(58, 28, 32),
                Accent = Rgb(160, 22, 14), AccentDark = Rgb(106, 10, 8),
                Ink = Rgb(250, 230, 208), Faded = Rgb(204, 158, 140), Good = Rgb(255, 160, 70),
                Arc = Rgb(255, 64, 20), Well = Rgb(16, 5, 6)
            };
        }
    }

    static partial class Forge
    {
        static readonly Color Soot = Color.FromArgb(255, 18, 14, 14);

        // A shape given as x, y pairs in units of u around cx, cy. side -1 mirrors it.
        static PointF[] Points(float cx, float cy, float u, int side, params float[] xy)
        {
            var pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(cx + side * xy[2 * i] * u, cy + xy[2 * i + 1] * u);
            return pts;
        }

        static void Plate(Graphics g, float cx, float cy, float u, int side, Color light, Color dark, params float[] xy)
        {
            using (var p = new GraphicsPath())
            {
                p.AddPolygon(Points(cx, cy, u, side, xy));
                Fill(g, p, light, dark, cx, cy, u);
            }
        }

        static void Rounded(Graphics g, float cx, float cy, float u, int side, Color light, Color dark, float tension, params float[] xy)
        {
            using (var p = new GraphicsPath())
            {
                p.AddClosedCurve(Points(cx, cy, u, side, xy), tension);
                Fill(g, p, light, dark, cx, cy, u);
            }
        }

        static void Flat(Graphics g, float cx, float cy, float u, int side, Color c, params float[] xy)
        {
            using (var b = new SolidBrush(c)) g.FillPolygon(b, Points(cx, cy, u, side, xy));
        }

        static void Stroke(Graphics g, float cx, float cy, float u, int side, Color c, float width, params float[] xy)
        {
            using (var pen = new Pen(c, Math.Max(0.4f, width * u)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, Points(cx, cy, u, side, xy));
        }

        static Color C(int r, int green, int b) { return Color.FromArgb(255, r, green, b); }

        static void MoreEmblems(Graphics g, float cx, float cy, float u)
        {
            Theme t = Theme.Now;
            switch (t.Emblem)
            {
                case Emblem.Fist: Fist(g, cx, cy, u); break;
                case Emblem.Cross: Cross(g, cx, cy, u); break;
                case Emblem.Drake: Drake(g, cx, cy, u); break;
                case Emblem.Eagle: Eagle(g, cx, cy, u); break;
                case Emblem.Ankh: Ankh(g, cx, cy, u); break;
                case Emblem.Ork: Ork(g, cx, cy, u); break;
                case Emblem.EightPoints: EightPoints(g, cx, cy, u); break;
                default: AnimeEmblems(g, cx, cy, u); break;
            }
        }

        static void Fist(Graphics g, float cx, float cy, float u)
        {
            Color light = C(255, 222, 96), dark = C(190, 118, 8);
            Plate(g, cx, cy, u, 1, C(214, 214, 210), C(92, 92, 96), -0.50f, 0.46f, 0.52f, 0.46f, 0.62f, 1.00f, -0.60f, 1.00f); // cuff
            Rounded(g, cx, cy, u, 1, light, dark, 0.2f, -0.78f, -0.20f, 0.74f, -0.20f, 0.80f, 0.26f, 0.56f, 0.62f, -0.54f, 0.62f, -0.80f, 0.30f);
            for (int i = 0; i < 4; i++) // fingers
            {
                float x = -0.60f + i * 0.40f, top = i == 0 ? -0.72f : i == 3 ? -0.76f : -0.92f;
                Rounded(g, cx, cy, u, 1, light, dark, 0.25f, x - 0.19f, top + 0.10f, x - 0.10f, top, x + 0.10f, top, x + 0.19f, top + 0.10f, x + 0.19f, -0.02f, x + 0.08f, 0.08f, x - 0.08f, 0.08f, x - 0.19f, -0.02f);
            }
            Rounded(g, cx, cy, u, 1, C(255, 236, 140), dark, 0.3f, 0.94f, -0.02f, 0.84f, 0.32f, 0.10f, 0.42f, -0.30f, 0.38f, -0.36f, 0.16f, 0.06f, 0.10f, 0.62f, -0.06f); // thumb
        }

        static void Cross(Graphics g, float cx, float cy, float u)
        {
            using (var p = new GraphicsPath())
            {
                var pts = new List<PointF>();
                foreach (var k in new[] { new PointF(0, -1), new PointF(1, 0), new PointF(0, 1), new PointF(-1, 0) })
                {
                    // Along k is outward, across it is sideways.
                    Func<float, float, PointF> at = (along, across) => new PointF(cx + (k.X * along - k.Y * across) * u, cy + (k.Y * along + k.X * across) * u);
                    pts.Add(at(0.20f, -0.17f)); pts.Add(at(0.66f, -0.24f)); pts.Add(at(1.02f, -0.50f));
                    pts.Add(at(1.02f, 0.50f)); pts.Add(at(0.66f, 0.24f)); pts.Add(at(0.20f, 0.17f));
                }
                p.AddPolygon(pts.ToArray());
                Fill(g, p, Color.White, C(168, 168, 172), cx, cy, u);
            }
            using (var b = new SolidBrush(C(20, 20, 24))) g.FillEllipse(b, cx - 0.46f * u, cy - 0.48f * u, 0.92f * u, 0.96f * u);
            Painter.Skull(g, cx, cy, 0.42f * u);
        }

        static void Drake(Graphics g, float cx, float cy, float u)
        {
            Color light = C(96, 220, 104), dark = C(14, 84, 40), horn = C(255, 232, 180);
            foreach (int side in new[] { -1, 1 })
            {
                Rounded(g, cx, cy, u, side, horn, C(150, 104, 52), 0.3f, 0.28f, -0.52f, 0.66f, -0.68f, 0.86f, -1.06f, 0.96f, -0.62f, 0.62f, -0.28f);
                Plate(g, cx, cy, u, side, light, dark, 0.50f, -0.22f, 1.04f, -0.26f, 0.80f, 0.02f, 1.00f, 0.26f, 0.68f, 0.30f, 0.72f, 0.56f, 0.40f, 0.46f); // frill
            }
            Plate(g, cx, cy, u, 1, light, dark, 0, -0.74f, 0.32f, -0.58f, 0.62f, -0.20f, 0.52f, 0.18f, 0.34f, 0.44f, 0.36f, 0.78f, 0.16f, 1.02f, -0.16f, 1.02f, -0.36f, 0.78f, -0.34f, 0.44f, -0.52f, 0.18f, -0.62f, -0.20f, -0.32f, -0.58f);
            Plate(g, cx, cy, u, 1, C(180, 250, 150), C(40, 130, 62), 0, -0.66f, 0.15f, -0.20f, 0.18f, 0.58f, 0, 0.72f, -0.18f, 0.58f, -0.15f, -0.20f); // ridge
            foreach (int side in new[] { -1, 1 })
            {
                Flat(g, cx, cy, u, side, Soot, 0.18f, 0.06f, 0.56f, -0.24f, 0.50f, 0.08f, 0.28f, 0.18f);
                Flat(g, cx, cy, u, side, Soot, 0.10f, 0.76f, 0.24f, 0.64f, 0.24f, 0.80f);
                Glow(g, cx + side * 0.37f * u, cy + 0.01f * u, 0.10f * u, C(255, 150, 30));
            }
        }

        static void Eagle(Graphics g, float cx, float cy, float u)
        {
            Color light = C(255, 244, 186), dark = C(176, 112, 26);
            // The bolt behind the head.
            Plate(g, cx, cy, u, 1, C(255, 110, 90), C(150, 10, 18), -0.30f, -1.04f, 0.16f, -1.04f, -0.16f, -0.42f, 0.10f, -0.42f, -0.62f, 1.04f, -0.42f, 0.02f, -0.78f, 0.02f);
            // Neck feathers, longest at the back.
            for (int i = 0; i < 3; i++)
            {
                float y = 0.18f + i * 0.22f, x = -0.70f + i * 0.20f;
                Plate(g, cx, cy, u, 1, light, dark, 0.28f, -0.34f + i * 0.2f, -0.34f, -0.40f + i * 0.2f, x, y + 0.14f, x + 0.20f, y + 0.10f, x + 0.24f, y + 0.36f, 0.34f, y + 0.18f);
            }
            using (var p = new GraphicsPath())
            {
                PointF[] q = Points(cx, cy, u, 1, -0.44f, -0.10f, -0.50f, -0.62f, -0.10f, -0.88f, 0.28f, -0.70f, 0.60f, -0.62f, 1.04f, -0.46f, 0.98f, 0.12f, 0.82f, -0.14f, 0.60f, -0.14f, 0.36f, -0.12f, 0.30f, 0.20f, 0.10f, 0.36f, -0.16f, 0.44f, -0.36f, 0.24f);
                p.AddBezier(q[0], q[1], q[2], q[3]);
                p.AddBezier(q[3], q[4], q[5], q[6]);
                p.AddBezier(q[6], q[7], q[8], q[9]);
                p.AddBezier(q[9], q[10], q[11], q[12]);
                p.AddLine(q[12], q[13]);
                p.CloseFigure();
                Fill(g, p, light, dark, cx, cy, u);
            }
            Stroke(g, cx, cy, u, 1, C(96, 50, 10), 0.07f, 0.36f, -0.66f, 0.34f, -0.40f, 0.42f, -0.18f);
            Stroke(g, cx, cy, u, 1, C(96, 50, 10), 0.08f, -0.14f, -0.56f, 0.24f, -0.46f);
            Glow(g, cx + 0.08f * u, cy - 0.38f * u, 0.09f * u, C(255, 60, 50));
        }

        static void Ankh(Graphics g, float cx, float cy, float u)
        {
            Color glow = Theme.Now.Good;
            foreach (int pass in new[] { 0, 1, 2 })
                using (var pen = new Pen(pass == 0 ? Color.FromArgb(70, glow) : pass == 1 ? glow : Color.FromArgb(220, 226, 255, 236), (pass == 0 ? 0.40f : pass == 1 ? 0.19f : 0.06f) * u) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    // A tall loop on a staff, between two rods, over a sunken sun.
                    g.DrawEllipse(pen, cx - 0.30f * u, cy - 0.98f * u, 0.60f * u, 0.82f * u);
                    g.DrawLine(pen, cx, cy - 0.16f * u, cx, cy + 0.98f * u);
                    g.DrawLine(pen, cx - 0.78f * u, cy - 0.02f * u, cx + 0.78f * u, cy - 0.02f * u);
                    foreach (int side in new[] { -1, 1 })
                    {
                        g.DrawLine(pen, cx + side * 0.78f * u, cy - 0.26f * u, cx + side * 0.78f * u, cy + 0.22f * u);
                        g.DrawLine(pen, cx + side * 0.40f * u, cy + 0.30f * u, cx + side * 0.40f * u, cy + 0.72f * u);
                    }
                }
        }

        static void Ork(Graphics g, float cx, float cy, float u)
        {
            Color light = C(150, 214, 72), dark = C(44, 92, 22);
            foreach (int side in new[] { -1, 1 }) Plate(g, cx, cy, u, side, light, dark, 0.60f, -0.34f, 1.10f, -0.62f, 0.98f, -0.08f, 0.66f, 0.12f); // ears
            Rounded(g, cx, cy, u, 1, light, dark, 0.25f, 0, -0.88f, 0.52f, -0.74f, 0.72f, -0.20f, 0.86f, 0.40f, 0.60f, 0.90f, 0, 1.00f, -0.60f, 0.90f, -0.86f, 0.40f, -0.72f, -0.20f, -0.52f, -0.74f);
            Flat(g, cx, cy, u, 1, C(34, 14, 10), -0.62f, 0.40f, 0.62f, 0.40f, 0.52f, 0.72f, -0.52f, 0.72f); // mouth
            foreach (int side in new[] { -1, 1 })
            {
                Flat(g, cx, cy, u, side, Soot, 0.12f, -0.20f, 0.62f, -0.36f, 0.56f, -0.02f, 0.22f, 0.02f);
                Stroke(g, cx, cy, u, side, C(32, 70, 16), 0.13f, 0.06f, -0.24f, 0.66f, -0.46f); // brow
                Glow(g, cx + side * 0.38f * u, cy - 0.13f * u, 0.095f * u, C(255, 54, 30));
                Plate(g, cx, cy, u, side, Color.White, BoneDark, 0.24f, 0.76f, 0.40f, 0.02f, 0.60f, 0.76f); // tusks
                Flat(g, cx, cy, u, side, Bone, 0.03f, 0.40f, 0.21f, 0.40f, 0.12f, 0.60f);
                Flat(g, cx, cy, u, side, Soot, 0.03f, 0.20f, 0.13f, 0.12f, 0.15f, 0.24f);
            }
        }

        static void EightPoints(Graphics g, float cx, float cy, float u)
        {
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a), reach = i % 2 == 0 ? 1.06f : 0.96f;
                Func<float, float, PointF> at = (along, across) => new PointF(cx + (c * along - s * across) * u, cy + (s * along + c * across) * u);
                using (var p = new GraphicsPath())
                {
                    p.AddPolygon(new[] { at(0.2f, -0.08f), at(reach - 0.32f, -0.07f), at(reach - 0.38f, -0.24f), at(reach, 0), at(reach - 0.38f, 0.24f), at(reach - 0.32f, 0.07f), at(0.2f, 0.08f) });
                    Fill(g, p, C(255, 214, 140), C(150, 70, 24), cx, cy, u);
                }
            }
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - 0.40f * u, cy - 0.40f * u, 0.80f * u, 0.80f * u);
                Fill(g, p, C(255, 214, 140), C(120, 50, 18), cx, cy, u);
            }
            using (var b = new SolidBrush(Soot)) g.FillEllipse(b, cx - 0.28f * u, cy - 0.28f * u, 0.56f * u, 0.56f * u);
            Glow(g, cx, cy, 0.14f * u, C(255, 60, 20));
        }

        // Flames that stand on a ring, leaning to one side: large ones, then small bright ones in front.
        static void Tongues(Graphics g, float cx, float cy, float root, float tip, int n, double lean, Color light, Color dark, Pen line)
        {
            foreach (bool front in new[] { false, true })
                using (var fire = new SolidBrush(front ? light : dark))
                    for (int i = 0; i < n; i++)
                    {
                        double a = (i + (front ? 0.5 : 0)) * 2 * Math.PI / n, w = Math.PI / n * (front ? 0.85 : 1.15);
                        float high = root + (tip - root) * (front ? 0.62f : i % 2 == 0 ? 1 : 0.78f) - root;
                        PointF from = Turn(cx, cy, root, a - w), to = Turn(cx, cy, root, a + w), top = Turn(cx, cy, root + high, a + lean);
                        using (var p = new GraphicsPath())
                        {
                            p.AddBezier(from, Turn(cx, cy, root + high * 0.75f, a - w * 1.1), Turn(cx, cy, root + high * 0.45f, a - w * 0.1), top);
                            p.AddBezier(top, Turn(cx, cy, root + high * 0.70f, a + w * 0.5), Turn(cx, cy, root + high * 0.60f, a + w * 1.2), to);
                            p.CloseFigure();
                            g.FillPath(fire, p);
                            if (!front) g.DrawPath(line, p);
                        }
                    }
        }

        static void MoreRims(Graphics g, float cx, float cy, float r, Brush metal, Pen line)
        {
            Theme t = Theme.Now;
            switch (t.Rim)
            {
                case Rim.Bastion: // battlements
                    var wall = new List<PointF>();
                    for (int i = 0; i < 12; i++)
                        foreach (var k in new[] { new PointF(-0.32f, 0.885f), new PointF(-0.32f, 1f), new PointF(0.32f, 1f), new PointF(0.32f, 0.885f) })
                            wall.Add(Turn(cx, cy, r * k.Y, (i + k.X) * Math.PI / 6));
                    g.FillPolygon(metal, wall.ToArray());
                    g.DrawPolygon(line, wall.ToArray());
                    break;
                case Rim.Chain:
                    Disc(g, cx, cy, r * 0.86f, metal, line);
                    for (int i = 0; i < 16; i++)
                    {
                        PointF at = Turn(cx, cy, r * 0.925f, i * Math.PI / 8);
                        GraphicsState state = g.Save();
                        g.TranslateTransform(at.X, at.Y);
                        g.RotateTransform(i * 22.5f + 90);
                        float w = r * 0.22f, h = r * (i % 2 == 0 ? 0.13f : 0.05f);
                        using (var shade = new Pen(line.Color, r * 0.085f)) g.DrawEllipse(shade, -w / 2, -h / 2, w, h);
                        using (var link = new Pen(i % 2 == 0 ? t.TrimLight : t.Trim, r * 0.045f)) g.DrawEllipse(link, -w / 2, -h / 2, w, h);
                        g.Restore(state);
                    }
                    break;
                case Rim.Flames:
                    Tongues(g, cx, cy, r * 0.80f, r * 1.03f, 14, 0.10, C(255, 226, 96), C(226, 62, 10), line);
                    Disc(g, cx, cy, r * 0.87f, metal, line);
                    break;
                case Rim.Sunburst:
                    Star(g, cx, cy, r * 1.0f, r * 0.84f, 16, 0.11, metal, line);
                    Star(g, cx, cy, r * 0.93f, r * 0.84f, 16, 0.08, metal, line, Math.PI / 16);
                    Disc(g, cx, cy, r * 0.88f, metal, line);
                    break;
                case Rim.Glyphs:
                    Disc(g, cx, cy, r * 0.985f, metal, line);
                    using (var dark = new Pen(C(8, 18, 13), r * 0.075f)) g.DrawEllipse(dark, cx - r * 0.90f, cy - r * 0.90f, r * 1.80f, r * 1.80f);
                    using (var light = new Pen(t.Good, r * 0.045f))
                        for (int i = 0; i < 12; i++) g.DrawArc(light, cx - r * 0.90f, cy - r * 0.90f, r * 1.80f, r * 1.80f, i * 30 + 4, i % 3 == 0 ? 6 : 19);
                    break;
                case Rim.Scrap: // plates hammered on by hand
                    var dice = new Random(7);
                    for (int i = 0; i < 9; i++)
                    {
                        double a = i * 2 * Math.PI / 9, w = 0.36 + dice.NextDouble() * 0.10;
                        float outer = r * (0.94f + (float)dice.NextDouble() * 0.08f);
                        var plate = new[] { Turn(cx, cy, r * 0.80f, a - w), Turn(cx, cy, outer, a - w * 0.9), Turn(cx, cy, outer * 0.98f, a + w * 0.5), Turn(cx, cy, r * 0.92f, a + w), Turn(cx, cy, r * 0.80f, a + w) };
                        using (var rust = Shine(cx, cy, r, i % 3 == 0 ? C(226, 74, 40) : t.TrimLight, i % 3 == 0 ? C(110, 20, 12) : t.TrimDark)) g.FillPolygon(rust, plate);
                        g.DrawPolygon(line, plate);
                        PointF bolt = Turn(cx, cy, r * 0.89f, a);
                        using (var b = new SolidBrush(line.Color)) g.FillEllipse(b, bolt.X - r * 0.035f, bolt.Y - r * 0.035f, r * 0.07f, r * 0.07f);
                    }
                    break;
                case Rim.Arrows:
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        var head = new[] { Turn(cx, cy, r * 0.80f, a - 0.20), Turn(cx, cy, r * 0.90f, a - 0.15), Turn(cx, cy, r * 1.03f, a), Turn(cx, cy, r * 0.90f, a + 0.15), Turn(cx, cy, r * 0.80f, a + 0.20) };
                        g.FillPolygon(metal, head);
                        g.DrawPolygon(line, head);
                    }
                    Disc(g, cx, cy, r * 0.88f, metal, line);
                    break;
                default: AnimeRims(g, cx, cy, r, metal, line); break;
            }
        }

        static void Band(Graphics g, RectangleF r, float height, Color dark, Color light, float step)
        {
            using (var b = new SolidBrush(dark)) g.FillRectangle(b, r.X, r.Bottom - height, r.Width, height);
            using (var b = new SolidBrush(light))
                for (float x = r.X - step; x < r.Right + step; x += step)
                    g.FillPolygon(b, new[] { new PointF(x, r.Bottom), new PointF(x + step / 2, r.Bottom), new PointF(x + step / 2 + height, r.Bottom - height), new PointF(x + height, r.Bottom - height) });
        }

        static void MoreFinishes(Graphics g, RectangleF r, Random dice)
        {
            Theme t = Theme.Now;
            switch (t.Finish)
            {
                case ClaudeMeter.Finish.Hazard:
                    Gloss(g, r);
                    using (var seam = new Pen(Color.FromArgb(70, 60, 30, 0), 1))
                        for (float x = r.X + 54; x < r.Right; x += 54) g.DrawLine(seam, x, r.Y, x, r.Bottom);
                    Band(g, r, 5, Color.FromArgb(235, 18, 16, 14), Color.FromArgb(235, 250, 190, 30), 10);
                    break;
                case ClaudeMeter.Finish.Crosses:
                    using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                        for (int row = 0; r.Y + row * 11 < r.Bottom + 6; row++)
                            for (float x = r.X + 4 + row % 2 * 9; x < r.Right; x += 18)
                            {
                                float y = r.Y + 5 + row * 11;
                                foreach (int s in new[] { -1, 1 })
                                {
                                    g.FillPolygon(b, new[] { new PointF(x, y), new PointF(x - 2.4f, y + s * 4), new PointF(x + 2.4f, y + s * 4) });
                                    g.FillPolygon(b, new[] { new PointF(x, y), new PointF(x + s * 4, y - 2.4f), new PointF(x + s * 4, y + 2.4f) });
                                }
                            }
                    Gloss(g, r);
                    using (var b = new SolidBrush(Color.FromArgb(200, 236, 234, 228))) g.FillRectangle(b, r.X, r.Bottom - 3.4f, r.Width, 1.2f);
                    break;
                case ClaudeMeter.Finish.Embers:
                    using (var pen = new Pen(Color.FromArgb(44, 170, 255, 150), 0.9f))
                        for (int row = 0; r.Y + row * 5 < r.Bottom + 5; row++)
                            for (float x = r.X - 10 + row % 2 * 5; x < r.Right; x += 10) g.DrawArc(pen, x, r.Y + row * 5 - 6, 10, 10, 0, 180);
                    Gloss(g, r);
                    Fire(g, r, dice, 15, Color.FromArgb(150, 200, 40, 4));
                    Fire(g, r, dice, 9, Color.FromArgb(210, 255, 150, 30));
                    break;
                case ClaudeMeter.Finish.Filigree:
                    Gloss(g, r);
                    using (var pen = new Pen(Color.FromArgb(120, 255, 240, 176), 1))
                        for (float x = r.X + 6; x < r.Right; x += 30)
                            foreach (int s in new[] { -1, 1 })
                            {
                                float y = s < 0 ? r.Y + 6 : r.Bottom - 6;
                                g.DrawBezier(pen, x, y, x + 8, y - s * -7, x + 20, y - s * 7, x + 30, y);
                                g.DrawArc(pen, x + 3, y - 3, 6, 6, 0, 270);
                                g.DrawArc(pen, x + 19, y - 3, 6, 6, 180, 270);
                            }
                    break;
                case ClaudeMeter.Finish.Runes:
                    using (var seam = new Pen(Color.FromArgb(90, 0, 0, 0), 1))
                    using (var edge = new Pen(Color.FromArgb(34, 255, 255, 255), 1))
                        for (float x = r.X + 30; x < r.Right; x += 46) { g.DrawLine(seam, x, r.Y, x, r.Bottom); g.DrawLine(edge, x + 1, r.Y, x + 1, r.Bottom); }
                    using (var pen = new Pen(Color.FromArgb(130, t.Good), 0.9f))
                    using (var node = new SolidBrush(Color.FromArgb(170, t.Good)))
                        for (float x = r.X + 7; x < r.Right; x += 23)
                        {
                            bool top = dice.Next(2) == 0;
                            float y = top ? r.Y : r.Bottom, d = top ? 1 : -1, len = 4 + dice.Next(4);
                            g.DrawLine(pen, x, y, x, y + d * len);
                            if (dice.Next(2) == 0) g.DrawEllipse(pen, x - 2, top ? y + len : y - len - 4, 4, 4);
                            else { g.DrawLine(pen, x - 4, y + d * len, x + 4, y + d * len); g.FillRectangle(node, x - 1, y + d * (len + 2) - 1, 2, 2); }
                        }
                    break;
                case ClaudeMeter.Finish.Dags:
                    using (var scratch = new Pen(Color.FromArgb(90, 240, 200, 160), 0.8f))
                        for (int i = 0; i < r.Width / 16 + 2; i++)
                        {
                            float x = r.X + dice.Next((int)r.Width), y = r.Y + dice.Next((int)r.Height);
                            g.DrawLine(scratch, x, y, x + 4 + dice.Next(9), y - 2 + dice.Next(5));
                        }
                    for (float x = r.X + 40; x < r.Right; x += 70 + dice.Next(30))
                    {
                        using (var seam = new Pen(Color.FromArgb(150, 40, 8, 4), 1.4f)) g.DrawLine(seam, x, r.Y, x + 4, r.Bottom);
                        using (var b = new SolidBrush(Color.FromArgb(170, 250, 220, 170))) g.FillEllipse(b, x + 5, r.Y + 3.5f, 2.4f, 2.4f);
                    }
                    using (var black = new SolidBrush(Color.FromArgb(230, 22, 18, 16)))
                    using (var white = new SolidBrush(Color.FromArgb(225, 236, 226, 204)))
                        for (int i = 0; r.X + i * 4 < r.Right; i++)
                            for (int k = 0; k < 2; k++) g.FillRectangle((i + k) % 2 == 0 ? black : white, r.X + i * 4, r.Bottom - 6 + k * 3, 4, 3);
                    break;
                case ClaudeMeter.Finish.Cracks:
                    foreach (int pass in new[] { 0, 1 })
                    {
                        var same = new Random(13);
                        using (var pen = new Pen(pass == 0 ? Color.FromArgb(80, 255, 50, 10) : Color.FromArgb(200, 255, 150, 50), pass == 0 ? 3 : 0.9f) { LineJoin = LineJoin.Round })
                            for (float x = r.X + 4; x < r.Right; x += 17 + same.Next(16))
                            {
                                bool top = same.Next(2) == 0;
                                var pts = new List<PointF> { new PointF(x, top ? r.Y : r.Bottom) };
                                for (int k = 0; k < 4; k++) pts.Add(new PointF(pts[k].X + same.Next(-5, 9), pts[k].Y + (top ? 1 : -1) * same.Next(2, 5)));
                                g.DrawLines(pen, pts.ToArray());
                                g.DrawLine(pen, pts[2], new PointF(pts[2].X - 5, pts[2].Y + (top ? 3 : -3)));
                            }
                    }
                    break;
                default: AnimeFinishes(g, r, dice); break;
            }
        }

        // Fire along the bottom of the plate.
        static void Fire(Graphics g, RectangleF r, Random dice, float height, Color c)
        {
            using (var p = new GraphicsPath())
            using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Bottom - height - 1, r.Width, height + 2), Color.FromArgb(c.A / 3, c), c, 90f))
            {
                var pts = new List<PointF> { new PointF(r.X, r.Bottom) };
                for (float x = r.X; x < r.Right + 10; )
                {
                    float w = 6 + dice.Next(7), h = height * (0.4f + (float)dice.NextDouble() * 0.6f);
                    p.AddBezier(x, r.Bottom - 1, x + w * 0.1f, r.Bottom - h * 0.5f, x + w * 0.9f, r.Bottom - h * 0.5f, x + w * 0.7f, r.Bottom - h);
                    p.AddBezier(x + w * 0.7f, r.Bottom - h, x + w * 1.3f, r.Bottom - h * 0.5f, x + w * 1.2f, r.Bottom - h * 0.2f, x + w, r.Bottom - 1);
                    x += w;
                }
                p.AddLine(r.Right + 20, r.Bottom + 1, r.X, r.Bottom + 1);
                p.CloseFigure();
                g.FillPath(b, p);
            }
        }

        static void MoreTokens(Graphics g, float cx, float cy)
        {
            Theme t = Theme.Now;
            Color iron = C(28, 24, 22);
            switch (t.Token)
            {
                case Token.Hammer:
                    Plate(g, cx, cy, 1, 1, C(196, 132, 72), C(82, 44, 18), -1.8f, 8, 1.8f, 8, 1.8f, 27, -1.8f, 27);
                    Plate(g, cx, cy + 27, 10, 1, C(228, 230, 226), C(84, 90, 88), -0.95f, -0.35f, -0.80f, -0.52f, 0.80f, -0.52f, 0.95f, -0.35f, 0.95f, 0.35f, 0.80f, 0.52f, -0.80f, 0.52f, -0.95f, 0.35f);
                    Glow(g, cx, cy + 27, 1.7f, C(255, 130, 30));
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, iron);
                    break;
                case Token.Plume:
                    for (int i = -3; i <= 3; i++)
                        using (var p = new GraphicsPath())
                        {
                            float tip = cx + i * 3.0f + 1, low = cy + 34 - Math.Abs(i) * 2.2f;
                            p.AddBezier(cx + i * 1.4f - 1.6f, cy + 6, cx + i * 2.4f - 3, cy + 16, cx + i * 3.2f - 3, cy + 26, tip, low);
                            p.AddBezier(tip, low, cx + i * 3.2f + 2, cy + 24, cx + i * 2.2f + 2, cy + 14, cx + i * 1.4f + 1.6f, cy + 6);
                            p.CloseFigure();
                            Fill(g, p, C(255, 70, 60), C(120, 4, 12), cx, cy + 20, 14);
                        }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(60, 12, 12));
                    break;
                case Token.Scarab:
                    using (var leg = new Pen(t.Trim, 1.3f) { LineJoin = LineJoin.Round })
                        foreach (int side in new[] { -1, 1 })
                            for (int i = 0; i < 3; i++) g.DrawLines(leg, Points(cx, cy, 1, side, 4, 17 + i * 4, 9, 14 + i * 6, 10.5f, 18 + i * 6));
                    Rounded(g, cx, cy + 21, 10, 1, C(176, 194, 188), C(34, 46, 42), 0.5f, 0, -0.95f, 0.62f, -0.50f, 0.66f, 0.40f, 0, 1.12f, -0.66f, 0.40f, -0.62f, -0.50f);
                    using (var seam = new Pen(t.Good, 1.1f)) { g.DrawLine(seam, cx, cy + 16, cx, cy + 31); g.DrawLine(seam, cx - 5.4f, cy + 16.5f, cx + 5.4f, cy + 16.5f); }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(6, 24, 14));
                    break;
                case Token.Tusks:
                    using (var cord = new Pen(C(112, 70, 36), 2)) g.DrawArc(cord, cx - 9, cy - 2, 18, 22, 10, 160);
                    foreach (var k in new[] { new PointF(-7, 14), new PointF(0, 18), new PointF(7, 14) })
                        using (var p = new GraphicsPath())
                        {
                            float x = cx + k.X, y = cy + k.Y, len = k.X == 0 ? 17 : 13;
                            p.AddBezier(x - 3, y, x - 3.4f, y + len * 0.5f, x - 1, y + len * 0.8f, x + 1.5f, y + len);
                            p.AddBezier(x + 1.5f, y + len, x + 2, y + len * 0.7f, x + 3.4f, y + len * 0.4f, x + 3, y);
                            p.CloseFigure();
                            Fill(g, p, Color.White, BoneDark, cx, cy + 20, 14);
                        }
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(40, 22, 14));
                    break;
                case Token.Pendant:
                    using (var chain = new Pen(t.TrimLight, 1.5f) { DashStyle = DashStyle.Dot }) { g.DrawLine(chain, cx - 4, cy + 7, cx, cy + 16); g.DrawLine(chain, cx + 4, cy + 7, cx, cy + 16); }
                    EightPoints(g, cx, cy + 24, 10);
                    Boss(g, cx, cy, 11, t.TrimLight, t.TrimDark, C(40, 8, 8));
                    break;
                default: AnimeTokens(g, cx, cy); break;
            }
        }
    }
}
