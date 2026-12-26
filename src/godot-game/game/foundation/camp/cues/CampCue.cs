using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One world cue: its stable key, kind, subject, copy, glyph, fill, emphasis and clamped frame.</summary>
internal sealed record CampCue
{
    internal CampCue(string key, CampCueKind kind, string subject, string copyId, string label, string? glyph,
            double? fraction, string? fill, bool emphasis, Rect frame, long? eventId)
    {
        Key = key;
        Kind = kind;
        Subject = subject;
        CopyId = copyId;
        Label = label;
        Glyph = glyph;
        Fraction = fraction;
        Fill = fill;
        Emphasis = emphasis;
        Frame = frame;
        EventId = eventId;
    }

    internal string Key { get; init; }
    internal CampCueKind Kind { get; init; }
    internal string Subject { get; init; }
    internal string CopyId { get; init; }
    internal string Label { get; init; }
    internal string? Glyph { get; init; }
    internal double? Fraction { get; init; }
    internal string? Fill { get; init; }
    internal bool Emphasis { get; init; }
    internal Rect Frame { get; init; }
    internal long? EventId { get; init; }

    /// <summary>
    /// Gets whether the label of another person who stands close by speaks for this cue too. It has the frame of that
    /// label and draws nothing of its own.
    /// </summary>
    internal bool Shared { get; init; }
}
