using System.Collections.Generic;

namespace SarahsToolkit.Models
{
    public class PresetDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<string> Tweaks { get; set; } = new List<string>();
        public List<string> Revert { get; set; } = new List<string>();
        public bool RevertAll { get; set; }
    }

    public class PresetImpact
    {
        public int Pending { get; set; }
        public int Measurable { get; set; }
        public int Total { get; set; }
    }
}
