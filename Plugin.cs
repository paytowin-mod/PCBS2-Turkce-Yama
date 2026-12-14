using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using I2.Loc;

namespace PCBS2Turkce;

[BepInPlugin("com.pcbs2.turkce", "PCBS2 Turkce Yama", "1.0.0")]
public class Plugin : BasePlugin
{
    public static string DictPath => Path.Combine(Paths.PluginPath, "PCBS2Turkce", "tr.json");
    internal static ManualLogSource LogSource;
    internal static Dictionary<string, string> Translations = new();
    private static bool _appliedToSources;

    public override void Load()
    {
        LogSource = Log;
        LoadTranslations();
        var harmony = new Harmony("com.pcbs2.turkce");
        harmony.PatchAll(typeof(Hooks));
        LogSource.LogInfo($"PCBS2 Turkce Yama yuklendi ({Translations.Count} ceviri).");
    }

    private static void LoadTranslations()
    {
        try
        {
            if (!File.Exists(DictPath))
            {
                LogSource.LogWarning($"Ceviri dosyasi bulunamadi: {DictPath}");
                return;
            }
            var json = File.ReadAllText(DictPath, Encoding.UTF8);
            var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (parsed != null)
            {
                Translations = parsed;
            }
        }
        catch (Exception ex)
        {
            LogSource.LogError($"tr.json okunamadi: {ex}");
        }
    }

    internal static void ApplyToSources()
    {
        if (_appliedToSources || Translations.Count == 0) return;
        try
        {
            if (LocalizationManager.Sources == null || LocalizationManager.Sources.Count == 0) return;

            int applied = 0;
            for (int s = 0; s < LocalizationManager.Sources.Count; s++)
            {
                var src = LocalizationManager.Sources[s];
                if (src == null || src.mTerms == null) continue;
                int enIdx = src.GetLanguageIndex("English", true, false);
                if (enIdx < 0) enIdx = 0;

                for (int i = 0; i < src.mTerms.Count; i++)
                {
                    var term = src.mTerms[i];
                    if (term == null || string.IsNullOrEmpty(term.Term)) continue;
                    if (Translations.TryGetValue(term.Term, out var tr) && !string.IsNullOrEmpty(tr))
                    {
                        if (term.Languages != null && enIdx < term.Languages.Length)
                        {
                            term.Languages[enIdx] = tr;
                            applied++;
                        }
                    }
                }
            }
            if (applied > 0)
            {
                _appliedToSources = true;
                LogSource.LogInfo($"Dil tablosuna {applied} Turkce ceviri uygulandi.");
            }
        }
        catch (Exception ex)
        {
            LogSource.LogError($"ApplyToSources hatasi: {ex}");
        }
    }

    private static class Hooks
    {
        [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.AddSource))]
        [HarmonyPostfix]
        private static void OnAddSourcePostfix()
        {
            ApplyToSources();
        }

        [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.LocalizeAll))]
        [HarmonyPrefix]
        private static void OnLocalizeAllPrefix()
        {
            ApplyToSources();
        }

        [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.DoLocalizeAll))]
        [HarmonyPrefix]
        private static void OnDoLocalizeAllPrefix()
        {
            ApplyToSources();
        }

        [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.UpdateSources))]
        [HarmonyPostfix]
        private static void OnUpdateSourcesPostfix()
        {
            ApplyToSources();
        }
    }
}
