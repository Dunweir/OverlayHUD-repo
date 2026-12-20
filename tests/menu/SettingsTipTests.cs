using BepInEx.Configuration;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private void TestSettingsTip()
        {
            void Advance(int count)
            {
                for (int i = 0; i < count; ++i) Frame(seconds: .1f);
            }

            var main = MenuPage.Open(MenuPageIndex.Main);
            gameplayActive = false;
            Advance(10);
            Check(nativeTips.Value && !settingsTip.Visible, "First launch skipped the tip delay");
            Advance(17);
            Check(settingsTip.InMenu && settingsTip.Message.Contains("<b>F5</b>") &&
                settingsTip.Message.Contains("OverlayHUD settings") && settingsTip.Progress is > 0 and < 1,
                "Missing localized first-launch tip or progress");
            NativeTipPanel.Ready = false;
            Advance(30);
            Check(!settingsTip.Visible && nativeTips.Value, "Game tip conflict consumed an unread tip");
            NativeTipPanel.Ready = true;
            Application.isFocused = false;
            Advance(30);
            Application.isFocused = true;
            MenuPagePopUp.instance = true;
            Advance(30);
            MenuPagePopUp.instance = false;
            Check(!settingsTip.Visible && nativeTips.Value, "Tip displayed behind a popup or in the background");
            foreach (string key in new[] { "None", "F11" })
            {
                openMenuKey.Value = key;
                Advance(30);
                Check(!settingsTip.Visible && nativeTips.Value, "Tip advertised an unusable shortcut");
            }

            nativeLanguage.Value = "ru";
            openMenuKey.Value = "F8";
            Advance(26);
            Check(settingsTip.Message.Contains("настройки OverlayHUD") && settingsTip.Message.Contains("<b>F8</b>"),
                "Tip ignored language or remapping");
            Frame(KeyCode.F8);
            Check(hudMenu != null && !settingsTip.Visible && !nativeTips.Value, "Opening settings did not dismiss tip");
            Frame(KeyCode.F8);
            Check(CurrentPage == main, "Tip affected page navigation");
            nativeLanguage.Value = "en";
            openMenuKey.Value = "F5";
            nativePreset.Value = "Legacy";
            Frame();
            nativePreset.Value = "Default";
            Advance(30);
            Check(!settingsTip.Visible && !nativeTips.Value, "Switching presets replayed the tip");

            OpenEditor();
            Click("Effects");
            Click("Off", 1);
            Check(nativeTips.Value && nativePreset.Value == "Default", "Replay changed preset or failed to arm");
            Click("Presets");
            Frame(KeyCode.F5);
            gameplayActive = true;
            MenuManager.instance.current = null;
            Advance(30);
            Check(!settingsTip.Visible && nativeTips.Value, "Replay began while loading");
            nativeState.Visible = true;
            Advance(25);
            Check(settingsTip.Visible && !settingsTip.InMenu, "Missed gameplay fallback");
            Advance(125);
            nativeState.Visible = false;
            Check(!settingsTip.Visible && !nativeTips.Value, "Tip did not expire after a full display");
            var file = new ConfigFile(Config.ConfigFilePath, false) { SaveOnConfigSet = false };
            Check(!file.Bind("Effects", "ShowTips", true).Value, "Tip completion did not persist across launches");

            nativeTips.Value = true;
            MenuPage.Open(MenuPageIndex.Lobby);
            Frame(KeyCode.F11);
            Advance(30);
            Check(!settingsTip.Visible && nativeTips.Value, "Hidden HUD showed or consumed a tip");
            Frame(KeyCode.F11);
            Advance(55);
            Check(settingsTip.InMenu && settingsTip.Visible, "Missed lobby tip");
            MenuPage.Open(MenuPageIndex.Settings);
            Frame();
            Check(!nativeTips.Value && !settingsTip.Visible, "A readable tip replayed after leaving the lobby");

            nativeTips.Value = true;
            MenuPage.Open(MenuPageIndex.Main);
            Frame(KeyCode.F5);
            Check(!nativeTips.Value && hudMenu != null, "Opening settings before the delay left a stale tip");
            Frame(KeyCode.F5);
        }
    }
}
