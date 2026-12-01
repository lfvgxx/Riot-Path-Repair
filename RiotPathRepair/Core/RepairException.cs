using System;

namespace RiotPathRepair.Core
{
    /// <summary>Error con un mensaje pensado para mostrarse tal cual al usuario.</summary>
    public class RepairException : Exception
    {
        public RepairException(string message) : base(message) { }
        public RepairException(string message, Exception inner) : base(message, inner) { }

        /// <summary>True si el fallo se debe a falta de permisos y reintentar como administrador podría resolverlo.</summary>
        public bool NeedsAdmin { get; set; }

        /// <summary>Mensaje legible para cualquier excepción de E/S.</summary>
        public static string Describe(Exception ex)
        {
            if (ex is UnauthorizedAccessException)
                return "No hay permisos para escribir en los archivos de Riot. Prueba a ejecutar la aplicación como administrador.";
            return ex.Message;
        }

        public static bool IsPermission(Exception ex)
        {
            while (ex != null)
            {
                if (ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception) return true;
                ex = ex.InnerException;
            }
            return false;
        }
    }
}
