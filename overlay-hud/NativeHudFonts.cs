using System;
using TMPro;
using UnityEngine;

namespace OverlayHUD
{
    internal static class NativeHudFonts
    {
        private static TMP_FontAsset multilingual;
        private static float nextLookup;

        // R.E.P.O. attaches its Oswald and Noto fallbacks to Teko, while the
        // default TMP font is Liberation Sans. Borrow the existing font asset.
        internal static TMP_FontAsset Multilingual
        {
            get
            {
                if (multilingual || Time.unscaledTime < nextLookup) return multilingual;
                nextLookup = Time.unscaledTime + 1;
                foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                {
                    if (!font.name.StartsWith("Teko", StringComparison.OrdinalIgnoreCase)
                        || !(font.fallbackFontAssetTable?.Count > 0)) continue;
                    multilingual = font;
                    break;
                }
                return multilingual;
            }
        }
    }
}
