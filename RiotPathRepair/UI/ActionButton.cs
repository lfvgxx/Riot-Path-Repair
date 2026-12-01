using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RiotPathRepair.UI
{
    /// <summary>Botón en forma de píldora con icono. El principal va en rojo; el resto, oscuros.</summary>
    public class ActionButton : Control
    {
        private readonly bool _primary;
        private readonly GlyphKind _glyph;
        private readonly Timer _fade = new Timer();
        private float _hoverT;       // 0 = reposo, 1 = cursor encima (se anima)
        private bool _hover;
        private bool _down;
        private bool _ring;          // anillo de foco, solo al llegar con el teclado

        public ActionButton(string text, GlyphKind glyph, bool primary)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            Text = text;
            _glyph = glyph;
            _primary = primary;
            Size = new Size(206, 46);   // 2 px de margen alrededor de la píldora para el anillo de foco
            Cursor = Cursors.Hand;

            _fade.Interval = 15;
            _fade.Tick += delegate
            {
                float target = _hover && Enabled ? 1f : 0f;
                float step = 0.22f;
                if (Math.Abs(target - _hoverT) <= step) { _hoverT = target; _fade.Stop(); }
                else _hoverT += _hoverT < target ? step : -step;
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _fade.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle pill = new Rectangle(2, 2, Width - 5, Height - 5);
            if (_down && Enabled) pill.Inflate(-1, -1);

            Color textColor;
            Color iconColor;
            Color? border = null;
            Color fillTop;
            Color fillBottom;

            if (!Enabled)
            {
                fillTop = fillBottom = Color.FromArgb(21, 21, 21);
                border = Color.FromArgb(34, 34, 34);
                textColor = iconColor = Color.FromArgb(105, 105, 105);
            }
            else if (_primary)
            {
                Color rest = Theme.Red, hover = Theme.RedHover;
                Color baseColor = _down ? Theme.RedDown : Theme.Lerp(rest, hover, _hoverT);
                fillTop = Theme.Lerp(baseColor, Color.White, 0.07f);
                fillBottom = Theme.Lerp(baseColor, Color.Black, 0.10f);
                textColor = iconColor = Color.White;
            }
            else
            {
                Color rest = Color.FromArgb(34, 34, 34), hover = Color.FromArgb(52, 52, 52);
                Color baseColor = _down ? Color.FromArgb(62, 62, 62) : Theme.Lerp(rest, hover, _hoverT);
                fillTop = Theme.Lerp(baseColor, Color.White, 0.03f);
                fillBottom = baseColor;
                border = Theme.Lerp(Theme.Border, Theme.BorderHover, _hoverT);
                textColor = Theme.Lerp(Theme.Body, Theme.Text, _hoverT);
                iconColor = Theme.Lerp(Theme.Muted, Theme.Text, _hoverT);
            }

            using (GraphicsPath path = Theme.RoundedRect(pill, pill.Height / 2))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(pill, fillTop, fillBottom, 90f))
                    g.FillPath(b, path);

                if (border.HasValue)
                    using (Pen p = new Pen(border.Value))
                        g.DrawPath(p, path);
            }

            if (_ring && Enabled)
            {
                Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath ring = Theme.RoundedRect(outer, outer.Height / 2))
                using (Pen p = new Pen(Color.FromArgb(200, 255, 255, 255), 1.5f))
                    g.DrawPath(p, ring);
            }

            // Icono + texto, centrados como un solo bloque
            const int iconSize = 16;
            const int gap = 9;
            Size ts = TextRenderer.MeasureText(g, Text, Theme.Nav, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int blockW = iconSize + gap + ts.Width;
            int x = pill.X + (pill.Width - blockW) / 2;
            int cy = pill.Y + pill.Height / 2;

            Glyphs.Draw(g, _glyph, new RectangleF(x, cy - iconSize / 2f, iconSize, iconSize), iconColor, 1.8f);
            TextRenderer.DrawText(g, Text, Theme.Nav, new Rectangle(x + iconSize + gap, pill.Y, ts.Width + 2, pill.Height), textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private void StartFade() { if (!_fade.Enabled) _fade.Start(); }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; StartFade(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; StartFade(); Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); Focus(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            _down = false;
            _hoverT = 0f;
            _fade.Stop();
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e) { _ring = Theme.FocusFromTab(); Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { _ring = false; Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                _ring = true;
                OnClick(EventArgs.Empty);
            }
        }
    }
}
