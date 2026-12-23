using System;
using System.Collections.Generic;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Population;

/// <summary>Applies bounded resources at exact points and intervals on the shared clock.</summary>
internal static class RunVitals
{
    internal static RunSurvivor? Spend(RunSurvivor survivor, decimal amount, decimal now)
    {
        return amount <= 0 || survivor.Stamina < amount ? null : ResetRest(survivor: survivor) with
        {
            Stamina = survivor.Stamina - amount,
            LastStaminaSpend = now,
        };
    }

    internal static RunSurvivor RegenerateStamina(RunSurvivor survivor,
            RunDefinitions definitions, decimal previous, decimal current)
    {
        var profile = ActorProfile.Of(definitions: definitions, survivor: survivor);
        decimal start = survivor.LastStaminaSpend is { } spent ? Math.Max(val1: previous,
                val2: spent + profile.StaminaDelay) : previous;
        decimal elapsed = Math.Max(val1: 0, val2: current - start);
        if (elapsed == 0 || survivor.Stamina >= profile.MaximumStamina)
        {
            return survivor;
        }

        return survivor with
        {
            Stamina = Math.Min(val1: profile.MaximumStamina,
                    val2: survivor.Stamina + elapsed * profile.StaminaPerSecond / 1000),
        };
    }

    internal static RunSurvivor ResetRest(RunSurvivor survivor)
    {
        return survivor.RestStartedAt.HasValue ? survivor with { RestStartedAt = null } : survivor;
    }

    internal static RunSurvivor RecheckRest(RunSurvivor survivor, RunWorld world)
    {
        decimal x = world.Origin.X + survivor.PositionSubunitsExact;
        return survivor.Health > 0 && !survivor.JumpStartedAt.HasValue && world.SafeGroundRest(x: x)
                ? survivor : ResetRest(survivor: survivor);
    }

    internal static VitalsRestMode RestState(RunSurvivor survivor, RunDefinitions definitions, long now)
    {
        if (survivor.RestStartedAt is not { } started)
        {
            return VitalsRestMode.Unsafe;
        }

        bool recovering = survivor.Health < definitions.MaximumHealth && definitions.Vitals.HealthPerSecond > 0
                && now >= started + definitions.Vitals.RestDelay;
        return recovering ? VitalsRestMode.Recovering : VitalsRestMode.Resting;
    }

    /// <summary>
    /// Continues, starts or ends the rest of a survivor on the ground over its walk and the time after it. A hostile
    /// row never rests, wherever it walks.
    /// </summary>
    internal static RunSurvivor RestAfterWalk(RunSurvivor survivor, RunDefinitions definitions,
            RunWorld world, decimal from, decimal velocity, decimal previous, decimal moving, decimal current)
    {
        if (survivor.Hostile)
        {
            return ResetRest(survivor: survivor);
        }

        decimal start = world.Origin.X + from;
        decimal end = world.Origin.X + survivor.PositionSubunitsExact;
        if (start != end)
        {
            survivor = WalkIntervals(survivor: survivor, definitions: definitions, world: world, start: start,
                    velocity: velocity, previous: previous, duration: moving);
        }

        return RestFor(survivor: survivor, definitions: definitions, previous: previous + moving, current: current,
                safe: world.SafeGroundRest(x: end));
    }

    private static RunSurvivor WalkIntervals(RunSurvivor survivor, RunDefinitions definitions,
            RunWorld world, decimal start, decimal velocity, decimal previous, decimal duration)
    {
        var stops = new SortedDictionary<decimal, bool>();
        (long left, long right) = world.CampBorders;
        AddStop(stops: stops, at: (left - start) / velocity, duration: duration, dangerous: false);
        AddStop(stops: stops, at: (right - start) / velocity, duration: duration, dangerous: false);
        AddDangerStops(stops: stops, world: world, start: start, velocity: velocity, duration: duration);
        stops[duration] = false;

        RunSurvivor rested = world.SafeGroundRest(x: start) ? survivor : ResetRest(survivor: survivor);
        decimal last = 0;
        foreach ((decimal at, bool dangerous) in stops)
        {
            decimal midpoint = start + velocity * ((last + at) / 2);
            rested = RestFor(survivor: rested, definitions: definitions, previous: previous + last,
                    current: previous + at, safe: world.SafeGroundRest(x: midpoint));
            if (dangerous)
            {
                rested = ResetRest(survivor: rested);
            }

            last = at;
        }

        return rested;
    }

    /// <summary>
    /// Adds the instants at which the way crosses the danger range of a hostile. At such an instant the hostile is at
    /// most the range away from a point of the way, so a hostile outside the way widened by the range has none. The
    /// band is rounded outward to whole numbers.
    /// </summary>
    private static void AddDangerStops(SortedDictionary<decimal, bool> stops, RunWorld world, decimal start,
            decimal velocity, decimal duration)
    {
        long range = world.Settings.DangerUnits * RunWorld.SubunitsPerUnit;
        long ground = world.Origin.Y + world.GroundContactSubunits;
        decimal end = start + velocity * duration;
        long low = decimal.ToInt64(d: decimal.Floor(d: Math.Min(val1: start, val2: end))) - range;
        long high = decimal.ToInt64(d: decimal.Ceiling(d: Math.Max(val1: start, val2: end))) + range;
        foreach (WorldHostile hostile in world.Hostiles)
        {
            long dy = hostile.Contact.Y - ground;
            if (hostile.Contact.X < low || hostile.Contact.X > high || Math.Abs(value: dy) > range)
            {
                continue;
            }

            decimal square = range * range - dy * dy;
            decimal radius = (decimal)Math.Sqrt(d: (double)square);
            if (radius != 0)
            {
                radius = (radius + square / radius) / 2;
            }

            decimal center = hostile.Contact.X - start;
            AddStop(stops: stops, at: (center - radius) / velocity, duration: duration, dangerous: true);
            AddStop(stops: stops, at: (center + radius) / velocity, duration: duration, dangerous: true);
        }
    }

    private static void AddStop(SortedDictionary<decimal, bool> stops, decimal at, decimal duration, bool dangerous)
    {
        if (at > 0 && at < duration)
        {
            stops[at] = dangerous || stops.GetValueOrDefault(key: at);
        }
    }

    private static RunSurvivor RestFor(RunSurvivor survivor, RunDefinitions definitions,
            decimal previous, decimal current, bool safe)
    {
        if (!safe || survivor.Hostile)
        {
            return ResetRest(survivor: survivor);
        }

        VitalsSettings settings = definitions.Vitals;
        decimal started = survivor.RestStartedAt ?? previous;
        decimal recovery = Math.Max(val1: 0, val2: current - Math.Max(val1: previous,
                val2: started + settings.RestDelay));
        return survivor with
        {
            RestStartedAt = started,
            Health = Math.Min(val1: definitions.MaximumHealth,
                    val2: survivor.Health + recovery * settings.HealthPerSecond / 1000),
        };
    }
}
