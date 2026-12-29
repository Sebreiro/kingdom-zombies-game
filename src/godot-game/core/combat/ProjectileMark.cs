using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// Where, when and how fast an arrow ended, kept for a short time so every client sees the end once: it can play
/// one sound for the arrow and leave the arrow stuck in the ground. Marks are a picture and change no rule, so a
/// saved run holds none.
/// </summary>
internal sealed record ProjectileMark
{
    /// <summary>The time an arrow stays in the ground or in a blocker, in milliseconds.</summary>
    internal const long TerrainMilliseconds = 3000;

    /// <summary>The time every other end stays known, in milliseconds.</summary>
    internal const long BodyMilliseconds = 1000;

    /// <summary>The most marks a run keeps; the oldest go first.</summary>
    internal const int Capacity = 24;

    internal ProjectileMark(ProjectileContact contact, bool stopped = false)
    {
        Stopped = stopped;
        ArrowId = contact.Arrow.Id;
        Type = contact.Arrow.Type;
        TargetId = contact.TargetId;
        Kind = contact.Kind;
        At = contact.At;
        Position = contact.Arrow.At(now: contact.At);
        Velocity = contact.Arrow.Path.VelocityAt(now: contact.At);
    }

    internal long ArrowId { get; }

    /// <summary>Gets what ended here.</summary>
    internal ProjectileType Type { get; }

    internal string TargetId { get; }
    internal ProjectileKind Kind { get; }

    /// <summary>Gets whether the raised shield of the target stopped the projectile, so nobody was hit.</summary>
    internal bool Stopped { get; }

    internal decimal At { get; }
    internal (decimal x, decimal y) Position { get; }

    /// <summary>Gets the velocity at the contact in subunits per millisecond.</summary>
    internal (decimal x, decimal y) Velocity { get; }

    /// <summary>Drops the marks whose time is over at a moment and adds the new ones.</summary>
    internal static ImmutableArray<ProjectileMark> Follow(ImmutableArray<ProjectileMark> marks,
            ImmutableArray<ProjectileMark> added, long now)
    {
        ProjectileMark[] kept = [.. marks.Where(predicate: mark => now - mark.At < (mark.Kind == ProjectileKind.Terrain
                ? TerrainMilliseconds : BodyMilliseconds)), .. added];
        return [.. kept.Skip(count: Math.Max(val1: 0, val2: kept.Length - Capacity))];
    }
}
