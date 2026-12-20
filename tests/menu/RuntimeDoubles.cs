// Run the actual editor, config bindings and presets. Stand in for Unity's page
// stack and rendering so button callbacks and bounds can be tested without R.E.P.O.
using BepInEx.Configuration;
using TMPro;
using UnityEngine;

namespace UnityEngine
{
    internal enum KeyCode { None, F5, F8, F11, LeftShift, RightShift }
    internal static class Input
    {
        internal static KeyCode Down;
        internal static bool Shift;
        internal static Vector2 mouseScrollDelta;
        internal static bool Pressed, Held;
        internal static bool GetMouseButtonDown(int button) => button == 0 && Pressed;
        internal static bool GetMouseButton(int button) => button == 0 && Held;
        internal static bool GetKey(KeyCode key) => Shift && key == KeyCode.LeftShift;
    }
    internal static class Application { internal static bool isFocused = true; }
    internal static class Time
    {
        internal static float realtimeSinceStartup, unscaledDeltaTime;
        internal static int frameCount;
    }
    internal record struct Vector2(float x, float y)
    {
        internal static Vector2 zero => default;
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
    }
    internal record struct Rect(float x, float y, float width, float height)
    {
        internal Rect(float width, float height) : this(0, 0, width, height) { }
        internal Vector2 center => new(x + width / 2, y + height / 2);
        internal bool Contains(Vector2 p) => p.x >= x && p.x < x + width && p.y >= y && p.y < y + height;
    }
    internal record struct Vector3(float x, float y, float z) { internal static Vector3 zero => default; }
    internal class CanvasGroup { internal float alpha = 1; }
    internal record struct Color(float R, float G, float B, float A) { internal static Color white => default; }
    internal class Transform
    {
        internal Transform parent;
        internal Vector3 localPosition;
        internal Transform gameObject => this;
        internal bool activeInHierarchy => active && (parent?.activeInHierarchy ?? true);
        private bool active = true;
        internal void SetActive(bool value) => active = value;
        internal T AddComponent<T>() where T : new() => new T();
    }
    internal sealed class RectTransform : Transform
    {
        internal Rect rect;
        internal Vector2 anchorMin, anchorMax, pivot, anchoredPosition;
        internal Vector2 Position => parent is RectTransform p
            ? new(anchoredPosition.x + p.Position.x, anchoredPosition.y + p.Position.y) : anchoredPosition;
    }
}

namespace UnityEngine.UI
{
    internal class Image { internal Color color; internal bool raycastTarget; }
    internal class RectMask2D { }
}

namespace TMPro
{
    internal enum TextAlignmentOptions { MidlineLeft, MidlineRight, Midline }
    internal class TextMeshProUGUI { internal Color color; internal string text; }
}

namespace OverlayHUD
{
    internal enum MenuPageIndex { Main, Escape, Lobby, Settings, Editor, Other }
    internal class MenuPage
    {
        internal enum PageState { Closing }
        internal MenuPageIndex menuPageIndex;
        internal MenuPage underneath;
        internal TextMeshProUGUI menuHeader;
        internal bool disableIntroAnimation;
        internal readonly CanvasGroup Group = new();
        internal T GetComponent<T>() where T : class => Group as T;
        internal readonly Transform transform = new();
        internal Transform gameObject => transform;
        internal static MenuPage Open(MenuPageIndex type, bool onTop = false)
        {
            var manager = MenuManager.instance;
            return manager.current = new MenuPage { menuPageIndex = type, underneath = onTop ? manager.current : null };
        }
        internal void PageStateSet(PageState state)
        {
            if (MenuManager.instance.current == this) MenuManager.instance.current = null;
            transform.SetActive(false);
        }
        public static implicit operator bool(MenuPage p) => p?.transform.activeInHierarchy == true;
    }

    internal class MenuManager
    {
        internal static readonly MenuManager instance = new();
        public MenuPage current;
        public static implicit operator bool(MenuManager manager) => manager != null;
        internal void PageReactivatePageUnderThisPage(MenuPage page) => current = page.underneath;
        internal void PageSetCurrent(MenuPageIndex page, MenuPage replacement) => current = replacement;
        internal void PageRemove(MenuPage page) { }
    }
    internal class GameDirector
    {
        internal enum gameState { Main, Load }
        internal static readonly GameDirector instance = new();
        internal gameState currentState;
        internal void SetDisableEscMenu(float time) { }
        public static implicit operator bool(GameDirector director) => director != null;
    }
    internal static class MenuHolder { internal static bool instance = true; }
    internal static class InputManager { internal static bool instance = true; }
    internal static class MenuPageTwoOptions { internal static bool instance = false; }
    internal static class MenuPagePopUp { internal static bool instance = false; }
    internal static class MenuPagePopUpTextInput { internal static bool instance = false; }
    internal enum InputKey { Back }
    internal static class SemiFunc
    {
        internal static bool RunIsTutorial() => false;
        internal static bool RunIsArena() => false;
        internal static bool Back, Typing;
        internal static Vector2 Mouse;
        internal static Vector2 UIMouseGetLocalPositionWithinRectTransform(RectTransform frame) => Mouse - frame.Position;
        internal static bool NoTextInputsActive() => !Typing;
        internal static bool InputDown(InputKey key) => Back;
    }
    internal static class GameUiFields
    {
        internal static readonly System.Reflection.FieldInfo CurrentMenuPage = typeof(MenuManager).GetField("current");
        internal static readonly System.Reflection.FieldInfo UnderlyingPage = typeof(MenuPage).GetField("underneath",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    }
    internal record struct KeyboardShortcut(KeyCode MainKey)
    {
        internal static KeyboardShortcut Deserialize(string value) => new(Enum.Parse<KeyCode>(value));
        internal bool IsDown() => MainKey != KeyCode.None && MainKey == Input.Down;
        public override string ToString() => MainKey.ToString();
    }

    internal sealed class NativeTipPanel
    {
        internal static bool Ready = true;
        internal string Message;
        internal bool Visible => Message != null;
        internal bool InMenu;
        internal float Progress;
        internal void Show(string message, MenuPageIndex? page) => (Message, InMenu) = (message, page.HasValue);
        internal void Animate(float progress, float reveal) => Progress = progress;
        internal void Hide() => Message = null;
    }

    internal class NativeMenuUI
    {
        internal static (NativeHudLayout.Guide X, NativeHudLayout.Guide Y)? VisibleGuides;
        internal class Guides
        {
            internal Guides(RectTransform viewport) { }
            internal void Show(float scale, NativeHudLayout.Guide x, NativeHudLayout.Guide y) => VisibleGuides = (x, y);
            internal void Hide() => VisibleGuides = null;
        }
        internal static Color Dim => default;
        internal Color Accent => default;
        internal static readonly List<Control> Buttons = new();
        internal static MenuPage OpenPage(bool onTop)
        {
            Buttons.Clear();
            return MenuPage.Open(MenuPageIndex.Editor, onTop);
        }
        internal static RectTransform Group(Transform parent, string name, int x, int y, int w, int h) =>
            new() { parent = parent, anchoredPosition = new(x, y), rect = new(w, h) };
        internal void Background(Transform page) { }
        internal void Panel(Transform parent, int x, int y, int w, int h) { }
        internal TextMeshProUGUI Text(Transform parent, int x, int y, int w, int h, int size,
            TextAlignmentOptions align = default, bool heading = false) => new();
        internal record Control(RectTransform Rect, int Width, int Height, Action Click)
        {
            internal string Caption;
            internal bool Enabled;
            internal float X => Rect.Position.x;
            internal float Y => Rect.Position.y;
            internal void Set(string caption, Color tint, bool enabled) => (Caption, Enabled) = (caption, enabled);
        }
        internal Control Button(Transform parent, int x, int y, int width, int height, int size, Action click, bool repeat)
        {
            var button = new Control(Group(parent, "", x, y, width, height), width, height, click);
            Buttons.Add(button);
            return button;
        }
    }

    internal class NativeHud
    {
        internal static NativeHud Preview;
        internal bool Suppressed, Disposed;
        internal RectTransform Viewport;
        internal NativePreviewZoom Zoom;
        internal NativeHudOptions Options;
        internal Rect HudBounds;
        internal Vector2? PreviewHudPosition;
        internal Vector2? PreviewAlertOffset;
        internal (float X, float Y, bool Below) AlertAnchor;
        internal Rect PreviewAlertBounds;
        internal NativeHud(NativeHudState state, NativeHudOptions options, Action<string> log = null, NativeHud assets = null)
        {
            Options = options;
            if (log == null) Preview = this;
        }
        internal void Configure(NativeHudOptions options) => Options = options;
        internal void SetPreviewViewport(RectTransform rect, NativePreviewZoom zoom) => (Viewport, Zoom) = (rect, zoom);
        internal void Tick(float now, bool suppressed = false)
        {
            Suppressed = suppressed;
            if (Viewport == null) return;
            var frame = ((RectTransform)Viewport.parent).rect;
            float left = PreviewHudPosition?.x ?? NativeHudLayout.HorizontalOrigin(Options.Alignment, 1920, 700) + Options.OffsetX;
            float top = PreviewHudPosition?.y ?? NativeHudLayout.ClampY(Options.OffsetY, 1080, 200,
                Options.AnchorToBottom, Options.CenterVertically);
            HudBounds = new Rect(610 + NativeHudLayout.ClampX(left - 610, 1920, 700), top, 700, 200);
            Zoom.Fit(frame.width, frame.height, 1920, 1080, HudBounds.center.x - 960, 540 - HudBounds.center.y, 700, 200);
            var shift = PreviewAlertOffset ?? new Vector2(Options.AlertOffsetX, Options.AlertOffsetY);
            AlertAnchor = NativeAlertLayout.Anchor(1920, 1080, HudBounds.x, HudBounds.y, 700, 200, Options.AnchorAlertsToScreen, shift.y);
            PreviewAlertBounds = !Options.ShowDestroyedItemAlerts ? default : new Rect(
                NativeAlertLayout.Position(AlertAnchor.X, shift.x, 1920, 300),
                NativeAlertLayout.Position(AlertAnchor.Y, shift.y, 1080, 37), 300, 37);
        }
        internal void Dispose() => Disposed = true;
    }
    public sealed partial class Plugin
    {
        private class Log
        {
            internal void LogInfo(string message) { }
            internal void LogWarning(string message) => throw new Exception(message);
            internal void LogError(string message) => throw new Exception(message);
        }
        private readonly Log Logger = new();
        private static readonly HudNameLocalization LocalizedHudNames = new();
        private ConfigFile Config;
        private ConfigEntry<bool> showDetectionBar, hideInPauseMenu;
        private readonly object oldHudSettings = null;
        private bool gameplayActive = true;
        private static bool IsLocalGameplayReady() => true;
        private void RefreshCosmeticBoxes(float time) { }
        private void MoveConfigEntry(object old, params string[] keys) => throw new NotSupportedException();
        private static void Destroy(Transform t) => t.SetActive(false);
    }
}
