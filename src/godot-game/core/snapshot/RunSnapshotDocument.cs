using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

/// <summary>Defines the detached, versioned run data independently from roster and recipient views.</summary>
internal sealed class RunSnapshotDocument
{
    public required int Version { get; init; }
    public required string SessionId { get; init; }
    public required long Revision { get; init; }
    public required long Elapsed { get; init; }
    public required SnapshotParticipantData[] Participants { get; init; }
    public required SnapshotWorldData World { get; init; }
    public required SnapshotPopulationData Population { get; init; }
    public required SnapshotInventoryData Inventory { get; init; }
    public required CombatData Combat { get; init; }
    public required LootData Loot { get; init; }
    public required SuccessionData Succession { get; init; }
    public required IntentData[] Intents { get; init; }
    public required FoodReceiptData[] FoodReceipts { get; init; }
    public required AttackReceiptData[] AttackReceipts { get; init; }
    public required RespawnReceiptData[] RespawnReceipts { get; init; }
    public required ItemReceiptData[] ItemReceipts { get; init; }
    public required CampData Camp { get; init; }
    public required CampReceiptData[] CampReceipts { get; init; }

    internal sealed class CombatData
    {
        public required HitData[] FatalHits { get; init; }
        public required ArrowData[] Arrows { get; init; }
        public required ImpactData[] Impacts { get; init; }
        public required long LastArrowId { get; init; }
    }

    internal sealed class HitData
    {
        public required string SourceId { get; init; }
        public required RunDamage.SourceKind SourceKind { get; init; }
        public required string TargetId { get; init; }
        public required decimal Raw { get; init; }
        public required decimal Damage { get; init; }
        public required decimal HealthBefore { get; init; }
        public required decimal HealthAfter { get; init; }
        public required decimal At { get; init; }
    }

    internal sealed class ArrowData
    {
        public required long Id { get; init; }
        public required string SourceId { get; init; }
        public required RunDamage.SourceKind SourceKind { get; init; }
        public required bool Hostile { get; init; }
        public required decimal Damage { get; init; }
        public required decimal LaunchedAt { get; init; }
        public required decimal ExpiresAt { get; init; }
        public required SnapshotVectorData Position { get; init; }
        public required SnapshotVectorData Velocity { get; init; }
        public required SnapshotAimData Aim { get; init; }
    }

    internal sealed class ImpactData
    {
        public required long ArrowId { get; init; }
        public required string SourceId { get; init; }
        public required RunDamage.SourceKind SourceKind { get; init; }
        public required string TargetId { get; init; }
        public required RunProjectiles.Kind Kind { get; init; }
        public required decimal At { get; init; }
        public required decimal Damage { get; init; }
        public required HitData? Hit { get; init; }
    }

    internal sealed class LootData
    {
        public required LootTargetData[] Targets { get; init; }
        public required DeathData[] Deaths { get; init; }
        public required long LastTargetId { get; init; }
    }

    internal sealed class LootTargetData
    {
        public required SnapshotAnchorData Anchor { get; init; }
        public required bool Generated { get; init; }
        public required decimal? EmptySince { get; init; }
    }

    internal sealed class DeathData
    {
        public required string SurvivorId { get; init; }
        public required string CorpseId { get; init; }
        public required SnapshotPointData Contact { get; init; }
        public required decimal At { get; init; }
        public required SnapshotLeaseData? Lease { get; init; }
    }

    internal sealed class SuccessionData
    {
        public required WaitData[] Waiting { get; init; }
        public required int Seed { get; init; }
        public required long DrawPosition { get; init; }
        public required string RuntimeContract { get; init; }
    }

    internal sealed class WaitData
    {
        public required string BindingId { get; init; }
        public required long Epoch { get; init; }
        public required int Slot { get; init; }
        public required long At { get; init; }
    }

    internal sealed class IntentData
    {
        public required string BindingId { get; init; }
        public required long Generation { get; init; }
        public required long Sequence { get; init; }
        public required int Direction { get; init; }
        public required bool Sprint { get; init; }
    }

    internal sealed class FoodReceiptData
    {
        public required string BindingId { get; init; }
        public required long Generation { get; init; }
        public required long Sequence { get; init; }
        public required FoodStatus Status { get; init; }
    }

    internal sealed class AttackReceiptData
    {
        public required string Id { get; init; }
        public required long Generation { get; init; }
        public required long Sequence { get; init; }
        public required RunCombat.Status Status { get; init; }
    }

    internal sealed class RespawnReceiptData
    {
        public required string BindingId { get; init; }
        public required long Epoch { get; init; }
        public required long Sequence { get; init; }
        public required RunSuccession.Status Status { get; init; }
    }

    internal sealed class ItemReceiptData
    {
        public required string BindingId { get; init; }
        public required long Generation { get; init; }
        public required long Sequence { get; init; }
        public required ItemActionStatus Status { get; init; }
        public required SelectionData? Selection { get; init; }
        public required bool SelectionLost { get; init; }
        public required PageEffectData? StashEffect { get; init; }
    }

    internal sealed class CampReceiptData
    {
        public required string BindingId { get; init; }
        public required long Generation { get; init; }
        public required long Sequence { get; init; }
        public required string Kind { get; init; }
        public required CampActionStatus Status { get; init; }
    }

    internal sealed class SelectionData
    {
        public required RunWorld.Access Kind { get; init; }
        public required string Id { get; init; }
        public required long Token { get; init; }
        public required int PageIndex { get; init; }
    }

    internal sealed class PageEffectData
    {
        public required int PageNumber { get; init; }
        public required CellData[] ChangedCells { get; init; }
        public required int MorePages { get; init; }
    }

    internal sealed class CellData
    {
        public required int X { get; init; }
        public required int Y { get; init; }
    }
}
