using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one roster group: its key (a job ID or controlled), its heading and its ordered rows.</summary>
internal sealed record CampRosterGroup
{
    internal CampRosterGroup(string key, string heading, ImmutableArray<CampRosterRow> rows)
    {
        Key = key;
        Heading = heading;
        Rows = rows;
    }

    internal string Key { get; init; }
    internal string Heading { get; init; }
    internal ImmutableArray<CampRosterRow> Rows { get; init; }
}
