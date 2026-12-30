using KingdomZombies.Core.Combat;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Population;

internal sealed record RunSurvivor
{
    internal RunSurvivor(string id, long positionSubunits, int facing, decimal health, decimal stamina,
            string role)
    {
        Id = id;
        PositionSubunitsExact = positionSubunits;
        Facing = facing;
        Health = health;
        Stamina = stamina;
        Role = role;
    }

    internal string Id { get; init; }
    internal long PositionSubunits => decimal.ToInt64(d: decimal.Round(d: PositionSubunitsExact));
    internal decimal PositionSubunitsExact { get; init; }
    internal decimal HeightSubunits { get; init; }
    internal int Facing { get; init; }
    internal decimal Health { get; init; }
    internal decimal Stamina { get; init; }
    internal string Role { get; init; }
    internal decimal? LastStaminaSpend { get; init; }
    internal long? JumpStartedAt { get; init; }
    internal (long generation, long sequence)? SprintFence { get; init; }
    internal LocomotionBlock SprintBlock { get; init; }
    internal decimal? RestStartedAt { get; init; }
    internal decimal? FoodAvailableAt { get; init; }
    internal decimal? AttackAvailableAt { get; init; }
    internal string MovementPose { get; init; } = "idle";
    internal decimal? MovementAt { get; init; }
    internal decimal? StrikeAt { get; init; }

    /// <summary>Gets how many melee strikes were accepted; after the highest number it goes on below zero.</summary>
    internal int Strikes { get; init; }

    internal CombatAim? StrikeAim { get; init; }

    /// <summary>Gets the named target of the last strike, or null when the last attack had no named target.</summary>
    internal string? StruckId { get; init; }

    internal decimal? FlinchAt { get; init; }

    /// <summary>Gets the running bow draw, or null while the string rests.</summary>
    internal BowDraw? Draw { get; init; }

    /// <summary>
    /// Gets the hand that made the last attack; null when the whole body made it. A run on disk does not hold it.
    /// </summary>
    internal CombatHand? StrikeHand { get; init; }

    /// <summary>
    /// Gets the last attack that the left hand made on its own, or null. A run on disk does not hold it.
    /// </summary>
    internal HandStrike? LeftStrike { get; init; }

    /// <summary>
    /// Gets the last attack that the right hand made on its own, or null. A run on disk does not hold it.
    /// </summary>
    internal HandStrike? RightStrike { get; init; }

    /// <summary>
    /// Gets the ID of the shield that the player who leads the survivor holds up with the left hand, or null. Only
    /// this item is up: another shield that comes into the hand has to be raised anew. A character without a player
    /// never has it set: <see cref="RunShields"/> tells when that one holds its shield up. A run on disk does not hold
    /// it.
    /// </summary>
    internal long? LeftShield { get; init; }

    /// <summary>
    /// Gets the ID of the shield that the player who leads the survivor holds up with the right hand, or null. A run
    /// on disk does not hold it.
    /// </summary>
    internal long? RightShield { get; init; }

    /// <summary>Gets whether the player holds the shield of the left hand up.</summary>
    internal bool LeftShieldUp => LeftShield.HasValue;

    /// <summary>Gets whether the player holds the shield of the right hand up.</summary>
    internal bool RightShieldUp => RightShield.HasValue;

    /// <summary>Gets whether the player holds at least one shield up; such a survivor does not sprint.</summary>
    internal bool ShieldUp => LeftShield.HasValue || RightShield.HasValue;

    /// <summary>
    /// Gets the last hit that the body took, or null. This and the three times below it are never saved: in a loaded
    /// run nobody was hit, staggers or is down.
    /// </summary>
    internal BodyHit? LastHit { get; init; }

    /// <summary>
    /// Gets how many hits the body took since the run was started or loaded. Everybody sees it with the last hit, so a
    /// machine that shows the hits knows a new one, also when two of them came at the same moment or one of them was
    /// replaced before anybody saw it. A run on disk does not hold it.
    /// </summary>
    internal int Hits { get; init; }

    /// <summary>
    /// Gets when the last stagger ends, or null. Until then the body starts no attack
    /// (<see cref="RunImpact.Refusal"/>).
    /// </summary>
    internal decimal? StaggerUntil { get; init; }

    /// <summary>Gets when the body was last thrown down, or null.</summary>
    internal decimal? DownAt { get; init; }

    /// <summary>
    /// Gets the side from which the blow came that last threw the body down: -1 for the left and 1 for the right, and
    /// 0 when none did. A later hit on the lying body does not change it, so the fall looks the same all the time.
    /// </summary>
    internal int DownSide { get; init; }

    /// <summary>Gets when the body acts again after it was last thrown down, or null.</summary>
    internal decimal? ActsAt { get; init; }

    /// <summary>
    /// Gets when the melee blow that the body winds up lands, or null when no blow is in the air. The blow of a zombie
    /// began at <see cref="StrikeAt"/> and lands on <see cref="StruckId"/>, and until then the zombie stands still and
    /// begins no attack. The blow of a player's survivor is a heavy one: it is that of <see cref="HeavyHand"/>, it
    /// began with the last strike of this hand, and the survivor walks and strikes with the other hand meanwhile. A
    /// stagger, a fall, death and the end of the control cancel a blow. It is never saved: in a loaded run no blow is
    /// in the air.
    /// </summary>
    internal decimal? LandsAt { get; init; }

    /// <summary>
    /// Gets the landing time of the last blow with a wind-up after it landed, on somebody or as a miss. It is null
    /// while a blow is in the air and after a cancel, so everybody can tell a landed blow from a cancelled one. A run
    /// on disk does not hold it.
    /// </summary>
    internal decimal? LandedAt { get; init; }

    /// <summary>
    /// Gets the hand of the last heavy blow, or null. The blow is in the air only while <see cref="LandsAt"/> is set. A
    /// run on disk does not hold it.
    /// </summary>
    internal CombatHand? HeavyHand { get; init; }

    /// <summary>
    /// Gets when the survivor last shoved, or null. The next shove waits from it (<see cref="RunShove.ReadyAt"/>). A
    /// run on disk does not hold it.
    /// </summary>
    internal decimal? ShoveAt { get; init; }

    /// <summary>Gets when the bag was last opened or closed, or null when that never happened.</summary>
    internal decimal? BagAt { get; init; }

    internal bool BagOpen { get; init; }

    /// <summary>Gets the time of the last meal.</summary>
    internal decimal? EatAt { get; init; }

    /// <summary>Gets when the survivor last reached for something outside its own gear.</summary>
    internal decimal? ReachAt { get; init; }

    internal bool Hostile { get; init; }

    /// <summary>
    /// Gets the id of the building the survivor is inside, or null. A survivor inside is not drawn and cannot be
    /// attacked. Only <c>CampShelter.Settle</c> and the restore of a saved run set it.
    /// </summary>
    internal string? InsideId { get; init; }

    internal bool EligibleForControl => !Hostile && Health > 0;

    /// <summary>
    /// Is true while the body lies on the ground or gets up. Such a body does nothing at all. A rule that covers a
    /// whole step asks with the time at which the step began, so the state ends between two steps.
    /// </summary>
    internal bool IsDown(decimal now)
    {
        return now < ActsAt;
    }
}
