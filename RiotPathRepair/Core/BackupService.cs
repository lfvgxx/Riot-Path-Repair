using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace RiotPathRepair.Core
{
    public static class BackupService
    {
        private const int MaxBackups = 10;

        // Fuera de las carpetas de Riot: una reparación o desinstalación de Riot no las borra.
        public static string BackupRoot
        {
            get { return Path.Combine(AppLog.AppDataRoot, "Backups"); }
        }

        /// <summary>Copia los archivos a una carpeta nueva con fecha y hora. Nunca sobrescribe nada.</summary>
        public static string CreateBackup(string[] files)
        {
            try
            {
                Directory.CreateDirectory(BackupRoot);

                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                string folder = Path.Combine(BackupRoot, stamp);
                int n = 1;
                while (Directory.Exists(folder))
                {
                    folder = Path.Combine(BackupRoot, stamp + "_" + n);
                    n++;
                }

                Directory.CreateDirectory(folder);
                foreach (string file in files)
                    File.Copy(file, Path.Combine(folder, Path.GetFileName(file)), false);

                Prune();
                return folder;
            }
            catch (Exception ex)
            {
                throw new RepairException("No se pudo crear la copia de seguridad: " + RepairException.Describe(ex), ex);
            }
        }

        /// <summary>Devuelve los archivos originales desde una copia de seguridad.</summary>
        public static void Restore(string backupFolder, string[] targets)
        {
            foreach (string target in targets)
                File.Copy(Path.Combine(backupFolder, Path.GetFileName(target)), target, true);
        }

        /// <summary>Carpeta de la copia más reciente, o null si no hay ninguna.</summary>
        public static string LatestBackup()
        {
            List<string> all = List();
            return all.Count > 0 ? all[0] : null;
        }

        /// <summary>Copias existentes, de la más nueva a la más antigua.</summary>
        private static List<string> List()
        {
            List<string> result = new List<string>();
            if (!Directory.Exists(BackupRoot)) return result;
            result.AddRange(Directory.GetDirectories(BackupRoot));
            // Los nombres empiezan por aaaaMMdd_HHmmss, así que el orden alfabético es el cronológico.
            result.Sort(StringComparer.OrdinalIgnoreCase);
            result.Reverse();
            return result;
        }

        /// <summary>Conserva solo las últimas copias.</summary>
        private static void Prune()
        {
            try
            {
                List<string> all = List();
                for (int i = MaxBackups; i < all.Count; i++)
                    Directory.Delete(all[i], true);
            }
            catch (Exception ex) { AppLog.Write("No se pudieron limpiar copias antiguas", ex); }
        }
    }
}
