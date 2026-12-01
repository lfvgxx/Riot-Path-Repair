using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RiotPathRepair.UI
{
    public enum FieldMarker { None, Ok, Warn }

    /// <summary>Campo de ruta de solo lectura, con botón "Examinar" opcional y marca de estado.</summary>
    public class PathField : Control
    {
        private bool _hover;
        private bool _ring;   // resaltado de foco: solo cuando se llega con Tab
        private bool _browsable;
        private string _placeholder = "";
        private FieldMarker _marker = FieldMarker.None;
        private string _tag = "";

        public event EventHandler BrowseClicked;

        /// <summary>Se produce al pegar (Ctrl+V) o soltar una carpeta/archivo en el campo.</summary>
        public event EventHandler<PathEnteredEventArgs> PathEntered;

        public PathField()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            Size = new Size(520, 42);
            TabStop = false;
        }

        public bool Browsable
        {
            get { return _browsable; }
            set
            {
                _browsable = value;
                TabStop = value;
                AllowDrop = value;
                AccessibleRole = value ? AccessibleRole.PushButton : AccessibleRole.StaticText;
                Cursor = value ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        public string Placeholder
        {
            get { return _placeholder; }
            set { _placeholder = value ?? ""; Invalidate(); }
        }

        /// <summary>Marca de estado del análisis: barra de color a la izquierda y etiqueta de texto.</summary>
        public void SetMarker(FieldMarker marker, string tag)
        {
            _marker = marker;
            _tag = marker == FieldMarker.None ? "" : (tag ?? "");
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool active = _browsable && (_hover || _ring);
            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = Theme.RoundedRect(box, 10))
            {
                using (SolidBrush b = new SolidBrush(active ? Theme.FieldHover : Theme.Field))
                    g.FillPath(b, path);

                // Barra de estado a la izquierda, recortada por la forma del campo
                if (_marker != FieldMarker.None)
                {
                    GraphicsState clipState = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    using (SolidBrush b = new SolidBrush(_marker == FieldMarker.Ok ? Theme.Ok : Theme.Warn))
                        g.FillRectangle(b, 0, 0, 4, Height);
                    g.Restore(clipState);
                }

                if (_browsable)
                    using (Pen pen = new Pen(active ? Theme.BorderHover : Theme.Border))
                        g.DrawPath(pen, path);
            }

            int browseW = _browsable ? 104 : 0;
            int tagW = 0;
            if (_tag.Length > 0)
                tagW = TextRenderer.MeasureText(g, _tag, Theme.Small, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + 16;

            bool empty = Text.Length == 0;
            int rightPad = 14 + browseW + tagW;
            Rectangle textRect = new Rectangle(18, 0, Math.Max(10, Width - 18 - rightPad), Height);
            TextRenderer.DrawText(g, empty ? _placeholder : Text, Theme.Input, textRect,
                empty ? Theme.Dim : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis
                | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (_tag.Length > 0)
            {
                Color tagColor = _marker == FieldMarker.Ok ? Theme.Ok : Theme.Warn;
                Rectangle tagRect = new Rectangle(Width - 14 - browseW - tagW, 0, tagW, Height);
                TextRenderer.DrawText(g, _tag, Theme.Small, tagRect, tagColor,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            if (_browsable)
            {
                // Botón interior "Examinar"
                Rectangle chip = new Rectangle(Width - 8 - 90, 7, 90, Height - 14);
                using (GraphicsPath cp = Theme.RoundedRect(chip, 7))
                {
                    using (SolidBrush b = new SolidBrush(active ? Color.FromArgb(58, 58, 58) : Color.FromArgb(40, 40, 40)))
                        g.FillPath(b, cp);
                }

                Color c = active ? Theme.Text : Theme.Body;
                Glyphs.Draw(g, GlyphKind.Folder, new RectangleF(chip.X + 11, chip.Y + (chip.Height - 14) / 2f, 14, 14), c, 1.5f);
                TextRenderer.DrawText(g, "Examinar", Theme.Small,
                    new Rectangle(chip.X + 30, chip.Y, chip.Width - 32, chip.Height), c,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { _ring = Theme.FocusFromTab(); Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { _ring = false; Invalidate(); base.OnLostFocus(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_browsable && e.Button == MouseButtons.Left) RaiseBrowse();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_browsable && e.Control && e.KeyCode == Keys.V)
            {
                e.Handled = true;
                try
                {
                    if (Clipboard.ContainsText()) RaisePath(Clipboard.GetText());
                }
                catch (System.Runtime.InteropServices.ExternalException) { }
                return;
            }
            if (_browsable && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                e.Handled = true;
                RaiseBrowse();
            }
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            drgevent.Effect = drgevent.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            string[] files = drgevent.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0) RaisePath(files[0]);
        }

        private void RaisePath(string raw)
        {
            EventHandler<PathEnteredEventArgs> handler = PathEntered;
            if (handler != null && raw != null) handler(this, new PathEnteredEventArgs(raw));
        }

        private void RaiseBrowse()
        {
            EventHandler handler = BrowseClicked;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }

    public class PathEnteredEventArgs : EventArgs
    {
        public PathEnteredEventArgs(string path) { Path = path; }
        public string Path { get; private set; }
    }
}
