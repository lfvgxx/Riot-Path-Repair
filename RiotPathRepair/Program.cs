using System;
using System.Threading;
using System.Windows.Forms;
using RiotPathRepair.Core;

namespace RiotPathRepair
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool elevatedRelaunch = args.Length > 0 && args[0] == "--elevated";

            // Una sola ventana a la vez (al relanzar como administrador se espera un instante a que la anterior se cierre).
            bool created;
            using (Mutex mutex = new Mutex(true, "RiotPathRepair.SingleInstance", out created))
            {
                if (!created && elevatedRelaunch)
                    created = mutex.WaitOne(5000);

                if (!created)
                {
                    MessageBox.Show("Riot Path Repair ya está abierto.", "Riot Path Repair",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Report(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Report(e.ExceptionObject as Exception);
                };

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }

        private static void Report(Exception ex)
        {
            AppLog.Write("Error no controlado", ex);
            try
            {
                MessageBox.Show(
                    "Ocurrió un error inesperado y no se pudo completar la acción." + Environment.NewLine + Environment.NewLine
                    + (ex != null ? ex.Message : "Error desconocido") + Environment.NewLine + Environment.NewLine
                    + "Tus archivos de Riot no se modifican salvo durante una reparación, y siempre con copia de seguridad." + Environment.NewLine
                    + "Detalles guardados en: " + AppLog.LogPath,
                    "Riot Path Repair", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception) { }
        }
    }
}
