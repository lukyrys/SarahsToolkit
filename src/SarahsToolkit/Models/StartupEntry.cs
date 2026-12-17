using System.Collections.Generic;

namespace SarahsToolkit.Models
{
    public class StartupEntry
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string Command { get; set; }
        public string Location { get; set; }
        public List<string> Locations { get; set; } = new List<string>();
    }
}
