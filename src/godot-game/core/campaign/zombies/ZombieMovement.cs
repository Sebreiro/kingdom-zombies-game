using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Says how a body without a player moves in the next step.</summary>
internal static class ZombieMovement
{
    /// <summary>
    /// Returns the intent, its generation and the place where the walk ends, in the coordinates of the exact survivor
    /// position. A zombie follows the choice in its record. A row without a zombie record keeps the intent of the camp
    /// and has no such place.
    /// </summary>
    internal static (FoundationHeldIntent? intent, long generation, decimal? stopX) Control(RunPublication current,
            RunSurvivor survivor)
    {
        return survivor.Hostile && Find(records: current.Campaign.Zombies, id: survivor.Id) is { } record
                ? (_walks[record.Direction + 1], 0, record.StopX)
                : (current.Camp.IntentFor(survivorId: survivor.Id), 0, null);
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
