using System;
using System.IO;
using RiotPathRepair.Models;

namespace RiotPathRepair.Core
{
    /// <summary>Valida las carpetas, detecta la raíz común y lee los valores actuales. No modifica nada.</summary>
    public static class PathAnalyzer
    {
        private const string LeagueYamlName = "league_of_legends.live.product_settings.yaml";
        private const string TftYamlName = "teamfighttactics.live.product_settings.yaml";

        public static string MetadataRoot
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    @"Riot Games\Metadata");
            }
        }

        public static RepairPlan Analyze(string leaguePath, string tftPath)
        {
            RepairPlan plan = new RepairPlan();
            plan.League = new InstallationInfo
            {
                GameName = "League of Legends",
                YamlPath = Path.Combine(MetadataRoot, @"league_of_legends.live\" + LeagueYamlName)
            };
            plan.Tft = new InstallationInfo
            {
                GameName = "Teamfight Tactics",
                YamlPath = Path.Combine(MetadataRoot, @"teamfighttactics.live\" + TftYamlName)
            };

            string league = Normalize(leaguePath);
            string tft = Normalize(tftPath);
            plan.League.FolderPath = league;
            plan.Tft.FolderPath = tft;

            // --- League of Legends ---
            bool leagueOk = false;
            if (league.Length == 0)
                plan.Errors.Add("No se ha seleccionado la carpeta de League of Legends.");
            else if (!Directory.Exists(league))
                plan.Errors.Add("La carpeta de League of Legends no existe: " + league);
            else if (!File.Exists(Path.Combine(league, "LeagueClient.exe")))
                plan.Errors.Add("No se encontró LeagueClient.exe en la carpeta de League of Legends seleccionada.");
            else
                leagueOk = true;

            // --- Teamfight Tactics ---
            bool tftOk = false;
            if (tft.Length == 0)
                plan.Errors.Add("No se ha seleccionado la carpeta de Teamfight Tactics.");
            else if (!Directory.Exists(tft))
                plan.Errors.Add("La carpeta de Teamfight Tactics no existe: " + tft);
            else if (!string.Equals(Path.GetFileName(tft), "Live", StringComparison.OrdinalIgnoreCase))
                plan.Errors.Add("La carpeta de Teamfight Tactics debe ser la carpeta \"Live\" (por ejemplo ...\\Teamfight Tactics\\Live).");
            else
                tftOk = true;

            // --- Carpeta raíz común ---
            if (leagueOk && tftOk)
            {
                string leagueParent = GetParent(league);
                string tftParent = GetParent(GetParent(tft));

                if (leagueParent == null || tftParent == null || !SamePath(leagueParent, tftParent))
                    plan.Errors.Add("No se encontró una carpeta raíz común: League of Legends y Teamfight Tactics deben estar dentro de la misma carpeta (por ejemplo D:\\Riot Games).");
                else
                    plan.Root = leagueParent;
            }

            // --- Archivos YAML ---
            ReadCurrentValues(plan.League, plan);
            ReadCurrentValues(plan.Tft, plan);

            // --- Valores nuevos ---
            if (plan.IsValid)
            {
                Fill(plan.League, league, plan.Root);
                Fill(plan.Tft, tft, plan.Root);
            }

            return plan;
        }

        private static void Fill(InstallationInfo info, string fullPath, string root)
        {
            info.NewFullPath = fullPath;
            info.NewRoot = root;
            info.NeedsRepair = !SamePath(info.CurrentFullPath, info.NewFullPath)
                            || !SamePath(info.CurrentRoot, info.NewRoot);
        }

        private static void ReadCurrentValues(InstallationInfo info, RepairPlan plan)
        {
            if (!File.Exists(info.YamlPath))
            {
                plan.Errors.Add("No se encontró el archivo de configuración de " + info.GameName + ":"
                    + Environment.NewLine + info.YamlPath);
                return;
            }

            try
            {
                byte[] data = File.ReadAllBytes(info.YamlPath);
                info.CurrentFullPath = YamlEditor.ReadProperty(data, YamlEditor.FullPathKey);
                info.CurrentRoot = YamlEditor.ReadProperty(data, YamlEditor.RootKey);
            }
            catch (RepairException ex)
            {
                plan.Errors.Add(info.GameName + ": " + ex.Message);
            }
            catch (Exception ex)
            {
                plan.Errors.Add(info.GameName + ": no se pudo leer el archivo de configuración. " + RepairException.Describe(ex));
            }
        }

        // ---------- utilidades de rutas ----------

        private static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            path = path.Trim().Trim('"');
            try { path = Path.GetFullPath(path); }
            catch (Exception) { return path; }
            return TrimSeparators(path);
        }

        private static string GetParent(string path)
        {
            return string.IsNullOrEmpty(path) ? null : Path.GetDirectoryName(path);
        }

        /// <summary>Quita separadores finales, salvo en la raíz de una unidad ("D:\").</summary>
        public static string TrimSeparators(string path)
        {
            string trimmed = path.TrimEnd('\\', '/');
            return (trimmed.Length == 2 && trimmed[1] == ':') ? path : trimmed;
        }

        /// <summary>Compara rutas ignorando mayúsculas, tipo de separador y separador final.</summary>
        public static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            return string.Equals(
                TrimSeparators(a.Replace('/', '\\')),
                TrimSeparators(b.Replace('/', '\\')),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
