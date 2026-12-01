using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RiotPathRepair.UI
{
    /// <summary>Colores, fuentes y utilidades de dibujo (estilo Riot Client: negro, grises y rojo).</summary>
    public static class Theme
    {
        public static readonly Color Background = Color.FromArgb(15, 15, 15);
        public static readonly Color Panel = Color.FromArgb(20, 20, 20);
        public static readonly Color Field = Color.FromArgb(26, 26, 26);
        public static readonly Color FieldHover = Color.FromArgb(33, 33, 33);
        public static readonly Color Border = Color.FromArgb(48, 48, 48);
        public static readonly Color BorderHover = Color.FromArgb(100, 100, 100);

        public static readonly Color Text = Color.FromArgb(245, 245, 245);
        public static readonly Color Body = Color.FromArgb(200, 200, 200);
        public static readonly Color Muted = Color.FromArgb(140, 140, 140);
        public static readonly Color Dim = Color.FromArgb(85, 85, 85);

        public static readonly Color Red = Color.FromArgb(209, 54, 57);
        public static readonly Color RedHover = Color.FromArgb(232, 72, 75);
        public static readonly Color RedDown = Color.FromArgb(168, 40, 43);
        public static readonly Color Ok = Color.FromArgb(78, 192, 143);
        public static readonly Color Warn = Color.FromArgb(236, 171, 70);
        public static readonly Color Fail = Color.FromArgb(240, 92, 95);

        public static readonly Color Chrome = Color.FromArgb(34, 34, 34);
        public static readonly Color ChromeHover = Color.FromArgb(58, 58, 58);

        // Fuentes preferidas, en orden. Se usa la primera que esté instalada en el equipo
        // (con estilos normal y negrita); si no hay ninguna, Segoe UI.
        private static readonly string[] FontCandidates = { "Montserrat", "Segoe UI" };

        public static readonly string FontFamily = ResolveFamily();

        public static readonly Font Heading = new Font(FontFamily, 18F, FontStyle.Bold);
        public static readonly Font Title = new Font(FontFamily, 11.5F, FontStyle.Bold);
        public static readonly Font Label = new Font(FontFamily, 9F, FontStyle.Bold);
        public static readonly Font Small = new Font(FontFamily, 8.5F, FontStyle.Bold);
        public static readonly Font Nav = new Font(FontFamily, 9F, FontStyle.Bold);
        public static readonly Font Mono = new Font("Consolas", 9F);
        public static readonly Font BodyFont = new Font(FontFamily, 9.5F);
        public static readonly Font Input = new Font(FontFamily, 10F);

        private static string ResolveFamily()
        {
            try
            {
                using (InstalledFontCollection installed = new InstalledFontCollection())
                {
                    foreach (string wanted in FontCandidates)
                    {
                        foreach (FontFamily f in installed.Families)
                        {
                            if (string.Equals(f.Name, wanted, StringComparison.OrdinalIgnoreCase)
                                && f.IsStyleAvailable(FontStyle.Regular)
                                && f.IsStyleAvailable(FontStyle.Bold))
                                return f.Name;
                        }
                    }
                }
            }
            catch (Exception) { }
            return "Segoe UI";
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, int alpha)
        {
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int vKey);

        /// <summary>True si el foco acaba de llegar con la tecla Tab (y no al abrir la ventana ni con el ratón).</summary>
        public static bool FocusFromTab()
        {
            try { return (GetKeyState(0x09) & 0x8000) != 0; }
            catch (Exception) { return false; }
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        /// <summary>Barras de desplazamiento oscuras (Windows 10/11). Si no se puede, se ignora.</summary>
        public static void DarkScrollbars(Control c)
        {
            if (c.IsHandleCreated) ApplyDarkTheme(c);
            else c.HandleCreated += delegate { ApplyDarkTheme(c); };
        }

        private static void ApplyDarkTheme(Control c)
        {
            try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); }
            catch (Exception) { }
        }
    }
}
