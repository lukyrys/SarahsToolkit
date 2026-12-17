namespace SarahsToolkit.Models
{
    public class ServiceDefinition
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public string Impact { get; set; } = "";
        public string Status { get; set; } = "Unknown";
        public string StartType { get; set; } = "Unknown";
    }
}
