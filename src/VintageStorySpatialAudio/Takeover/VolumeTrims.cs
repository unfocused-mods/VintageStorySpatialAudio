using System.Text.RegularExpressions;

namespace VintageStorySpatialAudio.Takeover;

/// <summary>
/// A level trim for chosen sounds, by the sound's asset path. Patterns take <c>*</c>; the first
/// that matches wins, so the file's order is the priority. A sound that matches nothing plays at
/// the level the game asks for.
/// </summary>
/// <remarks>
/// For recordings that sit too hot in the mix. The weather rumble is the first: it is a deep,
/// continuous bed, and on stereo and headphones it is far louder than the rain and wind around it.
/// A trim is applied to the voice gain, so it holds through fades and through the game's own
/// volume changes.
/// </remarks>
public sealed class VolumeTrims
{
    /// <summary>The engine's limits: quieter than this is inaudible, louder clips.</summary>
    public const float MinDb = -40f;

    /// <inheritdoc cref="MinDb"/>
    public const float MaxDb = 20f;

    /// <summary>Nothing matches: every sound plays at the level the game asks for.</summary>
    public static readonly VolumeTrims None = new([]);

    private readonly (Regex Pattern, float Gain)[] rules;

    private VolumeTrims((Regex Pattern, float Gain)[] rules) => this.rules = rules;

    /// <summary>Whether any sound could be trimmed.</summary>
    public bool Any => rules.Length > 0;

    /// <summary>
    /// Builds the table. Patterns are matched against the asset path without its <c>sounds/</c>
    /// prefix, domain or extension, as the game's own sound names are written
    /// (<c>weather/tracks/verylowtremble</c>). A trim of 0 dB switches a rule off (and, being
    /// first, exempts what it matches from the rules below it). Trims outside
    /// <see cref="MinDb"/>..<see cref="MaxDb"/>, and empty patterns, are dropped through
    /// <paramref name="warn"/>.
    /// </summary>
    public static VolumeTrims Build(IReadOnlyDictionary<string, float>? config, Action<string>? warn = null)
    {
        if (config is null || config.Count == 0)
        {
            return None;
        }

        var rules = new List<(Regex, float)>(config.Count);
        foreach ((string pattern, float db) in config)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                warn?.Invoke("a volume trim has no sound pattern; ignored");
                continue;
            }

            if (!float.IsFinite(db) || db < MinDb || db > MaxDb)
            {
                warn?.Invoke($"the volume trim for '{pattern}' is {db} dB, which is not within {MinDb}..{MaxDb}; ignored");
                continue;
            }

            string expression = "^" + Regex.Escape(OcclusionFloors.Normalise(pattern)).Replace("\\*", ".*", StringComparison.Ordinal) + "$";
            rules.Add((new Regex(expression, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase), MathF.Pow(10f, db / 20f)));
        }

        return rules.Count == 0 ? None : new VolumeTrims([.. rules]);
    }

    /// <summary>The linear gain for this sound, or 1 for none.</summary>
    public float For(string? assetLocation)
    {
        if (rules.Length == 0 || string.IsNullOrEmpty(assetLocation))
        {
            return 1f;
        }

        string path = OcclusionFloors.Normalise(assetLocation);
        foreach ((Regex pattern, float gain) in rules)
        {
            if (pattern.IsMatch(path))
            {
                return gain;
            }
        }

        return 1f;
    }
}
