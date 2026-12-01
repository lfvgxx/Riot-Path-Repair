using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RiotPathRepair.UI
{
    public enum ChromeKind { Minimize, Close, Settings }

    /// <summary>Botón redondeado oscuro de la barra de la ventana (minimizar / cerrar).</summary>
    public class ChromeButton : Control
    {
        private readonly ChromeKind _kind;
        private bool _hover;

        public ChromeButton(ChromeKind kind)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            _kind = kind;
            Size = new Size(30, 30);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color bg = _hover ? (_kind == ChromeKind.Close ? Theme.Red : Theme.ChromeHover) : Theme.Chrome;
            g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath box = Theme.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            using (SolidBrush b = new SolidBrush(bg))
                g.FillPath(b, box);

            float cx = Width / 2f;
            float cy = Height / 2f;
            using (Pen pen = new Pen(Color.White, 1.6f))
            {
                if (_kind == ChromeKind.Close)
                {
                    g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                    g.DrawLine(pen, cx - 5, cy + 5, cx + 5, cy - 5);
                }
                else if (_kind == ChromeKind.Settings)
                {
                    Glyphs.Draw(g, GlyphKind.Gear, new RectangleF(cx - 9, cy - 9, 18, 18), Color.White, 1.4f);
                }
                else
                {
                    g.DrawLine(pen, cx - 5, cy + 3, cx + 5, cy + 3);
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }
}
