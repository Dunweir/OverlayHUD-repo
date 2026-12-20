using BepInEx;
using BepInEx.Configuration;
using OverlayHUD;
using UnityEngine;
using Control = OverlayHUD.NativeMenuUI.Control;

string dir = Directory.CreateTempSubdirectory("overlayhud-editor-").FullName;
try
{
    typeof(Paths).GetProperty("BepInExConfigPath")!.SetValue(null, Path.Combine(dir, "BepInEx.cfg"));
    typeof(Paths).GetProperty("PluginPath")!.SetValue(null, dir);
    new Plugin().TestEditor(Path.Combine(dir, "OverlayHUD.cfg"));
}
finally { Directory.Delete(dir, true); }

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private static void Check(bool success, string reason)
        {
            if (!success) throw new Exception(reason);
        }

        private int frames;
        private static Control[] Visible => NativeMenuUI.Buttons.Where(b => b.Rect.activeInHierarchy).ToArray();

        private void Frame(KeyCode key = KeyCode.None, bool back = false, float seconds = .05f)
        {
            Time.frameCount = ++frames;
            Time.unscaledDeltaTime = seconds;
            Time.realtimeSinceStartup += seconds;
            SemiFunc.Back = back;
            Input.Down = key;
            UpdateHudShortcuts();
            Input.Down = KeyCode.None;
            TickNativeHud();
            if (hudMenu != null) RefreshHudMenu();
            TickSettingsTip();
            SemiFunc.Back = false;
            Input.Pressed = false;
            Input.mouseScrollDelta = Vector2.zero;
            if (hudMenu == null) return;
            var buttons = Visible;
            foreach (var b in buttons)
            {
                Check(!string.IsNullOrEmpty(b.Caption), "Missing button label");
                Check(b.X >= 4 && b.Y >= 3 && b.X + b.Width <= 716 && b.Y + b.Height <= 402, $"Clipped {b.Caption}");
                foreach (var other in buttons)
                    Check(b == other || b.X + b.Width <= other.X || other.X + other.Width <= b.X ||
                        b.Y + b.Height <= other.Y || other.Y + other.Height <= b.Y, $"Overlap {b.Caption} / {other.Caption}");
            }
            Check(nativeState.Monsters.Count == 0 && nativeState.DestroyedItems.Count == 0 && !nativeState.Visible,
                "Preview leaked into live HUD");
        }

        private void OpenEditor(float seconds = 1f / 60)
        {
            Frame(KeyCode.F5);
            var page = CurrentPage;
            Check(page == hudMenu.Page && page.Group.alpha == 0 && page.transform.localPosition == Vector3.zero,
                "Activation must stay hidden at the resting position until MenuPage.Start");
            // The game moves the page up by one screen height in Start.
            float previous = 405;
            page.transform.localPosition = new Vector3(0, previous, 0);
            int steps = 0;
            while (page.disableIntroAnimation && steps < 40)
            {
                Frame(seconds: seconds);
                var position = page.transform.localPosition;
                if (seconds == 1f / 60 && steps == 0) Check(Close(position.y, 135), "First step differs from game settings at 60 FPS");
                if (seconds == 1f / 60 && steps == 2) Check(Close(position.y, 15), "Editor still easing in after 50 ms");
                if (seconds == 1f / 144 && steps == 0) Check(Close(position.y, 292.5f), "First step differs from game settings at 144 FPS");
                Check(page.Group.alpha == 1 && position.x == 0 && position.y >= 0 && position.y < previous,
                    "Editor did not slide down from the top");
                previous = position.y;
                steps++;
            }
            Check(steps > 1 && steps * seconds <= .15f && previous == 0 && !page.disableIntroAnimation,
                "Editor skipped the slide or kept controls locked after settling");
        }

        private void Click(string caption, int index = 0, bool zoomButton = false)
        {
            var matches = Visible.Where(b => b.Caption == caption);
            if (caption is "+" or "-") matches = matches.Where(b => (b.X < 345) == zoomButton);
            var button = matches.OrderByDescending(b => b.Y).ElementAtOrDefault(index);
            Check(button?.Enabled == true, $"Unavailable button {caption} #{index}");
            button.Click();
            Frame();
        }

        private void TestShortcuts(string path, MenuPage lobby)
        {
            Config.Save();
            string original = File.ReadAllText(path);
            Check(openMenuKey.Definition.Section == "Controls" && original.Contains("OpenMenuKey = F5"),
                "The generated config must expose Controls / OpenMenuKey with the F5 default");
            File.WriteAllText(path, original.Replace("OpenMenuKey = F5", "OpenMenuKey = F8"));
            Config.Reload();
            Frame(KeyCode.F5);
            Check(CurrentPage == lobby, "Old shortcut still opens the editor after a config reload");
            Frame(KeyCode.F8);
            Check(hudMenu != null && CurrentPage == hudMenu.Page, "Configured shortcut did not open the editor");
            Frame(seconds: .25f);
            Check(CurrentPage.transform.localPosition.y > 0, "A long frame skipped the opening slide");
            Visible.Single(b => b.Caption == "Only Level").Click();
            Check(nativePreset.Value == "Default", "A moving button received a click");
            Frame(KeyCode.F8);
            Check(CurrentPage == lobby, "Configured shortcut did not close the editor");

            openMenuKey.Value = "None";
            Frame(KeyCode.F8);
            Frame();
            Check(CurrentPage == lobby && hudMenu == null, "Disabled shortcut opened the editor");
            openMenuKey.Value = "F11";
            Frame(KeyCode.F11);
            Check(nativeEnabled.Value && CurrentPage == lobby, "HUD toggle lost priority on duplicate shortcuts");
            Frame(KeyCode.F11);
            Check(!nativeEnabled.Value && CurrentPage == lobby, "HUD toggle did not restore visibility");
            openMenuKey.Value = "F5";
        }

        private void TestLanguages()
        {
            Click("English");
            Check(Visible.Length == 22, "Expected 21 language buttons and Back");
            Frame(back: true);
            Check(nativeLanguage.Value == "en" && Visible.Any(b => b.Caption == "Appearance"), "Esc didn't cancel language selection");
            string preset = nativePreset.Value;
            foreach (string code in NativeHudLanguage.Codes)
            {
                Click(NativeHudLanguage.Name(nativeLanguage.Value));
                Click(NativeHudLanguage.Name(code));
                Check(nativeLanguage.Value == code && NativeHud.Preview.Options.Language == code
                    && nativePreset.Value == preset && File.ReadAllText(Config.ConfigFilePath).Contains("Language = " + code),
                    $"Language or preset didn't persist for {code}");
                foreach (string tab in new[] { "Presets", "Layout", "Information", "Monsters", "Effects", "Upgrades", "Appearance" })
                {
                    Click(NativeHudLanguage.Text(code, tab));
                    if (tab == "Upgrades")
                        Check(Visible.Any(b => b.Caption == "-  " + NativeHudLanguage.Text(code, "Upgrade.strength")),
                            $"Lost upgrade label or selection for {code}");
                }
            }
            Click(NativeHudLanguage.Name(nativeLanguage.Value));
            Click("Русский");
        }

        internal void TestEditor(string path)
        {
            Config = new ConfigFile(path, false);
            BindPresetControls();
            showDetectionBar = BindNativeToggle("Detection", "ShowDetectionBar", true, "", 100);
            InitializeNativeHud();
            nativeLanguage.Value = "en";
            TestSettingsTip();
            nativeEnabled.Value = false;
            var lobby = MenuPage.Open(MenuPageIndex.Lobby);
            TestShortcuts(path, lobby);
            SemiFunc.Typing = true;
            Frame(KeyCode.F5);
            SemiFunc.Typing = false;
            MenuPageTwoOptions.instance = true;
            Frame(KeyCode.F5);
            MenuPageTwoOptions.instance = false;
            Check(CurrentPage == lobby, "Opened over a text field or dialog");
            OpenEditor();
            var editor = CurrentPage;
            Check(editor.underneath == lobby && nativeHud.Suppressed && NativeHud.Preview.Options.Enabled &&
                !nativeEnabled.Value, "Preview or page stack incorrect");
            TestZoom();
            TestHudDrag();
            TestAlertControls();
            Click("Only Level");
            Check(!NativeHud.Preview.Options.ShowMonsters && nativeScale.Value == 1.15f, "Preset not applied live");
            Click("Save");
            Click("Default");
            Click("Save");
            Frame(back: true);
            Click("Load");
            Check(nativeScale.Value == 1.15f && CurrentPage == editor, "Back should cancel overwrite");
            Click("Legacy");
            Click("Save");
            Click("Overwrite?");
            Click("Default");
            Click("Load");
            Check(!NativeHud.Preview.Options.GameStyle && !nativeGameUIEffects.Value, "Overwrite failed");
            Click("Default");

            string[] english = { "Presets", "Appearance", "Layout", "Information", "Monsters", "Effects", "Upgrades" };
            foreach (string tab in english) Click(tab);
            Click("+  Strength");
            Check(NativeHud.Preview.Options.HiddenUpgrades.Contains("strength"), "Upgrade visibility did not refresh");
            Click("Count");
            Click("Descending");
            Check(nativeUpgradeSortBy.Value == "Color" && nativeUpgradeSortOrder.Value == "Ascending", "Sorting failed");
            Click("Layout");
            Click("Strip");
            Click("+", 3);
            Check(nativeColumns.Value == 5 && nativeStripColumns.Value == 11, "Changed wrong row length");
            Click("Grid");
            Click("-", 3);
            Check(nativeStripColumns.Value == 10 && nativeColumns.Value == 5, "Grid setting lost");
            Click("Top");
            Input.Shift = true;
            for (int i = 0; i < 4; i++) Click("+", 2);
            Check(nativeScale.Value == 2, "Scale was not clamped");
            Click("200%");
            Input.Shift = false;
            Check(nativeScale.Value == 1 && nativePreset.Value == "Custom", "Numeric reset failed");
            nativeScale.Value = .75f;
            Frame();
            Check(Visible.Any(b => b.Caption == "75%"), "External edits did not refresh");
            Click("Full screen");
            Check(Visible.Length == 1 && NativeHud.Preview.Viewport == null, "Full-screen preview failed");
            var otherMod = MenuPage.Open(MenuPageIndex.Other, true);
            Frame(back: true);
            Check(CurrentPage == otherMod && hudMenu != null, "Stole Back from another mod");
            UpdateHudMenu(false);
            otherMod.PageStateSet(MenuPage.PageState.Closing);
            MenuManager.instance.current = editor;
            RefreshHudMenu();
            Check(CurrentPage == editor && Visible.Length == 1, "Back closed two pages in one frame");
            Frame(back: true);
            Check(CurrentPage == editor && NativeHud.Preview.Viewport != null, "Back didn't restore editor");
            Click("Appearance");
            TestLanguages();
            foreach (string tab in new[] { "Пресеты", "Внешний вид", "Раскладка", "Информация", "Монстры", "Эффекты", "Улучшения" })
                Click(tab);
            Click("-  Сила");
            Check(!NativeHud.Preview.Options.HiddenUpgrades.Contains("strength"), "Russian upgrade control failed");
            Click("Монстры");
            Click("Вкл", 2);
            Check(!showDetectionBar.Value, "Detection toggle failed");
            var stale = Visible.Single(b => b.Caption == "Раскладка");
            Frame(back: true);
            Check(CurrentPage == lobby && NativeHud.Preview.Disposed && hudMenu == null, "Failed to return to lobby");
            stale.Click();
            Frame();
            Check(!nativeHud.Suppressed && !nativeEnabled.Value, "Master visibility changed");

            // Closing with Esc should remember Monsters. A callback from the previous page must not change it.
            OpenEditor();
            Check(Visible.Count(b => b.Caption is "Вкл" or "Выкл") == 9, "Esc lost the Monsters tab");
            string unchanged = File.ReadAllText(path);
            foreach (string tab in new[] { "Улучшения", "Информация", "Пресеты", "Эффекты", "Внешний вид", "Монстры", "Раскладка" })
            {
                Click(tab);
                var expected = Visible.Select(b => b.Caption).ToArray();
                if (tab == "Раскладка") Click("Во весь экран");
                Frame(KeyCode.F5);
                Check(CurrentPage == lobby, "F5 did not close the editor");
                OpenEditor();
                Check(Visible.Select(b => b.Caption).SequenceEqual(expected), $"F5 failed to restore {tab}");
            }
            Click("Назад   Esc");
            OpenEditor();
            Check(Visible.Any(b => b.Caption == "75%"), "Back button lost the Layout tab");
            ResetHudMenuForLevel();
            Check(hudMenu == null && NativeHud.Preview.Disposed, "Level load left the old editor open");
            OpenEditor();
            Check(Visible.Any(b => b.Caption == "Только уровень"), "New level did not start on Presets");
            Check(File.ReadAllText(path) == unchanged, "Tab navigation changed the saved configuration");
            Click("Улучшения");
            Frame(KeyCode.F5);
            ResetHudMenuForLevel();

            foreach (var page in new[] { MenuPageIndex.Escape, MenuPageIndex.Main })
            {
                var previous = MenuPage.Open(page);
                OpenEditor(page == MenuPageIndex.Escape ? 1f / 30 : 1f / 144);
                Check(CurrentPage.underneath == previous, "Wrong parent page");
                Check(Visible.Any(b => b.Caption == "Только уровень"), "Closed editor kept its tab across levels");
                Check(NativeHud.Preview.Zoom.Factor == 1, "Zoom leaked into a new menu session");
                Frame(KeyCode.F5);
                Check(CurrentPage == previous, "Failed to restore parent");
            }
            MenuManager.instance.current = null;
            GameDirector.instance.currentState = GameDirector.gameState.Load;
            Frame(KeyCode.F5);
            Check(!CurrentPage, "Opened while loading");
            GameDirector.instance.currentState = GameDirector.gameState.Main;
            OpenEditor();
            Check(CurrentPage && !CurrentPage.underneath, "In-run editor failed");
            MenuManager.instance.current = null;
            Frame();
            Check(hudMenu == null && NativeHud.Preview.Disposed, "Page loss leaked preview");
            DisposeNativeConfig();
            var saved = new ConfigFile(path, false);
            Check(!saved.Bind("General", "Enabled", true).Value && saved.Bind("Layout", "Scale", 1f).Value == .75f &&
                saved.Bind("Appearance", "Language", "en").Value == "ru", "Edits not saved to disk");
            Console.WriteLine($"Menu checks passed across {frames} simulated frames.");
        }
    }
}
