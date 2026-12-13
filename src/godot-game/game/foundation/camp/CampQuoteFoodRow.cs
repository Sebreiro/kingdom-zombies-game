namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one food row of the list: its ID, icon key, name and stock-and-price line.</summary>
internal sealed record CampQuoteFoodRow
{
    internal CampQuoteFoodRow(string food, string icon, string name, string detail)
    {
        Food = food;
        Icon = icon;
        Name = name;
        Detail = detail;
    }

    internal string Food { get; init; }
    internal string Icon { get; init; }
    internal string Name { get; init; }
    internal string Detail { get; init; }
}
