namespace KingdomZombies.Core.Camp.Guards;

internal sealed record GuardSlot
{
    internal GuardSlot(string id, string structureId, decimal readyAt, string? targetId)
    {
        Id = id;
        StructureId = structureId;
        ReadyAt = readyAt;
        TargetId = targetId;
    }

    internal string Id { get; }
    internal string StructureId { get; }
    internal decimal ReadyAt { get; }
    internal string? TargetId { get; }
}
