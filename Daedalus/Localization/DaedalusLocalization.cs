namespace Daedalus.Localization;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Dalamud.Game;
using Dalamud.Plugin.Services;

public sealed class DaedalusLocalization : IDisposable
{
    public static DaedalusLocalization? Instance { get; private set; }

    public static readonly IReadOnlyDictionary<ClientLanguage, string> LanguageCodes = new Dictionary<ClientLanguage, string>
    {
        { ClientLanguage.English, "en" },
        { ClientLanguage.Japanese, "ja" },
        { ClientLanguage.German, "de" },
        { ClientLanguage.French, "fr" },
    };

    /// <summary>Community translations with no matching FFXIV client language.</summary>
    public static readonly IReadOnlyList<string> CommunityLanguages = new[]
    {
        "zh",  // Chinese Simplified
        "tw",  // Chinese Traditional
        "ko",  // Korean
        "es",  // Spanish
        "pt",  // Portuguese
        "ru",  // Russian
    };

    private readonly IPluginLog log;
    private readonly IClientState clientState;
    private readonly Configuration configuration;

    private Dictionary<string, string> currentStrings = new();
    private Dictionary<string, string> fallbackStrings = new();
    private string currentLanguageCode = "en";

    public event Action<string>? OnLanguageChanged;

    public string CurrentLanguage => this.currentLanguageCode;

    public DaedalusLocalization(
        IClientState clientState,
        Configuration configuration,
        IPluginLog log)
    {
        this.clientState = clientState;
        this.configuration = configuration;
        this.log = log;

        Instance = this;

        this.fallbackStrings = LoadLanguageFile("en");

        var initialLanguage = GetEffectiveLanguage();
        SetLanguage(initialLanguage);

        this.log.Information("DaedalusLocalization initialized with language: {Language}", this.currentLanguageCode);
    }

    private string GetEffectiveLanguage()
    {
        if (!string.IsNullOrEmpty(this.configuration.LanguageOverride))
        {
            return this.configuration.LanguageOverride;
        }

        if (LanguageCodes.TryGetValue(this.clientState.ClientLanguage, out var code))
        {
            return code;
        }

        return "en";
    }

    /// <summary>Call after changing LanguageOverride.</summary>
    public void ReloadLanguage()
    {
        var effectiveLanguage = GetEffectiveLanguage();
        this.currentStrings = new Dictionary<string, string>();
        SetLanguage(effectiveLanguage);
    }

    public void SetLanguage(string languageCode)
    {
        if (this.currentLanguageCode == languageCode && this.currentStrings.Count > 0)
            return;

        this.currentLanguageCode = languageCode;

        if (languageCode == "en")
        {
            this.currentStrings = this.fallbackStrings;
        }
        else
        {
            this.currentStrings = LoadLanguageFile(languageCode);
        }

        this.log.Information("Language changed to: {Language} ({StringCount} strings loaded)",
            languageCode, this.currentStrings.Count);

        OnLanguageChanged?.Invoke(languageCode);
    }

    private Dictionary<string, string> LoadLanguageFile(string languageCode)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = $"Daedalus.Localization.Loc.daedalus_{languageCode}.json";

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            this.log.Warning("Language file not found: {ResourceName}", resourceName);
            return new Dictionary<string, string>();
        }

        try
        {
            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return data ?? new Dictionary<string, string>();
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Error loading language file: {ResourceName}", resourceName);
            return new Dictionary<string, string>();
        }
    }

    /// <summary>Current language, then English, then <paramref name="fallback"/>.</summary>
    public string T(string key, string fallback)
    {
        if (this.currentStrings.TryGetValue(key, out var value))
            return value;

        if (this.currentLanguageCode != "en" && this.fallbackStrings.TryGetValue(key, out var fallbackValue))
            return fallbackValue;

        return fallback;
    }

    public string TFormat(string key, string fallback, params object[] args)
    {
        var template = T(key, fallback);
        try
        {
            return string.Format(template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    public bool HasKey(string key)
    {
        return this.currentStrings.ContainsKey(key) || this.fallbackStrings.ContainsKey(key);
    }

    public static IEnumerable<string> GetAllLanguageCodes()
    {
        foreach (var code in LanguageCodes.Values)
            yield return code;

        foreach (var code in CommunityLanguages)
            yield return code;
    }

    public static string GetLanguageDisplayName(string code)
    {
        return code switch
        {
            "en" => "English",
            "ja" => "Japanese",
            "de" => "German",
            "fr" => "French",
            "zh" => "Chinese (Simplified)",
            "tw" => "Chinese (Traditional)",
            "ko" => "Korean",
            "es" => "Spanish",
            "pt" => "Portuguese",
            "ru" => "Russian",
            _ => code,
        };
    }

    public void Dispose()
    {
        Instance = null;
    }
}

public static class Loc
{
    public static string T(string key, string fallback)
    {
        return DaedalusLocalization.Instance?.T(key, fallback) ?? fallback;
    }

    public static string TFormat(string key, string fallback, params object[] args)
    {
        return DaedalusLocalization.Instance?.TFormat(key, fallback, args) ?? string.Format(fallback, args);
    }
}
