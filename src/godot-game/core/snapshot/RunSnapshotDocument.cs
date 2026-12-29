using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;

namespace KingdomZombies.Core.Snapshot;

/// <summary>Defines the detached, versioned run data independently from roster and recipient views.</summary>
internal sealed record RunSnapshotDocument
{
    public required int Version { get; init; }
    public required string SessionId { get; init; }
    public required long Revision { get; init; }
    public required long Elapsed { get; init; }
    public required SnapshotParticipantData[] Participants { get; init; }
    public required SnapshotWorldData World { get; init; }
    public required SnapshotPopulationData Population { get; init; }
    public required SnapshotInventoryData Inventory { get; init; }
    public required SnapshotCombatData Combat { get; init; }
    public required SnapshotLootData Loot { get; init; }
    public required SnapshotSuccessionData Succession { get; init; }
    public required SnapshotIntentData[] Intents { get; init; }
    public required SnapshotFoodReceiptData[] FoodReceipts { get; init; }
    public required SnapshotAttackReceiptData[] AttackReceipts { get; init; }
    public required SnapshotRespawnReceiptData[] RespawnReceipts { get; init; }
    public required SnapshotItemReceiptData[] ItemReceipts { get; init; }
    public required CampData Camp { get; init; }
    public required SnapshotCampReceiptData[] CampReceipts { get; init; }
    public required CampaignData Campaign { get; init; }
    public required SnapshotLinkData[] Links { get; init; }
}
