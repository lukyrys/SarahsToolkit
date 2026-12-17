namespace SarahsToolkit.Models
{
    public class ScheduledTaskEntry
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
        public string State { get; set; }
        public string LastRun { get; set; }
        public string NextRun { get; set; }
    }
}
