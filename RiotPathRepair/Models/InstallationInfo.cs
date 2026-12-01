namespace RiotPathRepair.Models
{
    /// <summary>Datos de un juego: carpeta elegida, YAML asociado y valores actual/nuevo.</summary>
    public class InstallationInfo
    {
        public string GameName { get; set; }
        public string FolderPath { get; set; }
        public string YamlPath { get; set; }

        public string CurrentFullPath { get; set; }
        public string CurrentRoot { get; set; }

        public string NewFullPath { get; set; }
        public string NewRoot { get; set; }

        public bool NeedsRepair { get; set; }
    }
}
