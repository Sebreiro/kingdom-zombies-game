namespace KingdomZombies.Core.Camp.People;

internal sealed record CampPeopleRow
{
    internal CampPeopleRow(string survivorId, string role, CampActivityKind activity, string? targetId,
            CampInterruption? reason, bool atMainBuilding, int? controllerSlot)
    {
        SurvivorId = survivorId;
        Role = role;
        Activity = activity;
        TargetId = targetId;
        Reason = reason;
        AtMainBuilding = atMainBuilding;
        ControllerSlot = controllerSlot;
    }

    internal string SurvivorId { get; }
    internal string Role { get; }
    internal CampActivityKind Activity { get; }
    internal string? TargetId { get; }
    internal CampInterruption? Reason { get; }
    internal bool AtMainBuilding { get; }
    internal int? ControllerSlot { get; }
}
