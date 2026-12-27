using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// The people and zombies near a cloth as round bodies, two for each: the trunk and the head. Their speed comes from
/// their places in two frames.
/// </summary>
internal sealed class CampClothCrowd
{
    /// <summary>
    /// Gets who is between two places, in units of the world with y above the ground and negative upward. The seconds
    /// are the time since the last call.
    /// </summary>
    internal ImmutableArray<ClothBody> Near(EquipmentProjectionFrame frame, float left, float right, double seconds)
    {
        var bodies = new List<ClothBody>();
        var seen = new Dictionary<string, Vector2>(comparer: StringComparer.Ordinal);
        foreach (EquipmentProjectionSubject actor in frame.Actors.Where(predicate: actor => actor.DiedAt is null))
        {
            var at = new Vector2(x: (float)(actor.At.x / 1000), y: (float)((frame.Ground - actor.At.y) / 1000));
            if (at.X < left - Reach || at.X > right + Reach)
            {
                continue;
            }

            seen.Add(key: actor.Id, value: at);
            Vector2 velocity = seconds > 0 && _last.TryGetValue(key: actor.Id, value: out Vector2 before)
                    ? (at - before) / (float)seconds : Vector2.Zero;
            if (velocity.Length() > Fastest)
            {
                velocity = Vector2.Zero;
            }

            bodies.Add(item: Body(at: at, height: 1.05f, radius: 0.6f, velocity: velocity));
            bodies.Add(item: Body(at: at, height: 1.7f, radius: 0.42f, velocity: velocity));
        }

        _last = seen;
        return [.. bodies];
    }

    /// <summary>How far beyond the two places somebody can still touch the cloth.</summary>
    private const float Reach = 1.5f;

    /// <summary>A faster change of place is a new place and not a movement, in units per second.</summary>
    private const float Fastest = 15;

    private Dictionary<string, Vector2> _last = new(comparer: StringComparer.Ordinal);

    private static ClothBody Body(Vector2 at, float height, float radius, Vector2 velocity)
    {
        return new ClothBody { At = at - new Vector2(x: 0, y: height), Radius = radius, Velocity = velocity };
    }
}
