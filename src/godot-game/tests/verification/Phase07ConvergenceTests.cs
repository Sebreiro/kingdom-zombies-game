using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves projection convergence (07-32, B-18 guest half): a guest's world and camp scope match the host, two
/// participants race to one host order (E164, AC-07; D-27 limits Phase 7 to a host and one guest), the 100-survivor
/// camp scope fits the view limits and one frame of host cost (C-10), and the 07-18 and 07-24 contracts hold. The
/// class runs in <see cref="Phase07SerialGroup"/>, alone after the parallel Tier-1 classes, so the C-10 frame
/// median measures the camp readback and not the load of other classes (07-29 1D1-WR-04).
/// </summary>
[Trait("Tier", "1")]
[Collection(name: nameof(Phase07SerialGroup))]
public sealed class Phase07ConvergenceTests
{
    /// <summary>
    /// B-18 (one guest, D-27): over a populated authored camp the guest's world (Clock and every camp collection) is
    /// JSON-equal to the host's public world at the same revision, assembled from more than one part; before it asks,
    /// the guest receives no camp frame and no stash field; after it asks, its camp scope equals the host's
    /// projection for its identity; away from the main building it reads no stash money or foods.
    /// </summary>
    [Fact]
    public void Convergence_OneGuest_MatchesHostProjection()
    {
        var room = new Phase06PublicationTests.Room(read: Phase07CoherenceTests.Packaged);
        FoundationSession host = Phase06PublicationTests.Session(coordinator: room.Host);
        _ = Phase07CoherenceTests.Populate(session: host);
        FoundationCoordinator guest = room.Join(sender: 2);
        Sync(room: room, guest: guest, host: host);
        SameWorld(guest: guest, host: host);
        Frames(room: room, kind: "world-part").Any(predicate: frame => frame.Parts > 1).ShouldBeTrue();
        Frames(room: room, kind: "view-part").Where(predicate: frame => Same(left: frame.Scope, right: "camp"))
                .ShouldBeEmpty();
        Received(room: room).ShouldNotContain(expected: "StashMoney", customMessage: "no camp scope before asking");
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        Sync(room: room, guest: guest, host: host);
        SameScope(guest: guest, host: host);
        string survivor = Leased(session: host, binding: guest.BindingId);
        Phase07ReservesTests.Place(session: host, survivorId: survivor,
                x: Phase07OrderTests.Relative(session: host, x: -40_000));
        Sync(room: room, guest: guest, host: host);
        JsonElement header = SameScope(guest: guest, host: host);
        header.GetProperty(propertyName: "AtMainBuilding").GetBoolean().ShouldBeFalse();
        header.GetProperty(propertyName: "StashMoney").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        header.GetProperty(propertyName: "Foods").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        SameWorld(guest: guest, host: host);
    }

    /// <summary>
    /// E164 (two participants, D-27): the host and one guest race, within one exchange each, for the last fireside
    /// place, one survivor's job change, the last stash berry, a camp-build and a camp-clear; exactly one commits,
    /// the loser gets the answer to its own request with its specific status and its money unchanged, the winner
    /// pays once, the camp-clear race commits in the host frame that crosses dawn and that frame processes each dawn
    /// event once, a guest whose survivor dies before the host receives gets AccessLost without charge, and both
    /// peers hold the same camp collections afterwards.
    /// </summary>
    [Fact]
    public void Phase07_E164_TwoParticipantRacesCommitOnce()
    {
        var room = new Phase06PublicationTests.Room(read: Phase07CoherenceTests.Packaged);
        FoundationSession host = Phase06PublicationTests.Session(coordinator: room.Host);
        host.Step(elapsedMilliseconds: 1000);
        FoundationCoordinator guest = room.Join(sender: 2);
        string mine = Leased(session: host, binding: "local");
        string theirs = Leased(session: host, binding: guest.BindingId);
        Sync(room: room, guest: guest, host: host);
        Fill(session: host);
        Contest(room: room, guest: guest, host: host, x: 0, price: 12, kind: "camp-recruit",
                request: JsonSerializer.SerializeToElement(value: new { Price = 12 }), loser: "FiresideFull");
        string recruit = RunPopulation.SurvivorId(ordinal: Root(session: host).Camp.People.NextRecruitOrdinal - 1);
        Contest(room: room, guest: guest, host: host, x: 0, price: 8, kind: "camp-role", loser: "NotEligible",
                request: Role(survivor: recruit));
        LastBerry(session: host);
        Contest(room: room, guest: guest, host: host, x: 0, price: 0, kind: "camp-sell", loser: "StaleQuote",
                request: Sale());
        Contest(room: room, guest: guest, host: host, x: -25_000, price: 20, kind: "camp-build",
                request: Phase07OrderTests.Request(site: "left.wall.1", price: 20), loser: "OrderInProgress");
        Dawn(room: room, guest: guest, host: host);
        Lost(room: room, guest: guest, host: host, survivor: theirs);
        Same(left: mine, right: theirs).ShouldBeFalse();
    }

    /// <summary>
    /// C-10: the 100-survivor host-local camp scope stays within MaximumViewRows and MaximumViewParts, and the median
    /// of 31 frames (after 5 warm-ups) of the host readback plus the roster rebuild is at most 16 ms.
    /// </summary>
    [Fact]
    public void Convergence_HundredSurvivorScope_FitsFrameBudget()
    {
        var room = new Phase06PublicationTests.Room(read: Phase07CoherenceTests.Packaged);
        FoundationSession host = Phase06PublicationTests.Session(coordinator: room.Host);
        _ = Phase07CoherenceTests.Populate(session: host);
        room.Host.RequestRunCamp(open: true).ShouldBeTrue();
        room.Host.Update(elapsedMilliseconds: 0);
        (string scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) camp =
                Camp(host: host, binding: "local", player: room.Host.PlayerId);
        FoundationSnapshot roster = host.ReadRunPublic().ShouldNotBeNull().roster;
        camp.rows.Length.ShouldBeLessThanOrEqualTo(expected: FoundationProtocol.MaximumViewRows);
        var template = new FoundationRunFrame { Scope = "camp", Epoch = camp.generation, Body = camp.header };
        ImmutableArray<byte[]> parts = FoundationProtocol.EncodeView(rows: camp.rows, template: template,
                envelope: part => new FoundationEnvelope(kind: "view-part", sessionId: roster.SessionId,
                        revision: roster.Revision, snapshot: roster, attemptId: "visit", game: part));
        parts.Length.ShouldBeLessThanOrEqualTo(expected: FoundationProtocol.MaximumViewParts);
        FoundationCampCopy copy = Copy();
        double[] costs = [.. Enumerable.Range(start: 0, count: 36).Select(selector: _ => Frame(room: room,
                copy: copy)).Skip(count: 5).Order()];
        double median = costs[costs.Length / 2];
        int largest = parts.Max(selector: part => part.Length);
        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(formattable:
                $"C10_SCOPE rows={camp.rows.Length} parts={parts.Length} largest={largest} median_ms={median:F3}"));
        median.ShouldBeLessThanOrEqualTo(expected: 16d);
    }

    /// <summary>
    /// 07-18: across a populated camp's continuation through nightfall and dawn, every People row resolves through
    /// FoundationCampRoster without CAMP_ROSTER_TARGET, every target-bearing kind of the 07-18 table (Gathering,
    /// Building, Repairing and Guarding) included, and every delivered activity kind has its roster text.
    /// </summary>
    [Fact]
    public void Convergence_RosterTargets_ResolveEveryActivity()
    {
        FoundationSession session = Phase07CoherenceTests.Populated(read: Phase07CoherenceTests.Packaged);
        FoundationCampCopy copy = Copy();
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (long step in Phase07CoherenceTests.Schedule(from: Phase07CoherenceTests.Elapsed(session: session),
                to: 901_000))
        {
            session.Step(elapsedMilliseconds: step);
            JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
            foreach (FoundationCampRoster.Person person in FoundationCampRoster.People(world: world))
            {
                FoundationCampRoster.Activity(copy: copy, person: person, world: world).ShouldNotBeNullOrEmpty();
                _ = seen.Add(item: person.Activity);
            }
        }

        (seen.Contains(item: "Gathering"), seen.Contains(item: "Building"), seen.Contains(item: "Repairing"),
                seen.Contains(item: "Guarding")).ShouldBe(expected: (true, true, true, true));
        JsonElement last = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationCampRoster.Person idle = FoundationCampRoster.People(world: last).First(predicate: row =>
                row.ControllerSlot is null);
        foreach (string kind in Enum.GetNames<RunCampPeople.ActivityKind>().Where(predicate: name =>
                name is not ("Gathering" or "Building" or "Repairing" or "Guarding")))
        {
            FoundationCampRoster.Activity(copy: copy, person: idle with { Activity = kind, TargetId = null },
                    world: last).ShouldNotBeNullOrEmpty(customMessage: kind);
        }

        TestContext.Current.TestOutputHelper?.WriteLine(message: "ROSTER_SEEN " + string.Join(separator: ",",
                values: seen.Order(comparer: StringComparer.Ordinal)));
    }

    /// <summary>
    /// 07-24: FoundationCampSites.InReach and RunCampSites.InReach both include a Wall frame and a Tower frame with the
    /// local contact exactly 3.000 u from (site X, Ground) and both exclude it at 3.001 u.
    /// </summary>
    [Fact]
    public void Convergence_FrameReach_MatchesHostAtBoundary()
    {
        foreach (string site in new[] { "left.wall.1", "left.tower.1" })
        {
            foreach ((long offset, bool inside) in new[] { (3000L, true), (3001L, false) })
            {
                var room = new Phase06PublicationTests.Room(read: Phase07CoherenceTests.Packaged);
                FoundationSession host = Phase06PublicationTests.Session(coordinator: room.Host);
                (RunCampSites.SiteKind kind, long x) = Phase07RepairTests.Locate(session: host, id: site);
                Frame(session: host, site: site, kind: kind, x: x);
                Phase07ReservesTests.Place(session: host, survivorId: Phase06MeleeTests.Owner,
                        x: Phase07OrderTests.Relative(session: host, x: x + offset));
                room.Host.RequestRunCamp(open: true).ShouldBeTrue();
                room.Host.Update(elapsedMilliseconds: 0);
                FoundationRunReadback readback = room.Host.ReadRunRender().ShouldNotBeNull();
                FoundationCampSites.InReach(readback: readback, epoch: readback.Views["camp"].Epoch,
                        survivor: Phase06MeleeTests.Owner).ShouldNotBeNull().Contains(value: site,
                                comparer: StringComparer.Ordinal)
                        .ShouldBe(expected: inside, customMessage: site);
                FoundationSession.RunPublication root = Root(session: host);
                RunCampSites.InReach(world: root.World, definitions: root.Definitions,
                        survivor: Phase06MeleeTests.Survivor(session: host),
                        structure: Phase07OrderTests.Structure(session: host, id: site)).ShouldBe(expected: inside);
            }
        }
    }

    /// <summary>
    /// 07-24 panel contract: destroyed walls and towers report their last completed tier and carry a camp-rebuild row
    /// in reach while a destroyed main building has none; frames carry no purchase row; an uncleared clearing carries
    /// a camp-clear row, also while ordered; a completed structure carries camp-upgrade and camp-repair rows.
    /// </summary>
    [Fact]
    public void Convergence_SiteRows_MatchPanelContract()
    {
        FoundationSession session = Phase07CoherenceTests.Source(read: Phase07CoherenceTests.Packaged);
        session.Step(elapsedMilliseconds: 1000);
        Phase07RepairTests.Destroyed(session: session, id: "right.wall.1", lastTier: 2);
        Phase07RepairTests.Destroyed(session: session, id: "right.tower.1", lastTier: 1);
        foreach (string site in new[] { "right.wall.1", "right.tower.1" })
        {
            Tier(session: session, site: site).ShouldBe(expected: Same(left: site, right: "right.wall.1") ? 2 : 1);
            Eligible(session: session, x: 23_000, kind: "camp-rebuild", site: site).ShouldBeTrue(customMessage: site);
        }

        Phase07RepairTests.Destroyed(session: session, id: RunCampSites.MainId, lastTier: 1);
        Eligible(session: session, x: 0, kind: "camp-rebuild", site: RunCampSites.MainId).ShouldBeFalse();
        Frame(session: session, site: "left.wall.1", kind: RunCampSites.SiteKind.Wall, x: -25_000);
        Rows(session: session, x: -25_000).ShouldNotContain(elementPredicate: row => Same(left: row.TargetId,
                right: "left.wall.1"));
        Eligible(session: session, x: -50_000, kind: "camp-clear", site: "left.clearing.1").ShouldBeTrue();
        Phase07ClearingTests.SeedOrder(session: session, id: "left.clearing.1", paid: 15, workTotal: 30,
                workDone: 0, tier: 1);
        Eligible(session: session, x: -50_000, kind: "camp-clear", site: "left.clearing.1").ShouldBeTrue();
        Phase07RepairTests.Completed(session: session, id: "left.tower.1", tier: 1, health: 100);
        Eligible(session: session, x: -21_000, kind: "camp-upgrade", site: "left.tower.1").ShouldBeTrue();
        Eligible(session: session, x: -21_000, kind: "camp-repair", site: "left.tower.1").ShouldBeTrue();
    }

    /// <summary>
    /// The camp scope's food stock has one authority: with berries in direct stash cells and inside a stashed
    /// container, Foods Stock equals RunStash.StashQuantity (direct cells only).
    /// </summary>
    [Fact]
    public void Convergence_StashStock_UsesStashQuantity()
    {
        FoundationSession session = Phase07CoherenceTests.Source(read: Phase07CoherenceTests.Packaged);
        session.Step(elapsedMilliseconds: 1000);
        RunInventory.Item bag = Phase07CoherenceTests.Store(session: session, definitionId: "IT-23", quantity: 1);
        RunDefinitions.Item berry = session.Definitions.Items["IT-08"];
        var inner = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: berry.Id, quantity: 7,
                condition: berry.MaximumCondition, location: RunItemTransfer.Container(definition: berry,
                        containerId: bag.Id, x: 0, y: 0), storageGrid: berry.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(
                item: inner), nextItemId: checked(inner.Id + 1))).ShouldBeTrue();
        Phase07ReservesTests.Place(session: session, survivorId: Phase06MeleeTests.Owner,
                x: Phase07OrderTests.Relative(session: session, x: 0));
        FoundationSession.RunPublication root = Root(session: session);
        JsonElement header = RunProjections.CampView(root: root, actor: Phase06MeleeTests.Survivor(session: session),
                generation: 1).header;
        int stock = header.GetProperty(propertyName: "Foods").EnumerateArray().Single(predicate: row => Same(
                left: row.GetProperty(propertyName: "DefinitionId").GetString(), right: "IT-08"))
                .GetProperty(propertyName: "Stock").GetInt32();
        stock.ShouldBe(expected: RunStash.StashQuantity(inventory: root.Inventory, definitionId: "IT-08"));
        root.Inventory.Items.Where(predicate: item => Same(left: item.DefinitionId, right: "IT-08"))
                .Sum(selector: item => item.Quantity).ShouldBeGreaterThan(expected: stock);
    }

    /// <summary>Builds the camp-role request for a gatherer job at 8.</summary>
    private static JsonElement Role(string survivor)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            Role = "gatherer",
            Price = 8,
        });
    }

    /// <summary>Builds the camp-sell request for one berry at 1.</summary>
    private static JsonElement Sale()
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Food = "IT-08",
            Quantity = 1,
            UnitPrice = 1,
        });
    }

    /// <summary>Reads the host projection of the camp scope for the identity.</summary>
    private static (string scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows)
            Camp(FoundationSession host, string binding, string player)
    {
        return host.ReadRunViews(identity: (host.Snapshot.SessionId, binding, player), includeCamp: true)
                .ShouldNotBeNull().views.Single(predicate: row => Same(left: row.scope, right: "camp"));
    }

    /// <summary>Exchanges in 50 ms steps until the guest's world revision equals the host's (at most 40).</summary>
    private static void Sync(Phase06PublicationTests.Room room, FoundationCoordinator guest, FoundationSession host)
    {
        for (int pass = 0; pass < 40; pass++)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 50);
            if (guest.ReadRunRender() is { World: not null } readback
                    && readback.Roster.Revision == host.Snapshot.Revision
                    && (!guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp")
                            || readback.Views["camp"].Revision == host.Snapshot.Revision))
            {
                return;
            }
        }

        guest.ReadRunRender().ShouldNotBeNull().Roster.Revision.ShouldBe(expected: host.Snapshot.Revision);
    }

    /// <summary>Expects the guest's Clock and every member of its world to equal the host's public world.</summary>
    private static void SameWorld(FoundationCoordinator guest, FoundationSession host)
    {
        JsonElement world = guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull();
        JsonElement authority = host.ReadRunPublic().ShouldNotBeNull().world;
        world.GetProperty(propertyName: "Clock").GetRawText().ShouldBe(
                expected: authority.GetProperty(propertyName: "Clock").GetRawText());
        foreach (JsonProperty member in authority.EnumerateObject())
        {
            world.GetProperty(propertyName: member.Name).GetRawText().ShouldBe(expected: member.Value.GetRawText(),
                    customMessage: member.Name);
        }
    }

    /// <summary>Expects the guest camp scope to equal the host projection for its identity; returns its header.
    /// </summary>
    private static JsonElement SameScope(FoundationCoordinator guest, FoundationSession host)
    {
        FoundationRunView view = guest.ReadRunRender().ShouldNotBeNull().Views["camp"];
        (string scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) expected =
                Camp(host: host, binding: guest.BindingId, player: guest.PlayerId);
        view.Header.GetRawText().ShouldBe(expected: expected.header.GetRawText());
        view.Rows.Select(selector: row => row.GetRawText()).ShouldBe(
                expected: expected.rows.Select(selector: row => row.GetRawText()));
        return view.Header;
    }

    /// <summary>Lists the frames of the kind sent to the guest (peer 2).</summary>
    private static FoundationRunFrame[] Frames(Phase06PublicationTests.Room room, string kind)
    {
        return [.. room.History.Where(predicate: row => row.Peer == 2).Select(selector: row =>
                FoundationProtocol.Decode(bytes: row.Payload)).Where(predicate: envelope => Same(
                        left: envelope.Kind, right: kind))
                .Select(selector: envelope => envelope.Game.ShouldNotBeNull())];
    }

    /// <summary>Concatenates every payload sent to the guest as text.</summary>
    private static string Received(Phase06PublicationTests.Room room)
    {
        return string.Concat(values: room.History.Where(predicate: row => row.Peer == 2).Select(selector: row =>
                Encoding.UTF8.GetString(bytes: row.Payload)));
    }

    /// <summary>Finds the survivor leased by the binding.</summary>
    private static string Leased(FoundationSession session, string binding)
    {
        return session.Population.Leases.Single(predicate: row => Same(left: row.BindingId, right: binding))
                .SurvivorId;
    }

    /// <summary>Grows unassigned survivors until exactly one fireside place is left.</summary>
    private static void Fill(FoundationSession session)
    {
        RunCampPeople.Limits limits = RunCampPeople.Capacity(root: Root(session: session)).ShouldNotBeNull();
        int missing = limits.FiresideLimit - limits.Fireside - 1;
        if (missing > 0)
        {
            Phase07RecruitTests.Grow(session: session, count: missing, role: "unassigned");
        }

        RunCampPeople.Limits left = RunCampPeople.Capacity(root: Root(session: session)).ShouldNotBeNull();
        (left.FiresideLimit - left.Fireside).ShouldBe(expected: 1);
    }

    /// <summary>
    /// Runs one two-participant race: both survivors stand at x with the price funded, the host submits locally and
    /// the guest over the wire before the host receives; the host commits once and the guest gets the loser status
    /// with its money unchanged, the host pays the price once, and both peers then hold the same camp collections.
    /// </summary>
    private static void Contest(Phase06PublicationTests.Room room, FoundationCoordinator guest, FoundationSession host,
            long x, int price, string kind, JsonElement request, string loser, long elapsed = 0, int day = 0)
    {
        string mine = Leased(session: host, binding: "local");
        string theirs = Leased(session: host, binding: guest.BindingId);
        foreach (string id in new[] { mine, theirs })
        {
            Phase07ReservesTests.Place(session: host, survivorId: id, x: Phase07OrderTests.Relative(session: host,
                    x: x));
            if (price > 0)
            {
                Phase07RepairTests.Purse(session: host, amount: price, owner: id);
            }
        }

        Sync(room: room, guest: guest, host: host);
        (long hostMoney, long guestMoney) = (Phase07PaymentTests.Carried(session: host, survivorId: mine),
                Phase07PaymentTests.Carried(session: host, survivorId: theirs));
        (long sequence, _) = guest.SubmitRunAction(kind: kind, request: request).ShouldNotBeNull();
        room.Host.SubmitRunAction(kind: kind, request: request).ShouldNotBeNull().status.ShouldBe(
                expected: "Accepted", customMessage: kind);
        if (day > 0)
        {
            Root(session: host).Camp.Clock.Day.ShouldBe(expected: day, customMessage: kind);
        }

        room.Exchange(sender: 2, guest: guest, elapsed: elapsed);
        guest.RunActionFeedback.ShouldBe(expected: (sequence, kind, loser, false), customMessage: kind);
        Phase07PaymentTests.Carried(session: host, survivorId: mine).ShouldBe(expected: hostMoney - price);
        Phase07PaymentTests.Carried(session: host, survivorId: theirs).ShouldBe(expected: guestMoney);
        Sync(room: room, guest: guest, host: host);
        SameWorld(guest: guest, host: host);
    }

    /// <summary>Leaves exactly one berry in the stash: one direct stack of quantity 1.</summary>
    private static void LastBerry(FoundationSession session)
    {
        RunInventory.Item[] stacks = Phase07SaleTests.DirectStash(session: session, definitionId: "IT-08");
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items
                .Where(predicate: item => !stacks.Skip(count: 1).Any(predicate: other => other.Id == item.Id))
                .Select(selector: item => item.Id == stacks[0].Id ? item with { Quantity = 1 } : item)]))
                .ShouldBeTrue();
        Phase07SaleTests.Stock(session: session, food: "IT-08").ShouldBe(expected: 1);
    }

    /// <summary>
    /// Steps the host to 500 ms before dawn and races camp-clear there: the host commits locally on day 1 and the
    /// guest's request reaches the host in the single 1 000 ms exchange that crosses dawn. That frame answers the
    /// loser once, charges once and processes each DT-02 dawn event of day 2 exactly once, and both peers hold the
    /// same world (07-29 1D1-WR-03).
    /// </summary>
    private static void Dawn(Phase06PublicationTests.Room room, FoundationCoordinator guest, FoundationSession host)
    {
        foreach (long step in Phase07CoherenceTests.Schedule(from: Phase07CoherenceTests.Elapsed(session: host),
                to: 899_500))
        {
            host.Step(elapsedMilliseconds: step);
        }

        Contest(room: room, guest: guest, host: host, x: -50_000, price: 15, kind: "camp-clear",
                request: Phase07ClearingTests.Request(site: "left.clearing.1", price: 15), loser: "OrderInProgress",
                elapsed: 1000, day: 1);
        RunCamp camp = Root(session: host).Camp;
        camp.Clock.Day.ShouldBe(expected: 2);
        camp.Clock.Processed.ShouldBe(expected: [.. host.Definitions.Camp.Time.DawnEvents.Select(
                selector: id => "dawn.2." + id)], ignoreOrder: true);
        camp.Clock.Processed.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(
                expected: camp.Clock.Processed.Length);
        camp.Events.Count(predicate: row => row.Kind == RunCamp.EventKind.Dawn).ShouldBe(expected: 1);
        SameWorld(guest: guest, host: host);
    }

    /// <summary>
    /// The guest submits a funded recruit at the DT-07 price with a free fireside place, so the request would commit
    /// for a living survivor; its survivor dies before the host receives, and the host answers that request
    /// AccessLost with no Payment event and every money stack unchanged (07-29 1D1-IN-03).
    /// </summary>
    private static void Lost(Phase06PublicationTests.Room room, FoundationCoordinator guest, FoundationSession host,
            string survivor)
    {
        Phase07ReservesTests.Place(session: host, survivorId: survivor, x: Phase07OrderTests.Relative(session: host,
                x: 0));
        int price = host.Definitions.Camp.Jobs.Recruitment.Price;
        Phase07RepairTests.Purse(session: host, amount: price, owner: survivor);
        Sync(room: room, guest: guest, host: host);
        RunPopulation.Survivor actor = Root(session: host).Population.Survivors.Single(predicate: row =>
                Same(left: row.Id, right: survivor));
        RunCampActions.Eligibilities(root: Root(session: host), actor: actor).Single(predicate: row =>
                Same(left: row.Kind, right: "camp-recruit")).Status.ShouldBe(expected: RunCamp.Status.Accepted);
        Phase07PaymentTests.Carried(session: host, survivorId: survivor).ShouldBeGreaterThanOrEqualTo(
                expected: price);
        RunInventory.Item[] money = Money(session: host);
        (long sequence, _) = guest.SubmitRunAction(kind: "camp-recruit", request: JsonSerializer.SerializeToElement(
                value: new { Price = price })).ShouldNotBeNull();
        Phase07RecruitTests.Kill(session: host, victims: survivor);
        long next = Root(session: host).Camp.NextEventSequence;
        room.Exchange(sender: 2, guest: guest);
        guest.RunActionFeedback.ShouldBe(expected: (sequence, "camp-recruit", "AccessLost", false));
        Root(session: host).Camp.Events.ShouldNotContain(elementPredicate: row => row.Sequence >= next
                && row.Kind == RunCamp.EventKind.Payment);
        Money(session: host).Select(selector: item => (item.Id, item.Quantity)).ShouldBe(
                expected: money.Select(selector: item => (item.Id, item.Quantity)));
    }

    /// <summary>Lists every IT-01 money stack of the session in ID order.</summary>
    private static RunInventory.Item[] Money(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => Same(left: item.DefinitionId, right: "IT-01"))
                .OrderBy(keySelector: item => item.Id)];
    }

    /// <summary>Times one host frame: the camp readback plus the roster rebuild with every activity text.</summary>
    private static double Frame(Phase06PublicationTests.Room room, FoundationCampCopy copy)
    {
        var watch = Stopwatch.StartNew();
        FoundationRunReadback readback = room.Host.ReadRunRender().ShouldNotBeNull();
        JsonElement world = readback.World.ShouldNotBeNull();
        ImmutableArray<FoundationCampRoster.Person> people = FoundationCampRoster.People(world: world);
        int length = people.Sum(selector: person => FoundationCampRoster.Activity(copy: copy, person: person,
                world: world).Length);
        watch.Stop();
        length.ShouldBeGreaterThan(expected: 0);
        return watch.Elapsed.TotalMilliseconds;
    }

    /// <summary>Loads the English camp copy catalog.</summary>
    private static FoundationCampCopy Copy()
    {
        return FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01");
    }

    /// <summary>Seeds a frame with a paid Construction order and a living, unfinished Defense on the site.</summary>
    private static void Frame(FoundationSession session, string site, RunCampSites.SiteKind kind, long x)
    {
        string order = Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Construction, tier: 1, paid: 20,
                total: 20, done: 0, accepted: 0);
        Phase07RepairTests.Seat(session: session, id: site, tier: 0, last: 0, order: order,
                body: Phase07RepairTests.Body(id: site, x: x, completed: false, living: true, health: 50,
                        maximum: RunCampSites.TierOf(definitions: session.Definitions, kind: kind, tier: 1)
                                .MaximumHealth));
    }

    /// <summary>Reads the public Sites row Tier of one site.</summary>
    private static int Tier(FoundationSession session, string site)
    {
        return RunProjections.CampSites(root: Root(session: session)).Single(predicate: row => Same(
                left: row.GetProperty(propertyName: "Id").GetString(), right: site)).GetProperty(propertyName: "Tier")
                .GetInt32();
    }

    /// <summary>Lists the local eligibility rows with the player standing at the world x.</summary>
    private static RunCampActions.Eligibility[] Rows(FoundationSession session, long x)
    {
        Phase07ReservesTests.Place(session: session, survivorId: Phase06MeleeTests.Owner,
                x: Phase07OrderTests.Relative(session: session, x: x));
        return [.. RunCampActions.Eligibilities(root: Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session))];
    }

    /// <summary>Is true when a row of the kind targets the site in reach (not OutOfReach) from the world x.</summary>
    private static bool Eligible(FoundationSession session, long x, string kind, string site)
    {
        return Rows(session: session, x: x).Any(predicate: row => Same(left: row.Kind, right: kind)
                && Same(left: row.TargetId, right: site) && row.Status != RunCamp.Status.OutOfReach);
    }

    /// <summary>Reads the committed publication.</summary>
    private static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Compares ordinally.</summary>
    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }
}
