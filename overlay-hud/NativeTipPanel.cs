using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OverlayHUD
{
    // TutorialDirector records built-in lesson progress when activating a tip.
    // Borrow just the text strip, without the director, video player or input.
    internal sealed class NativeTipPanel
    {
        private RectTransform panel;
        private Transform bar;
        private AnimationCurve entrance;
        private Vector2 position;

        internal bool Visible => panel && panel.gameObject.activeInHierarchy;

        internal static bool Ready
        {
            get
            {
                var source = TutorialUI.instance;
                return source && source.mainTextContainer && source.Text && source.progressBar &&
                    !source.Text.isActiveAndEnabled &&
                    MenuHolder.instance && MenuHolder.instance.gameObject.activeInHierarchy;
            }
        }

        internal void Show(string message, MenuPageIndex? page)
        {
            var source = TutorialUI.instance;
            panel = Object.Instantiate(source.mainTextContainer, MenuHolder.instance.transform, false);
            panel.name = "OverlayHUD.SettingsTip";
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 0);
            bar = panel.GetChild(source.progressBar.GetSiblingIndex());
            entrance = source.scaleInCurve;
            // The 720-wide menu has controls up to x=210 (main) or x=354
            // (lobby). Keep the strip in the gap before the social buttons.
            bool lobby = page == MenuPageIndex.Lobby;
            float width = page.HasValue ? (lobby ? 320f : 420f) : panel.sizeDelta.x;
            position = page.HasValue ? new Vector2(lobby ? 170f : 75f, 14f) : new Vector2(0, 65f);

            // The original leaves a space on the left for its video. Center the
            // label and both tracks, preserving the fill bar's left-hand pivot.
            var label = panel.GetComponentInChildren<TextMeshProUGUI>(true);
            foreach (RectTransform child in panel)
            {
                child.gameObject.SetActive(true);
                if (page.HasValue)
                    child.sizeDelta = new Vector2(width - (child == label.rectTransform ? 32f : 16f), child.sizeDelta.y);
                child.anchoredPosition = new Vector2((child.pivot.x - .5f) * child.sizeDelta.x, child.anchoredPosition.y);
            }
            foreach (var graphic in panel.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
            label.enabled = true;
            label.richText = true;
            label.parseCtrlCharacters = false;
            label.useTextShaper = true;
            label.autoSetTextDirection = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Midline;
            var font = NativeHudFonts.Multilingual;
            if (font) label.font = font;
            label.text = message;
            panel.gameObject.SetActive(true);
            var size = SemiFunc.PreferredAutoscaledTextSize(label, label.rectTransform.sizeDelta.x, float.PositiveInfinity);
            panel.sizeDelta = new Vector2(width, Mathf.Max(size.y + 10f, 42f));
            label.rectTransform.offsetMin = new Vector2(label.rectTransform.offsetMin.x, 10f);
            label.rectTransform.offsetMax = new Vector2(label.rectTransform.offsetMax.x, 0f);
        }

        internal void Animate(float progress, float reveal)
        {
            float scale = entrance == null ? reveal : entrance.Evaluate(reveal);
            panel.localScale = new Vector3(1f, scale, 1f);
            panel.anchoredPosition = new Vector2(position.x, Mathf.LerpUnclamped(-panel.sizeDelta.y, position.y, scale));
            bar.localScale = new Vector3(progress, 1f, 1f);
        }

        internal void Hide()
        {
            if (panel)
            {
                panel.gameObject.SetActive(false);
                Object.Destroy(panel.gameObject);
            }
            panel = null;
            bar = null;
            entrance = null;
        }
    }
}
