using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.World;

/// <summary>Integrates held movement and one-time jump spending for an actual survivor.</summary>
internal static class RunLocomotion
{
    internal static LocomotionBurden Load(RunInventory inventory, RunDefinitions definitions, string survivorId)
    {
        decimal weight = 0;
        foreach (InventoryItem item in inventory.CarriedBy(survivorId: survivorId))
        {
            weight += definitions.Items[key: item.DefinitionId].WeightKilograms * item.Quantity;
        }

        LocomotionLoadCurve curve = definitions.Locomotion.Load;
        decimal fraction = Fraction(curve: curve, weight: weight);
        LocomotionLoadLevel level = weight >= curve.Severe ? LocomotionLoadLevel.Overloaded : weight > curve.Soft
                ? LocomotionLoadLevel.Heavy : LocomotionLoadLevel.Normal;
        return new LocomotionBurden(weight: weight, level: level, speed: Speed(curve: curve, weight: weight),
                actionCost: 1 + (curve.MaximumCost - 1) * fraction);
    }

    /// <summary>Gives the part of the full speed that a survivor keeps under this weight in kilograms.</summary>
    internal static decimal Speed(LocomotionLoadCurve curve, decimal weight)
    {
        return 1 - (1 - curve.MinimumSpeed) * Fraction(curve: curve, weight: weight);
    }

    /// <summary>
    /// Starts a jump. A body that is down has no feet on the ground, so it gets the answer of a body in the air.
    /// </summary>
    internal static (RunSurvivor? survivor, LocomotionBlock reason) Jump(RunSurvivor survivor,
            RunDefinitions definitions, LocomotionBurden load, long now)
    {
        if (survivor.JumpStartedAt.HasValue || survivor.IsDown(now: now))
        {
            return (null, LocomotionBlock.Airborne);
        }

        if (load.Level == LocomotionLoadLevel.Overloaded)
        {
            return (null, LocomotionBlock.Overloaded);
        }

        RunSurvivor? paid = RunVitals.Spend(survivor: survivor,
                amount: definitions.Locomotion.JumpCost * load.ActionCost, now: now);
        return paid is null ? (null, LocomotionBlock.InsufficientStamina)
                : (paid with { JumpStartedAt = now }, LocomotionBlock.None);
    }

    internal static RunSurvivor Advance(RunSurvivor survivor, RunDefinitions definitions,
            RunInventory inventory, RunWorld world, FoundationHeldIntent? intent, long generation, decimal previous,
            decimal current, decimal? stopX = null)
    {
        var profile = ActorProfile.Of(definitions: definitions, survivor: survivor);
        int direction = intent?.Direction ?? 0;
        LocomotionBurden load = direction == 0 ? LocomotionBurden.Unloaded
                : Load(inventory: inventory, definitions: definitions, survivorId: survivor.Id);
        decimal bound = Bound(survivor: survivor, definitions: definitions, world: world, direction: direction,
                stopX: stopX);
        decimal groundedFrom = previous;
        survivor = Turn(survivor: survivor, side: intent?.Facing ?? 0);
        if (survivor.JumpStartedAt is { } started)
        {
            groundedFrom = Math.Min(val1: current, val2: started + definitions.Locomotion.JumpDuration);
            survivor = AdvanceAir(survivor: survivor, definitions: definitions, direction: direction,
                    speed: WalkingSpeed(tuning: definitions.Locomotion, profile: profile, intent: intent) * load.Speed,
                    start: started, previous: previous, current: groundedFrom, bound: bound);
            if (survivor.JumpStartedAt.HasValue)
            {
                return survivor;
            }
        }

        return AdvanceGround(survivor: survivor, definitions: definitions, profile: profile, intent: intent,
                generation: generation, world: world, load: load, previous: groundedFrom, current: current,
                bound: bound);
    }

    /// <summary>
    /// Moves a body at once by a distance in one direction, as far as a walk would come: to the travel limit, a portal
    /// that holds people or a wall that holds hostiles. The body keeps its facing.
    /// </summary>
    internal static RunSurvivor Push(RunSurvivor survivor, RunDefinitions definitions, RunWorld world, int direction,
            decimal distance)
    {
        return Move(survivor: survivor, direction: distance == 0 ? 0 : direction, speed: 1, duration: distance,
                bound: Bound(survivor: survivor, definitions: definitions, world: world, direction: direction,
                        stopX: null));
    }

    /// <summary>Turns the survivor to a side; side 0 or the faced side keeps the same instance.</summary>
    internal static RunSurvivor Turn(RunSurvivor survivor, int side)
    {
        return side == 0 || side == survivor.Facing ? survivor : survivor with { Facing = side };
    }

    /// <summary>
    /// Finds the near face of the first survivor barrier in the direction of travel: moving right, the smallest
    /// Minimum.X at or beyond the contact; moving left, the largest Maximum.X at or before it; otherwise null.
    /// </summary>
    internal static decimal? BarrierFace(ImmutableArray<WorldSurvivorBarrier> barriers, decimal contactX,
            int direction)
    {
        decimal? face = null;
        foreach (WorldSurvivorBarrier barrier in barriers)
        {
            if (direction > 0 && barrier.Minimum.X >= contactX && (face is null || barrier.Minimum.X < face))
            {
                face = barrier.Minimum.X;
            }
            else if (direction < 0 && barrier.Maximum.X <= contactX && (face is null || barrier.Maximum.X > face))
            {
                face = barrier.Maximum.X;
            }
        }

        return face;
    }

    /// <summary>
    /// Traces the motion slices Advance would take; given the world, every slice stops at the same barrier or wall
    /// face, and without it the delivered travel-limit motion is unchanged.
    /// </summary>
    internal static IEnumerable<LocomotionMotion> Trace(RunSurvivor survivor, RunDefinitions definitions,
            RunInventory inventory, FoundationHeldIntent? intent, long generation, long previous, decimal until,
            RunWorld? world = null, decimal? stopX = null)
    {
        var profile = ActorProfile.Of(definitions: definitions, survivor: survivor);
        int direction = intent?.Direction ?? 0;
        LocomotionBurden load = direction == 0 ? LocomotionBurden.Unloaded
                : Load(inventory: inventory, definitions: definitions, survivorId: survivor.Id);
        decimal bound = Bound(survivor: survivor, definitions: definitions, world: world, direction: direction,
                stopX: stopX);
        LocomotionSettings tuning = definitions.Locomotion;
        decimal from = previous;
        decimal speed = WalkingSpeed(tuning: tuning, profile: profile, intent: intent) * load.Speed;
        decimal walking = direction * speed;
        if (survivor.JumpStartedAt is { } start)
        {
            from = Math.Min(val1: until, val2: start + tuning.JumpDuration);
            foreach (LocomotionMotion air in BoundedMotion(from: previous, to: from, x: survivor.PositionSubunitsExact,
                    velocity: walking * tuning.AirControl, limit: bound, jump: start))
            {
                yield return air;
            }

            if (from == until)
            {
                yield break;
            }

            survivor = AdvanceAir(survivor: survivor, definitions: definitions, direction: direction,
                    speed: speed, start: start, previous: previous, current: from, bound: bound);
        }

        if (intent is { Sprinting: true })
        {
            (RunSurvivor sprinted, decimal end) = Sprint(survivor: survivor, tuning: tuning,
                    sprintSpeed: profile.SprintSpeed, intent: intent, generation: generation, load: load,
                    previous: from, current: until, bound: bound);
            if (end > from)
            {
                foreach (LocomotionMotion sprint in BoundedMotion(from: from, to: end,
                        x: survivor.PositionSubunitsExact, velocity: direction * profile.SprintSpeed * load.Speed,
                        limit: bound))
                {
                    yield return sprint;
                }
            }

            (survivor, from) = (sprinted, end);
        }

        foreach (LocomotionMotion walk in BoundedMotion(from: from, to: until, x: survivor.PositionSubunitsExact,
                velocity: walking, limit: bound))
        {
            yield return walk;
        }
    }

    /// <summary>
    /// Gives how far the weight lies from the soft to the severe load, from 0 to 1. It divides only between the two,
    /// because a host can set them so close that no number holds the result for a weight outside.
    /// </summary>
    private static decimal Fraction(LocomotionLoadCurve curve, decimal weight)
    {
        return weight <= curve.Soft ? 0 : weight >= curve.Severe ? 1
                : (weight - curve.Soft) / (curve.Severe - curve.Soft);
    }

    /// <summary>
    /// Gets the unloaded speed of a step without sprint: the walking speed of the body, or the common backward speed
    /// against the faced side.
    /// </summary>
    private static decimal WalkingSpeed(LocomotionSettings tuning, ActorProfile profile, FoundationHeldIntent? intent)
    {
        return intent is { Backward: true } ? tuning.BackwardSpeed : profile.WalkSpeed;
    }

    /// <summary>
    /// Gets the place where a walk ends at the latest: the travel limit, the given stop or the obstacle of the body,
    /// whichever is nearer. Active portals hold people, and completed walls hold hostiles. A stop behind the body holds
    /// it where it is.
    /// </summary>
    private static decimal Bound(RunSurvivor survivor, RunDefinitions definitions, RunWorld? world, int direction,
            decimal? stopX)
    {
        decimal limit = direction < 0 ? -RunWorld.TravelLimitSubunits : RunWorld.TravelLimitSubunits;
        if (stopX is { } end)
        {
            decimal ahead = direction < 0 ? Math.Min(val1: end, val2: survivor.PositionSubunitsExact)
                    : Math.Max(val1: end, val2: survivor.PositionSubunitsExact);
            limit = direction < 0 ? Math.Max(val1: limit, val2: ahead) : Math.Min(val1: limit, val2: ahead);
        }

        if (world is null || direction == 0 || survivor.Health <= 0)
        {
            return limit;
        }

        decimal contactX = world.Origin.X + survivor.PositionSubunitsExact;
        decimal? face = survivor.Hostile ? ZombieMovement.WallFace(definitions: definitions, world: world,
                contactX: contactX, direction: direction)
                : BarrierFace(barriers: world.SurvivorBarriers, contactX: contactX, direction: direction);
        if (face is not { } blocked)
        {
            return limit;
        }

        decimal stop = blocked - world.Origin.X;
        return direction > 0 ? Math.Min(val1: limit, val2: stop) : Math.Max(val1: limit, val2: stop);
    }

    private static IEnumerable<LocomotionMotion> BoundedMotion(decimal from, decimal to, decimal x, decimal velocity,
            decimal limit, long? jump = null)
    {
        if (velocity != 0)
        {
            decimal stop = from + (limit - x) / velocity;
            if (stop < to)
            {
                if (stop > from)
                {
                    yield return new LocomotionMotion(from: from, to: stop, x: x, velocity: velocity, jump: jump);
                }

                yield return new LocomotionMotion(from: stop, to: to, x: limit, velocity: 0, jump: jump);
                yield break;
            }
        }

        yield return new LocomotionMotion(from: from, to: to, x: x, velocity: velocity, jump: jump);
    }

    private static RunSurvivor AdvanceAir(RunSurvivor survivor, RunDefinitions definitions,
            int direction, decimal speed, long start, decimal previous, decimal current, decimal bound)
    {
        LocomotionSettings tuning = definitions.Locomotion;
        decimal progress = Math.Clamp(value: (current - start) / tuning.JumpDuration, min: 0, max: 1);
        RunSurvivor airborne = Move(survivor: survivor, direction: direction,
                speed: speed * tuning.AirControl, duration: current - previous, bound: bound);
        return RunVitals.RegenerateStamina(survivor: RunVitals.ResetRest(survivor: airborne) with
        {
            HeightSubunits = 4 * tuning.JumpHeight * RunWorld.SubunitsPerUnit * progress * (1 - progress),
            JumpStartedAt = progress == 1 ? null : start,
        }, definitions: definitions, previous: previous, current: current);
    }

    private static RunSurvivor AdvanceGround(RunSurvivor survivor, RunDefinitions definitions,
            ActorProfile profile, FoundationHeldIntent? intent, long generation, RunWorld world,
            LocomotionBurden load, decimal previous, decimal current, decimal bound)
    {
        int direction = intent?.Direction ?? 0;
        decimal walkedFrom = previous;
        decimal before = survivor.PositionSubunitsExact;
        if (intent is { Sprinting: true })
        {
            (survivor, walkedFrom) = Sprint(survivor: survivor, tuning: definitions.Locomotion,
                    sprintSpeed: profile.SprintSpeed, intent: intent, generation: generation, load: load,
                    previous: previous, current: current, bound: bound);
        }
        else
        {
            survivor = survivor with { SprintBlock = LocomotionBlock.None };
        }

        if (walkedFrom == current && walkedFrom > previous && survivor.SprintBlock == LocomotionBlock.None)
        {
            return survivor.PositionSubunitsExact == before ? survivor
                    : survivor with { MovementPose = "faster", MovementAt = current };
        }

        RunSurvivor walked = Walk(survivor: survivor, definitions: definitions, world: world,
                direction: direction, speed: WalkingSpeed(tuning: definitions.Locomotion, profile: profile,
                        intent: intent) * load.Speed,
                previous: walkedFrom, current: current, bound: bound);
        if (walked.PositionSubunitsExact != before)
        {
            walked = walked with
            {
                MovementPose = walkedFrom == current ? "faster" : intent is { Backward: true } ? "back" : "walk",
                MovementAt = current,
            };
        }

        return RunVitals.RegenerateStamina(survivor: walked, definitions: definitions, previous: walkedFrom,
                current: current);
    }

    private static RunSurvivor Walk(RunSurvivor survivor, RunDefinitions definitions,
            RunWorld world, int direction, decimal speed, decimal previous, decimal current, decimal bound)
    {
        decimal duration = current - previous;
        decimal from = survivor.PositionSubunitsExact;
        decimal limit = Math.Max(val1: 0, val2: direction > 0 ? bound - from : from - bound);
        decimal moving = direction == 0 ? 0 : Math.Min(val1: duration, val2: limit / speed);
        RunSurvivor next = Move(survivor: survivor, direction: direction, speed: speed, duration: duration,
                bound: bound);
        return RunVitals.RestAfterWalk(survivor: next, definitions: definitions, world: world, from: from,
                velocity: direction * speed, previous: previous, moving: moving, current: current);
    }

    private static (RunSurvivor survivor, decimal end) Sprint(RunSurvivor survivor,
            LocomotionSettings tuning, decimal sprintSpeed, FoundationHeldIntent intent, long generation,
            LocomotionBurden load, decimal previous, decimal current, decimal bound)
    {
        (long generation, long sequence) fence = (generation, intent.Sequence);
        if (survivor.SprintFence == fence)
        {
            return (survivor, previous);
        }

        if (load.Level == LocomotionLoadLevel.Overloaded || survivor.Stamina <= 0)
        {
            return (survivor with
            {
                SprintFence = fence,
                SprintBlock = load.Level == LocomotionLoadLevel.Overloaded ? LocomotionBlock.Overloaded
                        : LocomotionBlock.InsufficientStamina,
            }, previous);
        }

        decimal perMillisecond = tuning.SprintCost * load.ActionCost / 1000;
        decimal affordable = survivor.Stamina / perMillisecond;
        decimal duration = Math.Min(val1: current - previous, val2: affordable);
        decimal end = previous + duration;
        RunSurvivor moved = Move(survivor: survivor, direction: intent.Direction,
                speed: sprintSpeed * load.Speed, duration: duration, bound: bound);
        decimal cost = duration == affordable ? survivor.Stamina : duration * perMillisecond;
        RunSurvivor paid = RunVitals.Spend(survivor: moved, amount: cost, now: end) ?? moved;
        return (paid with
        {
            SprintFence = paid.Stamina == 0 ? fence : null,
            SprintBlock = paid.Stamina == 0 ? LocomotionBlock.InsufficientStamina : LocomotionBlock.None,
        }, end);
    }

    private static RunSurvivor Move(RunSurvivor survivor, int direction, decimal speed,
            decimal duration, decimal bound)
    {
        decimal target = survivor.PositionSubunitsExact + direction * speed * duration;
        return direction == 0 ? survivor : survivor with
        {
            PositionSubunitsExact = direction > 0
                    ? Math.Clamp(value: target, min: -RunWorld.TravelLimitSubunits, max: bound)
                    : Math.Clamp(value: target, min: bound, max: RunWorld.TravelLimitSubunits),
        };
    }
}
