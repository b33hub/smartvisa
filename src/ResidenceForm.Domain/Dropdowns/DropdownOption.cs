using System.Text.RegularExpressions;

namespace ResidenceForm.Domain.Dropdowns;

/// <summary>
/// One choice of a dropdown in the PDF. <see cref="Raw"/> is the exact string stored in the PDF and is the only value ever written
/// back. <see cref="Label"/> is what people see: English only, without the Ministry's code numbers and without Arabic (Arabic is used
/// only when no English translation exists). Searching still matches the Arabic text and the code.
/// </summary>
public sealed record DropdownOption(string Raw, string Arabic, string? English)
{
    private static readonly Regex LeadingCode = new(@"^\d+\s+", RegexOptions.Compiled);        // "18 Private-sector work"
    private static readonly Regex TrailingCode = new(@"\s*-\s*\d+$", RegexOptions.Compiled);   // "Bangladesh - 145"

    /// <summary>What is shown in lists and buttons. Init-able so duplicate labels can be told apart (see <see cref="Distinguish"/>).</summary>
    public string Label { get; init; } = StripCode(English ?? Arabic);

    public string Display => Label;

    /// <summary>Lower-cased, Arabic-letter-normalised text used for searching: English with its code, and the Arabic.</summary>
    public string SearchKey { get; } = Normalise($"{English} {Arabic}");

    public static string StripCode(string text) => TrailingCode.Replace(LeadingCode.Replace(text.Trim(), ""), "").Trim();

    public static string Normalise(string text) =>
        text.Trim().ToLowerInvariant().Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ى', 'ي');

    /// <summary>Options containing every word of the query (English, Arabic or code); prefix matches first, original order otherwise.</summary>
    public static IReadOnlyList<DropdownOption> Search(IReadOnlyList<DropdownOption> options, string query)
    {
        var normalised = Normalise(query);
        if (normalised.Length == 0) return options;

        var words = normalised.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return options.Where(o => words.All(o.SearchKey.Contains))
                      .OrderByDescending(o => o.SearchKey.StartsWith(words[0], StringComparison.Ordinal))
                      .ToList();
    }

    /// <summary>
    /// Drops exact duplicates (the same stored value listed twice) and gives different options that would show the same label a
    /// neutral suffix ("(alternative)"), so people can still choose between them without seeing the code numbers.
    /// </summary>
    public static IReadOnlyList<DropdownOption> Distinguish(IEnumerable<DropdownOption> options)
    {
        var seenLabels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var result = new List<DropdownOption>();

        foreach (var option in options.DistinctBy(o => o.Raw.Trim()))
        {
            seenLabels.TryGetValue(option.Label, out var times);
            seenLabels[option.Label] = times + 1;

            result.Add(times == 0
                ? option
                : option with { Label = times == 1 ? $"{option.Label} (alternative)" : $"{option.Label} (alternative {times})" });
        }
        return result;
    }
}
