using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Says how a body without a player moves in the next step.</summary>
internal static class ZombieMovement
{
    /// <summary>
    /// Returns the intent, its generation and the place where the walk ends, in the coordinates of the exact survivor
    /// position. A zombie follows the choice in its record. While it winds up a blow it stands still and keeps its
    /// side. A row without a zombie record keeps the intent of the camp and has no such place.
    /// </summary>
    internal static (FoundationHeldIntent? intent, long generation, decimal? stopX) Control(RunPublication current,
            RunSurvivor survivor)
    {
        return survivor.Hostile && Find(records: current.Campaign.Zombies, id: survivor.Id) is { } record
                ? survivor.LandsAt.HasValue ? (_walks[1], 0, null) : (_walks[record.Direction + 1], 0, record.StopX)
                : (current.Camp.IntentFor(survivorId: survivor.Id), 0, null);
    }

    /// <summary>
    /// Finds the first completed living wall in the direction of travel and its near face, in world coordinates. A face
    /// at the place itself counts, so a body on it can only go back, and a body inside a wall is free on both sides.
    /// This is the only place that knows what blocks a zombie.
    /// </summary>
    internal static (string id, long face)? WallAhead(RunDefinitions definitions, RunWorld world, decimal contactX,
            int direction)
    {
        (string id, long face)? first = null;
        foreach (WorldDefense defense in world.Defenses)
        {
            if (!defense.IsWall || !defense.Completed || !defense.Living || RunCampSites.SiteOf(
                    definitions: definitions, id: defense.Id) is not { BlocksZombies: true } site)
            {
                continue;
            }

            long face = checked(defense.Contact.X + site.Collision.X + (direction < 0 ? site.Collision.Width : 0));
            if (direction * (face - contactX) >= 0 && (first is null || direction * (face - first.Value.face) < 0))
            {
                first = (defense.Id, face);
            }
        }

        return first;
    }

    /// <summary>Gets only the face of <see cref="WallAhead"/>.</summary>
    internal static long? WallFace(RunDefinitions definitions, RunWorld world, decimal contactX, int direction)
    {
        return WallAhead(definitions: definitions, world: world, contactX: contactX, direction: direction)?.face;
    }

    /// <summary>The walks to the left, on the spot and to the right. A zombie looks where it goes.</summary>
    private static readonly ImmutableArray<FoundationHeldIntent> _walks =
    [
        new FoundationHeldIntent(sequence: 0, direction: -1), new FoundationHeldIntent(sequence: 0, direction: 0),
        new FoundationHeldIntent(sequence: 0, direction: 1),
    ];

    /// <summary>Finds the record in the list, which stands in ordinal ID order, or null.</summary>
    private static ZombieRecord? Find(ImmutableArray<ZombieRecord> records, string id)
    {
        int low = 0;
        int high = records.Length - 1;
        while (low <= high)
        {
            int middle = (low + high) / 2;
            int order = StringComparer.Ordinal.Compare(x: records[middle].Id, y: id);
            if (order == 0)
            {
                return records[middle];
            }

            if (order < 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return null;
    }
}
