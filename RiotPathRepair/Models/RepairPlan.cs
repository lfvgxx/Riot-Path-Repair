using System.Collections.Generic;

namespace RiotPathRepair.Models
{
    /// <summary>Resultado del análisis: qué se escribiría y qué errores impiden hacerlo.</summary>
    public class RepairPlan
    {
        public RepairPlan()
        {
            Errors = new List<string>();
        }

        public InstallationInfo League { get; set; }
        public InstallationInfo Tft { get; set; }
        public string Root { get; set; }
        public List<string> Errors { get; private set; }

        public bool IsValid { get { return Errors.Count == 0; } }

        public bool NeedsRepair
        {
            get { return IsValid && (League.NeedsRepair || Tft.NeedsRepair); }
        }
    }
}
