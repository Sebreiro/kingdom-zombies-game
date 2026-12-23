using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the victory card and the defeat screen say to each role, where they stand, who owns a point and a key
/// while they show, and what their buttons lead to (AC-44, AC-46, AC-48, AC-49, AC-53, E148, E149, E151).
/// </summary>
[Trait("Tier", "1")]
public sealed class OutcomeCardTests
{
    /// <summary>
    /// Tracer: in a real solo run a blow destroys the sixth portal. The next world shows the card with its day, the
    /// warning and both buttons. Continue removes it and changes nothing else, and the clock goes on.
    /// </summary>
    [Fact]
    public void OutcomeTracer_LastPortal_ShowsTheCardUntilContinue()
    {
        FoundationCoordinator solo = Solo();
        Shown(coordinator: solo).ShouldBe(expected: new OutcomeView());
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        CampVictoryTests.Destroy(session: session);
        OutcomeView card = Shown(coordinator: solo);
        (card.Card, card.Screen, card.Title, card.Note, card.Day).ShouldBe(expected: (true, false, "Victory", null, 1));
        card.Lines.ShouldBe(expected: ["All portals destroyed on day 1.", Warning]);
        card.Buttons.ShouldBe(expected: [OutcomeButton.Continue, OutcomeButton.MainMenu]);

        RunPublication before = CampSeamTests.Root(session: session);
        solo.DismissVictory().ShouldBeTrue();
        Shown(coordinator: solo).ShouldBe(expected: new OutcomeView());
        solo.DismissVictory().ShouldBeFalse();
        RunPublication after = CampSeamTests.Root(session: session);
        (after.Population, after.Inventory, after.ElapsedMilliseconds).ShouldBe(
                expected: (before.Population, before.Inventory, before.ElapsedMilliseconds));
        solo.Update(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: session).ElapsedMilliseconds.ShouldBe(expected: before.ElapsedMilliseconds + 1000);
        Shown(coordinator: solo).ShouldBe(expected: new OutcomeView());
    }

    /// <summary>Everybody reads the same victory. Only a guest has no Continue, and its note says why.</summary>
    [Fact]
    public void Card_EachRole_HasItsButtonsAndNote()
    {
        const string Host = "Main menu ends the session for every player.";
        const string Guest = "Only the host can continue. You can keep playing.";
        (string role, CampaignViewFrame frame, string? note, bool mayContinue)[] roles =
        [
            ("solo", Solo(world: _won), null, true),
            ("host", Lan(world: _won, hosting: true), Host, true),
            ("guest", Lan(world: _won, hosting: false), Guest, false),
            ("watching host", Watching(frame: Lan(world: _won, hosting: true)), Host, true),
            ("watching guest", Watching(frame: Lan(world: _won, hosting: false)), Guest, false),
        ];
        foreach ((string role, CampaignViewFrame frame, string? note, bool mayContinue) in roles)
        {
            OutcomeView card = OutcomeState.Of(frame: frame, copy: _english);
            (card.Card, card.Title, card.Note).ShouldBe(expected: (true, "Victory", note), customMessage: role);
            card.Lines.ShouldBe(expected: ["All portals destroyed on day 9.", Warning], customMessage: role);
            card.Buttons.ShouldBe(expected: mayContinue ? [OutcomeButton.Continue, OutcomeButton.MainMenu]
                    : [OutcomeButton.MainMenu], customMessage: role);
        }
    }

    /// <summary>
    /// The same world gives the same card however often it comes. A closed card never comes back, neither with a later
    /// world nor after a restore, and a restored open one shows again.
    /// </summary>
    [Fact]
    public void Card_RepeatedAndRestoredWorld_StaysTheSame()
    {
        CampaignViewFrame[] frames = [.. Enumerable.Range(start: 0, count: 20).Select(selector: step =>
                Solo(world: _won with { Elapsed = step }) with { Now = step * 16 })];
        frames.Select(selector: frame => OutcomeState.Of(frame: frame, copy: _english)).Distinct()
                .ShouldHaveSingleItem().Card.ShouldBeTrue();
        FoundationSession session = CampVictoryTests.Ready();
        CampVictoryTests.Destroy(session: session);
        OutcomeView open = Seen(session: session);
        open.Card.ShouldBeTrue();
        Seen(session: PortalDefenseTests.Restored(session: session)).ShouldBe(expected: open);
        session.DismissVictory(bindingId: "local").ShouldBeTrue();
        Seen(session: session).ShouldBe(expected: new OutcomeView());
        FoundationSession restored = PortalDefenseTests.Restored(session: session);
        Seen(session: restored).ShouldBe(expected: new OutcomeView());
        restored.Step(elapsedMilliseconds: 1000);
        Seen(session: restored).ShouldBe(expected: new OutcomeView());
    }

    /// <summary>The frame record says exactly what the card shows.</summary>
    [Fact]
    public void Report_Card_EqualsTheView()
    {
        foreach (bool hosting in new[] { true, false })
        {
            OutcomeReport report = OutcomeState.Of(frame: Lan(world: _won, hosting: hosting), copy: _english).Report;
            (report.Card, report.Screen, report.Day, report.EarlierVictoryDay, report.MayContinue).ShouldBe(
                    expected: (true, false, 9, null, hosting));
            report.Causes.ShouldBeEmpty();
        }

        OutcomeReport none = OutcomeState.Of(frame: Solo(world: new CampaignWorld { Exists = true }), copy: _english)
                .Report;
        (none.Card, none.Screen, none.Day, none.MayContinue).ShouldBe(expected: (false, false, null, false));
    }

    private const string Warning = "Victory recorded. Living zombies can still threaten the camp.";

    /// <summary>The packaged English texts, read once for all tests.</summary>
    private static readonly FoundationCampCopy _english = FoundationCampCopy.Parse(catalog: File.ReadAllBytes(
            path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/content/text/en.json")),
            catalogId: "TXT-01");

    /// <summary>A run that was won on day 9 and goes on.</summary>
    private static readonly CampaignWorld _won = World(outcome: new OutcomeRow
    {
        VictoryAt = 7_000_000,
        VictoryDay = 9,
    });

    /// <summary>Gives a world with an outcome and the two flags that the reader derives from it.</summary>
    private static CampaignWorld World(OutcomeRow outcome)
    {
        return new CampaignWorld
        {
            Exists = true,
            Outcome = outcome,
            Defeated = outcome.DefeatAt is not null,
            VictoryShown = outcome is { VictoryAt: not null, Dismissed: false, DefeatAt: null },
        };
    }

    private static CampaignViewFrame Solo(CampaignWorld world)
    {
        return new CampaignViewFrame
        {
            World = world,
            Survivor = "survivor-01",
            Generation = 7,
            Hosting = true,
            Connected = true,
        };
    }

    private static CampaignViewFrame Lan(CampaignWorld world, bool hosting)
    {
        return Solo(world: world) with { Hosting = hosting, Lan = true };
    }

    private static CampaignViewFrame Watching(CampaignViewFrame frame)
    {
        return frame with { Survivor = null, Generation = 0, Spectator = true };
    }

    /// <summary>Starts a real solo run in which only the last portal stands.</summary>
    private static FoundationCoordinator Solo()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        CampOrderTests.Seed(session: SurvivorsPublicationTests.Session(coordinator: solo), edit: root =>
        {
            foreach (string id in CampVictoryTests.Five)
            {
                Fall(rows: CampaignRootTests.Rows(root: root, name: "Portals"), id: id, change: row =>
                {
                    row["Health"] = 0;
                    row["DestroyedAt"] = 0;
                });
                Fall(rows: CampSeamTests.Rows(root: root, section: "Territory", name: "Portals"), id: id,
                        change: row => row["Active"] = false);
            }
        });
        return solo;
    }

    private static void Fall(JsonArray rows, string id, Action<JsonNode> change)
    {
        change(obj: rows.Single(predicate: row => StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(),
                y: id)).ShouldNotBeNull());
    }

    /// <summary>Gives what the player of a coordinator sees now.</summary>
    private static OutcomeView Shown(FoundationCoordinator coordinator)
    {
        return OutcomeState.Of(frame: Solo(world: CampaignWorld.Read(readback: coordinator.ReadRunRender(),
                binding: coordinator.BindingId)), copy: _english);
    }

    /// <summary>Gives what a solo player of a session sees now.</summary>
    private static OutcomeView Seen(FoundationSession session)
    {
        (Core.Snapshot.FoundationSnapshot roster, System.Text.Json.JsonElement world) = session.ReadRunPublic()
                .ShouldNotBeNull();
        return OutcomeState.Of(frame: Solo(world: CampaignWorld.Read(readback: new FoundationRunReadback(
                roster: roster, world: world, views: [], feedback: null), binding: "local")), copy: _english);
    }
}
