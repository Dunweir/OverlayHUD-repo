using System;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private readonly NativeTipPanel settingsTip = new NativeTipPanel();
        private const float TipDelay = 2f, TipDuration = 12f, TipReadTime = 3f;
        private float tipTime;
        private bool tipFailed;
        private string tipLanguage, tipKey;
        private MenuPageIndex? tipPage;

        private void DismissSettingsTip(bool seen)
        {
            settingsTip.Hide();
            tipTime = 0;
            if (seen) nativeTips.Value = false;
        }

        private bool CanShowSettingsTip(MenuPage page)
        {
            if (!Application.isFocused || hudMenu != null || !MenuReady || openMenuShortcut.Equals(toggleOverlayShortcut) ||
                !CanOpenHudMenu(page) || !NativeTipPanel.Ready) return false;
            if (page) return page.menuPageIndex != MenuPageIndex.Escape;
            return gameplayActive && nativeState.Visible && !nativeState.Hidden && IsLocalGameplayReady() &&
                !SemiFunc.RunIsTutorial() && !SemiFunc.RunIsArena();
        }

        private void TickSettingsTip()
        {
            bool pending = nativeTips.Value && nativeEnabled.Value && openMenuShortcut.MainKey != KeyCode.None;
            if (tipFailed || (!pending && tipTime == 0)) return;
            try
            {
                var page = CurrentPage;
                MenuPageIndex? pageIndex = page ? page.menuPageIndex : (MenuPageIndex?)null;
                bool changed = tipLanguage != nativeLanguage.Value || tipKey != openMenuKey.Value;
                if (!pending || !CanShowSettingsTip(page) ||
                    (settingsTip.Visible && (changed || tipPage != pageIndex)))
                {
                    // A scene change or a game tip can cut the display short. Retry
                    // only if the player hasn't had time to read the shortcut yet.
                    if (tipTime > 0) DismissSettingsTip(!changed && tipTime >= TipDelay + TipReadTime);
                    return;
                }

                tipTime += Math.Min(Time.unscaledDeltaTime, .1f);
                if (tipTime < TipDelay) return;
                if (!settingsTip.Visible)
                {
                    tipLanguage = nativeLanguage.Value;
                    tipKey = openMenuKey.Value;
                    tipPage = pageIndex;
                    string key = "<color=#FF8500><u><b>" + openMenuShortcut + "</b></u></color>";
                    settingsTip.Show(NativeHudLanguage.Text(tipLanguage, "OpenSettingsTip").Replace("{0}", key), pageIndex);
                }
                float elapsed = tipTime - TipDelay;
                if (elapsed >= TipDuration) DismissSettingsTip(seen: true);
                else settingsTip.Animate(elapsed / TipDuration, nativeAnimations.Value
                    ? Math.Min(1f, Math.Min(elapsed, TipDuration - elapsed) * 3f) : 1f);
            }
            catch (Exception error)
            {
                tipFailed = true;
                DismissSettingsTip(seen: false);
                Logger.LogWarning("Could not display the OverlayHUD settings tip: " + error.Message);
            }
        }
    }
}
