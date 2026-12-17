namespace KingdomZombies.Core.Camp.Guards;

internal sealed class CampGuardsData
{
    public required GuardSlotData[] Slots { get; init; }
    public required GuardAttackerData[] Attackers { get; init; }
}
