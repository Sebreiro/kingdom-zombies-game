using System.Globalization;
using System.Linq;
using System.Text;

namespace KingdomZombies.Foundation;

/// <summary>Bounds network presentation without changing a profile's full persisted Unicode display name.</summary>
internal static class FoundationDisplay
{
    /// <summary>Gets whether a name from another computer stays in the line where it is shown.</summary>
    internal static bool IsLine(string value)
    {
        return !value.Any(predicate: Breaks);
    }

    /// <summary>Gets a name of this computer as one line. A space takes the place of each control character.</summary>
    internal static string Line(string value)
    {
        return string.Concat(values: value.Select(selector: letter => Breaks(letter: letter) ? ' ' : letter)).Trim();
    }

    internal static string Label(string value)
    {
        Rune[] runes = [.. value.EnumerateRunes().Take(count: 257)];
        return runes.Length <= 256 ? value : string.Concat(values: runes.Take(count: 255)) + "…";
    }

    private static bool Breaks(char letter)
    {
        return char.GetUnicodeCategory(c: letter) is UnicodeCategory.Control or UnicodeCategory.LineSeparator
                or UnicodeCategory.ParagraphSeparator;
    }
}
