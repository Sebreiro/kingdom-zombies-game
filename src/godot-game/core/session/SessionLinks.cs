using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Remembers which survivor each player had last. A player has one entry, the newest entry is the last one, and above
/// the limit the oldest one goes.
/// </summary>
internal sealed class SessionLinks
{
    internal const int Maximum = 64;

    internal static SessionLinks Empty { get; } = new(rows: []);

    internal static SessionLinks Restore(SnapshotLinkData[] rows)
    {
        return new SessionLinks(rows: [.. rows]);
    }

    internal SessionLinks With(string player, string survivor)
    {
        ImmutableArray<SnapshotLinkData> rows = Without(player: player)._rows.Add(item: new SnapshotLinkData
        {
            PlayerId = player,
            SurvivorId = survivor,
        });
        return new SessionLinks(rows: rows.Length > Maximum ? rows.RemoveAt(index: 0) : rows);
    }

    internal SessionLinks Without(string player)
    {
        return new SessionLinks(rows: _rows.RemoveAll(match: row => Same(row: row, player: player)));
    }

    /// <summary>Gets the survivor of a player, or null when the run does not know the player.</summary>
    internal string? Find(string player)
    {
        return _rows.FirstOrDefault(predicate: row => Same(row: row, player: player))?.SurvivorId;
    }

    internal SnapshotLinkData[] Capture()
    {
        return [.. _rows];
    }

    private readonly ImmutableArray<SnapshotLinkData> _rows;

    private SessionLinks(ImmutableArray<SnapshotLinkData> rows)
    {
        _rows = rows;
    }

    private static bool Same(SnapshotLinkData row, string player)
    {
        return StringComparer.Ordinal.Equals(x: row.PlayerId, y: player);
    }
}
