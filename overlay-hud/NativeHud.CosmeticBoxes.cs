using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace OverlayHUD
{
    internal sealed partial class NativeHud
    {
        // CosmeticWorldObjectUIElement, in SemiFunc.Rarity order.
        private static readonly Color[] BoxColors =
        {
            HeaderColor(17, 255, 0), HeaderColor(0, 154, 255),
            HeaderColor(255, 0, 149), HeaderColor(255, 130, 0)
        };
        private static readonly Color BoxTotalColor = HeaderColor(198, 152, 255);
        private readonly HeaderItem[] boxBadges = new HeaderItem[NativeCosmeticBoxes.Rarities];
        private readonly List<HeaderItem> visibleRarities = new List<HeaderItem>(NativeCosmeticBoxes.Rarities);
        private HeaderItem boxRarityGroup;
        private const float ClassicBoxRowGap = 4;
        private FieldInfo cosmeticUIInstance;
        private UnityEngine.Texture cosmeticIcon;
        private float nextCosmeticIconLookup;
        private RenderTexture filteredBoxIcon;
        private bool boxFilteringUnavailable;
        private CosmeticPlacement cosmeticPlacement;

        private void CreateCosmeticBoxes()
        {
            boxRarityGroup = new HeaderItem { Root = Rect("BoxRarities", headerSummaryPanel, 0, 0, 0, 0) };
            for (int i = 0; i < boxBadges.Length; i++)
            {
                var badge = CreateHeaderPill("Box" + i, boxRarityGroup.Root, 0, Color.clear, 5);
                badge.Icon = Rect("BoxIcon", badge.Root, 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
                badge.Icon.raycastTarget = false;
                badge.IconShadow = AddGameShadow(badge.Icon);
                badge.Number = CreateHeaderText(badge.Root, 22, "", BoxTotalColor);
                boxBadges[i] = badge;
            }
            boxBadges[0].Caption = CreateHeaderText(boxBadges[0].Root, 19, "", Color.white);
        }

        private void ResolveCosmeticIcon()
        {
            if (cosmeticIcon != null || Time.realtimeSinceStartup < nextCosmeticIconLookup) return;
            nextCosmeticIconLookup = Time.realtimeSinceStartup + 1;
            // The game has the prefab before the first extraction. Its texture is
            // owned by the game and must stay out of our disposable texture cache.
            cosmeticUIInstance ??= FindGameUIInstanceField("CosmeticWorldObjectUI");
            var ui = cosmeticUIInstance?.GetValue(null) as Component;
            if (ui == null) return;
            var prefab = ui.GetType().GetField("elementPrefab")?.GetValue(ui) as GameObject;
            if (prefab != null && prefab.TryGetComponent<RawImage>(out var image))
                cosmeticIcon = image.texture;
        }

        private UnityEngine.Texture BoxIconForDisplay()
        {
            ResolveCosmeticIcon();
            if (cosmeticIcon == null || boxFilteringUnavailable) return cosmeticIcon;
            if (filteredBoxIcon != null && filteredBoxIcon.IsCreated()) return filteredBoxIcon;
            try
            {
                if (RenderBoxIcon()) return filteredBoxIcon;
            }
            catch (Exception error)
            {
                logRenderingStatus?.Invoke("Using unfiltered cosmetic box icon: " + error.Message);
            }
            boxFilteringUnavailable = true;
            return cosmeticIcon;
        }

        private bool RenderBoxIcon()
        {
            // The HUD's frame reaches the texture edges. Render with a transparent
            // margin so the mip filter also covers the outside of all four edges.
            const int size = 448, inset = 24;
            if (filteredBoxIcon == null)
                filteredBoxIcon = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32)
                {
                    name = "OverlayHUD Cosmetic Box",
                    useMipMap = true,
                    autoGenerateMips = false,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            if (!filteredBoxIcon.Create()) return false;
            var previous = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                RenderTexture.active = filteredBoxIcon;
                GL.LoadPixelMatrix(0, size, size, 0);
                GL.Clear(false, true, Color.clear);
                Graphics.DrawTexture(new Rect(inset, inset, size - inset * 2, size - inset * 2), cosmeticIcon);
            }
            finally
            {
                RenderTexture.active = previous;
                GL.PopMatrix();
            }
            filteredBoxIcon.GenerateMips();
            return true;
        }

        private void PrepareCosmeticBoxes()
        {
            var boxes = state.CosmeticBoxes;
            var placement = boxes.Placement(options);
            bool under = placement == CosmeticPlacement.UnderTimer;
            bool stacked = under && options.ShowTimer;
            bool grouped = placement == CosmeticPlacement.ByRarity;
            boxRarityGroup.Root.gameObject.SetActive(grouped);
            if (!grouped) boxRarityGroup.Positioned = false;
            var parent = grouped ? boxRarityGroup.Root : stacked ? headerLevel.Root : headerSummaryPanel;
            var texture = placement == CosmeticPlacement.Hidden ? null : BoxIconForDisplay();
            bool tall = options.GameStyle && options.ShowLevel;
            float rowHeight = options.GameStyle ? NativeHudOptions.DefaultCosmeticBoxSize
                : (ClassicPriceHeight - ClassicBoxRowGap) / 2;
            float height = under ? (tall ? 28 : 23) : rowHeight;
            float iconSize = 23, fontSize = 26;
            if (options.GameStyle)
            {
                iconSize = under ? height - 3 : height * .82f;
                fontSize = under ? (tall ? 23 : 21) : height * .69f;
            }
            float padding = under || options.GameStyle ? 0 : 8;
            float numberX = padding + (texture != null ? iconSize + (under ? 2 : 3) : 0);
            // Teko's line box includes descenders. Center just the digits against the icon.
            float numberY = options.GameStyle ? 0 : fontSize * .07f;

            for (int i = 0; i < boxBadges.Length; i++)
            {
                var badge = boxBadges[i];
                int count = under ? (i == 0 ? boxes.Remaining : 0) : boxes.Count(i);
                bool visible = placement != CosmeticPlacement.Hidden && count > 0;
                badge.Root.gameObject.SetActive(visible);
                if (!visible || placement != cosmeticPlacement || badge.Root.parent != parent)
                    badge.Positioned = false;
                if (!visible) continue;
                if (badge.Root.parent != parent) badge.Root.SetParent(parent, false);

                Color tint = under ? BoxTotalColor : BoxColors[i];
                badge.Backing.enabled = !options.GameStyle && !under;
                badge.Backing.color = new Color(tint.r, tint.g, tint.b, .16f);
                badge.IconShadow.enabled = options.GameStyle;
                badge.Icon.enabled = texture != null;
                badge.Icon.texture = texture;
                badge.Icon.color = tint;
                SetHeaderRect(badge.Icon.rectTransform, padding, (height - iconSize) / 2, iconSize, iconSize);
                badge.Number.color = tint;
                SetHeaderFont(badge.Number, teko, fontSize);
                string value = count.ToString();
                badge.Number.Value = value;
                float labelWidth = StyleText(badge.Number, value, ref badge.Price, teko, useScanlines: false,
                    upgradeCount: under || options.GameStyle);
                SetHeaderRect(badge.Number.rectTransform, numberX, numberY, labelWidth, height);
                float width = numberX + labelWidth + padding;
                if (i == 0) badge.Caption.gameObject.SetActive(under);
                if (under)
                {
                    string total = "/" + boxes.Total;
                    SetHeaderFont(badge.Caption, teko, fontSize * .88f);
                    badge.Caption.Value = total;
                    float totalWidth = HeaderTextWidth(badge.Caption, total, upgradeCount: true);
                    // The slash in Teko extends slightly past its left bearing.
                    if (!options.GameStyle) width += 1;
                    SetHeaderRect(badge.Caption.rectTransform, width, options.GameStyle ? fontSize * .05f : numberY,
                        totalWidth, height);
                    width += totalWidth;
                }
                badge.Root.sizeDelta = new Vector2(width, height);
            }
            cosmeticPlacement = placement;
        }

        private void LayoutBoxRarities(float availableWidth)
        {
            visibleRarities.Clear();
            foreach (var badge in boxBadges)
            {
                if (!badge.Root.gameObject.activeSelf) continue;
                // The first badge may have been fitted under the timer.
                badge.Root.localScale = Vector3.one;
                visibleRarities.Add(badge);
            }
            // Use the upgrade row split and alignment. Fit the group as a whole
            // so even narrow layouts never wrap the badges into a third row.
            // Game icons already have vertical padding inside their row.
            LayoutHeaderItems(boxRarityGroup.Root, visibleRarities, float.PositiveInfinity,
                HeaderUpgradeGap, balanced: true, rowGap: options.GameStyle ? 0 : ClassicBoxRowGap);
            // Scale the complete group so Classic keeps its padding and both
            // styles keep their own proportions. UnderTimer is outside this group.
            float scale = Mathf.Clamp(options.CosmeticBoxSize, 20, 64) / NativeHudOptions.DefaultCosmeticBoxSize;
            FitHeaderItem(boxRarityGroup, availableWidth, scale);
        }

        private void LayoutLevelTimer(float x, float width, bool tall, float inset = 0)
        {
            if (cosmeticPlacement != CosmeticPlacement.UnderTimer)
            {
                SetHeaderRect(headerTimer.rectTransform, x, tall ? 7 : 4, width, tall ? 60 : 46);
                return;
            }
            SetHeaderRect(headerTimer.rectTransform, x, tall ? 4 : 1 + inset, width, tall ? 34 : 27);
            var badge = boxBadges[0];
            FitHeaderItem(badge, width);
            badge.Root.anchoredPosition = new Vector2(x + (width - badge.Width) / 2, tall ? -39 : -28 - inset);
        }
    }
}
