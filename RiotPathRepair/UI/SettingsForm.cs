using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RiotPathRepair.UI
{
    public enum SettingsAction { None, Restore, OpenBackups, OpenLog }

    /// <summary>Ventana de ajustes y «Acerca de». No ejecuta nada: devuelve la acción elegida para que la lance la ventana principal.</summary>
    public class SettingsForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        public SettingsAction Choice { get; private set; }

        public SettingsForm()
        {
            Choice = SettingsAction.None;
            Text = "Ajustes";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(440, 460);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            MouseDown += Drag;

            ChromeButton close = new ChromeButton(ChromeKind.Close);
            close.Location = new Point(ClientSize.Width - 48, 14);
            close.AccessibleName = "Cerrar ajustes";
            close.Click += delegate { Close(); };
            Controls.Add(close);

            Text_("Ajustes", Theme.Heading, Theme.Text, 40, 24, 0, 0);

            Text_("Copias de seguridad", Theme.Label, Theme.Text, 40, 84, 0, 0);

            Action("Restaurar última copia", GlyphKind.Restore, 116, SettingsAction.Restore);
            Action("Abrir carpeta de copias", GlyphKind.Folder, 162, SettingsAction.OpenBackups);
            Action("Abrir registro de errores", GlyphKind.Doc, 208, SettingsAction.OpenLog);

            Text_("Acerca de", Theme.Label, Theme.Text, 40, 282, 0, 0);
            Text_("Riot Path Repair", Theme.Label, Theme.Text, 100, 312, 0, 0);
            Text_("Versión " + Version() + "  ·  Desarrollado por lfvgxx", Theme.Small, Theme.Muted, 100, 338, 300, 20);
            Text_("Herramienta no oficial, no afiliada ni respaldada por Riot Games. Riot Games y sus marcas pertenecen a sus propietarios.",
                Theme.Small, Theme.Muted, 40, 384, 360, 48);
        }

        private static string Version()
        {
            string[] p = Application.ProductVersion.Split('.');
            return p.Length >= 3 ? p[0] + "." + p[1] + "." + p[2] : Application.ProductVersion;
        }

        private void Text_(string text, Font font, Color color, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.Location = new Point(x, y);
            if (w > 0) { l.AutoSize = false; l.Size = new Size(w, h); }
            else l.AutoSize = true;
            l.MouseDown += Drag;
            Controls.Add(l);
        }

        private void Action(string text, GlyphKind glyph, int y, SettingsAction action)
        {
            ActionButton b = new ActionButton(text, glyph, false);
            b.Location = new Point(38, y);
            b.Size = new Size(364, 38);
            b.AccessibleName = text;
            b.Click += delegate { Choice = action; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(b);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Glyphs.DrawBadge(e.Graphics, new Rectangle(40, 306, 48, 48));
            using (Pen border = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Drag(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 2, 0);
        }
    }
}
