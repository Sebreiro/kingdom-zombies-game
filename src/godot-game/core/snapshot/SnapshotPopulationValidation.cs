using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Checks the restored population against the run it joins (survivors, control leases, retired leases and
/// participation) and holds the shared restore checks: <see cref="Require"/>, IDs, past times, points, vectors and
/// control fences.
/// </summary>
internal static class SnapshotPopulationValidation
{
    internal static void ValidatePopulation(RunPublication root,
            Dictionary<string, RunSurvivor> survivors, string[] issued)
    {
        RunPopulation population = root.Population;
        Require(valid: population.Survivors.Any(predicate: survivor => !survivor.Hostile)
                && population.LastControlGeneration >= 1
                && population.IssuedBindings.Count == issued.Length
                && issued.All(predicate: id => ValidId(id: id)), problem: "POPULATION");
        foreach (RunSurvivor survivor in survivors.Values)
        {
            Require(valid: ValidSurvivor(root: root, survivor: survivor), problem: "SURVIVOR");
        }

        var generations = new HashSet<long>();
        var occupied = new HashSet<string>(comparer: StringComparer.Ordinal);
        var bindings = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (ControlLease lease in population.Leases)
        {
            Require(valid: ValidLease(root: root, lease: lease) && generations.Add(item: lease.Generation)
                    && occupied.Add(item: lease.SurvivorId) && bindings.Add(item: lease.BindingId)
                    && survivors.TryGetValue(key: lease.SurvivorId, value: out RunSurvivor? owner)
                    && owner.EligibleForControl && HasParticipant(root: root, lease: lease), problem: "LEASE");
        }

        foreach (LootDeath death in root.Loot.Deaths.Values)
        {
            if (death.Lease is { } retired)
            {
                Require(valid: ValidLease(root: root, lease: retired) && generations.Add(item: retired.Generation)
                        && StringComparer.Ordinal.Equals(x: retired.SurvivorId, y: death.SurvivorId),
                        problem: "RETIRED_LEASE");
            }
        }

        foreach (FoundationParticipantState participant in root.Snapshot.Participants)
        {
            Require(valid: population.IssuedBindings.Contains(item: participant.BindingId)
                    && participant.Actor.ElapsedMilliseconds <= root.ElapsedMilliseconds
                    && (bindings.Contains(item: participant.BindingId)
                            || MayWatch(root: root, participant: participant)),
                    problem: "PARTICIPATION");
        }
    }

    /// <summary>
    /// Checks which survivor each player had last. The survivor can be dead: such an entry gives nobody a survivor.
    /// </summary>
    internal static void ValidateLinks(SnapshotLinkData[] links, Dictionary<string, RunSurvivor> survivors)
    {
        var players = new HashSet<string>(comparer: StringComparer.Ordinal);
        Require(valid: links.Length <= SessionLinks.Maximum && links.All(predicate: row => ValidId(id: row.PlayerId)
                && players.Add(item: row.PlayerId)
                && survivors.TryGetValue(key: row.SurvivorId, value: out RunSurvivor? survivor)
                && !survivor.Hostile), problem: "LINKS");
    }

    internal static bool MatchesParticipant(FoundationParticipantState participant, ControlLease lease)
    {
        return StringComparer.Ordinal.Equals(x: participant.BindingId, y: lease.BindingId)
                && StringComparer.Ordinal.Equals(x: participant.Actor.PlayerId, y: lease.PlayerId)
                && participant.Slot == lease.Slot;
    }

    internal static bool ValidFence(RunPopulation population, string binding, long generation)
    {
        return population.IssuedBindings.Contains(item: binding) && generation >= 1
                && generation <= population.LastControlGeneration;
    }

    internal static bool ValidId(string id)
    {
        return !string.IsNullOrWhiteSpace(value: id) && id.Length <= 128;
    }

    /// <summary>
    /// Is true for the ID of a zombie that this run made at some time, in the one form in which it writes these IDs.
    /// Such a zombie can be gone: it left through a portal, or its corpse was emptied. What it did before stays.
    /// </summary>
    internal static bool IssuedZombie(RunPublication root, string id)
    {
        return CampaignChecks.Numbered(id: id, prefix: "zombie-", maximum: root.Campaign.LastZombie, format: "D6");
    }

    internal static bool ValidPast(decimal? time, long now)
    {
        return time is null || time >= 0 && time <= now;
    }

    internal static bool ValidPoint(WorldPoint point)
    {
        return point.X is >= -1000000000 and <= 1000000000 && point.Y is >= -1000000000 and <= 1000000000;
    }

    internal static bool ValidVector((decimal x, decimal y) vector)
    {
        return vector.x is >= -1000100000 and <= 1000100000 && vector.y is >= -1000100000 and <= 1000100000;
    }

    internal static void Require(bool valid, string problem)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_" + problem);
        }
    }

    private static bool ValidSurvivor(RunPublication root, RunSurvivor survivor)
    {
        long now = root.ElapsedMilliseconds;
        return ValidSurvivorStats(root: root, survivor: survivor)
                && ValidSurvivorTimers(root: root, survivor: survivor, now: now)
                && ValidHands(survivor: survivor, now: now, nextItem: root.Inventory.NextItemId)
                && SnapshotFightRecords.Valid(root: root, survivor: survivor);
    }

    /// <summary>
    /// Checks a survivor's IDs, position within the travel limit, facing, health, stamina and height above the
    /// ground; the first half of <see cref="ValidSurvivor"/>, in its order.
    /// </summary>
    private static bool ValidSurvivorStats(RunPublication root, RunSurvivor survivor)
    {
        return ValidId(id: survivor.Id) && ValidId(id: survivor.Role)
                && survivor.PositionSubunitsExact >= -RunWorld.TravelLimitSubunits
                && survivor.PositionSubunitsExact <= RunWorld.TravelLimitSubunits
                && survivor.Facing is -1 or 1 && survivor.Health >= 0
                && survivor.Health <= ActorProfile.HealthLimit(definitions: root.Definitions, survivor: survivor)
                && survivor.Stamina >= 0
                && survivor.Stamina <= ActorProfile.StaminaLimit(definitions: root.Definitions, survivor: survivor)
                && survivor.HeightSubunits >= 0
                && survivor.HeightSubunits <= root.Definitions.Locomotion.JumpHeight * RunWorld.SubunitsPerUnit
                && (survivor.JumpStartedAt.HasValue || survivor.HeightSubunits == 0);
    }

    /// <summary>
    /// Checks a survivor's past times, motion, food and attack cooldowns, sprint block and fence, and that a
    /// survivor without health has a death; the second half of <see cref="ValidSurvivor"/>, in its order.
    /// </summary>
    private static bool ValidSurvivorTimers(RunPublication root, RunSurvivor survivor,
            long now)
    {
        return ValidPast(time: survivor.LastStaminaSpend, now: now)
                && ValidPast(time: survivor.RestStartedAt, now: now)
                && ValidPast(time: survivor.JumpStartedAt, now: now)
                && ValidMotion(survivor: survivor, now: now)
                && ValidReady(time: survivor.FoodAvailableAt, now: now)
                && ValidReady(time: survivor.AttackAvailableAt, now: now)
                && Enum.IsDefined(value: survivor.SprintBlock)
                && (survivor.SprintFence is not { } stamp || stamp.generation >= 1
                        && stamp.generation <= root.Population.LastControlGeneration && stamp.sequence >= 1)
                && (survivor.Health > 0 || root.Loot.Deaths.ContainsKey(key: survivor.Id));
    }

    /// <summary>
    /// Is true for a ready time that a cooldown from now or earlier can have. No table has a longer duration than the
    /// limit. A later time would keep the survivor from the action for ever, and a zombie would never give back the
    /// place at the target that it struck.
    /// </summary>
    private static bool ValidReady(decimal? time, long now)
    {
        return time is null || time >= 0 && time - (RunDefinitions.MaximumDurationSeconds * 1000) <= now;
    }

    private static bool ValidMotion(RunSurvivor survivor, long now)
    {
        return (survivor.MovementAt.HasValue ? survivor.MovementPose is "walk" or "back" or "faster"
                : survivor.MovementPose is "idle")
                && ValidPast(time: survivor.MovementAt, now: now)
                && ValidPast(time: survivor.StrikeAt, now: now)
                && ValidPast(time: survivor.FlinchAt, now: now)
                && ValidPast(time: survivor.EatAt, now: now)
                && ValidPast(time: survivor.ReachAt, now: now)
                && (survivor.StrikeAt is not { } strike || survivor.AttackAvailableAt > strike)
                && (survivor.StrikeAim is null || survivor.StrikeAt.HasValue && survivor.StrikeAim.Valid)
                && (survivor.StruckId is null || survivor.StrikeAt.HasValue && survivor.StrikeAim is null
                        && ValidId(id: survivor.StruckId));
    }

    /// <summary>
    /// Checks that the last strike of each hand is possible and that the hands agree with the last strike of the
    /// survivor, as <see cref="RunHands.Struck"/> leaves them. Without this a changed save could give the guests a
    /// striking hand without a strike, which they refuse, or a hand that is ready before its blow is over.
    /// </summary>
    private static bool ValidHands(RunSurvivor survivor, long now, long nextItem)
    {
        if (!ValidHand(strike: survivor.LeftStrike, now: now, nextItem: nextItem)
                || !ValidHand(strike: survivor.RightStrike, now: now, nextItem: nextItem))
        {
            return false;
        }

        (decimal at, decimal ready)? last = (survivor.StrikeHand, survivor.LeftStrike, survivor.RightStrike) switch
        {
            (CombatHand.Left, { } left, _) => (left.At, left.ReadyAt),
            (CombatHand.Right, _, { } right) => (right.At, right.ReadyAt),
            (CombatHand.Both, { } left, { } right) => (Math.Min(val1: left.At, val2: right.At),
                    Math.Max(val1: left.ReadyAt, val2: right.ReadyAt)),
            _ => null,
        };
        return last is { } strike ? survivor.StrikeAt == strike.at && survivor.AttackAvailableAt == strike.ready
                : survivor.StrikeHand is null && survivor.LeftStrike is null && survivor.RightStrike is null;
    }

    /// <summary>
    /// Is true for a hand that never struck, or for a strike of the past with an interval that a weapon can have. The
    /// weapon may be gone since then, so only its number is checked: the run must have given it out.
    /// </summary>
    private static bool ValidHand(HandStrike? strike, long now, long nextItem)
    {
        return strike is null || ValidPast(time: strike.At, now: now) && ValidReady(time: strike.ReadyAt, now: now)
                && strike.ReadyAt > strike.At && (strike.Item is null || strike.Item > 0 && strike.Item < nextItem);
    }

    private static bool ValidLease(RunPublication root, ControlLease lease)
    {
        return StringComparer.Ordinal.Equals(x: lease.SessionId, y: root.Snapshot.SessionId)
                && root.Population.IssuedBindings.Contains(item: lease.BindingId) && ValidId(id: lease.PlayerId)
                && lease.Slot is >= 1 and <= 4 && lease.Generation >= 1
                && lease.Generation <= root.Population.LastControlGeneration;
    }

    /// <summary>
    /// Is true for a player who can be in the run without a survivor: it has lost one, it never had one and waits, or
    /// nobody waits any more, because the run is lost or nobody lives.
    /// </summary>
    private static bool MayWatch(RunPublication root, FoundationParticipantState participant)
    {
        return root.Loot.Deaths.Values.Any(predicate: death => death.Lease is { } retired
                && MatchesParticipant(participant: participant, lease: retired))
                || root.Succession.Waiting.Any(predicate: ticket => ticket.Epoch == SuccessionWait.NeverControlled
                        && StringComparer.Ordinal.Equals(x: ticket.BindingId, y: participant.BindingId))
                || root.Campaign.Ended
                || !root.Population.Survivors.Any(predicate: survivor => survivor.EligibleForControl);
    }

    private static bool HasParticipant(RunPublication root, ControlLease lease)
    {
        return root.Snapshot.Participants.Any(predicate: participant => MatchesParticipant(participant: participant,
                lease: lease));
    }
}
