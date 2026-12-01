using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RiotPathRepair.UI
{
    public enum StatusKind { Idle, Info, Ok, Attention, Error }

    /// <summary>
    /// Panel de estado: cabecera con insignia de color y título, y debajo el detalle
    /// (texto seleccionable, con rutas en tipografía monoespaciada).
    /// </summary>
    public class StatusPanel : Control
    {
        private const int HeaderHeight = 62;
        private const int Pad = 18;

        private static readonly Font GapFont = new Font(Theme.FontFamily, 4.5F);

        [DllImport("user32.dll")]
        private static extern bool HideCaret(IntPtr hWnd);

        private readonly RichTextBox _body = new RichTextBox();
        private StatusKind _kind = StatusKind.Idle;
        private string _title = "";

        public StatusPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;

            _body.BorderStyle = BorderStyle.None;
            _body.ReadOnly = true;
            _body.BackColor = Theme.Panel;     // después de ReadOnly, que lo cambia
            _body.ForeColor = Theme.Body;
            _body.Font = Theme.BodyFont;
            _body.ScrollBars = RichTextBoxScrollBars.Vertical;
            _body.WordWrap = true;
            _body.DetectUrls = false;
            _body.HideSelection = false;
            _body.TabStop = false;
            Controls.Add(_body);
            Theme.DarkScrollbars(_body);

            // Es de solo lectura: se puede seleccionar y copiar, pero sin cursor de texto parpadeando.
            _body.GotFocus += delegate { HideCaret(_body.Handle); };
            _body.MouseUp += delegate { HideCaret(_body.Handle); };
            _body.KeyUp += delegate { HideCaret(_body.Handle); };
        }

        // ---------- contenido ----------

        /// <summary>Empieza un estado nuevo: borra el detalle y cambia insignia y título.</summary>
        public void Begin(StatusKind kind, string title)
        {
            _kind = kind;
            _title = title ?? "";
            _body.Clear();
            Invalidate();
        }

        public void End()
        {
            _body.SelectionStart = 0;
            _body.SelectionLength = 0;
            _body.ScrollToCaret();
        }

        public void Line(string text) { Run(text + "\n", Theme.BodyFont, Theme.Body); }
        public void Line(string text, Color color) { Run(text + "\n", Theme.BodyFont, color); }
        public void Heading(string text) { Run(text + "\n", Theme.Label, Theme.Text); }
        public void Gap() { Run("\n", GapFont, Theme.Body); }

        /// <summary>Etiqueta pequeña y, debajo, el valor en monoespaciada (rutas).</summary>
        public void Pair(string label, string value, Color valueColor)
        {
            Run(label + "\n", Theme.Small, Theme.Muted);
            Run(value + "\n", Theme.Mono, valueColor);
            Gap();
        }

        private void Run(string text, Font font, Color color)
        {
            _body.SelectionStart = _body.TextLength;
            _body.SelectionLength = 0;
            _body.SelectionFont = font;
            _body.SelectionColor = color;
            _body.SelectedText = text;
        }

        // ---------- dibujo ----------

        private static Color KindColor(StatusKind k)
        {
            switch (k)
            {
                case StatusKind.Ok: return Theme.Ok;
                case StatusKind.Attention: return Theme.Warn;
                case StatusKind.Error: return Theme.Fail;
                case StatusKind.Info: return Theme.Body;
                default: return Theme.Muted;
            }
        }

        private static GlyphKind KindGlyph(StatusKind k)
        {
            switch (k)
            {
                case StatusKind.Ok: return GlyphKind.Check;
                case StatusKind.Attention: return GlyphKind.Wrench;
                case StatusKind.Error: return GlyphKind.Alert;
                case StatusKind.Info: return GlyphKind.Eye;
                default: return GlyphKind.Info;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _body.Bounds = new Rectangle(Pad, HeaderHeight + 10, Math.Max(10, Width - Pad * 2), Math.Max(10, Height - HeaderHeight - 10 - 14));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(box, 14))
            {
                using (SolidBrush b = new SolidBrush(Theme.Panel))
                    g.FillPath(b, path);
                using (Pen p = new Pen(Theme.Border))
                    g.DrawPath(p, path);
            }

            Color accent = KindColor(_kind);
            const int d = 36;
            Rectangle badge = new Rectangle(Pad, (HeaderHeight - d) / 2, d, d);
            using (SolidBrush b = new SolidBrush(Theme.Alpha(accent, 40)))
                g.FillEllipse(b, badge);
            Glyphs.Draw(g, KindGlyph(_kind), new RectangleF(badge.X + 9, badge.Y + 9, 18, 18), accent, 2f);

            TextRenderer.DrawText(g, _title, Theme.Title,
                new Rectangle(badge.Right + 14, 0, Width - badge.Right - 14 - Pad, HeaderHeight), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            using (Pen p = new Pen(Theme.Border))
                g.DrawLine(p, Pad, HeaderHeight, Width - Pad, HeaderHeight);
        }
    }
}
