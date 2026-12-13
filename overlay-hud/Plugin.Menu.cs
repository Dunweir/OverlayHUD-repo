using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private HudMenu hudMenu;
        private int hudMenuTab;
        private MenuPage closingHudPage;
        private volatile bool menuDirty;

        private static MenuPage CurrentPage => MenuManager.instance
            ? GameUiFields.CurrentMenuPage?.GetValue(MenuManager.instance) as MenuPage : null;

        private static bool DialogOpen => MenuPageTwoOptions.instance || MenuPagePopUp.instance ||
            MenuPagePopUpTextInput.instance;

        private void UpdateHudMenu(bool toggle)
        {
            if (!toggle && hudMenu == null) return;
            try
            {
                if (!MenuManager.instance || !MenuHolder.instance || !InputManager.instance ||
                    !GameDirector.instance || GameUiFields.CurrentMenuPage == null)
                {
                    CloseHudMenu();
                    return;
                }
                var current = CurrentPage;
                if (hudMenu != null)
                {
                    bool onTop = HudMenuOnTop(current);
                    if (hudMenu != null) hudMenu.AcceptBack = onTop;
                    if (!onTop) return;
                    GameDirector.instance.SetDisableEscMenu(.12f);
                    if (toggle) CloseHudMenu();
                    return;
                }

                if (closingHudPage || DialogOpen || !SemiFunc.NoTextInputsActive()) return;
                // Don't interrupt key capture, other mods' pages, loading or results.
                if (!current && GameDirector.instance.currentState != GameDirector.gameState.Main) return;
                if (current && current.menuPageIndex != MenuPageIndex.Main &&
                    current.menuPageIndex != MenuPageIndex.Lobby && current.menuPageIndex != MenuPageIndex.Escape) return;
                hudMenu = new HudMenu(this);
                hudMenu.Open(current);
                GameDirector.instance.SetDisableEscMenu(.12f);
            }
            catch (Exception error) { HudMenuError(error); }
        }

        private bool HudMenuOnTop(MenuPage current)
        {
            if (hudMenu.Page && current == hudMenu.Page && !DialogOpen) return true;
            // A game dialog or another mod can temporarily cover this page. Keep
            // the stack intact and let the topmost page handle Back and clicks.
            if (hudMenu.Page && current && (current == hudMenu.Page ||
                GameUiFields.UnderlyingPage?.GetValue(current) as MenuPage == hudMenu.Page))
                hudMenu.Suspend();
            else CloseHudMenu();
            return false;
        }

        private void RefreshHudMenu()
        {
            try
            {
                // Consume Back after the game's page updates, before restoring the previous page.
                if (!HudMenuOnTop(CurrentPage)) return;
                if (hudMenu.AcceptBack && SemiFunc.InputDown(InputKey.Back)) hudMenu.Back();
                if (hudMenu != null) hudMenu.Refresh();
            }
            catch (Exception error) { HudMenuError(error); }
        }

        private void HudMenuError(Exception error)
        {
            CloseHudMenu();
            Logger.LogError("OverlayHUD menu failed: " + error);
        }

        private void ResetHudMenuForLevel()
        {
            CloseHudMenu();
            hudMenuTab = 0;
        }

        private void CloseHudMenu()
        {
            var menu = hudMenu;
            hudMenu = null;
            if (menu == null) return;
            closingHudPage = menu.Page;
            try
            {
                menu.DisposePreview();
                if (!closingHudPage) return;
                var manager = MenuManager.instance;
                if (manager && CurrentPage == closingHudPage)
                    manager.PageReactivatePageUnderThisPage(closingHudPage);
                if (manager && closingHudPage.gameObject.activeInHierarchy)
                    closingHudPage.PageStateSet(MenuPage.PageState.Closing);
                else
                {
                    // An incomplete page has no Update to finish its closing animation.
                    if (manager && CurrentPage == closingHudPage) manager.PageSetCurrent(default, null);
                    if (manager) manager.PageRemove(closingHudPage);
                    Destroy(closingHudPage.gameObject);
                }
            }
            catch (Exception error)
            {
                if (closingHudPage) Destroy(closingHudPage.gameObject);
                Logger.LogError("Could not close OverlayHUD menu: " + error);
            }
        }

        private sealed partial class HudMenu
        {
            private readonly Plugin mod;
            private readonly NativeMenuUI ui = new NativeMenuUI();
            private readonly List<Action> bindings = new List<Action>();
            private readonly NativeHudPreview example = new NativeHudPreview(Time.realtimeSinceStartup);
            private readonly NativePreviewZoom zoom = new NativePreviewZoom();
            private NativeHud preview;
            private RectTransform editor, previewFrame, viewport, previewBack;
            private Vector2? dragFrom;
            private bool fullScreen;
            private int tabCount;
            private string confirming;
            internal MenuPage Page { get; private set; }
            internal bool AcceptBack;

            internal HudMenu(Plugin plugin) => mod = plugin;

            private string T(string ru, string en) => mod.nativeLanguage.Value == "ru" ? ru : en;

            private void Label(Transform parent, int x, int y, int w, int h, int size, Func<string> caption,
                TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool dim = false)
            {
                var label = ui.Text(parent, x, y, w, h, size, align);
                label.color = dim ? NativeMenuUI.Dim : Color.white;
                bindings.Add(() => label.text = caption());
            }

            private void Button(Transform parent, int x, int y, int w, int h, int size, Func<string> caption,
                Action click, Func<bool> selected = null, Func<bool> enabled = null, bool repeat = false)
            {
                var control = ui.Button(parent, x, y, w, h, size, () =>
                {
                    try
                    {
                        if (mod.hudMenu != this || !Page || CurrentPage != Page || DialogOpen ||
                            (enabled != null && !enabled())) return;
                        click();
                        mod.menuDirty = true;
                    }
                    catch (Exception error) { mod.HudMenuError(error); }
                }, repeat);
                bindings.Add(() => control.Set(caption(), selected == null ? Color.white :
                    selected() ? ui.Accent : NativeMenuUI.Dim, enabled == null || enabled()));
            }

            internal void Open(bool onTop)
            {
                Page = NativeMenuUI.OpenPage(onTop);
                var root = Page.transform;
                ui.Background(root);
                editor = NativeMenuUI.Group(root, "Editor", 0, 0, 720, 405);
                ui.Panel(editor, 20, 50, 317, 269);
                ui.Panel(editor, 345, 50, 352, 269);
                Page.menuHeader = ui.Text(editor, 24, 360, 146, 34, 32, heading: true);
                Page.menuHeader.text = "OverlayHUD";
                Label(editor, 177, 360, 287, 34, 21, () => T("Пресет   ", "Preset   ") + mod.nativePreset.Value);
                Button(editor, 476, 362, 217, 30, 21, () =>
                    (mod.toggleOverlayShortcut.MainKey == KeyCode.None ? "" : mod.toggleOverlayShortcut + "    ") +
                    (mod.nativeEnabled.Value ? T("HUD включён", "HUD enabled") : T("HUD выключен", "HUD disabled")),
                    () => mod.nativeEnabled.Value = !mod.nativeEnabled.Value, () => mod.nativeEnabled.Value);
                BuildPreview();
                BuildSettings();
                Button(editor, 20, 12, 118, 29, 21, () => T("Назад   Esc", "Back   Esc"), Back);
                Label(editor, 148, 12, 286, 29, 18, () => T("Автосохранение включено", "Changes save automatically"), dim: true);
                Label(editor, 438, 12, 255, 29, 18, () => T("Игра продолжается", "The game keeps running"),
                    TextAlignmentOptions.MidlineRight);
                mod.menuDirty = true;
                Refresh();
                // Awake discovers the selection box and button parents. Start uses this
                // resting position for the stock page transition after OnEnable resets it.
                Page.gameObject.SetActive(true);
                Page.transform.localPosition = Vector3.zero;
            }

            private void BuildPreview()
            {
                Label(editor, 35, 278, 60, 30, 22, () => T("Пример", "Preview"));
                Button(editor, 98, 279, 27, 28, 22, () => "-", () => zoom.Step(-1),
                    enabled: () => zoom.Factor > 1, repeat: true);
                Button(editor, 128, 279, 42, 28, 19, () => zoom.Factor.ToString("0.#", CultureInfo.InvariantCulture) + "x",
                    zoom.Reset, () => zoom.Factor > 1);
                Button(editor, 173, 279, 27, 28, 22, () => "+", () => zoom.Step(1),
                    enabled: () => zoom.Factor < NativePreviewZoom.Maximum, repeat: true);
                Button(editor, 204, 279, 118, 28, 19, () => T("Во весь экран", "Full screen"), () =>
                {
                    confirming = null;
                    dragFrom = null;
                    fullScreen = true;
                });
                previewFrame = NativeMenuUI.Group(editor, "Preview", 34, 107, 288, 162);
                var background = previewFrame.gameObject.AddComponent<Image>();
                background.color = new Color(.035f, .046f, .055f, .83f);
                background.raycastTarget = false;
                previewFrame.gameObject.AddComponent<RectMask2D>();
                viewport = NativeMenuUI.Group(previewFrame, "Viewport", 0, 0, 1920, 1080);
                viewport.anchorMin = viewport.anchorMax = viewport.pivot = new Vector2(.5f, .5f);
                viewport.anchoredPosition = Vector2.zero;
                previewBack = NativeMenuUI.Group(Page.transform, "Back", 0, 0, 190, 31);
                ui.Panel(previewBack, 0, 0, 190, 31);
                Button(previewBack, 4, 2, 182, 27, 19, () => T("К настройкам   Esc", "Settings   Esc"), Back);
                preview = new NativeHud(example.State, mod.GetNativeOptions(), assets: mod.nativeHud);
            }

            private void UpdatePreviewInput()
            {
                if (!Input.GetMouseButton(0)) dragFrom = null;
                float wheel = Input.mouseScrollDelta.y;
                bool pressed = Input.GetMouseButtonDown(0);
                if (wheel == 0 && !pressed && !dragFrom.HasValue) return;

                // Use the same coordinates as the game's menu buttons, including
                // the UI camera and letterboxing on non-16:9 displays.
                Vector2 mouse = SemiFunc.UIMouseGetLocalPositionWithinRectTransform(previewFrame);
                if (previewFrame.rect.Contains(mouse))
                {
                    if (wheel != 0)
                    {
                        Vector2 point = mouse - previewFrame.rect.center;
                        zoom.Step(Math.Sign(wheel), point.x, point.y);
                        mod.menuDirty = true;
                    }
                    if (pressed && zoom.Factor > 1) dragFrom = mouse;
                }
                if (dragFrom is Vector2 previous)
                {
                    zoom.Pan(mouse.x - previous.x, mouse.y - previous.y);
                    dragFrom = mouse;
                }
            }

            internal void Back()
            {
                if (fullScreen) fullScreen = false;
                else if (confirming != null) confirming = null;
                else mod.CloseHudMenu();
                mod.menuDirty = true;
            }

            internal void Suspend()
            {
                dragFrom = null;
                if (!fullScreen) return;
                preview.SetPreviewViewport(viewport, zoom);
                previewBack.gameObject.SetActive(false);
                mod.menuDirty = true;
            }

            internal void Refresh()
            {
                if (!fullScreen && previewFrame.gameObject.activeInHierarchy) UpdatePreviewInput();
                if (mod.menuDirty)
                {
                    mod.menuDirty = false;
                    mod.nativePresets.ApplyPending();
                    var options = mod.GetNativeOptions();
                    preview.Configure(options.ForPreview());
                    preview.SetPreviewViewport(fullScreen ? null : viewport, zoom);
                    editor.gameObject.SetActive(!fullScreen);
                    previewBack.gameObject.SetActive(fullScreen);
                    previewBack.anchoredPosition = new Vector2(options.Alignment == "Left" ? 507 : 21,
                        options.AnchorToBottom ? 359 : 14);
                    foreach (var update in bindings) update();
                }
                float now = Time.realtimeSinceStartup;
                example.Advance(now, mod.nativeLanguage.Value);
                preview.Tick(now);
            }

            internal void DisposePreview() => preview?.Dispose();
        }
    }
}
