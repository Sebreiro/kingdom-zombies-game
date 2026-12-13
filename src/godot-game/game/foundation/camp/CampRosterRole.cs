namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one configured job: its ID and its group, requirement and requirement-item copy rows.</summary>
internal sealed record CampRosterRole
{
    internal CampRosterRole(string id, string group, string requirement, string? item)
    {
        Id = id;
        Group = group;
        Requirement = requirement;
        Item = item;
    }

    internal string Id { get; init; }
    internal string Group { get; init; }
    internal string Requirement { get; init; }
    internal string? Item { get; init; }
}
