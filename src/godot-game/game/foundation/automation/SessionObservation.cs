using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Automation;

/// <summary>One session of the LAN list in the frame record: what its row says.</summary>
internal sealed record SessionObservation
{
    [JsonInclude]
    internal required string Name { get; init; }
    [JsonInclude]
    internal required string Host { get; init; }
    [JsonInclude]
    internal required string Address { get; init; }
    [JsonInclude]
    internal required int Players { get; init; }
    [JsonInclude]
    internal required int Limit { get; init; }

    /// <summary>Gets why the session cannot be joined, or an empty text.</summary>
    [JsonInclude]
    internal required string State { get; init; }

    internal static ImmutableArray<SessionObservation> Of(FoundationServices services)
    {
        return [.. services.Browser.Rows.Select(selector: row => Of(row: row, services: services))];
    }

    private static SessionObservation Of(SessionAdvertisement row, FoundationServices services)
    {
        return new SessionObservation
        {
            Name = row.SessionName,
            Host = row.HostLabel,
            Address = row.Address,
            Players = row.Occupied,
            Limit = row.Limit,
            State = FoundationBrowser.Refusal(row: row, own: services.Own).Name,
        };
    }
}
