using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace RiotPathRepair.Core
{
    /// <summary>Cierra el Riot Client para que no vuelva a escribir sus archivos de configuración durante la reparación.</summary>
    public static class RiotProcessService
    {
        // Procesos del Riot Client (el principal, la interfaz, su renderizador y el gestor de fallos).
        private static readonly string[] ProcessNames =
        {
            "RiotClientServices", "RiotClientUx", "RiotClientUxRender", "RiotClientCrashHandler", "Riot Client"
        };

        private static readonly string[] GameProcessNames =
        {
            "LeagueClient", "LeagueClientUx", "LeagueClientUxRender", "League of Legends"
        };

        /// <summary>Nombres de los procesos de juego de Riot que están en marcha (cliente de League o partida).</summary>
        public static List<string> RunningGames()
        {
            List<string> found = new List<string>();
            foreach (string name in GameProcessNames)
            {
                Process[] ps = Process.GetProcessesByName(name);
                if (ps.Length > 0 && !found.Contains(name)) found.Add(name);
                foreach (Process p in ps) p.Dispose();
            }
            return found;
        }

        /// <summary>
        /// Cierra todos los procesos del Riot Client que estén abiertos.
        /// Devuelve cuántos cerró; lanza RepairException si alguno no se pudo cerrar.
        /// </summary>
        public static int CloseRiotClient()
        {
            List<Process> targets = new List<Process>();
            foreach (string name in ProcessNames)
                targets.AddRange(Process.GetProcessesByName(name));

            int closed = 0;
            List<string> failed = new List<string>();

            foreach (Process p in targets)
            {
                try
                {
                    if (p.HasExited) { closed++; continue; }

                    // Primero se pide cerrar con calma; si no responde, se fuerza.
                    bool exited = false;
                    try
                    {
                        if (p.CloseMainWindow()) exited = p.WaitForExit(2500);
                    }
                    catch (InvalidOperationException) { exited = true; }

                    if (!exited)
                    {
                        p.Kill();
                        exited = p.WaitForExit(5000);
                    }

                    if (exited) closed++;
                    else failed.Add(p.ProcessName + " (PID " + p.Id + ")");
                }
                catch (InvalidOperationException)
                {
                    closed++;   // ya había terminado
                }
                catch (Exception)
                {
                    string name;
                    try { name = p.ProcessName; } catch (Exception) { name = "proceso"; }
                    failed.Add(name);
                }
                finally
                {
                    p.Dispose();
                }
            }

            if (failed.Count > 0)
                throw new RepairException("No se pudo cerrar el Riot Client: " + string.Join(", ", failed.ToArray())
                    + ". Ciérralo manualmente o reintenta como administrador.") { NeedsAdmin = true };

            return closed;
        }
    }
}
