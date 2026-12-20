using BepInEx;
using BepInEx.Configuration;
using OverlayHUD;

internal static class PresetTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private sealed class Profile
    {
        internal readonly ConfigFile Config;
        internal readonly ConfigEntry<string> Preset, Save, Language, Key, Style, Alignment;
        internal readonly ConfigEntry<bool> Pause, Detection, Logging, Timestamps, Enabled, Bottom, Upgrades;
        internal readonly ConfigEntry<bool> Alerts, ScreenAnchor, Centered;
        internal readonly ConfigEntry<float> Size, Scale, AlertX, AlertY;
        internal readonly NativePresetManager Manager;
        internal readonly List<string> Warnings = new();
        private readonly Dictionary<string, ConfigEntry<bool>> visibility = new();

        internal Profile(string path)
        {
            Config = new ConfigFile(path, false);
            Preset = Config.Bind("Presets", "Preset", "Default", new ConfigDescription("",
                new AcceptableValueList<string>("Default", "Fair", "Legacy", "Only Level", "Custom", "Original", "Custom1", "Custom2", "Custom3")));
            Save = Config.Bind("Presets", "SaveToSlot", "None", "");
            Language = Config.Bind("Appearance", "Language", "en", "");
            Pause = Config.Bind("Appearance", "HideInPauseMenu", true, "");
            Style = Config.Bind("Appearance", "Style", "Game", "");
            Config.Bind("Appearance", "LegacyIcons", false, "");
            Config.Bind("Appearance", "UseGameUIEffects", true, "");
            Key = Config.Bind("Controls", "ToggleOverlayKey", "F11", "");
            Enabled = Config.Bind("General", "Enabled", true, "");
            Detection = Config.Bind("Detection", "AlwaysShowMonsters", false, "");
            Logging = Config.Bind("Diagnostics", "Logging", false, "");
            Timestamps = Config.Bind("General", "SaveTimestamps", false, "");
            Alignment = Config.Bind("Layout", "Alignment", "Center", "");
            Bottom = Config.Bind("Layout", "AnchorToBottom", false, "");
            Centered = Config.Bind("Layout", "CenterVertically", false, "");
            Size = Config.Bind("Layout", "MonsterSize", 70f, "");
            Scale = Config.Bind("Layout", "Scale", 1f, "");
            void BindVisible(string section, params string[] keys)
            {
                foreach (string key in keys) visibility[key] = Config.Bind(section, key, true, "");
            }
            BindVisible("Detection", "ShowDetectionBar");
            BindVisible("Information", "ShowLevel", "ShowTimer", "ShowUpgrades", "ShowLostValue", "ShowMapValue", "ShowCosmeticBoxes");
            BindVisible("Monsters", "ShowMonsters", "ShowHealth", "ShowStrength", "ShowMonsterCounts", "ShowRespawnTimer", "ShowRespawnIndicator");
            BindVisible("Effects", "ShowDamageNumbers", "ShowDamageFlash", "ShowProximityWaves");
            Alerts = visibility["ShowDestroyedItemAlerts"] = Config.Bind("Effects", "ShowDestroyedItemAlerts", false, "");
            ScreenAnchor = Config.Bind("Effects", "AnchorAlertsToScreen", false, "");
            AlertX = Config.Bind("Effects", "AlertOffsetX", 0f, "");
            AlertY = Config.Bind("Effects", "AlertOffsetY", 0f, "");
            Upgrades = visibility["ShowUpgrades"];
            Manager = new NativePresetManager(Config, Preset, Save, Warnings.Add);
            Manager.ApplyPending();
            Config.SettingChanged += (_, e) => Manager.Changed(e.ChangedSetting);
        }

        internal void CheckVisible(params string[] expected)
        {
            foreach (var entry in visibility)
                Check(entry.Value.Value == expected.Contains(entry.Key), $"{Preset.Value} has incorrect {entry.Key}");
        }

        internal void Select(string name)
        {
            Preset.Value = name;
            Manager.ApplyPending();
            Check(Preset.Value == name && Save.Value == "None" && Warnings.Count == 0,
                $"Could not select {name}: {string.Join(", ", Warnings)}");
            Check(Language.Value == "ru" && Key.Value == "F9" && Detection.Value && Logging.Value
                && Timestamps.Value && !Enabled.Value, "Preset changed unrelated settings");
        }
    }

    internal static void Run()
    {
        string folder = Directory.CreateTempSubdirectory("overlayhud-presets-").FullName;
        try
        {
            // BepInEx initializes a core ConfigFile on first use, normally after its game bootstrap.
            typeof(Paths).GetProperty("BepInExConfigPath")!.SetValue(null, Path.Combine(folder, "BepInEx.cfg"));
            string freshPath = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "fresh")).FullName, "OverlayHUD.cfg");
            var fresh = new Profile(freshPath);
            Check(fresh.Preset.Value == "Default" && !fresh.Alerts.Value && fresh.Warnings.Count == 0,
                "Fresh installation did not start at Default with alerts off");
            Check(!fresh.Manager.HasSlot("Custom1") && !fresh.Manager.HasSlot("Original"), "Empty slot appeared occupied");
            fresh.Pause.Value = false;
            fresh.Preset.Value = "Custom1";
            fresh.Manager.ApplyPending();
            Check(fresh.Preset.Value == "Custom1" && fresh.Size.Value == 70 && !fresh.Pause.Value, "Empty slot failed");
            fresh.Size.Value = 90;
            fresh.Centered.Value = true;
            fresh.Alerts.Value = true;
            fresh.ScreenAnchor.Value = true;
            fresh.AlertX.Value = -.15f;
            fresh.AlertY.Value = .25f;
            fresh.Save.Value = "Custom1";
            fresh.Manager.ApplyPending();
            fresh.Preset.Value = "Only Level";
            fresh.Manager.ApplyPending();
            fresh = new Profile(freshPath);
            Check(fresh.Manager.HasSlot("Custom1") && fresh.Manager.HasSlot("Original") &&
                !fresh.Manager.HasSlot("Custom2"), "Editor slot availability did not survive restart");
            Check(fresh.Preset.Value == "Only Level" && fresh.Scale.Value == 1.15f, "Only Level did not survive restart");
            fresh.CheckVisible("ShowLevel", "ShowTimer");
            Check(!fresh.Centered.Value && !fresh.ScreenAnchor.Value && fresh.AlertX.Value == 0 && fresh.AlertY.Value == 0,
                "Built-in retained custom alert positioning");
            fresh.Preset.Value = "Custom1";
            fresh.Manager.ApplyPending();
            Check(fresh.Size.Value == 90 && !fresh.Pause.Value && fresh.Warnings.Count == 0, "Slot overwrite failed");
            Check(fresh.Centered.Value && fresh.Alerts.Value && fresh.ScreenAnchor.Value && fresh.AlertX.Value == -.15f && fresh.AlertY.Value == .25f,
                "Saved slot lost alert preferences on restart");
            File.WriteAllText(freshPath, File.ReadAllText(freshPath).Replace("Preset = Custom1", "Preset = Compact"));
            string oldStorage = Path.Combine(folder, "fresh", "OverlayHUD", "presets.json");
            File.WriteAllText(oldStorage, File.ReadAllText(oldStorage).Replace("\"Selected\": \"Custom1\"", "\"Selected\": \"Compact\""));
            fresh = new Profile(freshPath);
            Check(fresh.Preset.Value == "Custom" && fresh.Size.Value == 90, "Removed preset reset the active layout");

            string path = Path.Combine(folder, "OverlayHUD.cfg");
            File.WriteAllText(path, "[Appearance]\nHideInPauseMenu = false\nStyle = Classic\nLanguage = ru\n" +
                "[Layout]\nMonsterSize = 81\n[Controls]\nToggleOverlayKey = F9\n[General]\nEnabled = false\n" +
                "SaveTimestamps = true\n[Detection]\nAlwaysShowMonsters = true\n[Diagnostics]\nLogging = true\n");
            var p = new Profile(path);
            Check(p.Preset.Value == "Custom" && p.Size.Value == 81 && p.Style.Value == "Classic", "Migration replaced settings");
            p.Select("Fair");
            p.CheckVisible("ShowLevel", "ShowTimer", "ShowLostValue", "ShowUpgrades", "ShowMonsters", "ShowMonsterCounts");
            Check(!p.Pause.Value && p.Scale.Value == 1, "Fair or pause independence failed");
            string storage = Path.Combine(folder, "OverlayHUD", "presets.json");
            var oldFair = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(storage));
            oldFair.Remove("Version");
            File.WriteAllText(storage, oldFair.ToString());
            File.WriteAllText(path, File.ReadAllText(path).Replace("ShowMonsterCounts = true", "ShowMonsterCounts = false"));
            p = new Profile(path);
            Check(p.Preset.Value == "Fair" && !p.Pause.Value, "Reload failed");
            p.CheckVisible("ShowLevel", "ShowTimer", "ShowLostValue", "ShowUpgrades", "ShowMonsters", "ShowMonsterCounts");
            File.WriteAllText(path, File.ReadAllText(path).Replace("ShowMonsterCounts = true", "ShowMonsterCounts = false"));
            p = new Profile(path);
            Check(p.Preset.Value == "Custom" && !(bool)p.Config["Monsters", "ShowMonsterCounts"].BoxedValue,
                "Fair migration overwrote a newer manual change");
            p.Select("Fair");
            p.Pause.Value = true;
            p.Manager.ApplyPending();
            Check(p.Preset.Value == "Fair", "Pause edit changed preset");
            p.Select("Only Level");
            p.CheckVisible("ShowLevel", "ShowTimer");
            Check(p.Scale.Value == 1.15f && p.Pause.Value, "Only Level scale or pause failed");
            p.Select("Fair");
            p.CheckVisible("ShowLevel", "ShowTimer", "ShowLostValue", "ShowUpgrades", "ShowMonsters", "ShowMonsterCounts");
            p.Select("Default");
            Check(!p.Alerts.Value && p.Upgrades.Value && p.Size.Value == 70 && p.Pause.Value && p.Scale.Value == 1 &&
                (bool)p.Config["Detection", "ShowDetectionBar"].BoxedValue, "Default failed");
            var oldDefault = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(storage));
            oldDefault["Version"] = 2;
            File.WriteAllText(storage, oldDefault.ToString());
            File.WriteAllText(path, File.ReadAllText(path).Replace("ShowDestroyedItemAlerts = false", "ShowDestroyedItemAlerts = true"));
            p = new Profile(path);
            Check(p.Preset.Value == "Default" && !p.Alerts.Value, "Old Default did not migrate to alerts off");
            File.WriteAllText(path, File.ReadAllText(path).Replace("ShowDestroyedItemAlerts = false", "ShowDestroyedItemAlerts = true"));
            p = new Profile(path);
            Check(p.Preset.Value == "Custom" && p.Alerts.Value, "Migration overrode a subsequent manual alert edit");
            p.Select("Default");
            var baseline = p.Config.ToDictionary(pair => pair.Key, pair => pair.Value.GetSerializedValue());
            p.Select("Legacy");
            Check(p.Style.Value == "Classic" && !p.Alerts.Value, "Legacy did not select Classic with alerts off");
            var oldLegacy = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(storage));
            oldLegacy["Version"] = 1;
            File.WriteAllText(storage, oldLegacy.ToString());
            File.WriteAllText(path, File.ReadAllText(path).Replace("Style = Classic", "Style = Game")
                .Replace("ShowDestroyedItemAlerts = false", "ShowDestroyedItemAlerts = true"));
            p = new Profile(path);
            Check(p.Preset.Value == "Legacy" && p.Style.Value == "Classic" && (bool)p.Config["Appearance", "LegacyIcons"].BoxedValue
                && !(bool)p.Config["Appearance", "UseGameUIEffects"].BoxedValue, "Legacy flags did not survive restart");
            foreach (var pair in p.Config)
            {
                if (pair.Key.Section == "Presets" || pair.Key.Key == "Style" || pair.Key.Key == "LegacyIcons" || pair.Key.Key == "UseGameUIEffects") continue;
                Check(pair.Value.GetSerializedValue() == baseline[pair.Key], $"Legacy unexpectedly changed {pair.Key}");
            }
            File.WriteAllText(path, File.ReadAllText(path).Replace("Style = Classic", "Style = Game"));
            p = new Profile(path);
            Check(p.Preset.Value == "Custom" && p.Style.Value == "Game", "Legacy migration overwrote a newer manual change");
            p.Select("Default");
            Check(p.Config.All(pair => pair.Value.GetSerializedValue() == baseline[pair.Key]), "Legacy leaked into Default");
            p.Select("Original");
            Check(p.Style.Value == "Classic" && p.Size.Value == 81 && p.Pause.Value, "Original failed");
            foreach (string slot in new[] { "Custom1", "Custom2", "Custom3" })
            {
                p.Size.Value = 60 + slot.Last() - '0';
                p.Manager.ApplyPending();
                Check(p.Preset.Value == "Custom", "Manual edit did not select Custom");
                p.Save.Value = slot;
                p.Manager.ApplyPending();
                Check(p.Preset.Value == slot && p.Save.Value == "None", "Slot save did not clear command");
            }
            p.Pause.Value = false;
            p.Select("Default");
            p = new Profile(path);
            p.Select("Custom1");
            Check(!p.Pause.Value && p.Size.Value == 61, "First slot or pause mismatch");
            p.Select("Custom2");
            Check(p.Size.Value == 62, "Second slot mismatch");
            p.Select("Custom3");
            Check(p.Size.Value == 63, "Third slot mismatch");
            // Simulate the change batch from REPOConfig with either binding committed first.
            p.Size.Value = 77;
            p.Preset.Value = "Fair";
            p.Manager.ApplyPending();
            Check(p.Upgrades.Value && p.Size.Value == 77 && p.Preset.Value == "Custom", "Batch edit lost");
            p.Preset.Value = "Only Level";
            p.Size.Value = 78;
            p.Manager.ApplyPending();
            Check(!p.Upgrades.Value && p.Size.Value == 78 && p.Preset.Value == "Custom", "Reverse batch edit lost");
            p.Select("Custom3");
            Check(p.Size.Value == 63, "Editing a slot changed its saved copy");
            p.Select("Custom");
            Check(p.Size.Value == 78 && !p.Upgrades.Value, "Manual snapshot lost");
            p.Select("Original");
            Check(p.Size.Value == 81 && !p.Pause.Value && p.Config.SaveOnConfigSet, "Original changed");
            File.WriteAllText(path, File.ReadAllText(path).Replace("Preset = Original", "Preset = Only Level"));
            p = new Profile(path);
            Check(p.Scale.Value == 1.15f && p.Preset.Value == "Only Level", "Offline preset selection failed");
            File.WriteAllText(path, File.ReadAllText(path).Replace("MonsterSize = 70", "MonsterSize = 71"));
            p = new Profile(path);
            Check(p.Size.Value == 71 && p.Preset.Value == "Custom", "Offline edit was overwritten");
            string data = File.ReadAllText(storage);
            Check(!data.Contains("HideInPauseMenu") && !data.Contains("Detection.AlwaysShowMonsters") && !data.Contains("Language")
                && data.Contains("Detection.ShowDetectionBar"),
                "Profile stored independent keys");
            File.WriteAllText(storage, "{broken");
            p = new Profile(path);
            Check(p.Warnings.Count > 0 && p.Size.Value == 71 && File.ReadAllText(storage) == "{broken", "Damaged storage was overwritten");
            Check(NativeHudLayout.ClampY(48, 1080, 330, true) == 702 && NativeHudLayout.ClampY(48, 1080, 500, true) == 532,
                "Growing HUD should stay anchored above bottom margin");
            Console.WriteLine("BepInEx preset checks passed (migration, slots, overrides, restart, pause independence).");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
