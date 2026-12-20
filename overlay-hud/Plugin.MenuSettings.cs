using System;
using System.Globalization;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private sealed partial class HudMenu
        {
            private RectTransform Tab(string key, string hint)
            {
                int index = tabCount++;
                var group = NativeMenuUI.Group(editor, key, 0, 0, 720, 405);
                Button(editor, 20 + 97 * index, 326, 94, 29, 20, () => T(key),
                    () => { mod.hudMenuTab = index; confirming = null; }, () => mod.hudMenuTab == index);
                Label(group, 34, 56, 288, 46, 17, () => T(hint), TextAlignmentOptions.Midline, dim: true);
                bindings.Add(() => group.gameObject.SetActive(mod.hudMenuTab == index));
                return NativeMenuUI.Group(group, "Options", 358, 60, 326, 249);
            }

            private static int Row(int index) => 224 - 28 * index;

            private string PresetName(string name) =>
                name.StartsWith("Custom", StringComparison.Ordinal) && name.Length > 6
                    ? T("Slot") + " " + name.Substring(6) : T(name);

            private void BuildLanguagePicker(Transform style)
            {
                Label(style, 2, Row(0), 145, 25, 19, () => T("Language"));
                Button(style, 153, Row(0), 173, 25, 19, () => NativeHudLanguage.Name(mod.nativeLanguage.Value),
                    () => { CancelPreviewDrag(); choosingLanguage = true; }, () => true);
                languagePicker = NativeMenuUI.Group(Page.transform, "Languages", 0, 0, 720, 405);
                ui.Panel(languagePicker, 20, 50, 680, 300);
                Label(languagePicker, 28, 357, 664, 34, 26, () => T("Language"), TextAlignmentOptions.Midline);
                for (int i = 0; i < NativeHudLanguage.Codes.Length; i++)
                {
                    string code = NativeHudLanguage.Codes[i];
                    Button(languagePicker, 34 + i % 3 * 220, 305 - i / 3 * 40, 212, 32, 22,
                        () => NativeHudLanguage.Name(code), () =>
                        {
                            mod.nativeLanguage.Value = code;
                            choosingLanguage = false;
                        }, () => mod.nativeLanguage.Value == code);
                }
                Button(languagePicker, 20, 12, 118, 29, 21, () => T("Back") + "   Esc", Back);
            }

            private void Toggle(Transform parent, int row, ConfigEntry<bool> entry, string key,
                Func<string> value = null)
            {
                Label(parent, 2, Row(row), 193, 25, 19, () => T(key));
                Button(parent, 199, Row(row), 127, 25, 19,
                    value ?? (() => entry.Value ? T("On") : T("Off")),
                    () => entry.Value = !entry.Value, () => value != null || entry.Value);
            }

            private void Choice(Transform parent, int row, ConfigEntry<string> entry, string key)
            {
                var choices = ((AcceptableValueList<string>)entry.Description.AcceptableValues).AcceptableValues;
                Label(parent, 2, Row(row), 193, 25, 19, () => T(key));
                Button(parent, 199, Row(row), 127, 25, 19, () => T(entry.Value),
                    () => entry.Value = choices[(Array.IndexOf(choices, entry.Value) + 1) % choices.Length], () => true);
            }

            private void Number(Transform parent, int row, Func<ConfigEntryBase> setting, string key,
                float step = 1, bool percent = false)
            {
                void Adjust(int direction)
                {
                    var entry = setting();
                    if (entry is ConfigEntry<int> integer) integer.Value += direction;
                    else
                    {
                        var number = (ConfigEntry<float>)entry;
                        float delta = step * direction;
                        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) delta *= 10;
                        // ConfigEntry applies the same AcceptableValueRange as REPOConfig.
                        float value = (float)Math.Round(number.Value + delta, 3);
                        number.Value = number == mod.nativeOffsetY && !mod.nativeCenterVertically.Value
                            ? Math.Max(0, value) : value;
                    }
                }

                string Caption()
                {
                    float value = Convert.ToSingle(setting().BoxedValue, CultureInfo.InvariantCulture);
                    return percent ? (value * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%"
                        : value.ToString("0.##", CultureInfo.InvariantCulture);
                }

                int y = Row(row);
                Label(parent, 2, y, 193, 25, 19, () => T(key));
                Button(parent, 199, y, 30, 25, 22, () => "-", () => Adjust(-1), repeat: true);
                Button(parent, 232, y, 61, 25, 19, Caption, () => setting().BoxedValue =
                    setting() == mod.nativeOffsetY && mod.nativeCenterVertically.Value ? 0f : setting().DefaultValue, () => true);
                Button(parent, 296, y, 30, 25, 22, () => "+", () => Adjust(1), repeat: true);
            }

            private void BuildSettings()
            {
                BuildPresets();
                var style = Tab("Appearance", "AppearanceHint");
                BuildLanguagePicker(style);
                Choice(style, 1, mod.nativeStyle, "Style");
                Toggle(style, 2, mod.nativeGameUIEffects, "GameEffects");
                Toggle(style, 3, mod.legacyIcons, "LegacyIcons");
                Toggle(style, 4, mod.hideInPauseMenu, "HidePaused");
                Number(style, 5, () => mod.nativeMonsterSize, "MonsterSize");
                Number(style, 6, () => mod.nativeUpgradeSize, "UpgradeSize");
                Number(style, 7, () => mod.nativeCosmeticBoxSize, "BoxSize");

                var layout = Tab("Layout", "LayoutHint");
                Choice(layout, 0, mod.nativeAlignment, "Horizontal");
                Label(layout, 2, Row(1), 193, 25, 19, () => T("Vertical"));
                Button(layout, 199, Row(1), 127, 25, 19, () =>
                    mod.nativeCenterVertically.Value ? T("Center") :
                    mod.nativeAnchorToBottom.Value ? T("Bottom") : T("Top"), () =>
                    {
                        bool center = mod.nativeCenterVertically.Value, bottom = mod.nativeAnchorToBottom.Value;
                        mod.nativeAnchorToBottom.Value = !center && !bottom;
                        mod.nativeCenterVertically.Value = !center && bottom;
                        if (mod.nativeCenterVertically.Value) mod.nativeOffsetY.Value = 0;
                        else if (center) mod.nativeOffsetY.Value = (float)mod.nativeOffsetY.DefaultValue;
                    }, () => true);
                Number(layout, 2, () => mod.nativeOffsetX, "OffsetX", 5);
                Number(layout, 3, () => mod.nativeOffsetY, "OffsetY", 5);
                Number(layout, 4, () => mod.nativeScale, "HudScale", .05f, percent: true);
                Toggle(layout, 5, mod.nativeHorizontal, "Arrangement",
                    () => mod.nativeHorizontal.Value ? T("Strip") : T("Grid"));
                Number(layout, 6, () => mod.nativeHorizontal.Value ? mod.nativeStripColumns : mod.nativeColumns,
                    "MonstersPerRow");
                Number(layout, 7, () => mod.nativeUpgradeRows, "UpgradeRows");

                var info = Tab("Information", "InfoHint");
                Toggle(info, 0, mod.nativeLevel, "Level");
                Toggle(info, 1, mod.nativeTimer, "Timer");
                Toggle(info, 2, mod.nativeMapValue, "MapValue");
                Toggle(info, 3, mod.nativeLostValue, "Losses");
                Toggle(info, 4, mod.nativeWrapValueLabels, "WrapLabels");
                Toggle(info, 5, mod.nativeCosmeticBoxes, "Boxes");
                Choice(info, 6, mod.nativeCosmeticBoxLayout, "BoxCounter");

                var monsters = Tab("Monsters", "MonstersHint");
                Toggle(monsters, 0, mod.nativeMonsters, "MonsterTiles");
                Toggle(monsters, 1, mod.nativeHealth, "Health");
                Toggle(monsters, 2, mod.showDetectionBar, "DetectionBar");
                Toggle(monsters, 3, mod.nativeStrength, "RequiredStrength");
                Toggle(monsters, 4, mod.nativeMonsterCounts, "GroupCounts");
                Toggle(monsters, 5, mod.nativeRespawn, "RespawnTimer");
                Toggle(monsters, 6, mod.nativeRespawnIndicator, "RespawnCircle");
                Toggle(monsters, 7, mod.nativeOnlyAliveMonsters, "AliveOnly");
                Toggle(monsters, 8, mod.nativeFilterUndetectedMonsters, "FilterUnseen");

                var effects = Tab("Effects", "EffectsHint");
                Toggle(effects, 0, mod.nativeAnimations, "Animations");
                Toggle(effects, 1, mod.nativeProximityWaves, "Waves");
                Toggle(effects, 2, mod.nativeDamageNumbers, "DamageNumbers");
                Toggle(effects, 3, mod.nativeDamageFlash, "DamageFlash");
                Toggle(effects, 4, mod.nativeDestroyedItemAlerts, "BrokenItems");
                Toggle(effects, 5, mod.nativeAnchorAlertsToScreen, "AlertAnchor",
                    () => mod.nativeAnchorAlertsToScreen.Value ? T("ScreenCenter") : "HUD");
                Number(effects, 6, () => mod.nativeAlertOffsetX, "AlertX", .01f, percent: true);
                Number(effects, 7, () => mod.nativeAlertOffsetY, "AlertY", .01f, percent: true);
                Toggle(effects, 8, mod.nativeTips, "Tips");

                var upgrades = Tab("Upgrades", "UpgradesHint");
                Toggle(upgrades, 0, mod.nativeUpgrades, "ShowUpgrades");
                Choice(upgrades, 1, mod.nativeUpgradeSortBy, "SortBy");
                Choice(upgrades, 2, mod.nativeUpgradeSortOrder, "Order");
                for (int i = 0; i < mod.nativeUpgradeVisibility.Count; i++)
                {
                    var entry = mod.nativeUpgradeVisibility[i];
                    string key = "Upgrade." + entry.Definition.Key;
                    Button(upgrades, i % 2 * 165, Row(3 + i / 2), 161, 25, 17,
                        () => (entry.Value ? "+  " : "-  ") + T(key),
                        () => entry.Value = !entry.Value, () => entry.Value);
                }
            }

            private void BuildPresets()
            {
                var group = Tab("Presets", "PresetsHint");
                string[] presets = { "Default", "Fair", "Legacy", "Only Level", "Original", "Custom" };
                for (int i = 0; i < presets.Length; i++)
                {
                    string name = presets[i];
                    Button(group, i % 2 * 165, 214 - i / 2 * 34, 161, 30, 22, () => PresetName(name),
                        () => SelectPreset(name), () => mod.nativePreset.Value == name,
                        () => name != "Custom" && name != "Original" || mod.nativePresets.HasSlot(name));
                }
                Label(group, 2, 102, 322, 31, 21, () => T("Saved"));
                for (int i = 0; i < 3; i++)
                {
                    string slot = "Custom" + (i + 1);
                    int y = 68 - i * 33;
                    Label(group, 2, y, 92, 28, 19, () => PresetName(slot));
                    Button(group, 98, y, 109, 28, 19, () => confirming == slot ? T("Overwrite") :
                        mod.nativePresets.HasSlot(slot) ? T("Load") : T("Empty"), () =>
                    {
                        if (confirming == slot) SaveSlot(slot);
                        else SelectPreset(slot);
                    }, () => confirming == slot || mod.nativePreset.Value == slot, () => mod.nativePresets.HasSlot(slot));
                    Button(group, 212, y, 114, 28, 19, () => confirming == slot ? T("Cancel") : T("Save"), () =>
                    {
                        if (!mod.nativePresets.HasSlot(slot)) SaveSlot(slot);
                        else confirming = confirming == slot ? null : slot;
                    });
                }
            }

            private void SelectPreset(string name)
            {
                confirming = null;
                mod.nativePreset.Value = name;
            }

            private void SaveSlot(string slot)
            {
                confirming = null;
                mod.nativeSaveToSlot.Value = slot;
            }
        }
    }
}
