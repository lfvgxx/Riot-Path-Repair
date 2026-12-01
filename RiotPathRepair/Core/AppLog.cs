using System;
using System.Globalization;
using System.IO;

namespace RiotPathRepair.Core
{
    /// <summary>Log de texto en %LocalAppData%\RiotPathRepair para diagnosticar problemas. Nunca lanza excepciones.</summary>
    public static class AppLog
    {
        public static string AppDataRoot
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RiotPathRepair"); }
        }

        public static string LogPath { get { return Path.Combine(AppDataRoot, "RiotPathRepair.log"); } }

        public static void Write(string message)
        {
            try
            {
                Directory.CreateDirectory(AppDataRoot);
                FileInfo fi = new FileInfo(LogPath);
                if (fi.Exists && fi.Length > 512 * 1024) fi.Delete();
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message + Environment.NewLine,
                    System.Text.Encoding.UTF8);
            }
            catch (Exception) { }
        }

        public static void Write(string message, Exception ex)
        {
            Write(message + ": " + ex);
        }
    }
}
