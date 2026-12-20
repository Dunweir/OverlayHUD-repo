using System;
using System.Collections;
using System.Collections.Generic;
#if !NATIVE_ONLY
using System.Threading.Tasks;
using Newtonsoft.Json;
#endif
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        internal static readonly HudNameLocalization LocalizedHudNames = new HudNameLocalization();
        private readonly HashSet<string> requestedHudLanguages = new HashSet<string>();

        private IEnumerator SyncMonsterLocalization()
        {
            if (requestedHudLanguages.Count == 0) LocalizedHudNames.Clear();
            // Record requests before yielding. A quick language switch can start another
            // load while earlier tables are still needed by the current level's timestamps.
            var languages = new List<string>();
            if (requestedHudLanguages.Add("en")) languages.Add("en");
            string language = nativeMode ? NativeHudLanguage.Normalize(nativeLanguage.Value) : "ru";
            if (requestedHudLanguages.Add(language)) languages.Add(language);
            if (languages.Count == 0) yield break;
            // Explicit locales: never change the game's selected language or mutate a
            // LocalizedAsset's shared LocaleOverride. No synchronous Addressables waits.
            AsyncOperationHandle<LocalizationSettings> initialization;
            try { initialization = LocalizationSettings.InitializationOperation; }
            catch (Exception ex)
            {
                Logger.LogWarning("Game localization unavailable; using fallback HUD names. " + ex.Message);
                yield break;
            }
            if (initialization.IsValid()) yield return initialization;
            // These handles belong to the game and can be released while the coroutine yields.
            if (!initialization.IsValid() || initialization.Status != AsyncOperationStatus.Succeeded)
            {
                Logger.LogWarning("Game localization initialization failed; using fallback HUD names.");
                yield break;
            }

            var loaded = new HashSet<string>();
            // Missing tables/locales must not block the other language or retry forever.
            for (int attempt = 0; attempt < 6 && loaded.Count < languages.Count; attempt++)
            {
                foreach (string code in languages)
                {
                    if (loaded.Contains(code) || !TryRequestHudTable(NativeHudLanguage.Locale(code), out var operation)) continue;
                    yield return operation;
                    if (!operation.IsValid() || operation.Status != AsyncOperationStatus.Succeeded) continue;
                    var table = operation.Result;
                    if (table == null) continue;
                    // The database owns and caches these table handles; do not release them.
                    var entries = new List<KeyValuePair<string, string>>();
                    foreach (var entry in table.Values)
                        entries.Add(new KeyValuePair<string, string>(entry.Key, entry.Value));
                    if (LocalizedHudNames.SetTable(code, entries)) loaded.Add(code);
                }
                if (loaded.Count < languages.Count && attempt < 5) yield return new WaitForSecondsRealtime(10f);
            }
            Logger.LogInfo("Loaded official HUD names (ENEMY.* / STATS.UPGRADE.*) for "
                + loaded.Count + "/" + languages.Count + " requested locales (" + string.Join(", ", languages) + ").");
            if (loaded.Count < languages.Count)
                Logger.LogWarning("Some HUD localization tables are unavailable; missing names use English/original fallbacks.");

#if !NATIVE_ONLY
            // Native uses the cache directly. It must never start a desktop HTTP loop.
            if (nativeMode) yield break;
            var names = LocalizedHudNames.EnemyNames();
            var upgradeNames = LocalizedHudNames.UpgradeNames();
            if (names.Count == 0 && upgradeNames.Count == 0) yield break;
            string json = JsonConvert.SerializeObject(new { names, upgradeNames });

            // Retry startup races and republish after a desktop-server restart.
            while (true)
            {
                string url = BuildSiblingEndpoint(levelEndpoint.Value, "/api/monster-localization");
                Task<string> request = QueueNetworkRequest(() => SendHttpPost(url, json));
                while (!request.IsCompleted) yield return null;
                bool success = !request.IsFaulted && !request.IsCanceled && IsHttpSuccess(request.Result);
                yield return new WaitForSecondsRealtime(success ? 60f : 5f);
            }
#endif
        }

        private bool TryRequestHudTable(string code, out AsyncOperationHandle<StringTable> operation)
        {
            operation = default;
            try
            {
                var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
                if (locale == null) return false;
                operation = LocalizationSettings.StringDatabase.GetTableAsync("HUD", locale);
                return operation.IsValid();
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Cannot load HUD localization for " + code + ": " + ex.Message);
                return false;
            }
        }
    }
}
