namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one roster row: identity, label, activity, selection and the 2 s recruit highlight.</summary>
internal sealed record CampRosterRow
{
    internal CampRosterRow(string id, string label, string activity, bool selected, bool highlighted)
    {
        Id = id;
        Label = label;
        Activity = activity;
        Selected = selected;
        Highlighted = highlighted;
    }

    internal string Id { get; init; }
    internal string Label { get; init; }
    internal string Activity { get; init; }
    internal bool Selected { get; init; }
    internal bool Highlighted { get; init; }
}
