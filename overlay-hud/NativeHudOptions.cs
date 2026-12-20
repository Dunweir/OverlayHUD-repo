using System;
using System.Collections.Generic;

namespace OverlayHUD
{
    internal sealed class NativeHudOptions
    {
        internal float Scale = 1, OffsetX = 0, OffsetY = 50, MonsterSize = 70, UpgradeSize = 38;
        internal int Columns = 4, HorizontalColumns = 11, UpgradeRows = 2;
        internal bool HorizontalLayout = true, Enabled = true;
        internal bool AnchorToBottom = false, CenterVertically = false;
        internal bool ShowLevel = true, ShowTimer = true, ShowMapValue = true, ShowLostValue = true;
        internal bool ShowCosmeticBoxes = true;
        internal const float DefaultCosmeticBoxSize = 38;
        internal float CosmeticBoxSize = DefaultCosmeticBoxSize;
        internal string CosmeticBoxLayout = "UnderTimer";
        internal bool ShowMonsters = true, ShowProximityWaves = true, ShowRespawnIndicator = true;
        internal bool ShowDestroyedItemAlerts = false, AnchorAlertsToScreen = false;
        internal float AlertOffsetX = 0, AlertOffsetY = 0;
        internal bool ShowHealth = true, ShowRespawnTimer = true;
        internal bool ShowStrength = true, ShowUpgrades = true, ShowMonsterCounts = true;
        internal bool SortUpgradesByColor, UpgradesAscending;
        internal bool ShowDamageNumbers = true, ShowDamageFlash = true, ShowDetectionBar = true, Animations = true;
        internal bool OnlyAliveMonsters = false, FilterUndetectedMonsters = false;
        internal bool WrapValueLabels = true;
        internal bool UseGameUIEffects = true;
        internal bool LegacyIcons = false;
        internal bool GameStyle = true;
        internal string Language = NativeHudLanguage.DefaultLanguage, Alignment = "Center";
        internal HashSet<string> HiddenUpgrades = new HashSet<string>(StringComparer.Ordinal);

        internal string Translate(string key) => NativeHudLanguage.Text(Language, key);

        internal NativeHudOptions ForPreview()
        {
            if (Enabled) return this;
            var sample = (NativeHudOptions)MemberwiseClone();
            sample.Enabled = true;
            return sample;
        }

        // Use the artwork, not the label tint: the map card is green and the battery is brown.
        private static int UpgradeColorRank(string key)
        {
            switch (key)
            {
                case "deathHeadBattery": return 0;
                case "strength": case "range": return 1;
                case "sprintSpeed": case "crouchRest": case "stamina": return 2;
                case "health": case "mapPlayerCount": return 3;
                case "tumbleLaunch": case "tumbleWings": case "extraJump": case "tumbleClimb": return 4;
                default: return 5;
            }
        }

        internal int CompareUpgrades(string leftKey, int leftCount, int leftOrder,
            string rightKey, int rightCount, int rightOrder)
        {
            int result = SortUpgradesByColor ? UpgradeColorRank(leftKey).CompareTo(UpgradeColorRank(rightKey)) : 0;
            if (result == 0) result = leftCount.CompareTo(rightCount);
            // Equal values keep their original definition order in both directions.
            if (result == 0) return leftOrder.CompareTo(rightOrder);
            return UpgradesAscending ? result : -result;
        }

        internal List<NativeHudState.Monster> GetVisibleMonsters(NativeHudState state, double now)
        {
            if (!ShowMonsters || !state.HasRoster) return new List<NativeHudState.Monster>();
            var visible = state.GetDisplayMonsters(now);
            visible.RemoveAll(monster => !ShouldDisplayMonster(monster));
            return visible;
        }

        internal bool ShouldDisplayMonster(NativeHudState.Monster monster) => ShowMonsters
            && (!OnlyAliveMonsters || monster.Alive || (!monster.Seen && !FilterUndetectedMonsters));
    }
}
