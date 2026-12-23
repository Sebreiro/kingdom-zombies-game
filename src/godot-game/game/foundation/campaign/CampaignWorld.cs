using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Reads the public world typed for the campaign views. A row that is missing, or that has no readable value, gives an
/// empty value: the protocol has already refused a wrong world, and a view must never stop a frame.
/// </summary>
internal sealed record CampaignWorld
{
    /// <summary>Gets whether a public world has arrived.</summary>
    internal bool Exists { get; init; }

    /// <summary>Gets the time of this world, which on a guest is a little later than the drawn one.</summary>
    internal long Elapsed { get; init; }

    /// <summary>Gets the X of the world origin; every other X counts from the same zero.</summary>
    internal double Origin { get; init; }

    /// <summary>Gets the two camp borders, or null without them.</summary>
    internal (double left, double right)? Borders { get; init; }

    /// <summary>Gets whether the published phase is the night.</summary>
    internal bool Night { get; init; }

    /// <summary>Gets the start of the published phase.</summary>
    internal long PhaseStartedAt { get; init; }

    /// <summary>Gets the end of the published phase, or null before the first step of the run.</summary>
    internal long? PhaseEndsAt { get; init; }

    /// <summary>
    /// Gets the difficulty stage of the host from 0. It may be higher than the last stage of the own configuration.
    /// </summary>
    internal int Stage { get; init; }

    /// <summary>
    /// Gets the explored spans from left to right, or null while the host has not sent any. A view then knows nothing
    /// about the ground, which is not the same as a map without explored ground.
    /// </summary>
    internal ImmutableArray<(double from, double to)>? Explored { get; init; }

    /// <summary>Gets the portals that somebody has seen, in ordinal ID order.</summary>
    internal ImmutableArray<PortalRow> Portals { get; init; } = [];

    /// <summary>
    /// Gets the left and the right rally with the numbers that everybody may know, or no row in a run without a camp.
    /// The price and the reason of a player are in its own camp scope.
    /// </summary>
    internal ImmutableArray<RallyRow> Rallies { get; init; } = [];

    internal ImmutableArray<CampaignSite> Sites { get; init; } = [];

    /// <summary>Gets the players with a living survivor by player number.</summary>
    internal ImmutableArray<CampaignPlayer> Players { get; init; } = [];

    /// <summary>Gets the victory and the defeat of the run, or null while there was neither.</summary>
    internal OutcomeRow? Outcome { get; init; }

    /// <summary>Gets whether the run is lost.</summary>
    internal bool Defeated { get; init; }

    /// <summary>
    /// Gets whether the victory card shows now: the run is won, the host has not closed the card and no defeat
    /// followed. It can be true in the first world, because a run can start without a portal.
    /// </summary>
    internal bool VictoryShown { get; init; }

    /// <summary>Reads the newest public world of the readback for the player with the binding.</summary>
    internal static CampaignWorld Read(FoundationRunReadback? readback, string binding)
    {
        if (readback?.World is not { ValueKind: JsonValueKind.Object } world)
        {
            return new CampaignWorld();
        }

        OutcomeRow? outcome = OutcomeOf(world: world);
        _ = world.TryGetProperty(propertyName: "Clock", value: out JsonElement clock);
        return new CampaignWorld
        {
            Exists = true,
            Elapsed = (long)(Number(row: world, name: "Elapsed") ?? 0),
            Origin = Number(row: world, name: "OriginX") ?? 0,
            Borders = Number(row: world, name: "CampLeft") is { } left
                    && Number(row: world, name: "CampRight") is { } right ? (left, right) : null,
            Night = clock is { ValueKind: JsonValueKind.Object } && Flag(row: clock, name: "Night"),
            PhaseStartedAt = (long)(Number(row: clock, name: "PhaseStartedAt") ?? 0),
            PhaseEndsAt = (long?)Number(row: clock, name: "PhaseEndsAt"),
            Stage = Count(row: clock, name: "Stage"),
            Explored = Rows(world: world, name: "Explored").Select(selector: Spans).FirstOrDefault(),
            Portals = [.. Rows(world: world, name: "Portals").Select(selector: Portal).OfType<PortalRow>()],
            Rallies = [.. Rows(world: world, name: "Rallies").Select(selector: Rally).OfType<RallyRow>()],
            Outcome = outcome,
            Defeated = outcome is { DefeatAt: not null },
            VictoryShown = outcome is { VictoryAt: not null, Dismissed: false, DefeatAt: null },
            Sites = [.. Rows(world: world, name: "Sites").Select(selector: Site).OfType<CampaignSite>()],
            Players = [.. PlayersOf(readback: readback, world: world, binding: binding)
                    .OrderBy(keySelector: player => player.Slot)],
        };
    }

    private static ImmutableArray<(double from, double to)>? Spans(JsonElement row)
    {
        if (row.ValueKind is not JsonValueKind.Object || !row.TryGetProperty(propertyName: "Spans",
                value: out JsonElement borders) || borders.ValueKind is not JsonValueKind.Array)
        {
            return null;
        }

        double[] places = [.. borders.EnumerateArray().Where(predicate: border =>
                border.ValueKind is JsonValueKind.Number).Select(selector: border => border.GetDouble())];
        return [.. places.Chunk(size: 2).Where(predicate: pair => pair.Length == 2)
                .Select(selector: pair => (pair[0], pair[1]))];
    }

    private static PortalRow? Portal(JsonElement row)
    {
        return Text(row: row, name: "Id") is { } id && Number(row: row, name: "X") is { } x
                && Number(row: row, name: "Health") is { } health && Number(row: row, name: "Maximum") is { } maximum
                ? new PortalRow
                {
                    Id = id,
                    X = x,
                    Health = health,
                    Maximum = maximum,
                    DestroyedAt = (long?)Number(row: row, name: "DestroyedAt"),
                } : null;
    }

    private static RallyRow? Rally(JsonElement row)
    {
        return Text(row: row, name: "Id") is { } id && Text(row: row, name: "Side") is { } side
                && Number(row: row, name: "X") is { } x && Text(row: row, name: "State") is { } state
                ? new RallyRow
                {
                    Id = id,
                    Side = side,
                    X = x,
                    Stationed = Count(row: row, name: "Stationed"),
                    Ready = Count(row: row, name: "Ready"),
                    Needed = Count(row: row, name: "Needed"),
                    Melee = Count(row: row, name: "Melee"),
                    Archers = Count(row: row, name: "Archers"),
                    Unarmed = Count(row: row, name: "Unarmed"),
                    Next = Text(row: row, name: "Next"),
                    State = state,
                    Order = Text(row: row, name: "Order"),
                    Target = Text(row: row, name: "Target"),
                    Out = Count(row: row, name: "Out"),
                    OnTheWay = Count(row: row, name: "OnTheWay"),
                } : null;
    }

    private static OutcomeRow? OutcomeOf(JsonElement world)
    {
        return world.TryGetProperty(propertyName: nameof(Outcome), value: out JsonElement row)
                && row.ValueKind is JsonValueKind.Object ? new OutcomeRow
                {
                    VictoryAt = (long?)Number(row: row, name: "VictoryAt"),
                    VictoryDay = (int?)Number(row: row, name: "VictoryDay"),
                    Dismissed = Flag(row: row, name: "Dismissed"),
                    DefeatAt = (long?)Number(row: row, name: "DefeatAt"),
                    DefeatDay = (int?)Number(row: row, name: "DefeatDay"),
                    MainDestroyed = Flag(row: row, name: "MainDestroyed"),
                    NoSurvivors = Flag(row: row, name: "NoSurvivors"),
                } : null;
    }

    private static CampaignSite? Site(JsonElement row)
    {
        return Text(row: row, name: "Id") is { } id && Text(row: row, name: "Kind") is { } kind
                && Text(row: row, name: "Side") is { } side && Number(row: row, name: "X") is { } x
                && Text(row: row, name: "State") is { } state
                ? new CampaignSite { Id = id, Kind = kind, Side = side, X = x, State = state } : null;
    }

    /// <summary>
    /// Gives a player for each living character that belongs to somebody in the roster. The dead have no such row.
    /// </summary>
    private static IEnumerable<CampaignPlayer> PlayersOf(FoundationRunReadback readback, JsonElement world,
            string binding)
    {
        foreach (JsonElement row in Rows(world: world, name: "Actors"))
        {
            if (Text(row: row, name: "BindingId") is { } owner && Text(row: row, name: "Id") is { } id
                    && Number(row: row, name: "X") is { } x
                    && readback.Roster.Participants.FirstOrDefault(predicate: participant => Same(
                            left: participant.BindingId, right: owner)) is FoundationParticipantState player)
            {
                yield return new CampaignPlayer
                {
                    Slot = player.Slot,
                    Name = player.Label,
                    SurvivorId = id,
                    X = x,
                    Own = Same(left: owner, right: binding),
                };
            }
        }
    }

    private static JsonElement.ArrayEnumerator Rows(JsonElement world, string name)
    {
        return world.TryGetProperty(propertyName: name, value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array ? rows.EnumerateArray() : default;
    }

    private static string? Text(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.String ? value.GetString() : null;
    }

    private static double? Number(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.Number ? value.GetDouble() : null;
    }

    private static int Count(JsonElement row, string name)
    {
        return (int)(Number(row: row, name: name) ?? 0);
    }

    private static bool Flag(JsonElement row, string name)
    {
        return row.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.True;
    }

    private static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }
}
