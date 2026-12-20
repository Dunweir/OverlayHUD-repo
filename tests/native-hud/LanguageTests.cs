using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using OverlayHUD;

internal static class LanguageTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    internal static void Run()
    {
        var codes = NativeHudLanguage.Codes;
        Check(codes.Length == 21 && codes.Select(NativeHudLanguage.Locale).Distinct().Count() == 21
            && codes.Select(NativeHudLanguage.Name).Distinct().Count() == 21, "Missing or duplicate game locales");
        Dictionary<string, string> ReadCatalog(string code)
        {
            using var stream = typeof(NativeHudLanguage).Assembly.GetManifestResourceStream("OverlayHUD.Languages." + code + ".json");
            Check(stream != null, "Catalog missing from assembly: " + code);
            using var reader = new StreamReader(stream!);
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
        }
        var english = ReadCatalog("en");
        foreach (string code in codes)
        {
            var catalog = ReadCatalog(code);
            Check(catalog.Count == english.Count && english.Keys.All(key => catalog.TryGetValue(key, out string value)
                && !string.IsNullOrWhiteSpace(value) && NativeHudLanguage.Text(code, key) == value), "Incomplete catalog: " + code);
            Check(catalog.ContainsKey("Tips") && !catalog.ContainsKey("Tooltips") &&
                catalog["OpenSettingsTip"].Split("{0}").Length == 2 && !catalog["OpenSettingsTip"].Contains("F5"),
                "Each tip must use the configured shortcut exactly once: " + code);
            Check(NativeHudLanguage.FromCulture(CultureInfo.GetCultureInfo(NativeHudLanguage.Locale(code))) == code,
                "Game locale did not map back to " + code);
            var culture = NativeHudLanguage.NumberCulture(code);
            var separator = culture.NumberFormat.NumberGroupSeparator;
            var header = new NativeHudLanguage.HeaderText(code);
            Check(header.Level == catalog["Level"].ToUpper(culture) && header.Map == catalog["MapCaption"] &&
                header.Loss == catalog["LossCaption"], "Localized header: " + code);
            foreach (int amount in new[] { 0, 12345, 987654321 })
            {
                string formatted = amount.ToString("N0", culture).Replace('\u00a0', ' ').Replace('\u202f', ' ');
                Check(header.Price(false, amount) == "$" + formatted && header.Price(true, amount) == "-$" + formatted,
                    "Price format: " + code);
            }
            Check(culture.NumberFormat.NumberGroupSeparator == separator, "Shared culture was modified: " + code);
        }
        Check(NativeHudLanguage.Text("unknown", "AutoSave") == "Changes save automatically", "Invalid language fallback");
        foreach (string tag in new[] { "ru", "ru-RU", "ru-BY", "ru-KZ", "RU-ru" })
            Check(NativeHudLanguage.FromCulture(CultureInfo.GetCultureInfo(tag)) == "ru",
                "Russian primary language was not recognized: " + tag);
        foreach (string tag in new[] { "en", "en-US", "en-GB", "nl-NL", "be-BY", "el-GR" })
            Check(NativeHudLanguage.FromCulture(CultureInfo.GetCultureInfo(tag)) == "en",
                "English or unsupported UI language did not default to English: " + tag);
        foreach (var (tag, code) in new[] {
            ("zh-Hant", "zh-TW"), ("zh-HK", "zh-TW"), ("zh-SG", "zh-CN"), ("zh-Hans", "zh-CN"),
            ("es-MX", "es-419"), ("es-AR", "es-419"), ("es", "es-ES"), ("pt-AO", "pt-PT"),
            ("de-AT", "de"), ("fr-CA", "fr"), ("ar-EG", "ar"), ("uk-UA", "uk") })
            Check(NativeHudLanguage.FromCulture(CultureInfo.GetCultureInfo(tag)) == code, "Region mismatch: " + tag);
        Check(NativeHudLanguage.FromCulture(CultureInfo.InvariantCulture) == "en"
            && NativeHudLanguage.FromCulture(null) == "en", "Missing UI language must default to English");

        string expected;
        if (OperatingSystem.IsWindows())
        {
            ushort languageId = GetUserDefaultUILanguage();
            expected = NativeHudLanguage.FromCulture(CultureInfo.GetCultureInfo(languageId));
            Console.WriteLine($"Windows user UI LANGID: 0x{languageId:x4}; expected HUD default: {expected}");
        }
        else
        {
            expected = NativeHudLanguage.FromCulture(CultureInfo.InstalledUICulture);
        }
        Check(NativeHudLanguage.DefaultLanguage == expected, "Cached default does not match the OS UI language");

        var current = CultureInfo.CurrentCulture;
        var currentUi = CultureInfo.CurrentUICulture;
        var defaultUi = CultureInfo.DefaultThreadCurrentUICulture;
        try
        {
            // Simulate the game/mod changing both thread and process defaults, in both directions.
            foreach (string tag in new[] { "ru-RU", "en-US", "tr-TR" })
            {
                var culture = CultureInfo.GetCultureInfo(tag);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                Check(NativeHudLanguage.ReadSystemLanguage() == expected,
                    "OS detection followed mutable game/thread culture: " + tag);
                Check(new NativeHudOptions().Language == expected,
                    "NativeHudOptions disagrees with the config creation default: " + tag);
                foreach (string saved in codes)
                {
                    var options = new NativeHudOptions { Language = saved };
                    Check(options.Language == saved && options.Translate("Level") == NativeHudLanguage.Text(saved, "Level"),
                        "Explicit language was overridden by the system default: " + saved);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = current;
            CultureInfo.CurrentUICulture = currentUi;
            CultureInfo.DefaultThreadCurrentUICulture = defaultUi;
        }

        // Match the existing source-contract approach without loading Unity/BepInEx in this test runner.
        // Config.Bind applies its default only when the key is absent; existing ru/en must flow unchanged
        // into NativeHudOptions. Neither a migration nor an auto mode should replace saved choices.
        string source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Plugin.Native.source"));
        Check(Regex.IsMatch(source,
            "nativeLanguage = BindNativeSetting\\(NativeAppearanceSection, \"Language\", NativeHudLanguage.DefaultLanguage,\\s*\"[^\"]*\", 100, new AcceptableValueList<string>\\(NativeHudLanguage.Codes\\)\\);"),
            "Language binding must use the shared OS default and locale registry");
        Check(source.Contains("return Config.Bind(section, key, defaultValue, new ConfigDescription(description, acceptableValues,"),
            "Native settings no longer delegate default/persistence handling to Config.Bind");
        Check(source.Contains("Language = nativeLanguage.Value,"),
            "Native options must use the saved language rather than re-detecting the OS language");
        Check(!Regex.IsMatch(source, @"nativeLanguage\.Value\s*=(?!=)|nativeLanguage\.BoxedValue\s*="),
            "Native initialization must not overwrite the saved language");
        Console.WriteLine($"Native HUD language checks passed ({codes.Length} languages x {english.Count} strings, OS defaults and config binding).");
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ushort GetUserDefaultUILanguage();
}
