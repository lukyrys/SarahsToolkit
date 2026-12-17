using System;
using System.Collections.Generic;
using System.Linq;
using SarahsToolkit.Models;

namespace SarahsToolkit.Services
{
    public class AiPlanItem
    {
        public TweakDefinition Tweak { get; set; }
        public string Reason { get; set; }
    }

    public class AiPlan
    {
        public List<AiPlanItem> Items { get; set; } = new List<AiPlanItem>();
        public List<string> Notes { get; set; } = new List<string>();
    }

    public class AiPlanService
    {
        private const int MaxItems = 12;

        private static readonly string[] BatteryApplyIds =
            { "privacy.backgroundApps", "perf.transparency", "perf.animations" };
        private static readonly string[] BatteryCostIds =
            { "perf.powerThrottling", "perf.sysMain", "perf.prefetch", "perf.lastAccess",
              "gaming.hwScheduling", "power.coreParking", "power.pcieAspm", "power.usbSuspend",
              "power.wifiPerf", "power.ultimatePerf" };

        public AiPlan BuildPlan(string request, List<TweakDefinition> tweaks,
            TweakService tweakService, DashboardSnapshot snap, bool hasBattery)
        {
            string text = (request ?? "").ToLowerInvariant();
            var plan = new AiPlan();
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            bool batterySaving = (HasWord(text, "batter") &&
                    HasWord(text, "life", "longer", "save", "last", "extend", "drain", "saver"))
                || text.Contains("save power") || text.Contains("battery saver");
            bool gaming = HasWord(text, "game", "gaming", "fps", "play");
            bool power = !batterySaving && HasWord(text, "battery", "power", "laptop");
            bool boot = HasWord(text, "boot", "startup", "start");
            bool privacy = HasWord(text, "private", "privacy", "telemetry", "ads", "track");
            bool network = HasWord(text, "lag", "network", "ping", "internet", "wifi");
            bool performance = HasWord(text, "fast", "faster", "speed", "performance", "optimize", "optimise", "slow", "snappy", "smooth");

            var goalCats = new List<string>();
            string goalLabel = "a faster PC";
            if (batterySaving)
            {
                goalLabel = "longer battery";
            }
            else
            {
                if (gaming) { AddCats(goalCats, "Gaming", "Performance"); goalLabel = "gaming"; }
                if (power) { AddCats(goalCats, "Power"); goalLabel = "more power"; }
                if (boot) { AddCats(goalCats, "Performance"); goalLabel = "a faster boot"; }
                if (privacy) { AddCats(goalCats, "Privacy"); goalLabel = "more privacy"; }
                if (network) { AddCats(goalCats, "Network", "Gaming"); goalLabel = "less lag"; }
                if (performance) { AddCats(goalCats, "Performance", "Gaming"); goalLabel = "a faster PC"; }
                if (goalCats.Count == 0) { AddCats(goalCats, "Performance", "Gaming"); }
            }

            if (batterySaving)
            {
                foreach (string id in BatteryApplyIds)
                    TryAdd(plan, added, tweaks, tweakService, id,
                        "You asked for longer battery: " + ReasonFor(tweaks, id), true);
            }
            else
            {
                foreach (var tw in tweaks)
                {
                    if (plan.Items.Count >= MaxItems) break;
                    if (!goalCats.Contains(tw.Category, StringComparer.OrdinalIgnoreCase)) continue;
                    TryAdd(plan, added, tweaks, tweakService, tw.Id,
                        "You asked for " + goalLabel + ": " + ReasonFor(tweaks, tw.Id), true);
                }
            }

            if (!batterySaving && plan.Items.Count < MaxItems)
            {
                if (snap != null && snap.RamTotalGb > 0 && snap.RamTotalGb <= 16)
                {
                    string ram = "Your " + snap.RamTotalGb.ToString("0") + " GB of RAM";
                    TryAdd(plan, added, tweaks, tweakService, "perf.sysMain",
                        ram + ": " + ReasonFor(tweaks, "perf.sysMain"), false);
                    TryAdd(plan, added, tweaks, tweakService, "perf.prefetch",
                        ram + ": " + ReasonFor(tweaks, "perf.prefetch"), false);
                }
                if (snap != null && snap.DiskFreeGb > 0 && snap.DiskFreeGb < 64)
                {
                    TryAdd(plan, added, tweaks, tweakService, "perf.hibernate",
                        "Only " + snap.DiskFreeGb.ToString("0") + " GB free on your disk. Removing " +
                        "hiberfil.sys frees roughly your RAM's worth of space (" +
                        snap.RamTotalGb.ToString("0") + " GB).", false);
                }
                if (hasBattery)
                {
                    foreach (var tw in tweaks)
                    {
                        if (plan.Items.Count >= MaxItems) break;
                        if (!string.Equals(tw.Category, "Power", StringComparison.OrdinalIgnoreCase)) continue;
                        TryAdd(plan, added, tweaks, tweakService, tw.Id,
                            "You're on a laptop: " + ReasonFor(tweaks, tw.Id), false);
                    }
                }
            }

            if (plan.Items.Count < MaxItems)
            {
                foreach (var tw in tweaks)
                {
                    if (plan.Items.Count >= MaxItems) break;
                    if (!tw.Recommended) continue;
                    TryAdd(plan, added, tweaks, tweakService, tw.Id,
                        "Recommended: " + ReasonFor(tweaks, tw.Id), false);
                }
            }

            if (snap != null && snap.PendingReboot)
                plan.Notes.Add("Windows has a reboot pending. Restart first so earlier changes finish before you judge this plan.");
            if (batterySaving)
            {
                var onNow = new List<string>();
                foreach (string id in BatteryCostIds)
                {
                    var tw = tweaks.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
                    if (tw == null) continue;
                    if (tweakService.GetState(tw) == TweakState.Applied) onNow.Add(tw.Name);
                }
                if (onNow.Count > 0)
                {
                    string names = onNow.Count <= 3
                        ? string.Join(", ", onNow)
                        : string.Join(", ", onNow.Take(3)) + ", and " + (onNow.Count - 3) + " more";
                    plan.Notes.Add("Already on and using extra battery: " + names +
                        ". Revert them from the Presets page to save the most battery.");
                }
            }
            return plan;
        }

        private static void TryAdd(AiPlan plan, HashSet<string> added,
            List<TweakDefinition> tweaks, TweakService tweakService,
            string id, string reason, bool isGoal)
        {
            if (plan.Items.Count >= MaxItems) return;
            if (!added.Add(id)) return;
            var tw = tweaks.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
            if (tw == null) return;
            var state = tweakService.GetState(tw);
            if (state == TweakState.Applied) return;
            if (state == TweakState.Unknown && !isGoal) return;
            plan.Items.Add(new AiPlanItem { Tweak = tw, Reason = reason });
        }

        private static string ReasonFor(List<TweakDefinition> tweaks, string id)
        {
            var tw = tweaks.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
            if (tw == null || string.IsNullOrWhiteSpace(tw.Description)) return "";
            string first = FirstSentence(tw.Description.Trim());
            if (first.Length == 0) return "";
            return char.ToLowerInvariant(first[0]) + first.Substring(1);
        }

        private static string FirstSentence(string description)
        {
            for (int i = 0; i + 2 < description.Length; i++)
            {
                if (description[i] == '.' && description[i + 1] == ' ' &&
                    char.IsUpper(description[i + 2]))
                    return description.Substring(0, i + 1);
            }
            return description;
        }

        private static void AddCats(List<string> cats, params string[] names)
        {
            foreach (string n in names)
                if (!cats.Contains(n, StringComparer.OrdinalIgnoreCase))
                    cats.Add(n);
        }

        private static bool HasWord(string text, params string[] words)
        {
            var parts = text.Split(
                new[] { ' ', ',', '.', '!', '?', ';', ':', '/', '\'', '"', '(', ')', '-', '_' },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
                foreach (string w in words)
                    if (p == w || p.StartsWith(w, StringComparison.Ordinal))
                        return true;
            return false;
        }
    }
}
