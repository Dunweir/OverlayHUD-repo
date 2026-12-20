using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
#if !NATIVE_ONLY
        public enum RendererMode
        {
            Electron,
            Native
        }
#endif
        private const string NativePresetsSection = "Presets";
        private const string NativeAppearanceSection = "Appearance";
        private const string NativeControlsSection = "Controls";
        private const string NativeGeneralSection = "General";
        private const string NativeLayoutSection = "Layout";
        private const string NativeInformationSection = "Information";
        private const string NativeMonstersSection = "Monsters";
        private const string NativeEffectsSection = "Effects";
        private const string NativeUpgradesSection = "Upgrades";
        private ConfigEntry<string> toggleOverlayKey, openMenuKey;
        private ConfigEntry<string> nativePreset, nativeSaveToSlot;
        private NativePresetManager nativePresets;
        private KeyboardShortcut toggleOverlayShortcut, openMenuShortcut;
        private ConfigEntry<bool> legacyIcons;
        private ConfigEntry<string> nativeStyle;
        private bool nativeMode;
        private NativeHud nativeHud;
        private NativeTimestampWriter nativeTimestamps;
        private ConfigEntry<bool> nativeSaveTimestamps;
        private readonly NativeHudState nativeState = new NativeHudState();
        private ConfigEntry<float> nativeScale, nativeOffsetX, nativeOffsetY, nativeMonsterSize, nativeUpgradeSize, nativeCosmeticBoxSize;
        private ConfigEntry<int> nativeColumns, nativeStripColumns, nativeUpgradeRows;
        private ConfigEntry<string> nativeLanguage, nativeAlignment;
        private ConfigEntry<string> nativeUpgradeSortBy, nativeUpgradeSortOrder;
        private ConfigEntry<bool> nativeHorizontal, nativeEnabled, nativeGameUIEffects, nativeAnchorToBottom, nativeCenterVertically;
        private ConfigEntry<bool> nativeLevel, nativeTimer, nativeMapValue, nativeLostValue;
        private ConfigEntry<bool> nativeCosmeticBoxes;
        private ConfigEntry<string> nativeCosmeticBoxLayout;
        private ConfigEntry<bool> nativeMonsters, nativeProximityWaves, nativeRespawnIndicator, nativeDestroyedItemAlerts;
        private ConfigEntry<bool> nativeAnchorAlertsToScreen;
        private ConfigEntry<float> nativeAlertOffsetX, nativeAlertOffsetY;
        private ConfigEntry<bool> nativeHealth, nativeRespawn, nativeUpgrades, nativeStrength;
        private ConfigEntry<bool> nativeMonsterCounts, nativeDamageNumbers, nativeDamageFlash, nativeAnimations;
        private ConfigEntry<bool> nativeOnlyAliveMonsters, nativeFilterUndetectedMonsters, nativeWrapValueLabels, nativeTips;
        private readonly List<ConfigEntry<bool>> nativeUpgradeVisibility = new();
        private NativeHudOptions nativeOptions;
        private volatile bool nativeOptionsDirty = true;

        private void BindPresetControls()
        {
            nativePreset = BindNativeSetting(NativePresetsSection, "Preset", "Default",
                "Fair shows level, timer, losses, upgrades and portraits with group counts. Legacy uses Classic with original icons and no game UI effects. Only Level enlarges the level and timer. Save and reopen to refresh controls. Custom restores your latest edits. Original restores your starting layout. Empty slots copy your current layout.", 100,
                new AcceptableValueList<string>("Default", "Fair", "Legacy", "Only Level", "Custom", "Original", "Custom1", "Custom2", "Custom3"));
            nativeSaveToSlot = BindNativeSetting(NativePresetsSection, "SaveToSlot", "None",
                "Save the current layout to a slot, replacing its previous contents. Resets to None after saving. Load saved slots using Preset.", 90,
                new AcceptableValueList<string>("None", "Custom1", "Custom2", "Custom3"));
        }

        private void InitializeNativeHud()
        {
#if NATIVE_ONLY
            nativeMode = true;
#else
            nativeMode = BindNativeSetting("General", "Renderer", RendererMode.Electron,
                "Electron desktop HUD (default) or Native Unity HUD. Restart the game after changing.", 100).Value == RendererMode.Native;
#endif
            nativeLanguage = BindNativeSetting(NativeAppearanceSection, "Language", NativeHudLanguage.DefaultLanguage,
                "HUD language. Defaults to the operating system UI language if supported.", 100, new AcceptableValueList<string>(NativeHudLanguage.Codes));
            nativeStyle = BindNativeSetting(NativeAppearanceSection, "Style", "Game",
                "Game uses the in-game quota text and inventory slot artwork. Applies immediately.", 90,
                new AcceptableValueList<string>("Game", "Classic"));
            nativeGameUIEffects = BindNativeToggle(NativeAppearanceSection, "UseGameUIEffects", true,
                "Use the game's UI camera. Disable for sharper text and icons.", 80);
            hideInPauseMenu = BindNativeToggle(NativeAppearanceSection, "HideInPauseMenu", true,
                "Hide the HUD while your pause menu or one of its submenus is open.", 70);
            legacyIcons = BindNativeToggle(NativeAppearanceSection, "LegacyIcons", false,
                "Use the original monster icons.", 60);
            toggleOverlayKey = BindNativeSetting(NativeControlsSection, "ToggleOverlayKey", "F11",
                "Toggle the HUD and save its Enabled setting. Enter a key name or a combination, e.g. F11 or F11 + LeftShift. Enter None to disable.", 100);
            toggleOverlayShortcut = KeyboardShortcut.Deserialize(toggleOverlayKey.Value);
            openMenuKey = BindNativeSetting(NativeControlsSection, "OpenMenuKey", "F5",
                "Open or close OverlayHUD settings. Enter a key (F5) or combination (F8 + LeftShift). None disables this shortcut. ToggleOverlayKey takes priority if both match.", 90);
            openMenuShortcut = KeyboardShortcut.Deserialize(openMenuKey.Value);
            nativeEnabled = BindNativeToggle(NativeGeneralSection, "Enabled", true, "Show the HUD while continuing to track the run.", 100);
            nativeSaveTimestamps = BindNativeSetting(NativeGeneralSection, "SaveTimestamps", false,
                "Save level start times, map names and seen monster names/counts in BepInEx/plugins/OverlayHUD/timestamps. Disabling finalizes the current line; enabling starts at the next level.", 80);

            nativeAlignment = BindNativeSetting(NativeLayoutSection, "Alignment", "Center",
                "Horizontal screen alignment of the HUD: Left, Center or Right. OffsetX shifts it from this anchor. Applies immediately.", 120, new AcceptableValueList<string>("Left", "Center", "Right"));
            nativeAnchorToBottom = BindNativeToggle(NativeLayoutSection, "AnchorToBottom", false,
                "Measure OffsetY from the bottom edge and let the HUD grow upward.", 115);
            nativeCenterVertically = BindNativeToggle(NativeLayoutSection, "CenterVertically", false,
                "Measure OffsetY from the screen centre instead of either edge. Set OffsetY to 0 for exact centring.", 112);
            nativeOffsetX = BindNativeSetting(NativeLayoutSection, "OffsetX", 0f,
                "Horizontal offset from the selected Alignment in scaled HUD pixels; positive moves right. Applies immediately.", 110, new AcceptableValueRange<float>(-1920f, 1920f));
            nativeOffsetY = BindNativeSetting(NativeLayoutSection, "OffsetY", 50f,
                "Distance from the chosen edge in HUD pixels. When centred, positive moves down and negative moves up. Applies immediately.", 100, new AcceptableValueRange<float>(-1080f, 1080f));
            nativeScale = BindNativeSetting(NativeLayoutSection, "Scale", 1f,
                "HUD scale relative to 1080p. Applies immediately.", 90, new AcceptableValueRange<float>(0.5f, 2f));
            nativeHorizontal = BindNativeToggle(NativeLayoutSection, "HorizontalLayout", true,
                "Use the compact topbar and horizontal monster strip. True uses HorizontalColumns; false uses the grid layout and Columns. Neither setting changes monster visibility.", 80);
            nativeStripColumns = BindNativeSetting(NativeLayoutSection, "HorizontalColumns", 11,
                "Maximum monster tiles per row when HorizontalLayout is true; extra tiles wrap onto another row. Ignored when false. Applies immediately.", 70, new AcceptableValueRange<int>(1, 24));
            nativeColumns = BindNativeSetting(NativeLayoutSection, "Columns", 4,
                "Maximum monster tiles per row when HorizontalLayout is false (grid layout); extra tiles wrap onto another row. Ignored when true; use HorizontalColumns instead. Applies immediately.", 60, new AcceptableValueRange<int>(1, 24));
            nativeMonsterSize = BindNativeSetting(NativeLayoutSection, "MonsterSize", 70f,
                "Monster tile size in HUD pixels before Scale is applied. Applies immediately.", 50, new AcceptableValueRange<float>(32f, 128f));
            nativeUpgradeSize = BindNativeSetting(NativeLayoutSection, "UpgradeSize", 38f,
                "Player upgrade icon size in HUD pixels before Scale is applied. Applies immediately.", 40, new AcceptableValueRange<float>(20f, 64f));
            nativeCosmeticBoxSize = BindNativeSetting(NativeLayoutSection, "CosmeticBoxSize", 38f,
                "Adjust ByRarity counters in both Game and Classic. 38 keeps each style's default proportions. Independent of UpgradeSize. Does not affect UnderTimer. Applies immediately.", 35, new AcceptableValueRange<float>(20f, 64f));
            nativeUpgradeRows = BindNativeSetting(NativeLayoutSection, "UpgradeRows", 2,
                "Number of rows used to arrange visible player upgrades (1 or 2). Applies immediately.", 30, new AcceptableValueRange<int>(1, 2));
            nativeWrapValueLabels = BindNativeToggle(NativeLayoutSection, "WrapValueLabels", true, "Stack map value above loss in Game style, or put labels above amounts in Classic. Disable for inline display.", 20);

            nativeLevel = BindNativeToggle(NativeInformationSection, "ShowLevel", true, "Show the current level number.", 100);
            nativeTimer = BindNativeToggle(NativeInformationSection, "ShowTimer", true, "Show the elapsed level timer.", 90);
            nativeMapValue = BindNativeToggle(NativeInformationSection, "ShowMapValue", true, "Show the value of valuables remaining on the map.", 80);
            nativeLostValue = BindNativeToggle(NativeInformationSection, "ShowLostValue", true, "Show the lost value of valuables.", 70);
            nativeCosmeticBoxes = BindNativeToggle(NativeInformationSection, "ShowCosmeticBoxes", true,
                "Show cosmetic boxes still on the level. Hides automatically at zero.", 68);
            nativeCosmeticBoxLayout = BindNativeSetting(NativeInformationSection, "CosmeticBoxLayout", "UnderTimer",
                "UnderTimer: remaining/total under the timer or in its place when hidden. ByRarity: two rows beside map value and losses, using the HUD Alignment setting.", 66,
                new AcceptableValueList<string>("UnderTimer", "ByRarity"));
            nativeUpgrades = BindNativeToggle(NativeInformationSection, "ShowUpgrades", true, "Show player upgrade icons; individual upgrades can also be hidden in Upgrades.", 60);

            nativeMonsters = BindNativeToggle(NativeMonstersSection, "ShowMonsters", true, "Show the monster tiles; does not hide the level, timer, values or upgrades.", 100);
            nativeHealth = BindNativeToggle(NativeMonstersSection, "ShowHealth", true, "Show monster health bars.", 90);
            nativeRespawn = BindNativeToggle(NativeMonstersSection, "ShowRespawnTimer", true, "Show seen monsters' numeric respawn timers, independently of ShowRespawnIndicator.", 80);
            nativeRespawnIndicator = BindNativeToggle(NativeMonstersSection, "ShowRespawnIndicator", true, "Show the circular monster respawn indicator, independently of ShowRespawnTimer.", 70);
            nativeStrength = BindNativeToggle(NativeMonstersSection, "ShowStrength", true, "Show required strength on seen monsters, including during respawn. Green means sufficient strength, red insufficient; amber X means impossible and ? unknown.", 60);
            nativeMonsterCounts = BindNativeToggle(NativeMonstersSection, "ShowMonsterCounts", true, "Show counts on grouped monster tiles.", 50);
            nativeOnlyAliveMonsters = BindNativeToggle(NativeMonstersSection, "OnlyAliveMonsters", false, "Hide dead detected monsters until they respawn; does not reveal undetected monsters.", 40);
            nativeFilterUndetectedMonsters = BindNativeToggle(NativeMonstersSection, "FilterUndetectedMonsters", false, "When OnlyAliveMonsters is true, also remove dead undetected placeholders. False keeps all undetected placeholders. Ignored when OnlyAliveMonsters is false.", 30);

            nativeAnimations = BindNativeToggle(NativeEffectsSection, "Animations", true, "Animate HUD transitions and effects. False also disables waves, damage flashes and floating damage numbers; numeric timers still update.", 100);
            nativeProximityWaves = BindNativeToggle(NativeEffectsSection, "ShowProximityWaves", true, "Show proximity waves around nearby monster tiles.", 90);
            nativeDamageNumbers = BindNativeToggle(NativeEffectsSection, "ShowDamageNumbers", true, "Show floating monster damage numbers.", 80);
            nativeDamageFlash = BindNativeToggle(NativeEffectsSection, "ShowDamageFlash", true, "Flash a monster portrait red when it takes damage.", 75);
            nativeDestroyedItemAlerts = BindNativeToggle(NativeEffectsSection, "ShowDestroyedItemAlerts", false, "Show notifications about destroyed valuables and their last holder.", 70);
            nativeAnchorAlertsToScreen = BindNativeToggle(NativeEffectsSection, "AnchorAlertsToScreen", false,
                "Position broken item alerts relative to the screen centre. When off, alerts start above or below the HUD.", 65);
            nativeAlertOffsetX = BindNativeSetting(NativeEffectsSection, "AlertOffsetX", 0f,
                "Horizontal shift of broken item alerts as a fraction of screen width. Positive moves right. Applies immediately.", 60, new AcceptableValueRange<float>(-1f, 1f));
            nativeAlertOffsetY = BindNativeSetting(NativeEffectsSection, "AlertOffsetY", 0f,
                "Vertical shift of broken item alerts as a fraction of screen height. Positive moves down. Applies immediately.", 55, new AcceptableValueRange<float>(-1f, 1f));
            nativeTips = BindNativeToggle(NativeEffectsSection, "ShowTips", true, "Show the settings shortcut tip once. Turns off after viewing the tip or opening settings. Turn it on again to replay.", 50);

            nativeUpgradeSortBy = BindNativeSetting(NativeUpgradesSection, "SortBy", "Count",
                "Sort upgrades by quantity or group by icon color, then quantity. Applies immediately.", 120,
                new AcceptableValueList<string>("Count", "Color"));
            nativeUpgradeSortOrder = BindNativeSetting(NativeUpgradesSection, "SortOrder", "Descending",
                "Ascending: low to high, brown, orange, yellow, green, blue. Descending reverses both. Applies immediately.", 110,
                new AcceptableValueList<string>("Descending", "Ascending"));
            // The editor is available before the first level loads the HUD string tables.
            BindNativeUpgrade("strength", "Strength");
            BindNativeUpgrade("tumbleLaunch", "Tumble Launch");
            BindNativeUpgrade("range", "Range");
            BindNativeUpgrade("sprintSpeed", "Sprint Speed");
            BindNativeUpgrade("tumbleWings", "Tumble Wings");
            BindNativeUpgrade("crouchRest", "Crouch Rest");
            BindNativeUpgrade("extraJump", "Extra Jump");
            BindNativeUpgrade("tumbleClimb", "Tumble Climb");
            BindNativeUpgrade("health", "Health");
            BindNativeUpgrade("stamina", "Stamina");
            BindNativeUpgrade("mapPlayerCount", "Map Player Count");
            BindNativeUpgrade("deathHeadBattery", "Death Head Battery");

            if (nativeMode)
            {
                nativePresets = new NativePresetManager(Config, nativePreset, nativeSaveToSlot, message => Logger.LogWarning(message));
                nativePresets.ApplyPending();
            }
            Config.SettingChanged -= OnNativeSettingChanged;
            Config.SettingChanged += OnNativeSettingChanged;
            nativeOptionsDirty = true;
            if (!nativeMode) return;
            try
            {
                NativeHudOptions options = GetNativeOptions();
                nativeHud = new NativeHud(nativeState, options,
                    message => Logger.LogInfo(message));
                nativeTimestamps = new NativeTimestampWriter(nativeState, LocalizedHudNames,
                    System.IO.Path.Combine(BepInEx.Paths.PluginPath, "OverlayHUD", "timestamps"),
                    error => Logger.LogWarning("Native timestamp saving disabled for this session: " + error.Message));
                Logger.LogInfo("Native HUD initialized with bundled Teko and Roboto font atlases.");
            }
            catch (Exception error)
            {
                nativeHud?.Dispose();
                nativeHud = null;
#if NATIVE_ONLY
                Logger.LogError("Native HUD initialization failed: " + error);
#else
                // Keep the desktop path usable if a resource or Unity component is missing.
                nativeMode = false;
                Logger.LogError("Native HUD initialization failed; using Electron for this session: " + error);
#endif
            }
        }

        // ConfigurationManager reads public tag fields by name; no dependency on that optional plugin.
        private sealed class NativeConfigurationManagerAttributes
        {
            public int Order;
        }

        private ConfigEntry<T> BindNativeSetting<T>(string section, string key, T defaultValue,
            string description, int order, AcceptableValueBase acceptableValues = null)
        {
            if (oldHudSettings != null)
                MoveConfigEntry(oldHudSettings, "NativeHUD", key, section, key);
            return Config.Bind(section, key, defaultValue, new ConfigDescription(description, acceptableValues,
                new NativeConfigurationManagerAttributes { Order = order }));
        }

        private ConfigEntry<bool> BindNativeToggle(string section, string key, bool defaultValue, string description, int order)
        {
            return BindNativeSetting(section, key, defaultValue, description + " Applies immediately.", order);
        }

        private void BindNativeUpgrade(string key, string label)
        {
            var entry = BindNativeToggle(NativeUpgradesSection, key, true,
                "Show the " + label + " upgrade when owned and ShowUpgrades is enabled.", 100 - nativeUpgradeVisibility.Count);
            nativeUpgradeVisibility.Add(entry);
        }

        private void UpdateHudShortcuts()
        {
            bool toggle = toggleOverlayShortcut.IsDown();
            if (toggle) nativeEnabled.Value = !nativeEnabled.Value;
            UpdateHudMenu(!toggle && openMenuShortcut.IsDown());
        }

        private void OnNativeSettingChanged(object sender, SettingChangedEventArgs args)
        {
            nativePresets?.Changed(args.ChangedSetting);
            if (args.ChangedSetting == toggleOverlayKey)
                toggleOverlayShortcut = KeyboardShortcut.Deserialize(toggleOverlayKey.Value);
            if (args.ChangedSetting == openMenuKey)
                openMenuShortcut = KeyboardShortcut.Deserialize(openMenuKey.Value);
            menuDirty = true;
            string section = args.ChangedSetting.Definition.Section;
            if (args.ChangedSetting == showDetectionBar || section == NativeAppearanceSection || section == NativeGeneralSection || section == NativeLayoutSection
                || section == NativeInformationSection || section == NativeMonstersSection
                || section == NativeEffectsSection || section == NativeUpgradesSection)
                nativeOptionsDirty = true;
        }

        private NativeHudOptions GetNativeOptions()
        {
            if (!nativeOptionsDirty && nativeOptions != null) return nativeOptions;
            // Clear first so a setting changed during the rebuild is picked up next tick.
            nativeOptionsDirty = false;
            var options = new NativeHudOptions
            {
                LegacyIcons = legacyIcons.Value,
                GameStyle = nativeStyle.Value == "Game",
                Scale = nativeScale.Value,
                OffsetX = nativeOffsetX.Value,
                OffsetY = nativeOffsetY.Value,
                MonsterSize = nativeMonsterSize.Value,
                UpgradeSize = nativeUpgradeSize.Value,
                CosmeticBoxSize = nativeCosmeticBoxSize.Value,
                Columns = nativeColumns.Value,
                HorizontalColumns = nativeStripColumns.Value,
                UpgradeRows = nativeUpgradeRows.Value,
                SortUpgradesByColor = nativeUpgradeSortBy.Value == "Color",
                UpgradesAscending = nativeUpgradeSortOrder.Value == "Ascending",
                HorizontalLayout = nativeHorizontal.Value,
                Enabled = nativeEnabled.Value,
                Language = nativeLanguage.Value,
                Alignment = nativeAlignment.Value,
                AnchorToBottom = nativeAnchorToBottom.Value,
                CenterVertically = nativeCenterVertically.Value,
                ShowLevel = nativeLevel.Value,
                ShowTimer = nativeTimer.Value,
                ShowMapValue = nativeMapValue.Value,
                ShowLostValue = nativeLostValue.Value,
                ShowCosmeticBoxes = nativeCosmeticBoxes.Value,
                CosmeticBoxLayout = nativeCosmeticBoxLayout.Value,
                ShowMonsters = nativeMonsters.Value,
                ShowProximityWaves = nativeProximityWaves.Value,
                ShowRespawnIndicator = nativeRespawnIndicator.Value,
                ShowDestroyedItemAlerts = nativeDestroyedItemAlerts.Value,
                AnchorAlertsToScreen = nativeAnchorAlertsToScreen.Value,
                AlertOffsetX = nativeAlertOffsetX.Value,
                AlertOffsetY = nativeAlertOffsetY.Value,
                ShowHealth = nativeHealth.Value,
                ShowDetectionBar = showDetectionBar.Value,
                ShowRespawnTimer = nativeRespawn.Value,
                ShowStrength = nativeStrength.Value,
                ShowUpgrades = nativeUpgrades.Value,
                ShowMonsterCounts = nativeMonsterCounts.Value,
                ShowDamageNumbers = nativeDamageNumbers.Value,
                ShowDamageFlash = nativeDamageFlash.Value,
                Animations = nativeAnimations.Value,
                OnlyAliveMonsters = nativeOnlyAliveMonsters.Value,
                FilterUndetectedMonsters = nativeFilterUndetectedMonsters.Value,
                WrapValueLabels = nativeWrapValueLabels.Value,
                UseGameUIEffects = nativeGameUIEffects.Value
            };
            foreach (var upgrade in nativeUpgradeVisibility)
                if (!upgrade.Value) options.HiddenUpgrades.Add(upgrade.Definition.Key);
            nativeOptions = options;
            return options;
        }

        private void DisposeNativeConfig()
        {
            DismissSettingsTip(tipTime >= TipDelay + TipReadTime);
            nativePresets?.ApplyPending();
            Config.SettingChanged -= OnNativeSettingChanged;
            nativeTimestamps?.Dispose();
        }

        private void TickNativeHud()
        {
            nativePresets?.ApplyPending();
            // PostVisibility changes Visible directly, bypassing DispatchNative.
            nativeTimestamps?.Tick(Time.realtimeSinceStartup, nativeSaveTimestamps.Value);
            if (nativeHud == null) return;
            var options = GetNativeOptions();
            nativeHud.Configure(options);
            if (gameplayActive && options.Enabled && options.ShowCosmeticBoxes)
                RefreshCosmeticBoxes(Time.realtimeSinceStartup);
            nativeHud.Tick(Time.realtimeSinceStartup, hudMenu != null);
        }

        private bool DispatchNative(string route, string json)
        {
            if (!nativeMode) return false;
            double now = Time.realtimeSinceStartup;
            nativeTimestamps?.Tick(now, nativeSaveTimestamps.Value);
            if (route == "level")
                nativeTimestamps?.BeforeLevel(json, now, nativeSaveTimestamps.Value, nativeLanguage.Value);
            nativeState.Apply(route, json, now);
            return true;
        }
    }
}
