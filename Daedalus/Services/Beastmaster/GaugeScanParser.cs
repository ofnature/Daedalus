#if DEBUG
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Daedalus.Services.Beastmaster;

/// <param name="Name">Resolved from the target; the reply never names the beast.</param>
/// <param name="Difficulty">Unknown when no confirmed phrase matched.</param>
/// <param name="Capturable">Null unless a confirmed phrase decided it.</param>
/// <param name="AlreadyCaptured">Null unless a confirmed phrase decided it.</param>
public readonly record struct GaugeScanResult(
    string? Name,
    BeastCaptureDifficulty Difficulty,
    bool? Capturable,
    bool? AlreadyCaptured)
{
    public bool Recognised => Capturable.HasValue || AlreadyCaptured.HasValue;
}

public readonly record struct ScanPhrase(
    string Text,
    BeastCaptureDifficulty Tier,
    bool? Capturable,
    bool? AlreadyCaptured);

/// <summary>
/// Parses the Beastmaster Gauge action's reply. Every phrase is copied from a real reply. An unknown reply stays
/// <see cref="BeastCaptureDifficulty.Unknown"/> with every flag null, which the auto-capture rule refuses to act on.
/// </summary>
public static class GaugeScanParser
{
    /// <summary>
    /// Replies use "befriend" or "pact". Whole words only, so a damage line mentioning "Impact" is not a reply;
    /// "befriend" is a prefix so "befriended" and "Befriending" count.
    /// </summary>
    private static readonly Regex ReplyMarker =
        new(@"\b(?:befriend\w*|pact)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Verbatim fragments, matched longest first so a specific phrase beats a substring of itself.</summary>
    public static readonly IReadOnlyList<ScanPhrase> ConfirmedPhrases =
    [
        new("should take no effort at all", BeastCaptureDifficulty.Trivial, Capturable: true, AlreadyCaptured: false),

        new("should be easy", BeastCaptureDifficulty.Easy, Capturable: true, AlreadyCaptured: false),

        // "not yet" means it opens up as the player levels.
        new("not yet strong enough to befriend", BeastCaptureDifficulty.LevelGated, Capturable: false, AlreadyCaptured: false),

        // The reply carries no difficulty.
        new("already befriended this beast", BeastCaptureDifficulty.Unknown, Capturable: true, AlreadyCaptured: true),

        new("no pact can be forged", BeastCaptureDifficulty.Impossible, Capturable: false, AlreadyCaptured: false),
    ];

    public static bool IsScanReply(string? text) =>
        !string.IsNullOrWhiteSpace(text) && ReplyMarker.IsMatch(text!);

    public static GaugeScanResult Parse(string? text, string? knownName = null)
        => Parse(text, knownName, ConfirmedPhrases);

    internal static GaugeScanResult Parse(string? text, string? knownName, IReadOnlyList<ScanPhrase> table)
    {
        var name = string.IsNullOrWhiteSpace(knownName) ? null : knownName;
        if (string.IsNullOrWhiteSpace(text))
            return new GaugeScanResult(name, BeastCaptureDifficulty.Unknown, null, null);

        ScanPhrase? best = null;
        foreach (var phrase in table)
        {
            if ((best is null || phrase.Text.Length > best.Value.Text.Length)
                && text!.Contains(phrase.Text, StringComparison.OrdinalIgnoreCase))
            {
                best = phrase;
            }
        }

        return best is { } p
            ? new GaugeScanResult(name, p.Tier, p.Capturable, p.AlreadyCaptured)
            : new GaugeScanResult(name, BeastCaptureDifficulty.Unknown, null, null);
    }

    /// <summary>For <see cref="BeastCaptureLedger.Reparse"/>: null when nothing matched.</summary>
    public static (BeastCaptureDifficulty Tier, bool? Capturable, bool? AlreadyCaptured)? Derive(string sample)
    {
        var r = Parse(sample);
        return r.Recognised ? (r.Difficulty, r.Capturable, r.AlreadyCaptured) : null;
    }
}
#endif
