using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Guide = OverlayHUD.NativeHudLayout.Guide;

namespace OverlayHUD
{
    // Match the native menu used by StreamQueue. Clone only the game's controls,
    // leaving focus, sound, selection, cursor and page transitions to MenuManager.
    internal sealed class NativeMenuUI
    {
        private const MenuPageIndex PageIndex = (MenuPageIndex)(-3241661);
        private readonly MenuPageTwoOptions dialog;
        private readonly TextMeshProUGUI title;
        private readonly Image panel;
        private readonly RawImage shade;
        private readonly MenuSelectionBox selection;
        internal Color Accent => title.color;
        internal static readonly Color Dim = new Color(.69f, .69f, .69f);

        internal NativeMenuUI()
        {
            var entry = MenuManager.instance.menuPages.Find(p => p.menuPageIndex == MenuPageIndex.PopUpTwoOptions);
            if (entry == null || !entry.menuPage) throw new InvalidOperationException("Missing game menu template.");
            var prefab = entry.menuPage;
            dialog = prefab.GetComponent<MenuPageTwoOptions>();
            title = prefab.GetComponent<MenuPage>().menuHeader;
            panel = prefab.transform.Find("Panel")?.GetComponent<Image>();
            shade = prefab.transform.Find("Background")?.GetComponent<RawImage>();
            selection = prefab.GetComponentInChildren<MenuSelectionBox>(true);
            if (!dialog || !dialog.bodyTextMesh || !dialog.option1Button || !title || !panel || !shade || !selection)
                throw new InvalidOperationException("Missing game menu controls.");
        }

        internal static MenuPage OpenPage(bool onTop)
        {
            var manager = MenuManager.instance;
            var template = Group(MenuHolder.instance.transform, "OverlayHUD.Settings", 0, 0, 720, 405);
            template.gameObject.SetActive(false);
            var entry = new MenuManager.MenuPages { menuPageIndex = PageIndex, menuPage = template.gameObject };
            try
            {
                var page = template.gameObject.AddComponent<MenuPage>();
                page.menuPageIndex = PageIndex;
                page.onPageEnd = new UnityEvent();
                manager.menuPages.Add(entry);
                return onTop ? manager.PageOpenOnTop(PageIndex) : manager.PageOpen(PageIndex);
            }
            finally
            {
                manager.menuPages.Remove(entry);
                Object.Destroy(template.gameObject);
            }
        }

        // Game menu coordinates begin at the lower left of a 720 x 405 page.
        internal static void Place(RectTransform rect, int x, int y, int width, int height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition3D = new Vector3(x, y, 0);
        }

        internal static RectTransform Group(Transform parent, string name, int x, int y, int width, int height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            Place(rect, x, y, width, height);
            return rect;
        }

        // Child of the virtual screen so the frame's mask clips the guides at every zoom.
        internal sealed class Guides
        {
            private readonly RectTransform viewport, root;
            private readonly Image[] lines = new Image[6];

            internal Guides(RectTransform viewport)
            {
                this.viewport = viewport;
                root = Group(viewport, "Alignment guides", 0, 0, 0, 0);
                root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
                for (int i = 0; i < lines.Length; i++)
                {
                    var rect = Group(root, "Guide", 0, 0, 0, 0);
                    rect.pivot = new Vector2(.5f, .5f);
                    lines[i] = rect.gameObject.AddComponent<Image>();
                    lines[i].raycastTarget = false;
                }
            }

            internal void Hide() => root.gameObject.SetActive(false);

            internal void Show(float scale, Guide x, Guide y)
            {
                root.gameObject.SetActive(true);
                root.SetAsLastSibling();
                float w = viewport.rect.width - 2 * NativeHudLayout.SafeMargin;
                float h = viewport.rect.height - 2 * NativeHudLayout.SafeMargin;
                for (int i = 0; i < lines.Length; i++)
                {
                    bool vertical = i < 3;
                    int slot = i % 3;
                    bool snapped = (vertical ? x : y) == (Guide)(slot + 1);
                    float thickness = (snapped ? 1f : .5f) / scale;
                    float direction = (slot - 1) * .5f;
                    var line = lines[i];
                    line.color = snapped ? new Color(1f, .65f, .15f, .95f) :
                        new Color(.6f, .9f, 1f, slot == 1 ? .35f : .6f);
                    line.rectTransform.sizeDelta = vertical ? new Vector2(thickness, h) : new Vector2(w, thickness);
                    line.rectTransform.anchoredPosition = vertical ? new Vector2(direction * w, 0) : new Vector2(0, -direction * h);
                }
            }
        }

        internal void Background(Transform page)
        {
            var background = Object.Instantiate(shade, page, false);
            background.raycastTarget = false;
            Place(background.rectTransform, 0, 0, 720, 405);
            Object.Instantiate(selection, page, false);
        }

        internal void Panel(Transform parent, int x, int y, int width, int height)
        {
            var image = Object.Instantiate(panel, parent, false);
            image.raycastTarget = false;
            Place(image.rectTransform, x, y, width, height);
        }

        private static void Format(TextMeshProUGUI label, int size, TextAlignmentOptions alignment)
        {
            label.raycastTarget = false;
            label.richText = false;
            label.parseCtrlCharacters = false;
            var font = NativeHudFonts.Multilingual;
            if (font && label.font != font) label.font = font;
            label.useTextShaper = true;
            label.autoSetTextDirection = true;
            label.margin = new Vector4(0, -.32f * size, 0, -.32f * size);
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = label.fontSize = size;
        }

        internal TextMeshProUGUI Text(Transform parent, int x, int y, int width, int height, int size,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool heading = false)
        {
            var label = Object.Instantiate(heading ? title : dialog.bodyTextMesh, parent, false);
            Place(label.rectTransform, x, y, width, height);
            Format(label, size, align);
            return label;
        }

        internal sealed class Control
        {
            private readonly MenuButton button;
            private readonly MenuSelectableElement selectable;
            private readonly TextMeshProUGUI label;

            internal Control(MenuButton button, MenuSelectableElement selectable, TextMeshProUGUI label)
            {
                this.button = button;
                this.selectable = selectable;
                this.label = label;
            }

            internal void Set(string caption, Color tint, bool enabled)
            {
                label.text = caption;
                selectable.interactable = enabled;
                button.colorNormal = enabled ? tint : Color.gray * .65f;
                if (!enabled) label.color = button.colorNormal;
            }
        }

        internal Control Button(Transform parent, int x, int y, int width, int height, int size,
            UnityAction action, bool repeat)
        {
            var button = Object.Instantiate(dialog.option1Button, parent, false);
            Place((RectTransform)button.transform, x, y, width, height);
            // Remove serialized actions too. MenuButton invokes this event through the game's input loop.
            var click = button.GetComponent<Button>();
            click.onClick = new Button.ButtonClickedEvent();
            click.onClick.AddListener(action);
            click.image.raycastTarget = false;
            click.navigation = new Navigation { mode = Navigation.Mode.None };
            var selectable = button.GetComponent<MenuSelectableElement>();
            selectable.navigation = Navigation.defaultNavigation;
            button.rectTransformSelection = (RectTransform)button.transform;
            button.resizeButton = false;
            button.doButtonEffect = button.doHoverEffect = button.customHoverArea = true;
            button.holdLogic = button.hasHold = repeat;
            button.customColors = true;
            button.colorHover = Color.white;
            button.colorClick = Accent;
            button.buttonTextString = "BUTTON";
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            Format(label, size, TextAlignmentOptions.Midline);
            return new Control(button, selectable, label);
        }
    }
}
