using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using Newtonsoft.Json;
using Values = System.Collections.Generic.Dictionary<string, string>;

namespace OverlayHUD
{
    // BepInEx entries remain authoritative. Presets update them once, never on every HUD refresh.
    internal sealed class NativePresetManager
    {
        private sealed class Storage
        {
            public int Version;
            public string Selected;
            public Dictionary<string, Values> Slots = new Dictionary<string, Values>();
        }

        private readonly ConfigFile config;
        private readonly ConfigEntry<string> preset, saveToSlot;
        private readonly Dictionary<string, ConfigEntryBase> entries = new Dictionary<string, ConfigEntryBase>();
        private readonly Values defaults = new Values();
        private readonly string path;
        private readonly Action<string> warn;
        private Storage storage;
        private Values previous;
        private string active;
        private bool applying, pending = true;

        internal bool HasSlot(string name) => storage?.Slots.ContainsKey(name) == true;

        internal NativePresetManager(ConfigFile config, ConfigEntry<string> preset, ConfigEntry<string> saveToSlot, Action<string> warn)
        {
            this.config = config;
            this.preset = preset;
            this.saveToSlot = saveToSlot;
            this.warn = warn;
            path = Path.Combine(Path.GetDirectoryName(config.ConfigFilePath), "OverlayHUD", "presets.json");
            foreach (var pair in config)
            {
                if (!Managed(pair.Key)) continue;
                string id = pair.Key.Section + "." + pair.Key.Key;
                entries.Add(id, pair.Value);
                defaults.Add(id, TomlTypeConverter.ConvertToString(pair.Value.DefaultValue, pair.Value.SettingType));
            }
        }

        // Use the same allowlist for built-ins, snapshots, manual edits and loading from disk.
        private static bool Managed(ConfigDefinition key)
        {
            switch (key.Section)
            {
                case "Appearance":
                    return key.Key == "Style" || key.Key == "UseGameUIEffects" || key.Key == "LegacyIcons";
                case "Detection":
                    return key.Key == "ShowDetectionBar";
                case "Effects":
                    return key.Key != "ShowTips";
                case "Layout":
                case "Information":
                case "Monsters":
                case "Upgrades":
                    return true;
                default:
                    return false;
            }
        }

        internal void Changed(ConfigEntryBase entry)
        {
            if (!applying && (entry == preset || entry == saveToSlot || Managed(entry.Definition)))
                pending = true;
        }

        private Values Snapshot()
        {
            var values = new Values();
            foreach (var pair in entries) values.Add(pair.Key, pair.Value.GetSerializedValue());
            return values;
        }

        private Values Resolve(string name, Values current)
        {
            var values = new Values(defaults);
            switch (name)
            {
                case "Default":
                    break;
                case "Legacy":
                    values["Appearance.Style"] = "Classic";
                    values["Appearance.LegacyIcons"] = "true";
                    values["Appearance.UseGameUIEffects"] = "false";
                    break;
                case "Fair":
                case "Only Level":
                    values["Detection.ShowDetectionBar"] = "false";
                    values["Information.ShowMapValue"] = "false";
                    values["Information.ShowCosmeticBoxes"] = "false";
                    values["Monsters.ShowHealth"] = "false";
                    values["Monsters.ShowStrength"] = "false";
                    values["Monsters.ShowRespawnTimer"] = "false";
                    values["Monsters.ShowRespawnIndicator"] = "false";
                    values["Effects.ShowProximityWaves"] = "false";
                    values["Effects.ShowDamageNumbers"] = "false";
                    values["Effects.ShowDamageFlash"] = "false";
                    if (name == "Only Level")
                    {
                        values["Layout.Scale"] = "1.15";
                        values["Information.ShowLostValue"] = "false";
                        values["Information.ShowUpgrades"] = "false";
                        values["Monsters.ShowMonsters"] = "false";
                        values["Monsters.ShowMonsterCounts"] = "false";
                    }
                    break;
                default:
                    if (!storage.Slots.TryGetValue(name, out var saved)) return new Values(current);
                    // Ignore retired keys and keep new settings at their current values.
                    values = new Values(current);
                    // Earlier slots only knew top and bottom, even when loaded from a centred layout.
                    if (defaults.TryGetValue("Layout.CenterVertically", out var center)) values["Layout.CenterVertically"] = center;
                    foreach (var pair in saved)
                        if (entries.ContainsKey(pair.Key)) values[pair.Key] = pair.Value;
                    break;
            }
            return values;
        }

        // REPOConfig commits all edits in one callback. Wait until the next Update
        // so an explicit edit wins even if the preset control was committed last.
        internal void ApplyPending()
        {
            if (!pending || applying) return;
            pending = false;
            applying = true;
            bool autoSave = config.SaveOnConfigSet;
            try
            {
                if (storage == null)
                {
                    storage = ReadStorage();
                    active = storage.Selected;
                    // BepInEx maps removed preset names to Default. Keep the existing layout on upgrade.
                    if (active != null && preset.Description.AcceptableValues?.IsValid(active) == false)
                        active = null;
                }
                var current = Snapshot();
                string selected = preset.Value;
                string slot = saveToSlot.Value;
                bool firstLoad = previous == null;
                bool switching = selected != active && (active != null || selected != "Default");
                var target = new Values(current);
                var next = new Storage { Version = Math.Max(3, storage.Version), Slots = new Dictionary<string, Values>(storage.Slots) };

                if (switching || slot != "None")
                {
                    if (!next.Slots.ContainsKey("Original"))
                        next.Slots["Original"] = previous ?? current;
                    if (active == "Custom" || (active == null && selected != "Custom"))
                        next.Slots["Custom"] = previous ?? current;
                }

                if (switching)
                {
                    target = Resolve(selected, current);
                    if (selected != "Custom" && !next.Slots.ContainsKey(selected) && selected.StartsWith("Custom", StringComparison.Ordinal))
                        next.Slots[selected] = new Values(target);
                    if (!firstLoad)
                    {
                        foreach (var pair in current)
                        {
                            if (previous[pair.Key] == pair.Value) continue;
                            if (target[pair.Key] != pair.Value) selected = "Custom";
                            target[pair.Key] = pair.Value;
                        }
                    }
                }
                else if (selected != "Custom")
                {
                    // Preserve existing installs and offline edits on launch.
                    var expected = Resolve(selected, current);
                    // Update a changed built-in only if the saved layout still matches its old definition.
                    bool ChangedDefault(string key)
                    {
                        if (!firstLoad) return false;
                        if (selected == "Fair" && storage.Version == 0 && key == "Monsters.ShowMonsterCounts") return true;
                        if (selected == "Legacy" && storage.Version < 2 && key == "Appearance.Style") return true;
                        return storage.Version < 3 && active == selected && (selected == "Default" || selected == "Legacy")
                            && key == "Effects.ShowDestroyedItemAlerts";
                    }
                    foreach (var pair in current)
                    {
                        if (expected[pair.Key] != pair.Value && !ChangedDefault(pair.Key)) { selected = "Custom"; break; }
                    }
                    if (selected != "Custom") target = expected;
                }

                if (selected == "Custom") next.Slots["Custom"] = target;
                if (slot != "None")
                {
                    next.Slots[slot] = target;
                    selected = slot;
                }
                next.Selected = selected;

                // Validate before applying any value or replacing the previous snapshot.
                var updates = new Dictionary<ConfigEntryBase, object>();
                foreach (var pair in entries)
                {
                    string value = target[pair.Key];
                    if (value == current[pair.Key]) continue;
                    var entry = pair.Value;
                    object parsed = TomlTypeConverter.ConvertToValue(value, entry.SettingType);
                    if (parsed == null || entry.Description.AcceptableValues?.IsValid(parsed) == false)
                        throw new InvalidDataException("Invalid preset value for " + pair.Key);
                    updates.Add(entry, parsed);
                }

                if (storage.Version != next.Version || switching || slot != "None" || selected != active || (!firstLoad && selected == "Custom"))
                    WriteStorage(next);
                config.SaveOnConfigSet = false;
                bool changed = updates.Count != 0 || selected != preset.Value || slot != "None";
                foreach (var pair in updates) pair.Key.BoxedValue = pair.Value;
                preset.Value = selected;
                saveToSlot.Value = "None";
                if (changed) config.Save();
                storage = next;
                active = selected;
                previous = Snapshot();
            }
            catch (Exception error)
            {
                warn("Could not apply HUD preset: " + error.Message);
                preset.Value = active ?? "Custom";
                saveToSlot.Value = "None";
            }
            finally
            {
                config.SaveOnConfigSet = autoSave;
                applying = false;
            }
        }

        private Storage ReadStorage()
        {
            if (!File.Exists(path)) return new Storage();
            var data = JsonConvert.DeserializeObject<Storage>(File.ReadAllText(path));
            if (data?.Slots == null) throw new InvalidDataException("Invalid preset data in " + path);
            return data;
        }

        private void WriteStorage(Storage data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(data, Formatting.Indented));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
