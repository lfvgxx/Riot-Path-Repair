using System;
using System.Collections.Generic;
using System.IO;
using RiotPathRepair.Models;

namespace RiotPathRepair.Core
{
    public static class RepairService
    {
        private class Job
        {
            public string Path;
            public byte[] NewBytes;
            public string FullPath;
        }

        /// <summary>
        /// Aplica el plan, tocando solo los archivos que lo necesitan. Devuelve la carpeta de la copia de seguridad.
        /// Si algo falla, intenta restaurar los originales y lanza RepairException.
        /// </summary>
        public static string Repair(RepairPlan plan)
        {
            if (plan == null || !plan.IsValid)
                throw new RepairException("El plan de reparación no es válido. Analiza las rutas primero.");

            // 1) Preparar TODO en memoria antes de tocar el disco.
            List<Job> jobs = new List<Job>();
            try
            {
                if (plan.League.NeedsRepair)
                    jobs.Add(Prepare(plan.League, plan.Root));
                if (plan.Tft.NeedsRepair)
                    jobs.Add(Prepare(plan.Tft, plan.Root));
            }
            catch (RepairException) { throw; }
            catch (Exception ex)
            {
                throw new RepairException("No se pudieron leer los archivos de configuración: " + RepairException.Describe(ex), ex)
                { NeedsAdmin = RepairException.IsPermission(ex) };
            }

            if (jobs.Count == 0)
                throw new RepairException("No hay nada que reparar.");

            string[] files = new string[jobs.Count];
            for (int i = 0; i < jobs.Count; i++) files[i] = jobs[i].Path;

            // 2) Copia de seguridad.
            string backup = BackupService.CreateBackup(files);
            AppLog.Write("Copia de seguridad creada en " + backup);

            // 3) Escribir (de forma atómica) y verificar; si falla algo, restaurar.
            try
            {
                foreach (Job job in jobs)
                {
                    WriteAtomic(job.Path, job.NewBytes);
                    Verify(job.Path, job.NewBytes, job.FullPath, plan.Root);
                    AppLog.Write("Reparado: " + job.Path);
                }
            }
            catch (Exception ex)
            {
                AppLog.Write("Fallo durante la reparación", ex);
                string restoreNote;
                try
                {
                    BackupService.Restore(backup, files);
                    restoreNote = "Se restauraron los archivos originales.";
                }
                catch (Exception restoreEx)
                {
                    restoreNote = "No se pudieron restaurar automáticamente (" + restoreEx.Message
                        + "). Copia manualmente los archivos desde: " + backup;
                }
                throw new RepairException("Error durante la reparación: " + RepairException.Describe(ex) + " " + restoreNote, ex)
                { NeedsAdmin = RepairException.IsPermission(ex) };
            }

            return backup;
        }

        /// <summary>Restaura la última copia de seguridad sobre los archivos actuales. Devuelve la carpeta usada.</summary>
        public static string RestoreLatest(RepairPlan plan)
        {
            string backup = BackupService.LatestBackup();
            if (backup == null)
                throw new RepairException("Todavía no hay copias de seguridad.");

            // Solo se restauran los archivos que existen en la copia.
            List<string> targets = new List<string>();
            string[] candidates = { plan != null && plan.League != null ? plan.League.YamlPath : null,
                                    plan != null && plan.Tft != null ? plan.Tft.YamlPath : null };
            foreach (string c in candidates)
                if (c != null && File.Exists(Path.Combine(backup, Path.GetFileName(c)))) targets.Add(c);

            if (targets.Count == 0)
                throw new RepairException("La última copia no corresponde a las carpetas analizadas. Ábrela con «Abrir copias» y cópiala a mano.");

            try { BackupService.Restore(backup, targets.ToArray()); }
            catch (Exception ex)
            {
                AppLog.Write("Fallo al restaurar", ex);
                throw new RepairException("No se pudo restaurar: " + RepairException.Describe(ex), ex)
                { NeedsAdmin = RepairException.IsPermission(ex) };
            }
            AppLog.Write("Restaurada la copia " + backup);
            return backup;
        }

        private static Job Prepare(InstallationInfo info, string root)
        {
            Job j = new Job();
            j.Path = info.YamlPath;
            j.FullPath = info.NewFullPath;
            j.NewBytes = YamlEditor.Update(File.ReadAllBytes(info.YamlPath), info.NewFullPath, root);
            return j;
        }

        /// <summary>Escribe en un temporal junto al destino y lo intercambia, para no dejar nunca un archivo a medias.</summary>
        private static void WriteAtomic(string path, byte[] data)
        {
            string tmp = path + ".rpr.tmp";
            try
            {
                File.WriteAllBytes(tmp, data);
                File.Replace(tmp, path, null);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
            }
        }

        private static void Verify(string path, byte[] expected, string fullPath, string root)
        {
            byte[] actual = File.ReadAllBytes(path);
            if (!BytesEqual(actual, expected))
                throw new RepairException("El archivo no contiene los cambios esperados: " + path);

            if (!PathAnalyzer.SamePath(YamlEditor.ReadProperty(actual, YamlEditor.FullPathKey), fullPath)
                || !PathAnalyzer.SamePath(YamlEditor.ReadProperty(actual, YamlEditor.RootKey), root))
                throw new RepairException("Los valores guardados no coinciden con los esperados: " + path);
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
