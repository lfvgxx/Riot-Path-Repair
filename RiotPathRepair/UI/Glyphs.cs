using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RiotPathRepair.UI
{
    public enum GlyphKind { Search, Eye, Wrench, Folder, Check, Alert, Info, Gear, Restore, Doc }

    /// <summary>Logo de la app (llave blanca sobre fondo rojo) e iconos vectoriales pequeños.</summary>
    public static class Glyphs
    {
        // ---------- logo ----------

        /// <summary>Llave inglesa con la cabeza hacia arriba a la derecha, ajustada al rectángulo dado.</summary>
        public static GraphicsPath WrenchPath(RectangleF bounds)
        {
            const float cx = 50f, cy = 28f, r = 22f, hw = 7f;
            float dy = (float)Math.Sqrt(r * r - hw * hw);
            float a = (float)(Math.Atan2(dy, hw) * 180.0 / Math.PI);

            GraphicsPath p = new GraphicsPath(FillMode.Alternate);
            RectangleF head = new RectangleF(cx - r, cy - r, r * 2, r * 2);

            p.StartFigure();
            p.AddLine(cx - hw, cy - dy, cx - hw, 30f);          // mandíbula izquierda de la ranura
            p.AddLine(cx - hw, 30f, cx + hw, 30f);              // fondo de la ranura
            p.AddLine(cx + hw, 30f, cx + hw, cy - dy);          // mandíbula derecha
            p.AddArc(head, -a, a * 2);                          // cabeza, lado derecho
            p.AddLine(cx + hw, cy + dy, cx + hw, 84f);          // mango
            p.AddArc(new RectangleF(cx - hw, 84f - hw, hw * 2, hw * 2), 0, 180); // punta redonda
            p.AddLine(cx - hw, 84f, cx - hw, cy + dy);
            p.AddArc(head, 180f - a, a * 2);                    // cabeza, lado izquierdo
            p.CloseFigure();

            p.StartFigure();                                    // agujero para colgar
            p.AddEllipse(47f, 81f, 6f, 6f);

            using (Matrix m = new Matrix())
            {
                m.RotateAt(45f, new PointF(50f, 48.5f));
                p.Transform(m);
            }

            RectangleF src = p.GetBounds();
            float k = Math.Min(bounds.Width / src.Width, bounds.Height / src.Height);
            using (Matrix m = new Matrix())
            {
                m.Translate(bounds.X + (bounds.Width - src.Width * k) / 2f - src.X * k,
                            bounds.Y + (bounds.Height - src.Height * k) / 2f - src.Y * k);
                m.Scale(k, k, MatrixOrder.Prepend);
                p.Transform(m);
            }
            return p;
        }

        /// <summary>Insignia cuadrada roja con la llave blanca (igual que el icono de la aplicación).</summary>
        public static void DrawBadge(Graphics g, Rectangle r)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (GraphicsPath box = Theme.RoundedRect(new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1), (int)(r.Width * 0.225f)))
            using (LinearGradientBrush bg = new LinearGradientBrush(r, Color.FromArgb(228, 66, 69), Color.FromArgb(186, 36, 40), 90f))
                g.FillPath(bg, box);

            float inset = r.Width * 0.20f;
            using (GraphicsPath w = WrenchPath(new RectangleF(r.X + inset, r.Y + inset, r.Width - inset * 2, r.Height - inset * 2)))
            using (SolidBrush white = new SolidBrush(Color.White))
                g.FillPath(white, w);

            g.SmoothingMode = old;
        }

        // ---------- iconos pequeños ----------

        public static void Draw(Graphics g, GlyphKind kind, RectangleF r, Color color, float stroke)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Func<float, float> px = delegate(float u) { return r.X + u * r.Width; };
            Func<float, float> py = delegate(float v) { return r.Y + v * r.Height; };

            using (Pen pen = new Pen(color, stroke))
            using (SolidBrush fill = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (kind)
                {
                    case GlyphKind.Search:
                        g.DrawEllipse(pen, px(0.10f), py(0.10f), r.Width * 0.60f, r.Height * 0.60f);
                        g.DrawLine(pen, px(0.66f), py(0.66f), px(0.92f), py(0.92f));
                        break;

                    case GlyphKind.Eye:
                        using (GraphicsPath eye = new GraphicsPath())
                        {
                            eye.AddBezier(px(0.03f), py(0.5f), px(0.28f), py(0.12f), px(0.72f), py(0.12f), px(0.97f), py(0.5f));
                            eye.AddBezier(px(0.97f), py(0.5f), px(0.72f), py(0.88f), px(0.28f), py(0.88f), px(0.03f), py(0.5f));
                            g.DrawPath(pen, eye);
                        }
                        g.FillEllipse(fill, px(0.5f) - r.Width * 0.14f, py(0.5f) - r.Height * 0.14f, r.Width * 0.28f, r.Height * 0.28f);
                        break;

                    case GlyphKind.Wrench:
                        using (GraphicsPath w = WrenchPath(r))
                            g.FillPath(fill, w);
                        break;

                    case GlyphKind.Folder:
                        g.DrawPolygon(pen, new PointF[]
                        {
                            new PointF(px(0.06f), py(0.20f)), new PointF(px(0.38f), py(0.20f)),
                            new PointF(px(0.50f), py(0.34f)), new PointF(px(0.94f), py(0.34f)),
                            new PointF(px(0.94f), py(0.84f)), new PointF(px(0.06f), py(0.84f))
                        });
                        break;

                    case GlyphKind.Check:
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(px(0.18f), py(0.54f)), new PointF(px(0.42f), py(0.76f)), new PointF(px(0.82f), py(0.28f))
                        });
                        break;

                    case GlyphKind.Alert:
                        g.DrawLine(pen, px(0.5f), py(0.14f), px(0.5f), py(0.60f));
                        g.FillEllipse(fill, px(0.5f) - stroke * 0.65f, py(0.86f) - stroke * 0.65f, stroke * 1.3f, stroke * 1.3f);
                        break;

                    case GlyphKind.Gear:
                        // Engranaje relleno: 8 dientes trapezoidales y un agujero central.
                        using (GraphicsPath gear = new GraphicsPath(FillMode.Alternate))
                        {
                            const int teeth = 8;
                            const float outer = 0.47f, root = 0.35f, hole = 0.16f;
                            PointF[] pts = new PointF[teeth * 4];
                            double[] radii = { root, outer, outer, root };
                            double[] offs = { -0.30, -0.17, 0.17, 0.30 };
                            for (int t = 0; t < teeth; t++)
                            {
                                double c = t * 2.0 * Math.PI / teeth;
                                for (int q = 0; q < 4; q++)
                                {
                                    double ang = c + offs[q];
                                    pts[t * 4 + q] = new PointF(
                                        px(0.5f + (float)(radii[q] * Math.Cos(ang))),
                                        py(0.5f + (float)(radii[q] * Math.Sin(ang))));
                                }
                            }
                            gear.AddPolygon(pts);
                            gear.AddEllipse(px(0.5f - hole), py(0.5f - hole), r.Width * hole * 2f, r.Height * hole * 2f);
                            g.FillPath(fill, gear);
                        }
                        break;

                    case GlyphKind.Restore:
                    {
                        // Flecha circular en sentido antihorario con la punta en el extremo del arco.
                        float rad = 0.36f;
                        float start = -20f, sweep = -270f;
                        g.DrawArc(pen, px(0.5f - rad), py(0.5f - rad), r.Width * rad * 2f, r.Height * rad * 2f, start, sweep);
                        double end = (start + sweep) * Math.PI / 180.0;
                        float ex = 0.5f + rad * (float)Math.Cos(end), ey = 0.5f + rad * (float)Math.Sin(end);
                        // Tangente en sentido antihorario: (sen, -cos).
                        double tx = Math.Sin(end), ty = -Math.Cos(end);
                        double back = Math.Atan2(-ty, -tx);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            double ang = back + k * 0.65;
                            g.DrawLine(pen, px(ex), py(ey), px(ex + 0.22f * (float)Math.Cos(ang)), py(ey + 0.22f * (float)Math.Sin(ang)));
                        }
                        break;
                    }

                    case GlyphKind.Doc:
                        g.DrawPolygon(pen, new PointF[]
                        {
                            new PointF(px(0.20f), py(0.08f)), new PointF(px(0.62f), py(0.08f)), new PointF(px(0.82f), py(0.28f)),
                            new PointF(px(0.82f), py(0.92f)), new PointF(px(0.20f), py(0.92f))
                        });
                        g.DrawLine(pen, px(0.33f), py(0.52f), px(0.69f), py(0.52f));
                        g.DrawLine(pen, px(0.33f), py(0.72f), px(0.69f), py(0.72f));
                        break;

                    case GlyphKind.Info:
                        g.FillEllipse(fill, px(0.5f) - stroke * 0.65f, py(0.14f) - stroke * 0.65f, stroke * 1.3f, stroke * 1.3f);
                        g.DrawLine(pen, px(0.5f), py(0.40f), px(0.5f), py(0.88f));
                        break;
                }
            }

            g.SmoothingMode = old;
        }
    }
}
