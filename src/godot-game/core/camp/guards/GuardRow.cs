namespace KingdomZombies.Core.Camp.Guards;

internal sealed record GuardRow
{
    internal GuardRow(string id, string structureId, string? targetId)
    {
        Id = id;
        StructureId = structureId;
        TargetId = targetId;
    }

    internal string Id { get; }
    internal string StructureId { get; }
    internal string? TargetId { get; }
}
