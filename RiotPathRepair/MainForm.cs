using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RiotPathRepair.Core;
using RiotPathRepair.Models;
using RiotPathRepair.UI;

namespace RiotPathRepair
{
    public class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        private const int ContentX = 40;
        private const int ContentWidth = 640;

        private PathField _leagueBox;
        private PathField _tftBox;
        private PathField _rootBox;
        private StatusPanel _status;
        private ActionButton _previewButton;
        private ActionButton _repairButton;
        private bool _busy;

        // Último análisis válido. Es null si las rutas cambiaron o hubo errores.
        private RepairPlan _plan;

        public MainForm()
        {
            BuildUi();
            UpdateButtons();
            ShowIdle();
        }

        // Ventana sin borde: sombra y soporte de minimizar desde la barra de tareas.
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x20000;       // WS_MINIMIZEBOX
                cp.ClassStyle |= 0x20000;  // CS_DROPSHADOW
                return cp;
            }
        }

        // ---------- construcción de la interfaz ----------

        private void BuildUi()
        {
            SuspendLayout();

            Text = "Riot Path Repair";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 686);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            MouseDown += DragWindow;
            LoadIcon();

            // Botones de la ventana
            ChromeButton settings = new ChromeButton(ChromeKind.Settings);
            settings.Location = new Point(ClientSize.Width - 120, 14);
            settings.AccessibleName = "Ajustes y acerca de";
            settings.Click += OnSettings;
            Controls.Add(settings);

            ChromeButton minimize = new ChromeButton(ChromeKind.Minimize);
            minimize.Location = new Point(ClientSize.Width - 84, 14);
            minimize.AccessibleName = "Minimizar";
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(minimize);

            ChromeButton close = new ChromeButton(ChromeKind.Close);
            close.Location = new Point(ClientSize.Width - 48, 14);
            close.AccessibleName = "Cerrar";
            close.Click += delegate { Close(); };
            Controls.Add(close);

            // Cabecera (la insignia con la llave se dibuja en OnPaint)
            AddText("Riot Path Repair", Theme.Heading, Theme.Text, ContentX + 60, 33);

            // Campos
            AddText("League of Legends", Theme.Label, Theme.Text, ContentX, 108);
            _leagueBox = AddField(130, true, "Carpeta que contiene LeagueClient.exe");
            _leagueBox.BrowseClicked += OnBrowseLeague;

            AddText("Teamfight Tactics", Theme.Label, Theme.Text, ContentX, 188);
            _tftBox = AddField(210, true, "Carpeta \"Live\" de Teamfight Tactics");
            _tftBox.BrowseClicked += OnBrowseTft;

            AddText("Carpeta raíz", Theme.Label, Theme.Text, ContentX, 268);
            _rootBox = AddField(290, false, "Se detecta automáticamente al analizar");

            _leagueBox.AccessibleName = "Carpeta de League of Legends. Pulsa Intro para examinar o Ctrl+V para pegar una ruta.";
            _tftBox.AccessibleName = "Carpeta Live de Teamfight Tactics. Pulsa Intro para examinar o Ctrl+V para pegar una ruta.";
            _rootBox.AccessibleName = "Carpeta raíz detectada";
            _leagueBox.PathEntered += delegate(object s, PathEnteredEventArgs a) { AcceptPath(_leagueBox, a.Path, ValidateLeagueFolder); };
            _tftBox.PathEntered += delegate(object s, PathEnteredEventArgs a) { AcceptPath(_tftBox, a.Path, ValidateTftFolder); };
            _leagueBox.TextChanged += OnPathsChanged;
            _tftBox.TextChanged += OnPathsChanged;

            // Estado
            _status = new StatusPanel();
            _status.Bounds = new Rectangle(ContentX, 360, ContentWidth, 250);
            Controls.Add(_status);

            // Botones al pie, alineados a la derecha (la píldora queda en el borde de los campos; el control tiene 2 px de margen)
            _previewButton = AddAction("Vista previa", GlyphKind.Eye, false, 334, 624, 150, OnPreview);
            _repairButton = AddAction("Reparar instalación", GlyphKind.Wrench, true, 492, 624, 190, OnRepair);

            _previewButton.AccessibleName = "Vista previa de los cambios";
            _repairButton.AccessibleName = "Reparar instalación";

            ResumeLayout(false);
        }

        private void LoadIcon()
        {
            try
            {
                using (System.IO.Stream s = System.Reflection.Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("RiotPathRepair.app.ico"))
                {
                    if (s != null) Icon = new Icon(s);
                }
            }
            catch (Exception) { }
        }

        private Label AddText(string text, Font font, Color color, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            l.MouseDown += DragWindow;
            Controls.Add(l);
            return l;
        }

        private ActionButton AddAction(string text, GlyphKind glyph, bool primary, int x, int y, int width, EventHandler onClick)
        {
            ActionButton b = new ActionButton(text, glyph, primary);
            b.Location = new Point(x, y);
            b.Size = new Size(width, 38);
            b.Click += onClick;
            Controls.Add(b);
            return b;
        }

        private PathField AddField(int y, bool browsable, string placeholder)
        {
            PathField f = new PathField();
            f.Location = new Point(ContentX, y);
            f.Size = new Size(ContentWidth, 42);
            f.Browsable = browsable;
            f.Placeholder = placeholder;
            Controls.Add(f);
            return f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Glyphs.DrawBadge(e.Graphics, new Rectangle(ContentX, 24, 48, 48));
            using (Pen border = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        // ---------- eventos ----------

        private void OnBrowseLeague(object sender, EventArgs e)
        {
            string path = PickValidFolder(_leagueBox.Text,
                "Selecciona la carpeta de League of Legends (la que contiene LeagueClient.exe).",
                ValidateLeagueFolder);
            if (path != null) _leagueBox.Text = path;
        }

        private void OnBrowseTft(object sender, EventArgs e)
        {
            string path = PickValidFolder(_tftBox.Text,
                "Selecciona la carpeta \"Live\" de Teamfight Tactics.",
                ValidateTftFolder);
            if (path != null) _tftBox.Text = path;
        }

        /// <summary>Devuelve el motivo por el que la carpeta no vale como carpeta de League of Legends, o null si es correcta.</summary>
        private static string ValidateLeagueFolder(string path)
        {
            if (!System.IO.File.Exists(System.IO.Path.Combine(path, "LeagueClient.exe")))
                return "No se encontró LeagueClient.exe en esa carpeta."
                    + Environment.NewLine + Environment.NewLine
                    + "Ejemplo: D:\\Riot Games\\League of Legends";
            return null;
        }

        /// <summary>Devuelve el motivo por el que la carpeta no vale como carpeta de Teamfight Tactics, o null si es correcta.</summary>
        private static string ValidateTftFolder(string path)
        {
            string name = System.IO.Path.GetFileName(path.TrimEnd('\\', '/'));
            if (!string.Equals(name, "Live", StringComparison.OrdinalIgnoreCase))
                return "Debes seleccionar la carpeta \"Live\" de Teamfight Tactics."
                    + Environment.NewLine + Environment.NewLine
                    + "Ejemplo: D:\\Riot Games\\Teamfight Tactics\\Live";
            return null;
        }

        /// <summary>
        /// Muestra el selector de carpetas y solo da por buena una carpeta que supere la validación.
        /// Si se pulsa «Seleccionar carpeta» con una incorrecta, se explica el motivo y el selector
        /// vuelve a abrirse en esa misma carpeta. Devuelve null si se cancela.
        /// </summary>
        private string PickValidFolder(string current, string description, Func<string, string> validate)
        {
            string start = current;
            while (true)
            {
                string path = PickFolder(start, description);
                if (path == null) return null;

                string problem = validate(path);
                if (problem == null) return path;

                MessageBox.Show(this,
                    problem + Environment.NewLine + Environment.NewLine + "Has seleccionado: " + path,
                    "Carpeta no válida",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                start = path;
            }
        }

        /// <summary>Muestra el selector de carpetas. Devuelve null si se cancela.</summary>
        private string PickFolder(string current, string description)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = description;
                dialog.ShowNewFolderButton = false;
                if (current.Length > 0 && System.IO.Directory.Exists(current))
                    dialog.SelectedPath = current;

                return dialog.ShowDialog(this) == DialogResult.OK ? dialog.SelectedPath : null;
            }
        }

        /// <summary>Acepta una ruta pegada o soltada (también un archivo dentro de la carpeta) si supera la validación.</summary>
        private void AcceptPath(PathField field, string raw, Func<string, string> validate)
        {
            if (_busy) return;
            string path = raw.Trim().Trim('"');
            try
            {
                if (System.IO.File.Exists(path)) path = System.IO.Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(path) || !System.IO.Directory.Exists(path))
                {
                    MessageBox.Show(this, "Esa ruta no existe:" + Environment.NewLine + raw, "Carpeta no válida",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception)
            {
                MessageBox.Show(this, "La ruta no es válida:" + Environment.NewLine + raw, "Carpeta no válida",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string problem = validate(path);
            if (problem != null)
            {
                MessageBox.Show(this, problem + Environment.NewLine + Environment.NewLine + "Ruta: " + path,
                    "Carpeta no válida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.Equals(field.Text, path, StringComparison.OrdinalIgnoreCase)) Reanalyze();
            else field.Text = path;
        }

        private void OnPathsChanged(object sender, EventArgs e)
        {
            // En cuanto las dos carpetas están puestas, se analiza solo.
            if (_leagueBox.Text.Length > 0 && _tftBox.Text.Length > 0)
            {
                ShowAnalysis(PathAnalyzer.Analyze(_leagueBox.Text, _tftBox.Text));
                return;
            }

            if (_plan == null) return;

            _plan = null;
            _rootBox.Text = "";
            ClearMarkers();
            UpdateButtons();

            _status.Begin(StatusKind.Idle, "Faltan carpetas");
            _status.Line("Selecciona las carpetas de League of Legends y Teamfight Tactics para analizarlas.");
            _status.End();
        }

        private void OnPreview(object sender, EventArgs e)
        {
            if (_busy || !Reanalyze()) return;

            _status.Begin(StatusKind.Info, "Vista previa de los cambios");
            _status.Line("No se ha modificado ningún archivo.");
            _status.Gap();
            AppendGame(_plan.League);
            _status.Gap();
            AppendGame(_plan.Tft);
            _status.End();
        }

        /// <summary>Vuelve a leer los YAML del disco. Devuelve false si ya no hay un plan válido que mostrar.</summary>
        private bool Reanalyze()
        {
            if (_leagueBox.Text.Length == 0 || _tftBox.Text.Length == 0) return false;
            RepairPlan fresh = PathAnalyzer.Analyze(_leagueBox.Text, _tftBox.Text);
            ShowAnalysis(fresh);
            return fresh.IsValid;
        }

        private async void OnRepair(object sender, EventArgs e)
        {
            if (_busy || _plan == null || !_plan.NeedsRepair) return;

            // Los YAML pueden haber cambiado desde el último análisis: se comprueba de nuevo antes de pedir confirmación.
            if (!Reanalyze() || !_plan.NeedsRepair) return;

            List<string> games = RiotProcessService.RunningGames();
            if (games.Count > 0)
            {
                DialogResult goOn = MessageBox.Show(this,
                    "Hay un juego o el cliente de League of Legends en ejecución (" + string.Join(", ", games.ToArray()) + ")." + Environment.NewLine
                    + "Cerrar el Riot Client durante una partida o una actualización puede dejar la instalación a medias." + Environment.NewLine + Environment.NewLine
                    + "Cierra el juego y vuelve a intentarlo. ¿Quieres continuar de todos modos?",
                    "Juego en ejecución",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (goOn != DialogResult.Yes) return;
            }

            DialogResult answer = MessageBox.Show(this,
                "Se modificarán únicamente las propiedades product_install_full_path y product_install_root "
                + "en los archivos de configuración de Riot que lo necesiten." + Environment.NewLine + Environment.NewLine
                + "Antes se cerrará el Riot Client (si está abierto) y se creará una copia de seguridad." + Environment.NewLine + Environment.NewLine
                + "¿Deseas continuar?",
                "Confirmar reparación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes) return;

            RepairPlan plan = _plan;
            SetBusy(true, "Cerrando Riot Client…");
            try
            {
                // Cerrar procesos puede tardar decenas de segundos: fuera del hilo de la interfaz.
                int closedProcesses = await Task.Run(() => RiotProcessService.CloseRiotClient());
                _status.Begin(StatusKind.Info, "Reparando…");
                _status.Line("Creando copia de seguridad y escribiendo los cambios.");
                _status.End();
                string backup = await Task.Run(() => RepairService.Repair(plan));

                // Comprobación final sobre lo que realmente quedó en disco.
                RepairPlan after = PathAnalyzer.Analyze(_leagueBox.Text, _tftBox.Text);
                bool ok = after.IsValid && !after.NeedsRepair;

                if (ok)
                {
                    _status.Begin(StatusKind.Ok, "Reparación completada");
                    _status.Line("Verificado: las rutas de ambos juegos ya son correctas.", Theme.Ok);
                    _status.Line("Ya puedes abrir el Riot Client.");
                }
                else
                {
                    _status.Begin(StatusKind.Attention, "Reparación completada con avisos");
                    _status.Line("Tras reparar, el análisis aún detecta diferencias. Revisa la vista previa o vuelve a elegir las carpetas.", Theme.Warn);
                }
                _status.Gap();
                if (closedProcesses > 0)
                    _status.Line("Riot Client cerrado antes de reparar.");
                _status.Pair("Copia de seguridad", Show(backup), Theme.Text);
                _status.End();

                _plan = after.IsValid ? after : null;
                _rootBox.Text = _plan != null ? _plan.Root : "";
                ApplyMarkers();
            }
            catch (Exception ex)
            {
                ShowFailure(ex, "No se pudo completar la reparación");
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void OnSettings(object sender, EventArgs e)
        {
            if (_busy) return;
            SettingsAction choice;
            using (SettingsForm f = new SettingsForm())
            {
                f.ShowDialog(this);
                choice = f.Choice;
            }

            switch (choice)
            {
                case SettingsAction.Restore: OnRestore(this, EventArgs.Empty); break;
                case SettingsAction.OpenBackups: OnOpenBackups(this, EventArgs.Empty); break;
                case SettingsAction.OpenLog: OnOpenLog(); break;
            }
        }

        private void OnOpenLog()
        {
            try
            {
                if (!System.IO.File.Exists(AppLog.LogPath))
                {
                    MessageBox.Show(this, "Todavía no hay registro: aún no se ha producido ningún evento.", "Registro",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Process.Start("notepad.exe", "\"" + AppLog.LogPath + "\"");
            }
            catch (Exception ex)
            {
                AppLog.Write("No se pudo abrir el registro", ex);
                MessageBox.Show(this, "No se pudo abrir el registro:" + Environment.NewLine + AppLog.LogPath, "Registro",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRestore(object sender, EventArgs e)
        {
            if (_busy) return;
            string latest = BackupService.LatestBackup();
            if (latest == null)
            {
                MessageBox.Show(this, "Todavía no hay copias de seguridad.", "Restaurar copia",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult answer = MessageBox.Show(this,
                "Se restaurarán los archivos de configuración de Riot desde la copia más reciente:" + Environment.NewLine
                + latest + Environment.NewLine + Environment.NewLine
                + "Se cierra primero el Riot Client si está abierto. ¿Continuar?",
                "Restaurar última copia",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            RestoreAsync();
        }

        private async void RestoreAsync()
        {
            RepairPlan plan = _plan;
            SetBusy(true, "Cerrando Riot Client…");
            try
            {
                await Task.Run(() => RiotProcessService.CloseRiotClient());
                string used = await Task.Run(() => RepairService.RestoreLatest(plan));

                _status.Begin(StatusKind.Ok, "Copia restaurada");
                _status.Line("Se restauraron los archivos desde la copia más reciente.");
                _status.Pair("Copia usada", Show(used), Theme.Text);
                _status.End();
            }
            catch (Exception ex)
            {
                ShowFailure(ex, "No se pudo restaurar la copia");
            }
            finally
            {
                SetBusy(false, null);
                if (_leagueBox.Text.Length > 0 && _tftBox.Text.Length > 0)
                {
                    RepairPlan fresh = PathAnalyzer.Analyze(_leagueBox.Text, _tftBox.Text);
                    _plan = fresh.IsValid ? fresh : null;
                    _rootBox.Text = _plan != null ? _plan.Root : "";
                    ApplyMarkers();
                    UpdateButtons();
                }
            }
        }

        private void OnOpenBackups(object sender, EventArgs e)
        {
            try
            {
                System.IO.Directory.CreateDirectory(BackupService.BackupRoot);
                Process.Start("explorer.exe", "\"" + BackupService.BackupRoot + "\"");
            }
            catch (Exception ex)
            {
                AppLog.Write("No se pudo abrir la carpeta de copias", ex);
                MessageBox.Show(this, "No se pudo abrir la carpeta:" + Environment.NewLine + BackupService.BackupRoot,
                    "Abrir copias", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Muestra el error en el panel de estado y, si falta permiso, ofrece reintentar como administrador.</summary>
        private void ShowFailure(Exception ex, string title)
        {
            AppLog.Write(title, ex);
            RepairException re = ex as RepairException;
            bool needsAdmin = (re != null && re.NeedsAdmin) || RepairException.IsPermission(ex);

            _status.Begin(StatusKind.Error, re != null ? title : "Error inesperado");
            _status.Line(re != null ? re.Message : RepairException.Describe(ex));
            _status.End();

            if (needsAdmin && !IsAdministrator())
            {
                DialogResult retry = MessageBox.Show(this,
                    "Faltan permisos (el Riot Client o sus archivos pueden estar protegidos)." + Environment.NewLine + Environment.NewLine
                    + "¿Quieres reiniciar Riot Path Repair como administrador?",
                    "Se necesitan permisos de administrador",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (retry == DialogResult.Yes) RelaunchAsAdmin();
            }
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch (Exception) { return false; }
        }

        private void RelaunchAsAdmin()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--elevated");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                Close();
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // El usuario canceló el aviso de control de cuentas (UAC).
            }
            catch (Exception ex)
            {
                AppLog.Write("No se pudo relanzar como administrador", ex);
            }
        }

        private void SetBusy(bool busy, string message)
        {
            _busy = busy;
            UseWaitCursor = busy;
            if (busy)
            {
                _status.Begin(StatusKind.Info, message);
                _status.Line("Esto puede tardar unos segundos. No cierres la aplicación.");
                _status.End();
            }
            UpdateButtons();
        }

        // ---------- presentación ----------

        private void ShowIdle()
        {
            _status.Begin(StatusKind.Idle, "Listo para empezar");
            _status.Line("Selecciona las carpetas de League of Legends y Teamfight Tactics. El análisis empieza solo al elegir las dos.");
            _status.End();
        }

        private void ShowAnalysis(RepairPlan plan)
        {
            if (!plan.IsValid)
            {
                _plan = null;
                _rootBox.Text = "";
                ClearMarkers();
                UpdateButtons();

                _status.Begin(StatusKind.Error, "No se puede continuar");
                _status.Line("Se encontraron errores:");
                _status.Gap();
                foreach (string error in plan.Errors)
                    _status.Line("•  " + error, Theme.Text);
                _status.End();
                return;
            }

            _plan = plan;
            _rootBox.Text = plan.Root;
            ApplyMarkers();
            UpdateButtons();

            _status.Begin(plan.NeedsRepair ? StatusKind.Attention : StatusKind.Ok,
                plan.NeedsRepair ? "Hay rutas que reparar" : "Todo está en orden");
            AppendVerdict(plan.League);
            _status.Gap();
            AppendVerdict(plan.Tft);
            _status.Gap();
            _status.Pair("Carpeta raíz detectada", Show(plan.Root), Theme.Text);
            _status.Line(plan.NeedsRepair
                ? "Pulsa «Vista previa» para ver los cambios o «Reparar instalación» para aplicarlos."
                : "No hay nada que reparar.");
            _status.End();
        }

        private void AppendVerdict(InstallationInfo info)
        {
            _status.Heading(info.GameName);
            _status.Line(info.NeedsRepair ? "Necesita reparación" : "La ruta ya es correcta",
                info.NeedsRepair ? Theme.Warn : Theme.Ok);
        }

        private void AppendGame(InstallationInfo info)
        {
            _status.Heading(info.GameName);
            _status.Line(info.NeedsRepair ? "Necesita reparación" : "Sin cambios",
                info.NeedsRepair ? Theme.Warn : Theme.Ok);
            _status.Gap();
            _status.Pair("Ruta actual", Show(info.CurrentFullPath), Theme.Muted);
            _status.Pair("Ruta nueva", Show(info.NewFullPath), Theme.Text);
            _status.Gap();
            _status.Pair("Carpeta raíz actual", Show(info.CurrentRoot), Theme.Muted);
            _status.Pair("Carpeta raíz nueva", Show(info.NewRoot), Theme.Text);
        }

        /// <summary>Ruta para mostrar en el estado: siempre con «\», aunque el archivo de Riot la guarde con «/».</summary>
        private static string Show(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            return PathAnalyzer.TrimSeparators(path.Replace('/', '\\'));
        }

        private void ApplyMarkers()
        {
            if (_plan == null) { ClearMarkers(); return; }
            SetMarker(_leagueBox, _plan.League);
            SetMarker(_tftBox, _plan.Tft);
        }

        private static void SetMarker(PathField field, InstallationInfo info)
        {
            if (info.NeedsRepair) field.SetMarker(FieldMarker.Warn, "Por reparar");
            else field.SetMarker(FieldMarker.Ok, "Correcta");
        }

        private void ClearMarkers()
        {
            _leagueBox.SetMarker(FieldMarker.None, "");
            _tftBox.SetMarker(FieldMarker.None, "");
        }

        private void UpdateButtons()
        {
            _previewButton.Enabled = !_busy && _plan != null;
            _repairButton.Enabled = !_busy && _plan != null && _plan.NeedsRepair;
        }
    }
}
