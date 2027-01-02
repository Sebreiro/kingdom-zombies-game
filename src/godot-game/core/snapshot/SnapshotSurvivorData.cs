using KingdomZombies.Core.Combat;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// The saved state of one survivor. A drawn bow, a heavy blow and an open bag are not saved: they last only while a
/// player holds them or leads the survivor, and nobody does after a load.
/// </summary>
internal sealed class SnapshotSurvivorData
{
    public required string Id { get; init; }
    public required decimal Position { get; init; }
    public required decimal Height { get; init; }
    public required int Facing { get; init; }
    public required decimal Health { get; init; }
    public required decimal Stamina { get; init; }
    public required string Role { get; init; }
    public required decimal? LastStaminaSpend { get; init; }
    public required long? JumpStartedAt { get; init; }
    public required SnapshotFenceData? SprintFence { get; init; }
    public required LocomotionBlock SprintBlock { get; init; }
    public required decimal? RestStartedAt { get; init; }
    public required decimal? FoodAvailableAt { get; init; }
    public required decimal? AttackAvailableAt { get; init; }
    public string MovementPose { get; init; } = "idle";
    public decimal? MovementAt { get; init; }
    public decimal? StrikeAt { get; init; }
    public int Strikes { get; init; }
    public SnapshotAimData? StrikeAim { get; init; }
    public string? StruckId { get; init; }
    public required CombatHand? StrikeHand { get; init; }
    public required SnapshotHandStrikeData? LeftStrike { get; init; }
    public required SnapshotHandStrikeData? RightStrike { get; init; }
    public decimal? FlinchAt { get; init; }
    public decimal? EatAt { get; init; }
    public decimal? ReachAt { get; init; }
    public required SnapshotFightData? Fight { get; init; }
    public required bool Hostile { get; init; }
    public string? InsideId { get; init; }
}
