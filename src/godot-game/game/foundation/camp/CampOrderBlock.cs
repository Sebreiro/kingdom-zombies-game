namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one priced block: button text, enabled flag, explanation or reason, price and status.</summary>
internal sealed record CampOrderBlock
{
    internal CampOrderBlock(string kind, string text, bool enabled, string? note, int? price, string status)
    {
        Kind = kind;
        Text = text;
        Enabled = enabled;
        Note = note;
        Price = price;
        Status = status;
    }

    internal string Kind { get; init; }
    internal string Text { get; init; }
    internal bool Enabled { get; init; }
    internal string? Note { get; init; }
    internal int? Price { get; init; }
    internal string Status { get; init; }
}
