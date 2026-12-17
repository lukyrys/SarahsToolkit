using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SarahsToolkit.Services
{
    public class SettingsService
    {
        public string FolderPath { get; }
        public string SettingsPath { get; }
        public string BackupPath { get; }
        public AppSettings Settings { get; private set; } = new AppSettings();
        public bool LoadedOk { get; private set; }
        public bool HadFile { get; private set; }
        private bool _brokenConfig;
        private bool _mainFileBad;

        public SettingsService()
        {
            FolderPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SarahsToolkit");
            SettingsPath = Path.Combine(FolderPath, "settings.json");
            BackupPath = Path.Combine(FolderPath, "settings.json.bak");
        }

        public SettingsService(string folderPath)
        {
            FolderPath = folderPath;
            SettingsPath = Path.Combine(FolderPath, "settings.json");
            BackupPath = Path.Combine(FolderPath, "settings.json.bak");
        }

        public void Load()
        {
            LoadedOk = false;
            HadFile = false;
            _brokenConfig = false;
            _mainFileBad = false;
            bool mainOk = false;
            if (File.Exists(SettingsPath))
            {
                HadFile = true;
                try
                {
                    var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                    if (s != null) { Settings = s; mainOk = true; }
                }
                catch { }
                if (!mainOk) _mainFileBad = true;
            }
            if (!mainOk && File.Exists(BackupPath))
            {
                HadFile = true;
                try
                {
                    var b = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(BackupPath));
                    if (b != null) { Settings = b; LoadedOk = true; }
                }
                catch { }
            }
            else if (mainOk)
            {
                LoadedOk = true;
            }
            _brokenConfig = HadFile && !LoadedOk;
            Sanitize();
        }

        public void Save()
        {
            if (_brokenConfig) return;
            try
            {
                Sanitize();
                Directory.CreateDirectory(FolderPath);
                var json = JsonSerializer.Serialize(Settings,
                    new JsonSerializerOptions { WriteIndented = true });
                var tmp = SettingsPath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(SettingsPath))
                {
                    if (_mainFileBad)
                    {
                        try { File.Delete(SettingsPath); } catch { }
                        _mainFileBad = false;
                        File.Move(tmp, SettingsPath);
                    }
                    else
                    {
                        try { if (File.Exists(BackupPath)) File.Delete(BackupPath); } catch { }
                        File.Replace(tmp, SettingsPath, BackupPath);
                    }
                }
                else
                {
                    if (File.Exists(BackupPath)) { try { File.Delete(BackupPath); } catch { } }
                    File.Move(tmp, SettingsPath);
                }
            }
            catch
            {
            }
        }

        public void Reset()
        {
            Settings = new AppSettings();
            _brokenConfig = false;
            LoadedOk = true;
            HadFile = true;
            Save();
        }

        public void ExportTo(string path)
        {
            if (_brokenConfig)
                throw new InvalidOperationException("Settings are unreadable (the settings file is corrupt), so there is nothing safe to export.");
            Save();
            if (!File.Exists(SettingsPath))
                throw new InvalidOperationException("No settings file exists yet to export.");
            File.Copy(SettingsPath, path, true);
        }

        public void ImportFrom(string path)
        {
            AppSettings imported;
            string raw;
            try
            {
                raw = File.ReadAllText(path);
                imported = JsonSerializer.Deserialize<AppSettings>(raw);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("That file could not be read as settings: " + ex.Message);
            }
            if (imported == null)
                throw new InvalidOperationException("That file is not a Sarah's Toolkit settings file.");
            if (!LooksLikeSettingsFile(raw))
                throw new InvalidOperationException("That file doesn't look like a Sarah's Toolkit settings export. It has none of the settings fields.");
            Settings = imported;
            _brokenConfig = false;
            LoadedOk = true;
            HadFile = true;
            Save();
        }

        private static readonly string[] SettingsFieldNames =
        {
            "GuiScale", "MinimizeToTray", "CheckUpdatesOnLaunch", "StartWithWindows",
            "TrayBalloonShown",
            "DefaultPage", "LastPage", "TempFahrenheit", "LogPerformance", "IdleTempC",
            "BootBaselinePreset", "BootBaselineAvgSec", "BootBaselineBootId", "BootBaselineDate",
            "ScheduledClean", "LastScheduledClean"
        };

        private static bool LooksLikeSettingsFile(string raw)
        {
            try
            {
                using (var doc = JsonDocument.Parse(raw))
                {
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        foreach (var name in SettingsFieldNames)
                        {
                            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                                return true;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        private void Sanitize()
        {
            var s = Settings;
            if (s.GuiScale < 0.8 || s.GuiScale > 1.5) s.GuiScale = 1.0;
            if (s.DefaultPage != "Home" && s.DefaultPage != "Last") s.DefaultPage = "Home";
            if (s.ScheduledClean != "Off" && s.ScheduledClean != "Startup" &&
                s.ScheduledClean != "Daily" && s.ScheduledClean != "Weekly" &&
                s.ScheduledClean != "Monthly") s.ScheduledClean = "Off";
            if (string.IsNullOrWhiteSpace(s.LastPage)) s.LastPage = "Home";
        }
    }

    public class AppSettings
    {
        public double GuiScale { get; set; } = 1.0;
        public bool MinimizeToTray { get; set; } = true;
        public bool TrayBalloonShown { get; set; } = false;
        public bool CheckUpdatesOnLaunch { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
        public string DefaultPage { get; set; } = "Home";
        public string LastPage { get; set; } = "Home";
        public bool TempFahrenheit { get; set; } = false;
        public bool LogPerformance { get; set; } = true;
        public string ScheduledClean { get; set; } = "Off";
        public string LastScheduledClean { get; set; } = "";
        public int IdleTempC { get; set; } = -1;
        public string BootBaselinePreset { get; set; } = "";
        public double BootBaselineAvgSec { get; set; } = -1;
        public string BootBaselineBootId { get; set; } = "";
        public string BootBaselineDate { get; set; } = "";
        public string AccentColor { get; set; } = "#8B5CF6";
        public double WindowWidth { get; set; } = 0;
        public double WindowHeight { get; set; } = 0;
        public double WindowLeft { get; set; } = 0;
        public double WindowTop { get; set; } = 0;
        public bool WindowMaximized { get; set; } = false;
        public bool WindowGeometrySaved { get; set; } = false;
    }
}
