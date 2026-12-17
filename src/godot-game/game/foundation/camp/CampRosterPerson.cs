namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one public People row (07-05 field names).</summary>
internal sealed record CampRosterPerson
{
    internal CampRosterPerson(string id, long ordinal, string role, string activity, string? targetId, string? reason,
            bool atMainBuilding, int? controllerSlot)
    {
        Id = id;
        Ordinal = ordinal;
        Role = role;
        Activity = activity;
        TargetId = targetId;
        Reason = reason;
        AtMainBuilding = atMainBuilding;
        ControllerSlot = controllerSlot;
    }

    internal string Id { get; init; }
    internal long Ordinal { get; init; }
    internal string Role { get; init; }
    internal string Activity { get; init; }
    internal string? TargetId { get; init; }
    internal string? Reason { get; init; }
    internal bool AtMainBuilding { get; init; }
    internal int? ControllerSlot { get; init; }
}
