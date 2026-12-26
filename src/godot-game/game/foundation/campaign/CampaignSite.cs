namespace KingdomZombies.Foundation.Campaign;

/// <summary>One public site of the camp: the main building, a wall, a tower or a clearing.</summary>
internal sealed record CampaignSite
{
    internal string Id { get; init; } = "";

    /// <summary>Gets Main, Wall, Tower or Clearing.</summary>
    internal string Kind { get; init; } = "";

    /// <summary>Gets Left, Right or Center.</summary>
    internal string Side { get; init; } = "";

    internal double X { get; init; }

    /// <summary>Gets Unbuilt, Frame, Completed or Destroyed.</summary>
    internal string State { get; init; } = "";
}
