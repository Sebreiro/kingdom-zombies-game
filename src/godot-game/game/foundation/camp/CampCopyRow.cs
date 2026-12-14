using System.Collections.Frozen;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

internal sealed class CampCopyRow
{
    internal CampCopyRow(string text, FrozenDictionary<string, string> placeholders, ImmutableArray<string>? plural)
    {
        Text = text;
        Placeholders = placeholders;
        Plural = plural;
    }

    internal string Text { get; }
    internal FrozenDictionary<string, string> Placeholders { get; }
    internal ImmutableArray<string>? Plural { get; }
}
