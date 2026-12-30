using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The melee blow at a named target that needs time to land. It is paid and aimed when it begins, and what it does is
/// decided when it lands. Only zombies strike so.
/// </summary>
internal static class RunWindUp
{
    /// <summary>
    /// Begins a blow with every hand that can strike at one named target, which the caller found in reach. A bow counts
    /// as a hand that cannot strike. The attacker pays once, turns to the target and lands the blow after the wind-up
    /// of its kind. A missing, dead or allied target and a survivor inside a building are rejected, and that costs
    /// nothing.
    /// </summary>
    internal static (CombatStatus status, RunPopulation? population) Begin(RunPublication current,
            RunSurvivor attacker, string targetId)
    {
        RunSurvivor? body = Body(current: current, attacker: attacker, targetId: targetId);
        WorldDefense? structure = body is null ? Structure(current: current, attacker: attacker, targetId: targetId)
                : null;
        if (body is null && structure is null)
        {
            return (CombatStatus.Rejected, null);
        }

        if (RunImpact.Refusal(survivor: attacker, now: current.ElapsedMilliseconds) is { } held)
        {
            return (held, null);
        }

        (CombatStatus status, _, RunSurvivor? paid) = RunCombat.PayStrikes(current: current, attacker: attacker,
                goods: [], hand: null);
        if (paid is null)
        {
            return (status, null);
        }

        decimal place = body is null ? structure.GetValueOrDefault().Contact.X
                : RunCombat.Contact(world: current.World, survivor: body).x;
        RunSurvivor turned = RunLocomotion.Turn(survivor: paid with
        {
            StruckId = targetId,
            LandedAt = null,
            LandsAt = current.ElapsedMilliseconds + ActorProfile.WindUpOf(definitions: current.Definitions,
                    survivor: attacker),
        }, side: Math.Sign(value: place - RunCombat.Contact(world: current.World, survivor: attacker).x));
        return (CombatStatus.Accepted, current.Population.Replace(previous: attacker, current: turned));
    }

    /// <summary>
    /// Ends the blow that the attacker has in the air, with the hands as they are now. A person takes it when it is
    /// still alive, outside a building, in front of the attacker, in the reach of its hands and not behind terrain.
    /// For a structure that still lives the caller applies the returned raw damage. Every other blow misses: it does
    /// no damage and wears nothing.
    /// </summary>
    internal static (CombatCandidate candidate, decimal structureDamage) Land(RunPublication current,
            RunSurvivor attacker)
    {
        RunSurvivor done = attacker with { LandsAt = null, LandedAt = attacker.LandsAt };
        RunPopulation population = current.Population.Replace(previous: attacker, current: done);
        RunInventory inventory = current.Inventory;
        string targetId = attacker.StruckId ?? string.Empty;
        ImmutableArray<Strike> strikes = RunImpact.Refusal(survivor: attacker, now: current.ElapsedMilliseconds)
                is not null ? [] : RunCombat.HandStrikes(definitions: current.Definitions, inventory: inventory,
                        survivor: attacker);
        ImmutableArray<DamageHit>.Builder hits = ImmutableArray.CreateBuilder<DamageHit>();
        var blows = new List<Blow>();
        decimal structureDamage = 0;
        if (strikes.Min(selector: strike => strike.Rule.Reach) is not { } reach)
        {
            return (Candidate(current: current, population: population, inventory: inventory, world: current.World,
                    hits: []), 0);
        }

        if (Body(current: current, attacker: attacker, targetId: targetId) is { } body)
        {
            foreach (Strike strike in MeleeTargets.Reaches(world: current.World, attacker: attacker, target: body,
                    reach: reach) ? strikes : [])
            {
                (inventory, RunSurvivor wounded) = RunCombat.Hit(current: current, inventory: inventory,
                        attacker: done, target: body, strike: strike, hits: hits, blows: blows);
                population = population.Replace(previous: body, current: wounded);
                body = wounded;
            }
        }
        else if (Structure(current: current, attacker: attacker, targetId: targetId) is not null)
        {
            foreach (Strike strike in strikes)
            {
                inventory = RunCombat.WearHand(inventory: inventory, rules: current.Definitions.Combat,
                        strike: strike);
                structureDamage += strike.Damage;
            }
        }

        (population, RunWorld world) = RunImpact.Act(current: current, population: population, attacker: done,
                blows: blows);
        return (Candidate(current: current, population: population, inventory: inventory, world: world,
                hits: hits.ToImmutable()), structureDamage);
    }

    private static CombatCandidate Candidate(RunPublication current, RunPopulation population, RunInventory inventory,
            RunWorld world, ImmutableArray<DamageHit> hits)
    {
        return new CombatCandidate(world: world, population: population, inventory: inventory,
                state: current.Combat.WithHits(hits: hits), hits: hits);
    }

    /// <summary>Finds the living enemy outside the buildings with the ID, or null.</summary>
    private static RunSurvivor? Body(RunPublication current, RunSurvivor attacker, string targetId)
    {
        return current.Population.Survivors.FirstOrDefault(predicate: row => row.Health > 0 && row.InsideId is null
                && row.Hostile != attacker.Hostile && StringComparer.Ordinal.Equals(x: row.Id, y: targetId));
    }

    /// <summary>Finds the living structure with the ID, or null. Only a hostile attacker can hit one.</summary>
    private static WorldDefense? Structure(RunPublication current, RunSurvivor attacker, string targetId)
    {
        return attacker.Hostile && RunCampSites.DefenseOf(world: current.World, id: targetId)
                is { Living: true } structure ? structure : null;
    }
}
