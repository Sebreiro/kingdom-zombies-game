namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds one job button: its text, enabled flag and price, the requirement and its own block note.
/// </summary>
internal sealed record CampRosterJobLine
{
    internal CampRosterJobLine(string role, string text, bool enabled, string requirement, string? note, int price)
    {
        Role = role;
        Text = text;
        Enabled = enabled;
        Requirement = requirement;
        Note = note;
        Price = price;
    }

    internal string Role { get; init; }
    internal string Text { get; init; }
    internal bool Enabled { get; init; }
    internal string Requirement { get; init; }
    internal string? Note { get; init; }
    internal int Price { get; init; }
}
