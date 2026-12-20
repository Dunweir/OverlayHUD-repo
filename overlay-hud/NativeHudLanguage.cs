using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Newtonsoft.Json;

namespace OverlayHUD
{
    internal static class NativeHudLanguage
    {
        // Config codes are stable. Unity uses the full identifier, including the region.
        private static readonly Dictionary<string, (string Locale, string Name)> Languages = new()
        {
            ["en"] = ("en-US", "English"),
            ["ru"] = ("ru-RU", "Русский"),
            ["ar"] = ("ar-001", "العربية"),
            ["da"] = ("da-DK", "Dansk"),
            ["de"] = ("de-DE", "Deutsch"),
            ["es-ES"] = ("es-ES", "Español (España)"),
            ["es-419"] = ("es-419", "Español (Latinoamérica)"),
            ["fi"] = ("fi-FI", "Suomi"),
            ["fr"] = ("fr-FR", "Français"),
            ["it"] = ("it-IT", "Italiano"),
            ["ja"] = ("ja-JP", "日本語"),
            ["ko"] = ("ko-KR", "한국어"),
            ["pl"] = ("pl-PL", "Polski"),
            ["pt-BR"] = ("pt-BR", "Português (Brasil)"),
            ["pt-PT"] = ("pt-PT", "Português (Portugal)"),
            ["sv"] = ("sv-SE", "Svenska"),
            ["th"] = ("th-TH", "ไทย"),
            ["tr"] = ("tr-TR", "Türkçe"),
            ["uk"] = ("uk-UA", "Українська"),
            ["zh-CN"] = ("zh-CN", "简体中文"),
            ["zh-TW"] = ("zh-TW", "繁體中文")
        };

        internal static readonly string[] Codes = Languages.Keys.ToArray();
        internal static readonly string DefaultLanguage = ReadSystemLanguage();

        internal static bool Supported(string code) => code != null && Languages.ContainsKey(code);
        internal static string Normalize(string code) => Supported(code) ? code : "en";
        internal static string Locale(string code) => Languages[Normalize(code)].Locale;
        internal static string Name(string code) => Languages[Normalize(code)].Name;

        internal static string FromCulture(CultureInfo culture)
        {
            string language = culture?.TwoLetterISOLanguageName;
            string name = culture?.Name.ToLowerInvariant();
            switch (language)
            {
                case "zh":
                    return name.Contains("hant") || name == "zh-tw" || name == "zh-hk" || name == "zh-mo"
                        || name == "zh-cht" ? "zh-TW" : "zh-CN";
                case "es":
                    return name == "es" || name == "es-es" || name == "es-gq" ? "es-ES" : "es-419";
                case "pt":
                    return name == "pt-br" ? "pt-BR" : "pt-PT";
                default:
                    return Normalize(language);
            }
        }

        internal static CultureInfo NumberCulture(string code)
        {
            // Some Unity/Mono versions do not ship the neutral regional cultures.
            string locale = code == "ar" ? "ar-SA" : code == "es-419" ? "es-MX" : Locale(code);
            try { return CultureInfo.GetCultureInfo(locale); }
            catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; }
        }

        // Reuse captions and number formatting through header refreshes and loss animations.
        internal sealed class HeaderText
        {
            internal readonly string Level, Map, Loss;
            private readonly NumberFormatInfo prices;

            internal HeaderText(string code)
            {
                var culture = NumberCulture(code);
                Level = Text(code, "Level").ToUpper(culture);
                Map = Text(code, "MapCaption");
                Loss = Text(code, "LossCaption");
                // The bitmap atlases use plain spaces for digit grouping.
                prices = (NumberFormatInfo)culture.NumberFormat.Clone();
                prices.NumberGroupSeparator = prices.NumberGroupSeparator.Replace('\u00a0', ' ').Replace('\u202f', ' ');
            }

            internal string Price(bool loss, int amount) => (loss ? "-$" : "$") + amount.ToString("N0", prices);
        }

        private static readonly Dictionary<string, Dictionary<string, string>> Catalogs = new();

        internal static string Text(string code, string key)
        {
            if (Catalog(Normalize(code)).TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text))
                return text;
            return Catalog("en").TryGetValue(key, out string english) ? english : key;
        }

        // The F5 editor is available before the game's localization database is ready.
        private static Dictionary<string, string> Catalog(string code)
        {
            if (Catalogs.TryGetValue(code, out var cached)) return cached;
            using var stream = typeof(NativeHudLanguage).Assembly.GetManifestResourceStream("OverlayHUD.Languages." + code + ".json");
            if (stream == null) return Catalogs[code] = new Dictionary<string, string>();
            using var reader = new StreamReader(stream);
            return Catalogs[code] = JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
        }

        internal static string ReadSystemLanguage()
        {
            try
            {
                // CurrentUICulture can be changed by the game/mods; InstalledUICulture on Windows
                // is the install language, not necessarily the current user's display language.
                // Query Windows directly rather than relying on Unity's locale mapping.
                var culture = Environment.OSVersion.Platform == PlatformID.Win32NT
                    ? CultureInfo.GetCultureInfo(GetUserDefaultUILanguage())
                    : CultureInfo.InstalledUICulture;
                return FromCulture(culture);
            }
            catch (CultureNotFoundException) { return "en"; }
            catch (DllNotFoundException) { return "en"; }
            catch (EntryPointNotFoundException) { return "en"; }
        }

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern ushort GetUserDefaultUILanguage();
    }
}
