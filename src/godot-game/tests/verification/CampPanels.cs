using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Makes what the line builders of the building panels read: a small world, the site of the panel and its Works rows.
/// The world has the main building and one building of each new kind, all standing.
/// </summary>
internal static class CampPanels
{
    internal const string Barracks = "left.barracks.1";
    internal const string Sawmill = "right.sawmill.1";
    internal const string Workshop = "right.workshop.1";

    /// <summary>Gets the packaged numbers of the buildings, as the client reads them.</summary>
    internal static CampBuildingFacts Facts => _facts.Value;

    /// <summary>Reads the packaged buildings.json.</summary>
    internal static byte[] Document()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/buildings.json"));
    }

    /// <summary>
    /// Makes a world with these people, by day or at night. An actor of the list <paramref name="actors"/> stands so
    /// many subunits away from the workshop, on the ground.
    /// </summary>
    internal static JsonElement World(IEnumerable<JsonElement> people, bool night = false,
            params (string id, long distance)[] actors)
    {
        JsonNode world = JsonSerializer.SerializeToNode(value: Fixture.World(people: people, sites:
        [
            Fixture.Site(id: "main", kind: "Main"),
            Fixture.Site(id: Barracks, kind: "Barracks", side: "Left", x: -13_000),
            Fixture.Site(id: Sawmill, kind: "Sawmill", x: 13_000),
            Fixture.Site(id: Workshop, kind: "Workshop", x: BenchX),
        ])).ShouldNotBeNull();
        world["Clock"] = new JsonObject { ["Night"] = night };
        world["Ground"] = 0;
        world["Actors"] = JsonSerializer.SerializeToNode(value: actors.Select(selector: actor =>
                new { Id = actor.id, X = BenchX + actor.distance, Y = 0 }));
        return JsonSerializer.SerializeToElement(value: world);
    }

    internal static CampOrderSite Site(string id, string kind, int tier = 1, string state = "Completed",
            int? target = null, string? waiting = null)
    {
        return new CampOrderSite(id: id, kind: kind, side: "Right", x: BenchX, tier: tier, state: state, health: null,
                maximum: null, order: target is null ? null : "Construction", orderTier: target, workDone: null,
                workTotal: null, workers: 0, waiting: waiting);
    }

    internal static CampOrderContext Context(JsonElement world, CampOrderSite site, CampWindowSubmission? inFlight,
            params CampWorksRow[] works)
    {
        return new CampOrderContext(copy: Fixture.English, readback: Fixture.Base, world: world, site: site,
                survivor: Fixture.Owner, generation: 1, inFlight: inFlight)
        {
            Works = [.. works],
        };
    }

    /// <summary>Makes the row of the main building, which carries the alarm of the camp.</summary>
    internal static CampWorksRow Hall(bool alarm)
    {
        return new CampWorksRow { Id = "main", Kind = "Main", Inside = 2, Places = 9, Alarm = alarm };
    }

    /// <summary>Makes a request of the window that has no answer yet.</summary>
    internal static CampWindowSubmission Sent(string kind, string subject, object? request = null)
    {
        return new CampWindowSubmission(sequence: 1, tab: CampWindowTab.Main, terms: new CampWindowTerms(kind: kind,
                request: JsonSerializer.SerializeToElement(value: request ?? new { }), subject: subject, quantity: 1,
                price: 0), watermark: 0);
    }

    internal static CampOrderOffer Offer(string kind, string target, string status)
    {
        return new CampOrderOffer(kind: kind, targetId: target, price: null, status: status);
    }

    private const long BenchX = 21_000;

    private static readonly Lazy<CampBuildingFacts> _facts = new(valueFactory: () =>
            CampBuildingFacts.Parse(document: Document()));
}
