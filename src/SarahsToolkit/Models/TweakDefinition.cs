using System.Collections.Generic;

namespace SarahsToolkit.Models
{
    public class RegistryOperation
    {
        public string Hive { get; set; }
        public string KeyPath { get; set; }
        public string ValueName { get; set; }
        public string Kind { get; set; }
        public string Data { get; set; }
    }

    public class RegistryCheck
    {
        public string Hive { get; set; }
        public string KeyPath { get; set; }
        public string ValueName { get; set; }
        public string Kind { get; set; }
        public string Expected { get; set; }
    }

    public class TweakDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public bool RequiresReboot { get; set; }
        public bool Recommended { get; set; }
        public List<RegistryOperation> Apply { get; set; } = new List<RegistryOperation>();
        public List<RegistryOperation> Revert { get; set; } = new List<RegistryOperation>();
        public RegistryCheck Check { get; set; }
        public string ApplyScript { get; set; }
        public string RevertScript { get; set; }
        public string CheckScript { get; set; }
    }

    public enum TweakState
    {
        Applied,
        NotApplied,
        Unknown
    }
}
