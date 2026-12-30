using System;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Tells everybody what a fight does to a living character: the last hit, a fall, a blow that winds up, a kick and
/// wounds. Zombies and all others follow the same rules here; <see cref="HostileFightColumns"/> only writes them
/// shorter.
/// </summary>
internal static class FightProjections
{
    /// <summary>The time a hit shows, in milliseconds. It covers the longest reaction, a stumble of 0.75 s.</summary>
    internal const long HitMilliseconds = 1000;

    /// <summary>
    /// The time that the blow of a zombie still shows after it landed, in milliseconds. It is the follow-through of the
    /// fastest unarmed blow, that of a runner, so it makes no unarmed blow longer.
    /// </summary>
    internal const long FollowMilliseconds = 400;

    /// <summary>Is true for a body whose health is at most the hurt share of the highest health of its kind.</summary>
    internal static bool Hurt(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.Health <= definitions.Combat.Impact.HurtHealth
                * ActorProfile.Of(definitions: definitions, survivor: survivor).MaximumHealth;
    }

    /// <summary>Gets the last hit while it shows, or null.</summary>
    internal static BodyHit? Shown(RunSurvivor survivor, decimal now)
    {
        return survivor.LastHit is { } hit && now - hit.At < HitMilliseconds ? hit : null;
    }

    /// <summary>
    /// Gets how the thing in <see cref="BodyHit.By"/> hits: a punch, a thrust, a swing, a kick, an arrow or a spit.
    /// </summary>
    internal static HitKind Kind(string by)
    {
        return by switch
        {
            RunImpact.Fists => HitKind.Punch,
            RunImpact.Kick => HitKind.Kick,
            RunImpact.Arrow => HitKind.Arrow,
            RunImpact.Spit => HitKind.Spit,
            "IT-03" => HitKind.Thrust,
            _ => HitKind.Swing,
        };
    }

    /// <summary>Gets how far a hit moved the body, in tenths of a unit.</summary>
    internal static long Tenths(BodyHit hit)
    {
        return decimal.ToInt64(d: decimal.Round(d: hit.Push / 100, decimals: 0, mode: MidpointRounding.AwayFromZero));
    }

    /// <summary>Gets the member <c>Hit</c> of the row of a character, or null while no hit shows.</summary>
    internal static JsonElement? Hit(RunSurvivor survivor, decimal now)
    {
        return Shown(survivor: survivor, now: now) is not { } hit ? null : JsonSerializer.SerializeToElement(value: new
        {
            hit.At,
            Kind = Name(value: Kind(by: hit.By)),
            hit.Heavy,
            hit.Side,
            Effect = Name(value: hit.Effect),
            Push = Tenths(hit: hit),
            Number = survivor.Hits,
        });
    }

    /// <summary>
    /// Gets the member <c>Fall</c> of the row of a character from the throw until the body acts again, or null.
    /// </summary>
    internal static JsonElement? Fall(RunSurvivor survivor, decimal now)
    {
        return !survivor.IsDown(now: now) ? null : JsonSerializer.SerializeToElement(value: new
        {
            At = survivor.DownAt,
            Until = survivor.ActsAt,
            Side = survivor.DownSide,
        });
    }

    /// <summary>
    /// Gets the member <c>WindUp</c> of the row of a character: its heavy blow from the beginning until its hand is
    /// ready again, or null. A cancelled blow is gone at once.
    /// </summary>
    internal static JsonElement? WindUp(RunSurvivor survivor, decimal now)
    {
        if (RunHeavyBlow.Blow(survivor: survivor) is not { Heavy: true } strike)
        {
            return null;
        }

        decimal? lands = Lands(survivor: survivor, since: strike.At, until: strike.ReadyAt, now: now);
        return lands is null ? null : JsonSerializer.SerializeToElement(value: new
        {
            Hand = RunHands.Name(hand: survivor.HeavyHand),
            strike.At,
            LandsAt = lands.Value,
        });
    }

    /// <summary>
    /// Gets when the blow that began at <paramref name="since"/> lands or landed. Null means that it was cancelled,
    /// that it needed no wind-up, or that it landed and does not show any more after
    /// <paramref name="until"/>.
    /// </summary>
    internal static decimal? Lands(RunSurvivor survivor, decimal since, decimal? until, decimal now)
    {
        return survivor.LandsAt ?? (survivor.LandedAt >= since && now < until ? survivor.LandedAt : null);
    }

    /// <summary>
    /// Gets until when the last strike of a zombie shows, or null when it has none. That is the end of the interval of
    /// its attack, but a blow with a wind-up shows at least for <see cref="FollowMilliseconds"/> after its landing: a
    /// fast weapon can be ready before the blow of a slow zombie lands. A shot and a cancelled blow end with the
    /// interval.
    /// </summary>
    internal static decimal? StrikeUntil(RunSurvivor zombie)
    {
        if (zombie.StrikeAt is not { } since || zombie.AttackAvailableAt is not { } ready)
        {
            return null;
        }

        decimal? lands = zombie.StrikeAim is not null ? null
                : zombie.LandsAt ?? (zombie.LandedAt >= since ? zombie.LandedAt : null);
        return lands + FollowMilliseconds > ready ? lands + FollowMilliseconds : ready;
    }

    /// <summary>Gets when the survivor kicked, until it can kick again, or null.</summary>
    internal static decimal? ShoveAt(RunDefinitions definitions, RunSurvivor survivor, decimal now)
    {
        return now < RunShove.ReadyAt(definitions: definitions, survivor: survivor) ? survivor.ShoveAt : null;
    }

    private static string Name(HitKind value)
    {
        return value switch
        {
            HitKind.Punch => "punch",
            HitKind.Thrust => "thrust",
            HitKind.Swing => "swing",
            HitKind.Kick => "kick",
            HitKind.Arrow => "arrow",
            HitKind.Spit => "spit",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(value)),
        };
    }

    private static string Name(HitEffect value)
    {
        return value switch
        {
            HitEffect.None => "none",
            HitEffect.Stagger => "stagger",
            HitEffect.Down => "down",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(value)),
        };
    }
}
