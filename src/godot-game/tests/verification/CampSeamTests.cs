using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the camp root seam: publication, step tick, receipt-fenced commands and snapshot.</summary>
[Trait("Tier", "1")]
public sealed class CampSeamTests
{
    /// <summary>
    /// Every root carries a camp: the first step changes only the clock, and an unrelated publish keeps the same camp.
    /// </summary>
    [Fact]
    public void CampSeam_EveryPublication_CarriesTheCamp()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        RunCamp initial = Root(session: session).Camp.ShouldNotBeNull();
        initial.Events.ShouldBeEmpty();
        initial.NextEventSequence.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 100);
        RunPublication stepped = Root(session: session);
        RunCamp camp = stepped.Camp.ShouldNotBeNull();
        camp.Territory.ShouldBeSameAs(expected: initial.Territory);
        camp.Sites.ShouldBeSameAs(expected: initial.Sites);
        camp.People.ShouldBeSameAs(expected: initial.People);
        camp.Resources.ShouldBeSameAs(expected: initial.Resources);
        camp.Guards.ShouldBeSameAs(expected: initial.Guards);
        camp.Works.ShouldBeSameAs(expected: initial.Works);
        camp.Events.ShouldBeEmpty();
        camp.NextEventSequence.ShouldBe(expected: 1);
        RunCampClock.Header(camp: camp).ShouldBe(expected: new ClockHeaderRow(day: 1, night: false,
                phaseStartedAt: 0, phaseEndsAt: RunCampClock.Duration(definitions: stepped.Definitions,
                        night: false)));
        camp.Clock.Processed.ShouldBe(expected: [.. stepped.Definitions.Camp.Time.DawnEvents.Select(
                selector: item => RunCampClock.DawnEventId(day: 1, dawnEvent: item))
                .Order(comparer: StringComparer.Ordinal)]);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 50, stamina: 50).ShouldBeTrue();
        Root(session: session).Camp.ShouldBeSameAs(expected: camp);
        FoundationSession restored = Load(data: session.CaptureRunSnapshot());
        Root(session: restored).Camp.ShouldNotBeNull().NextEventSequence.ShouldBe(expected: 1);
    }

    /// <summary>One step raises the revision once and drops events older than the retention window.</summary>
    [Fact]
    public void CampSeam_Step_TicksOnceAndExpiresOldEvents()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 500);
        Accept(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Root(session: session).Camp.Events.Single().At.ShouldBe(expected: 500);
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 9999);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Root(session: session).Camp.Events.Length.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).Camp.Events.Length.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1);
        RunCamp expired = Root(session: session).Camp;
        expired.Events.ShouldBeEmpty();
        expired.NextEventSequence.ShouldBe(expected: 2);
        Accept(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Root(session: session).Camp.Events.Single().Sequence.ShouldBe(expected: 2);
    }

    /// <summary>A repeated command replays its receipt without running the handler again.</summary>
    [Fact]
    public void CampSeam_RepeatedCommand_CommitsOnceAndReplaysItsReceipt()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        int calls = 0;
        PreparedCampAction Prepare(RunPublication current, RunSurvivor actor)
        {
            calls++;
            actor.Id.ShouldBe(expected: SurvivorsMeleeTests.Owner);
            return Accepted(current: current, subject: "sale");
        }

        long revision = session.Snapshot.Revision;
        Apply(session: session, sequence: 3, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        RunPublication committed = Root(session: session);
        committed.Camp.Events.Single().Subject.ShouldBe(expected: "sale");
        Apply(session: session, sequence: 3, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        Apply(session: session, sequence: 2, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.StaleRequest, false));
        Apply(session: session, sequence: 3, kind: "camp-build", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.StaleRequest, false));
        calls.ShouldBe(expected: 1);
        Root(session: session).ShouldBeSameAs(expected: committed);
    }

    /// <summary>Lost access, a non-positive sequence and an unknown kind record nothing and run nothing.</summary>
    [Fact]
    public void CampSeam_StaleOrForeignRequests_ChangeNothing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        RunPublication before = Root(session: session);
        int calls = 0;
        PreparedCampAction Prepare(RunPublication current, RunSurvivor actor)
        {
            calls++;
            return Accepted(current: current, subject: actor.Id);
        }

        var stale = new ItemActionController(sessionId: "combat", bindingId: "local", generation: 99);
        session.ApplyCampAction(controller: guest, sequence: 1, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.AccessLost, false));
        session.ApplyCampAction(controller: stale, sequence: 1, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.AccessLost, false));
        Apply(session: session, sequence: 0, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.StaleRequest, false));
        Apply(session: session, sequence: 1, kind: "camp-bogus", prepare: Prepare)
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        calls.ShouldBe(expected: 0);
        Root(session: session).ShouldBeSameAs(expected: before);
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 0);
    }

    /// <summary>Rejected, empty, invalid and throwing candidates change nothing and record their status.</summary>
    [Fact]
    public void CampSeam_RejectedOrInvalidCandidates_ChangeNothing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        RunPublication before = Root(session: session);
        (long sequence, CampActionStatus expected, Func<RunPublication, PreparedCampAction> prepare)[]
                cases =
                [
                    (1, CampActionStatus.Unavailable, current => new PreparedCampAction(
                            status: CampActionStatus.Unavailable,
                            candidate: Accepted(current: current, subject: "unused").Candidate)),
                    (2, CampActionStatus.Rejected, _ => new PreparedCampAction(status: CampActionStatus.Accepted,
                            candidate: null)),
                    (3, CampActionStatus.Rejected, current => new PreparedCampAction(status: CampActionStatus.Accepted,
                            candidate: new CampCandidate(camp: current.Camp, inventory: current.Inventory.WithItems(
                                    items: current.Inventory.Items, nextItemId: current.Inventory.NextItemId - 1)))),
                    (4, CampActionStatus.InvalidAction, _ => throw new InvalidDataException(message: "BAD")),
                ];
        foreach ((long sequence, CampActionStatus expected, Func<RunPublication,
                PreparedCampAction> prepare) in cases)
        {
            Apply(session: session, sequence: sequence, kind: "camp-build", prepare: (current, _) =>
                    prepare(arg: current)).ShouldBe(expected: (expected, false));
            Apply(session: session, sequence: sequence, kind: "camp-build", prepare: (_, _) =>
                    throw new InvalidOperationException(message: "REPLAYED"))
                    .ShouldBe(expected: (expected, true));
            Root(session: session).ShouldBeSameAs(expected: before);
        }
    }

    /// <summary>Capture, restore and capture keep events and receipts byte for byte, and receipts replay.</summary>
    [Fact]
    public void CampSeam_SnapshotRoundTrip_KeepsCampAndReceipts()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 250);
        Accept(session: session, sequence: 5).ShouldBe(expected: (CampActionStatus.Accepted, false));
        session.Step(elapsedMilliseconds: 100);
        byte[] data = session.CaptureRunSnapshot();
        Receipts(data: data).Count.ShouldBe(expected: 1);
        FoundationSession restored = Load(data: data);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        RunCamp camp = Root(session: restored).Camp;
        camp.Events.Single().At.ShouldBe(expected: 250);
        camp.NextEventSequence.ShouldBe(expected: 2);
        Apply(session: restored, sequence: 5, kind: "camp-recruit", prepare: (_, _) =>
                throw new InvalidOperationException(message: "REPLAYED"))
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>Every removed or nulled camp member and each malformed event or receipt rejects atomically.</summary>
    [Fact]
    public void CampSeam_MalformedCampData_RejectsAtomically()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 10);
        Accept(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Accept(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
        byte[] baseline = session.CaptureRunSnapshot();
        RejectEveryCampMember(session: session, baseline: baseline);
        RejectEdit(session: session, baseline: baseline, edit: root => Camp(root: root)["Extra"] = 1);
        RejectEdit(session: session, baseline: baseline, edit: root => Camp(root: root)["NextEventSequence"] = 0);
        RejectEdit(session: session, baseline: baseline, edit: root => Events(root: root).Add(
                item: Events(root: root)[0].ShouldNotBeNull().DeepClone()));
        RejectEdit(session: session, baseline: baseline, edit: root =>
        {
            JsonArray events = Events(root: root);
            JsonNode first = events[0].ShouldNotBeNull();
            events.RemoveAt(index: 0);
            events.Add(item: first);
        });
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Events(root: root)[0].ShouldNotBeNull()["At"] = 11);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Events(root: root)[0].ShouldNotBeNull()["Kind"] = 99);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Events(root: root)[0].ShouldNotBeNull()["Subject"] = " ");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Receipts(root: root)[0].ShouldNotBeNull()["Kind"] = "camp-bogus");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Receipts(root: root)[0].ShouldNotBeNull()["Status"] = 99);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Receipts(root: root)[0].ShouldNotBeNull()["BindingId"] = "absent");
        RejectEdit(session: session, baseline: baseline, edit: root => Receipts(root: root).Add(
                item: Receipts(root: root)[0].ShouldNotBeNull().DeepClone()));
        RejectEdit(session: session, baseline: baseline, edit: root => _ = root.Remove(propertyName: "Camp"));
        RejectEdit(session: session, baseline: baseline, edit: root => root["CampReceipts"] = null);
    }

    /// <summary>With an empty camp intent table only the leased survivor with a player intent moves.</summary>
    [Fact]
    public void CampSeam_UnleasedSurvivorsWithoutCampIntent_HoldStill()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var before = session.Population.Survivors.ToDictionary(
                keySelector: survivor => survivor.Id, elementSelector: survivor => survivor.PositionSubunitsExact,
                comparer: StringComparer.Ordinal);
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                input: new LocomotionInput(right: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        foreach (RunSurvivor survivor in session.Population.Survivors)
        {
            bool leased = StringComparer.Ordinal.Equals(x: survivor.Id, y: SurvivorsMeleeTests.Owner);
            (survivor.PositionSubunitsExact != before[survivor.Id]).ShouldBe(expected: leased,
                    customMessage: survivor.Id);
        }
    }

    /// <summary>A fresh camp starts on day 1 in daylight with no territory or structures.</summary>
    [Fact]
    public void CampSeam_FreshSession_StartsOnDayOneWithoutSites()
    {
        RunPublication root = Root(session: SurvivorsMeleeTests.Start());
        ClockHeaderRow header = RunCampClock.Header(camp: root.Camp);
        header.ShouldBe(expected: new ClockHeaderRow(day: 1, night: false, phaseStartedAt: 0,
                phaseEndsAt: null));
        root.Camp.Clock.Processed.ShouldBeEmpty();
        root.Camp.Territory.Portals.ShouldBeEmpty();
        root.Camp.Territory.Clearings.ShouldBeEmpty();
        root.Camp.Sites.Structures.ShouldBeEmpty();
        CampSiteRecords.Rows(root: root).ShouldBeEmpty();
    }

    /// <summary>Seeded clock, portal, clearing and structure records restore and capture byte for byte.</summary>
    [Fact]
    public void CampSeam_SeededSites_RoundTripByteIdentical()
    {
        (FoundationSession session, byte[] seeded) = Seeded(seed: SeedSites);
        RunPublication root = Root(session: session);
        root.Camp.Clock.Processed.ShouldBe(expected: ["dawn.1.advance-day"]);
        root.Camp.Territory.Portals.Select(selector: portal => (portal.Id, portal.X, portal.Active))
                .ShouldBe(expected: [("left.portal.1", -40_000, true), ("right.portal.1", 40_000, false)]);
        CampStructure wall = root.Camp.Sites.Structures.Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: "left.wall.1"));
        wall.Order.ShouldNotBeNull().Contributors.ShouldBe(expected: ["survivor-02", "survivor-03"]);
        root.Camp.Sites.Structures.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: "left.tower.1")).LastCompletedTier.ShouldBe(expected: 2);
        Load(data: seeded).CaptureRunSnapshot().ShouldBe(expected: seeded);
        ImmutableArray<CampSiteRow> clearings = CampTerritoryRecords.ClearingRows(root: root);
        clearings.Select(selector: row => (row.Id, row.Kind, row.State, row.Order)).ShouldBe(expected:
        [
            ("left.clearing.1", SiteKind.Clearing, SiteState.Completed, null),
            ("right.clearing.1", SiteKind.Clearing, SiteState.Unbuilt,
                    (SiteOrderKind?)SiteOrderKind.Clearing),
        ]);
    }

    /// <summary>
    /// Site rows take their state and health from the matching world defense: the seeded ordered left.wall.1 frame
    /// (07-29 1B-IN-01: an order needs its frame row) is a Frame and every unbodied row is Unbuilt.
    /// </summary>
    [Fact]
    public void CampSeam_SiteRows_FollowWorldDefenses()
    {
        (FoundationSession session, _) = Seeded(seed: SeedSites);
        foreach (CampSiteRow row in CampSiteRecords.Rows(root: Root(session: session)).Where(predicate: row =>
                !StringComparer.Ordinal.Equals(x: row.Id, y: "left.wall.1")))
        {
            row.State.ShouldBe(expected: SiteState.Unbuilt);
            row.Health.ShouldBeNull();
        }

        CampSiteRecords.Rows(root: Root(session: session)).Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.Id, y: "left.wall.1")).State.ShouldBe(expected: SiteState.Frame);

        RunWorld world = Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses:
        [
            new WorldDefense(id: "left.tower.1", contact: new WorldPoint(x: -20000, y: 0), completed: true,
                    living: false, isWall: false),
            new WorldDefense(id: "left.wall.1", contact: new WorldPoint(x: -15000, y: 0), completed: false,
                    living: true, isWall: true, health: 40),
            new WorldDefense(id: "right.tower.1", contact: new WorldPoint(x: 20000, y: 0), completed: true,
                    living: true, isWall: false, health: 75),
        ])).ShouldBeTrue();
        ImmutableArray<CampSiteRow> rows = CampSiteRecords.Rows(root: Root(session: session));
        rows.Select(selector: row => (row.Id, row.State, row.Health)).ShouldBe(expected:
        [
            ("left.tower.1", SiteState.Destroyed, 0m),
            ("left.wall.1", SiteState.Frame, 40m),
            ("right.tower.1", SiteState.Completed, 75m),
            ("right.wall.1", SiteState.Unbuilt, (decimal?)null),
        ]);
        foreach (CampSiteRow row in rows)
        {
            row.Maximum.ShouldBeNull();
            row.Waiting.ShouldBeNull();
        }

        CampSiteRow wall = rows[1];
        (wall.Order, wall.OrderTier, wall.WorkDone, wall.WorkTotal, wall.Workers)
                .ShouldBe(expected: (SiteOrderKind.Construction, 1, 4.5m, 30m, 2));
        rows[2].Tier.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Malformed clock, territory and structure data each reject atomically with their own rule's diagnostic; the
    /// moved Processed duplicate and misordering reject as CLOCK_PROCESSED (07-26 move record, 07-29 1D1-IN-04).
    /// </summary>
    [Fact]
    public void CampSeam_MalformedSites_RejectAtomically()
    {
        (FoundationSession session, byte[] baseline) = Seeded(seed: SeedSites);
        (string Problem, Action<JsonObject> Edit)[] edits =
        [
            ("CLOCK", root => Section(root: root, name: "Clock")["Day"] = 0),
            ("CLOCK", root =>
            {
                Section(root: root, name: "Clock")["PhaseStartedAt"] = 500;
                Section(root: root, name: "Clock")["PhaseEndsAt"] = 400;
            }),
            ("CLOCK", root => Section(root: root, name: "Clock")["PhaseStartedAt"] = 1001),
            ("CLOCK_PROCESSED", root => Section(root: root, name: "Clock")["Processed"] = new JsonArray(
                    "dawn.1.advance-day", "dawn.1.advance-day")),
            ("CLOCK_PROCESSED", root => Section(root: root, name: "Clock")["Processed"] = new JsonArray(
                    "dawn.1.update-stage", "dawn.1.advance-day")),
            ("STRUCTURE", root => Structures(root: root).Add(item: Structures(root: root)[0].ShouldNotBeNull()
                    .DeepClone())),
            ("STRUCTURE", root => Structure(root: root, index: 0)["LastCompletedTier"] = 4),
            ("STRUCTURE", root => Structure(root: root, index: 2)["LastCompletedTier"] = 0),
            ("STRUCTURE", root => Structure(root: root, index: 0)["Kind"] = 3),
            ("STRUCTURE", root => Structure(root: root, index: 0)["Kind"] = 9),
            ("STRUCTURE", root => Structure(root: root, index: 0)["Side"] = 9),
            ("ORDER", root => WallOrder(root: root)["TargetTier"] = 4),
            ("ORDER", root => WallOrder(root: root)["WorkDone"] = 31),
            ("ORDER", root => WallOrder(root: root)["Contributors"] = new JsonArray("survivor-02", "nobody")),
            ("ORDER", root => WallOrder(root: root)["Contributors"] = new JsonArray("survivor-02", "survivor-02")),
            ("ORDER", root => WallOrder(root: root)["AcceptedAt"] = 1001),
            ("ORDER", root => WallOrder(root: root)["Kind"] = 9),
            ("CLEARING", root => Clearing(root: root, index: 0)["Order"] = WallOrder(root: root).DeepClone()),
            ("WORLD_FIXTURE_ID", root => Rows(root: root, section: "Territory", name: "Portals").Add(
                    item: Rows(root: root, section: "Territory", name: "Portals")[0].ShouldNotBeNull().DeepClone())),
        ];
        foreach ((string problem, Action<JsonObject> edit) in edits)
        {
            RejectEdit(session: session, baseline: baseline, edit: edit, problem: Problem(code: problem));
        }
    }

    /// <summary>An unleased survivor walks on its camp intent; the leased survivor keeps its player intent.</summary>
    [Fact]
    public void CampSeam_CampIntent_MovesOnlyUnleasedSurvivors()
    {
        (FoundationSession session, _) = Seeded(seed: root => Section(root: root, name: "People")["Intents"] =
                JsonNode.Parse(json: """
                        [{"SurvivorId":"survivor-01","Direction":-1},{"SurvivorId":"survivor-02","Direction":1}]
                        """));
        RunSurvivor owner = SurvivorsMeleeTests.Survivor(session: session);
        RunSurvivor walker = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02");
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                input: new LocomotionInput(right: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        RunSurvivor walked = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02");
        walked.PositionSubunitsExact.ShouldBeGreaterThan(expected: walker.PositionSubunitsExact);
        walked.SprintFence.ShouldBeNull();
        walked.MovementPose.ShouldBe(expected: "walk");
        SurvivorsMeleeTests.Survivor(session: session).PositionSubunitsExact
                .ShouldBeGreaterThan(expected: owner.PositionSubunitsExact);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-03").PositionSubunitsExact
                .ShouldBe(expected: walker.PositionSubunitsExact);
        session.CaptureRunSnapshot().ShouldBe(expected: Load(data: session.CaptureRunSnapshot()).CaptureRunSnapshot());
    }

    /// <summary>
    /// A fresh camp has six people in six places, the next recruit ordinal 7, empty people and resources, and its own
    /// seed.
    /// </summary>
    [Fact]
    public void CampSeam_FreshSession_HasEmptyPeopleAndResources()
    {
        RunPublication root = Root(session: SurvivorsMeleeTests.Start());
        RunCamp camp = root.Camp;
        camp.People.NextRecruitOrdinal.ShouldBe(expected: root.Definitions.SurvivorCount + 1);
        camp.People.NextRecruitOrdinal.ShouldBe(expected: 7);
        camp.People.Activities.ShouldBeEmpty();
        camp.People.Intents.ShouldBeEmpty();
        camp.People.Reservations.ShouldBeEmpty();
        camp.Resources.Plants.ShouldBeEmpty();
        camp.Resources.Animals.ShouldBeEmpty();
        camp.Resources.WildlifeDraw.ShouldBe(expected: 0);
        camp.Resources.WildlifeSeed.ShouldNotBe(expected: root.Succession.Seed);
        camp.Guards.Slots.ShouldBeEmpty();
        RunCampPeople.Capacity(root: root).ShouldBe(expected: new CampPeopleLimits(population: 6,
                populationCap: 6));
        RunCampResources.PlantRows(root: root).ShouldBeEmpty();
        RunCampResources.WildlifeRows(root: root).ShouldBeEmpty();
        RunCampGuards.Rows(root: root).ShouldBeEmpty();
    }

    /// <summary>Seeded activities, reservations, plants, animals and guard slots round-trip byte for byte.</summary>
    [Fact]
    public void CampSeam_SeededPeopleAndResources_RoundTripByteIdentical()
    {
        (FoundationSession session, byte[] seeded) = Seeded(seed: root =>
        {
            SeedSites(root: root);
            SeedPeople(root: root);
        });
        RunCamp camp = Root(session: session).Camp;
        camp.People.Activities.Select(selector: row => row.SurvivorId)
                .ShouldBe(expected: ["survivor-02", "survivor-03"]);
        camp.People.Activities[0].Cargo.Length.ShouldBe(expected: 2);
        camp.People.Reservations.Length.ShouldBe(expected: 2);
        camp.Resources.Plants.Length.ShouldBe(expected: 6);
        camp.Resources.Plants[0].Stock.ShouldBe(expected: 3);
        camp.Resources.Animals.Single().X.ShouldBe(expected: -45000.5m);
        RunCampGuards.Rows(root: Root(session: session)).Single().StructureId.ShouldBe(expected: "left.tower.1");
        Load(data: seeded).CaptureRunSnapshot().ShouldBe(expected: seeded);
        RunCampPeople.Rows(root: Root(session: session)).Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.SurvivorId, y: "survivor-02")).Activity
                .ShouldBe(expected: CampActivityKind.Hauling);
    }

    /// <summary>People rows list living non-hostile survivors in ordinal order with presence and control.</summary>
    [Fact]
    public void CampSeam_PeopleRows_ListLivingSurvivorsInOrdinalOrder()
    {
        (FoundationSession session, _) = Seeded(seed: root => Member(root: root, path: ["Population", "Survivors"])
                .AsArray()[1].ShouldNotBeNull()["Position"] = -3000);
        session.TryAddHostile(id: "zombie-1", position: 30000, facing: -1, health: 50).ShouldBeTrue();
        RunPublication root = Root(session: session);
        ImmutableArray<CampPeopleRow> rows = RunCampPeople.Rows(root: root);
        rows.Select(selector: row => row.SurvivorId).ShouldBe(expected: [.. Enumerable.Range(start: 1, count: 6)
                .Select(selector: ordinal => FormattableString.Invariant(formattable: $"survivor-{ordinal:D2}"))]);
        foreach (CampPeopleRow row in rows)
        {
            bool owner = StringComparer.Ordinal.Equals(x: row.SurvivorId, y: SurvivorsMeleeTests.Owner);
            row.ControllerSlot.ShouldBe(expected: owner ? 1 : null);
            row.AtMainBuilding.ShouldBe(expected: StringComparer.Ordinal.Equals(x: row.SurvivorId, y: "survivor-02"));
            row.Role.ShouldBe(expected: root.Definitions.InitialRole);
            row.Activity.ShouldBe(expected: CampActivityKind.Idle);
            row.TargetId.ShouldBeNull();
            row.Reason.ShouldBeNull();
        }

        RunCampPeople.Capacity(root: root).ShouldBe(expected: new CampPeopleLimits(population: 6,
                populationCap: 6));
    }

    /// <summary>Malformed people, resource and guard data each reject atomically with their own rule's diagnostic.
    /// </summary>
    [Fact]
    public void CampSeam_MalformedPeopleAndResources_RejectAtomically()
    {
        (FoundationSession session, byte[] baseline) = Seeded(seed: root =>
        {
            SeedSites(root: root);
            SeedPeople(root: root);
        });
        (string Problem, Action<JsonObject> Edit)[] edits =
        [
            ("INTENT", root => People(root: root, name: "Intents").Add(item: JsonNode.Parse(
                    json: """{"SurvivorId":"ghost","Direction":0}"""))),
            ("INTENT", root => People(root: root, name: "Intents")[0].ShouldNotBeNull()["Direction"] = 2),
            ("ACTIVITY", root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["SurvivorId"] = "ghost"),
            ("ACTIVITY", root => People(root: root, name: "Activities")[1].ShouldNotBeNull()["SurvivorId"] =
                    "survivor-02"),
            ("ACTIVITY", root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["Kind"] = 99),
            ("ACTIVITY", root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["Cargo"] =
                    new JsonArray(999999)),
            ("ACTIVITY", root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["Cargo"] =
                    new JsonArray(1, 1)),
            ("RESERVATION", root => People(root: root, name: "Reservations")[0].ShouldNotBeNull()["Quantity"] = 1000),
            ("RESERVATION", root => People(root: root, name: "Reservations")[0].ShouldNotBeNull()["SurvivorId"] =
                    "ghost"),
            ("RECRUIT_ORDINAL", root => Section(root: root, name: "People")["NextRecruitOrdinal"] = 6),
            ("PLANT", root => Resource(root: root, name: "Plants").Add(item: Resource(root: root, name: "Plants")[0]
                    .ShouldNotBeNull().DeepClone())),
            ("PLANT", root => Resource(root: root, name: "Plants")[0].ShouldNotBeNull()["Stock"] = -1),
            ("ANIMAL", root => Resource(root: root, name: "Animals").Add(item: Resource(root: root, name: "Animals")[0]
                    .ShouldNotBeNull().DeepClone())),
            ("ANIMAL", root => Resource(root: root, name: "Animals")[0].ShouldNotBeNull()["Day"] = 2),
            ("ANIMAL", root => Resource(root: root, name: "Animals")[0].ShouldNotBeNull()["Facing"] = 0),
            ("ANIMAL", root => Resource(root: root, name: "Animals")[0].ShouldNotBeNull()["Health"] = 0),
            ("WILDLIFE_RANDOM", root => Section(root: root, name: "Resources")["WildlifeDraw"] = 1_000_001L),
            ("WILDLIFE_RANDOM", root => Section(root: root, name: "Resources")["RuntimeContract"] = "other"),
            ("GUARD", root => Rows(root: root, section: "Guards", name: "Slots")[0].ShouldNotBeNull()["StructureId"] =
                    "none"),
        ];
        foreach ((string problem, Action<JsonObject> edit) in edits)
        {
            RejectEdit(session: session, baseline: baseline, edit: edit, problem: Problem(code: problem));
        }
    }

    /// <summary>
    /// Every camp kind routes to its own handler (07-29 1A-IN-03: no stub remains; 2R2-IN-01): an empty request is
    /// refused with a status other than Unavailable and Accepted, and each kind's well-formed request draws a
    /// kind-specific refusal from that kind's handler only, so a deleted or swapped dispatch arm fails. Nothing
    /// changes.
    /// </summary>
    [Fact]
    public void CampSeam_EveryActionKind_RoutesToItsHandler()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        RunPublication before = Root(session: session);
        long sequence = 0;
        foreach (string kind in RunCamp.ActionKinds)
        {
            sequence++;
            (CampActionStatus status, bool replayed) = Submit(session: session, sequence: sequence, kind: kind);
            status.ShouldNotBe(expected: CampActionStatus.Unavailable, customMessage: kind);
            status.ShouldNotBe(expected: CampActionStatus.Accepted, customMessage: kind);
            replayed.ShouldBeFalse(customMessage: kind);
            Root(session: session).ShouldBeSameAs(expected: before);
        }

        session.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision);
        RunCamp.ActionKinds.ShouldBe(expected:
        [
            "camp-recruit", "camp-role", "camp-sell", "camp-build", "camp-upgrade", "camp-repair", "camp-rebuild",
            "camp-clear", "camp-bell", "camp-craft", "camp-uncraft", "camp-assault", "camp-recall",
        ]);
        RouteRequests();
    }

    /// <summary>Non-object requests and unknown kinds are invalid, and a removed binding has no access.</summary>
    [Fact]
    public void CampSeam_InvalidSubmissions_RecordNothing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        RunPublication before = Root(session: session);
        Submit(session: session, sequence: 1, kind: "camp-clear", request: "[1]")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        Submit(session: session, sequence: 1, kind: "camp-clear", request: "7")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 0);
        Submit(session: session, sequence: 1, kind: "camp-clear")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        Submit(session: session, sequence: 2, kind: "camp-bogus")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        Submit(session: session, sequence: 2, kind: "camp-clear")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        using var request = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: guest, sequence: 3, kind: "camp-clear",
                request: request.RootElement).ShouldBe(expected: (CampActionStatus.AccessLost, false));
        Root(session: session).ShouldBeSameAs(expected: before);
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The eligibility rows name only the thirteen camp kinds and none reports Unavailable (07-29 1A-IN-03: the stub
    /// rows are gone); every priced row carries a non-negative price.
    /// </summary>
    [Fact]
    public void CampSeam_Eligibilities_ListNoUnavailableKind()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        RunPublication root = Root(session: session);
        ImmutableArray<CampActionEligibility> rows = RunCampActions.Eligibilities(root: root,
                actor: SurvivorsMeleeTests.Survivor(session: session));
        rows.ShouldNotBeEmpty();
        rows.Where(predicate: row => !RunCamp.ActionKinds.Contains(item: row.Kind,
                equalityComparer: StringComparer.Ordinal)).ShouldBeEmpty();
        rows.ShouldAllBe(elementPredicate: row => row.Status != CampActionStatus.Unavailable);
        rows.Where(predicate: row => row.Price is not null).ShouldAllBe(elementPredicate: row => row.Price >= 0);
    }

    /// <summary>A submitted command's receipt travels through the snapshot and replays after restore.</summary>
    [Fact]
    public void CampSeam_SubmittedReceipt_ReplaysAfterRestore()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Submit(session: session, sequence: 4, kind: "camp-clear")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        byte[] data = session.CaptureRunSnapshot();
        JsonNode receipt = Receipts(data: data).Single().ShouldNotBeNull();
        receipt["Kind"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "camp-clear");
        receipt["Sequence"].ShouldNotBeNull().GetValue<long>().ShouldBe(expected: 4);
        FoundationSession restored = Load(data: data);
        Submit(session: restored, sequence: 4, kind: "camp-clear")
                .ShouldBe(expected: (CampActionStatus.InvalidAction, true));
        Submit(session: restored, sequence: 3, kind: "camp-clear")
                .ShouldBe(expected: (CampActionStatus.StaleRequest, false));
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>
    /// A processed ID that is not the exact current-day identity of a known dawn event rejects atomically, while
    /// any ordered subset of the current day's identities restores (CLOCK_PROCESSED_ID, E166).
    /// </summary>
    [Fact]
    public void CampSeam_ForgedProcessedIds_RejectAtomically()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Camp.Clock.Processed.ShouldBe(expected: [.. RunCampDefinitions.KnownDawnEvents
                .Select(selector: item => RunCampClock.DawnEventId(day: 1, dawnEvent: item))
                .Order(comparer: StringComparer.Ordinal)]);
        byte[] baseline = session.CaptureRunSnapshot();
        string[] forged =
        [
            "dawn.2.refill-plants", "dawn.1.harvest", "dawn.01.refill-plants", "dawn.١.refill-plants",
            "Dawn.1.refill-plants", "dawn.1.refill-plants ", "dusk.1.refill-plants",
        ];
        foreach (string id in forged)
        {
            RejectFor(session: session, baseline: baseline, problem: "CLOCK_PROCESSED_ID", edit: root =>
                    Section(root: root, name: "Clock")["Processed"] = Ordered(ids: Processed(root: root).Select(
                            selector: item => item is "dawn.1.refill-plants" ? id : item)));
        }

        Restores(baseline: baseline, fresh: SurvivorsInventoryTests.Start, edit: root =>
                Section(root: root, name: "Clock")["Processed"] = new JsonArray("dawn.1.advance-day",
                        "dawn.1.update-stage"));
        Restores(baseline: baseline, fresh: SurvivorsInventoryTests.Start, edit: root =>
                Section(root: root, name: "Clock")["Processed"] = new JsonArray());
    }

    /// <summary>
    /// A phase end at or before the elapsed time, or an unscheduled phase after a step, rejects atomically; a later
    /// end and the unstepped clock restore (CLOCK_PHASE_END).
    /// </summary>
    [Fact]
    public void CampSeam_PhaseEndNotAfterElapsed_RejectsAtomically()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 5000);
        Root(session: session).Camp.Clock.PhaseEndsAt.ShouldBe(expected: 600_000);
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (long? end in new long?[] { 5000, 4999, null })
        {
            RejectFor(session: session, baseline: baseline, problem: "CLOCK_PHASE_END", edit: root =>
                    Section(root: root, name: "Clock")["PhaseEndsAt"] = end);
        }

        Restores(baseline: baseline, fresh: SurvivorsInventoryTests.Start, edit: root =>
                Section(root: root, name: "Clock")["PhaseEndsAt"] = 5001);
        Restores(baseline: baseline, fresh: SurvivorsInventoryTests.Start, edit: _ => { });
        FoundationSession unstepped = SurvivorsMeleeTests.Start();
        RunCampClock.Header(camp: Root(session: unstepped).Camp).PhaseEndsAt.ShouldBeNull();
        RoundTrips(session: unstepped, fresh: SurvivorsInventoryTests.Start);
    }

    /// <summary>
    /// A real authored camp at its opening dawn and around nightfall and the next dawn, and a camp-mode fixture
    /// session, restore and re-capture byte for byte under every tightened rule.
    /// </summary>
    [Fact]
    public void CampSeam_SteppedAuthoredCamp_RestoresUnderTightenedRules()
    {
        FoundationSession session = CampSafetyTests.Camp();
        session.Step(elapsedMilliseconds: 0);
        RoundTrips(session: session, fresh: () => CampSafetyTests.Camp());
        foreach (long instant in new long[] { 599_999, 600_000, 899_999, 900_000, 900_001 })
        {
            StepTo(session: session, instant: instant);
            Root(session: session).ElapsedMilliseconds.ShouldBe(expected: instant);
            RoundTrips(session: session, fresh: () => CampSafetyTests.Camp());
        }

        RunCamp camp = Root(session: session).Camp;
        (camp.Clock.Day, camp.Resources.PlantDay, camp.Resources.WildlifeDay).ShouldBe(expected: (2, 2, 2));
        camp.Resources.Animals.ShouldNotBeEmpty();
        FoundationSession fixture = Fixture();
        fixture.Step(elapsedMilliseconds: 1000);
        RoundTrips(session: fixture, fresh: Fixture);
    }

    /// <summary>
    /// On the authored map an animal outside the DT-09 zones or without its canonical admission ID rejects
    /// atomically; an unused canonical ID and a plain session's free-form animal restore.
    /// </summary>
    [Fact]
    public void CampSeam_ForgedAuthoredAnimals_RejectAtomically()
    {
        FoundationSession session = CampSafetyTests.Camp();
        session.Step(elapsedMilliseconds: 0);
        Root(session: session).Camp.Resources.Animals.Length.ShouldBe(expected: 18);
        byte[] baseline = session.CaptureRunSnapshot();
        const string Zone = "left.wildlife.1";
        const string Rabbit = Zone + ".d1.rabbit.1";
        (string zone, string id, string problem)[] cases =
        [
            ("left.wildlife.9", Rabbit, "WILDLIFE_ZONE"), ("meadow", Rabbit, "WILDLIFE_ZONE"),
            (Zone, "rabbit-1", "WILDLIFE_ID"), (Zone, Zone + ".d2.rabbit.1", "WILDLIFE_ID"),
            (Zone, Zone + ".d1.deer.9", "WILDLIFE_ID"), (Zone, Zone + ".d1.rabbit.0", "WILDLIFE_ID"),
            (Zone, Zone + ".d1.rabbit.01", "WILDLIFE_ID"), (Zone, Zone + ".d1.rabbit.١", "WILDLIFE_ID"),
        ];
        foreach ((string zone, string id, string problem) in cases)
        {
            RejectFor(session: session, baseline: baseline, problem: problem, edit: root =>
                    Rename(root: root, from: Rabbit, to: id, zone: zone));
        }

        Restores(baseline: baseline, fresh: () => CampSafetyTests.Camp(), edit: root =>
                Rename(root: root, from: Rabbit, to: Zone + ".d1.rabbit.9", zone: Zone));
        FoundationSession plain = SurvivorsMeleeTests.Start();
        plain.Step(elapsedMilliseconds: 1000);
        Restores(baseline: plain.CaptureRunSnapshot(), fresh: SurvivorsInventoryTests.Start, edit: root =>
                Section(root: root, name: "Resources")["Animals"] = JsonNode.Parse(json: """
                        [{"Id":"animal-1","Species":"deer","Zone":"test","Day":1,"X":0,"Facing":1,"Health":40}]
                        """));
    }

    /// <summary>
    /// On the authored map a processed refill or batch whose section day lags the clock rejects atomically; the
    /// outstanding forms, the E045 dropped-batch form and a plain session's day-0 sections restore.
    /// </summary>
    [Fact]
    public void CampSeam_StaleSectionDays_RejectAtomically()
    {
        FoundationSession session = CampSafetyTests.Camp();
        StepTo(session: session, instant: 900_001);
        RunCamp camp = Root(session: session).Camp;
        (camp.Clock.Day, camp.Resources.PlantDay, camp.Resources.WildlifeDay).ShouldBe(expected: (2, 2, 2));
        camp.Clock.Processed.Length.ShouldBe(expected: 6);
        camp.Resources.Animals.Any(predicate: animal => animal.Day == 2).ShouldBeTrue();
        byte[] baseline = session.CaptureRunSnapshot();
        RejectFor(session: session, baseline: baseline, problem: "PLANT_REFILL_DAY", edit: root =>
                Section(root: root, name: "Resources")["PlantDay"] = 1);
        RejectFor(session: session, baseline: baseline, problem: "WILDLIFE_BATCH_DAY", edit: root =>
                Section(root: root, name: "Resources")["WildlifeDay"] = 1);
        Restores(baseline: baseline, fresh: () => CampSafetyTests.Camp(), edit: root =>
        {
            Section(root: root, name: "Resources")["PlantDay"] = 1;
            Drop(root: root, id: "dawn.2.refill-plants");
        });
        Restores(baseline: baseline, fresh: () => CampSafetyTests.Camp(), edit: root =>
        {
            Section(root: root, name: "Resources")["WildlifeDay"] = 1;
            Drop(root: root, id: "dawn.2.introduce-wildlife");
        });
        Restores(baseline: baseline, fresh: () => CampSafetyTests.Camp(), edit: root =>
                Drop(root: root, id: "dawn.2.introduce-wildlife"));
        FoundationSession plain = SurvivorsMeleeTests.Start();
        StepTo(session: plain, instant: 900_001);
        RunCamp open = Root(session: plain).Camp;
        (open.Resources.PlantDay, open.Resources.WildlifeDay).ShouldBe(expected: (0, 0));
        open.Clock.Processed.ShouldBe(expected: [.. RunCampDefinitions.KnownDawnEvents.Select(selector: item =>
                RunCampClock.DawnEventId(day: 2, dawnEvent: item)).Order(comparer: StringComparer.Ordinal)]);
        RoundTrips(session: plain, fresh: SurvivorsInventoryTests.Start);
    }

    /// <summary>
    /// A guard slot that is not its own structure's DT-11 socket or attachment, aims at no hostile survivor, or is
    /// ready later than one DT-11 interval rejects atomically; the canonical slot restores (GUARD_SLOT_SOURCE).
    /// </summary>
    [Fact]
    public void CampSeam_ForgedGuardSlots_RejectAtomically()
    {
        (FoundationSession session, byte[] baseline) = Seeded(seed: root =>
        {
            SeedSites(root: root);
            SeedPeople(root: root);
        });
        Root(session: session).Camp.Guards.Slots.Single().Id.ShouldBe(expected: "left.tower.1.guard-0");
        Action<JsonNode>[] edits =
        [
            slot => slot["Id"] = "left.tower.1.guard-9",
            slot => slot["Id"] = "guard.left.tower.1",
            slot => slot["Id"] = "right.tower.1.guard-0",
            slot =>
            {
                slot["Id"] = "left.wall.1.guard-0";
                slot["StructureId"] = "left.wall.1";
            },
            slot => slot["TargetId"] = "survivor-03",
            slot => slot["TargetId"] = "ghost",
            slot => slot["ReadyAt"] = 2400.5m,
        ];
        foreach (Action<JsonNode> edit in edits)
        {
            RejectFor(session: session, baseline: baseline, problem: "GUARD_SLOT_SOURCE", edit: root =>
                    edit(obj: Rows(root: root, section: "Guards", name: "Slots")[0].ShouldNotBeNull()));
        }

        Restores(baseline: baseline, fresh: SurvivorsInventoryTests.Start, edit: root =>
                Rows(root: root, section: "Guards", name: "Slots")[0].ShouldNotBeNull()["ReadyAt"] = 2400);
        Restores(baseline: baseline, fresh: SurvivorsInventoryTests.Start, edit: _ => { });
    }

    internal static RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    internal static FoundationSession Load(byte[] data)
    {
        FoundationSession restored = SurvivorsInventoryTests.Start();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return restored;
    }

    /// <summary>
    /// Restores an edited copy of the baseline and asserts an atomic rejection: false, a diagnostic (exactly
    /// <paramref name="problem"/> when given, so another rule rejecting the same edit fails the test: 07-29
    /// 1D1-IN-04), the publication instance kept and the capture unchanged.
    /// </summary>
    internal static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit,
            string? problem = null)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        byte[] data = Encoding.UTF8.GetBytes(s: changes.ToJsonString());
        RunPublication before = Root(session: session);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeFalse(
                customMessage: changes.ToJsonString());
        error.ShouldNotBeNullOrEmpty();
        if (problem is not null)
        {
            error.ShouldBe(expected: problem, customMessage: changes.ToJsonString());
        }

        Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    internal static void RejectEveryCampMember(FoundationSession session, byte[] baseline)
    {
        JsonObject parsed = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        foreach (string[] path in MemberPaths(node: Camp(root: parsed), prefix: []))
        {
            RejectEdit(session: session, baseline: baseline, edit: root =>
                    _ = Parent(root: root, path: path).Remove(propertyName: path[^1]));
            if (Parent(root: parsed, path: path)[path[^1]] is not null)
            {
                RejectEdit(session: session, baseline: baseline, edit: root =>
                        Parent(root: root, path: path)[path[^1]] = null);
            }
        }
    }

    internal static JsonObject Camp(JsonObject root)
    {
        return root["Camp"].ShouldNotBeNull().AsObject();
    }

    internal static JsonObject Section(JsonObject root, string name)
    {
        return Camp(root: root)[name].ShouldNotBeNull().AsObject();
    }

    internal static JsonArray Rows(JsonObject root, string section, string name)
    {
        return Section(root: root, name: section)[name].ShouldNotBeNull().AsArray();
    }

    internal static (FoundationSession session, byte[] seeded) Seeded(Action<JsonObject> seed)
    {
        FoundationSession source = SurvivorsMeleeTests.Start();
        source.Step(elapsedMilliseconds: 1000);
        JsonObject root = JsonNode.Parse(utf8Json: source.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        seed(obj: root);
        byte[] seeded = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        FoundationSession session = Load(data: seeded);
        session.CaptureRunSnapshot().ShouldBe(expected: seeded);
        return (session, seeded);
    }

    internal static void SeedSites(JsonObject root)
    {
        Section(root: root, name: "Clock")["Processed"] = new JsonArray("dawn.1.advance-day");
        Camp(root: root)["Territory"] = JsonNode.Parse(json: """
                {"Portals":[{"Id":"left.portal.1","Side":0,"X":-40000,"Active":true},
                {"Id":"right.portal.1","Side":1,"X":40000,"Active":false}],
                "Clearings":[{"Id":"left.clearing.1","Side":0,"X":-30000,"Cleared":true,"Order":null},
                {"Id":"right.clearing.1","Side":1,"X":30000,"Cleared":false,"Order":{"Kind":4,"TargetTier":1,
                "Paid":5,"WorkTotal":20,"WorkDone":2.5,"Contributors":["survivor-04"],"AcceptedAt":500}}]}
                """);
        Camp(root: root)["Sites"] = JsonNode.Parse(json: """
                {"Structures":[
                {"Id":"left.tower.1","Kind":2,"Side":0,"X":-20000,"CompletedTier":0,"LastCompletedTier":2,
                "Order":null},
                {"Id":"left.wall.1","Kind":1,"Side":0,"X":-15000,"CompletedTier":0,"LastCompletedTier":0,
                "Order":{"Kind":0,"TargetTier":1,"Paid":10,"WorkTotal":30,"WorkDone":4.5,
                "Contributors":["survivor-02","survivor-03"],"AcceptedAt":600}},
                {"Id":"right.tower.1","Kind":2,"Side":1,"X":20000,"CompletedTier":1,"LastCompletedTier":1,
                "Order":null},
                {"Id":"right.wall.1","Kind":1,"Side":1,"X":15000,"CompletedTier":0,"LastCompletedTier":0,
                "Order":null}]}
                """);
        CampOrderTests.Body(root: root, id: "left.wall.1", x: -15_000, completed: false, wall: true, health: 62.5m,
                maximum: 250);
    }

    /// <summary>
    /// Gets the six DT-09 plants a seeded authored camp holds once its opening dawn ran (PlantDay 1), in capture
    /// order; left.berry.1 has 3 of its 8 berries left.
    /// </summary>
    internal static JsonArray AuthoredPlants()
    {
        return JsonNode.Parse(json: """
                [{"Id":"left.berry.1","Food":"IT-08","X":-10000,"Stock":3},
                {"Id":"left.berry.2","Food":"IT-08","X":-50000,"Stock":8},
                {"Id":"left.fruit.1","Food":"IT-09","X":-16000,"Stock":6},
                {"Id":"right.berry.1","Food":"IT-08","X":10000,"Stock":8},
                {"Id":"right.berry.2","Food":"IT-08","X":50000,"Stock":8},
                {"Id":"right.fruit.1","Food":"IT-09","X":16000,"Stock":6}]
                """).ShouldNotBeNull().AsArray();
    }

    /// <summary>Gets the seeded deer: a canonical day-1 animal of DT-09 zone left.wildlife.1 with no meat.</summary>
    internal static JsonNode SeededDeer()
    {
        return JsonNode.Parse(json: """
                {"Id":"left.wildlife.1.d1.deer.1","Species":"deer","Zone":"left.wildlife.1","Day":1,"X":-45000.5,
                "Facing":-1,"Health":40}
                """).ShouldNotBeNull();
    }

    /// <summary>Seeds the idle archer slot of the destroyed left.tower.1 at its DT-11 socket guard-0.</summary>
    internal static void SeedSlot(JsonObject root)
    {
        Section(root: root, name: "Guards")["Slots"] = JsonNode.Parse(json: """
                [{"Id":"left.tower.1.guard-0","StructureId":"left.tower.1","ReadyAt":250.5,"TargetId":null}]
                """);
    }

    internal static (CampActionStatus, bool) Apply(FoundationSession session, long sequence, string kind,
            Func<RunPublication, RunSurvivor, PreparedCampAction> prepare)
    {
        return session.ApplyCampAction(controller: SurvivorsMeleeTests.Control(), sequence: sequence, kind: kind,
                prepare: prepare);
    }

    /// <summary>
    /// Submits each kind's distinguishing request under every camp kind: only the kind's own handler answers with its
    /// expected status, and no submission replays or changes the publication (2R2-IN-01).
    /// </summary>
    private static void RouteRequests()
    {
        FoundationSession main = CampOrderTests.Authored(contactX: 0);
        FoundationSession wall = CampOrderTests.Authored(contactX: -25_000);
        FoundationSession ruin = CampOrderTests.Plain(contactX: -23_000);
        CampRepairTests.Destroyed(session: ruin, id: CampRepairTests.Wall, lastTier: 1);
        (FoundationSession session, string kind, string request, CampActionStatus expected)[] routes =
        [
            (main, "camp-recruit", """{"Price":0}""", CampActionStatus.StaleQuote),
            (main, "camp-role", """{"Survivor":"survivor-999","From":"unassigned","Role":"gatherer","Price":8}""",
                    CampActionStatus.SurvivorGone),
            (main, "camp-sell", """{"Food":"IT-08","Quantity":0,"UnitPrice":0}""", CampActionStatus.InvalidQuantity),
            (wall, "camp-build", SiteRequest(site: CampRepairTests.Wall), CampActionStatus.StaleQuote),
            (main, "camp-upgrade", SiteRequest(site: RunCampSites.MainId), CampActionStatus.StaleQuote),
            (main, "camp-repair", SiteRequest(site: RunCampSites.MainId), CampActionStatus.FullHealth),
            (ruin, "camp-rebuild", SiteRequest(site: CampRepairTests.Wall), CampActionStatus.StaleQuote),
            (main, "camp-clear", SiteRequest(site: "left.clearing.1"), CampActionStatus.OutOfReach),
            (wall, "camp-bell", "{}", CampActionStatus.OutOfReach),
            (main, "camp-craft", """{"Site":"right.workshop.1","Product":"IT-26"}""", CampActionStatus.OutOfReach),
            (main, "camp-uncraft", """{"Site":"right.sawmill.1","Position":0,"Product":"IT-26","Moves":0}""",
                    CampActionStatus.NotEligible),
            (main, "camp-assault", """{"Rally":"left.rally","Price":0,"Target":"left.portal.1"}""",
                    CampActionStatus.OutOfReach),
            (main, "camp-recall", """{"Rally":"left.rally","Order":"assault.left.1"}""",
                    CampActionStatus.OutOfReach),
        ];
        routes.Select(selector: route => route.kind).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: RunCamp.ActionKinds.Order(comparer: StringComparer.Ordinal));
        long sequence = 0;
        foreach ((FoundationSession session, string own, string request, CampActionStatus expected) in routes)
        {
            foreach (string kind in RunCamp.ActionKinds)
            {
                sequence++;
                RunPublication before = Root(session: session);
                (CampActionStatus status, bool replayed) = Submit(session: session, sequence: sequence, kind: kind,
                        request: request);
                (status == expected).ShouldBe(expected: StringComparer.Ordinal.Equals(x: kind, y: own),
                        customMessage: own + " request under " + kind + ": " + status);
                replayed.ShouldBeFalse(customMessage: own + " under " + kind);
                Root(session: session).ShouldBeSameAs(expected: before);
            }
        }
    }

    /// <summary>Builds a site order request at price 0, which every in-reach eligible site refuses as stale.</summary>
    private static string SiteRequest(string site)
    {
        return "{\"Site\":\"" + site + "\",\"Price\":0}";
    }

    private static (CampActionStatus, bool) Submit(FoundationSession session, long sequence, string kind,
            string request = "{}")
    {
        using var document = JsonDocument.Parse(json: request);
        return RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                kind: kind, request: document.RootElement);
    }

    private static (CampActionStatus, bool) Accept(FoundationSession session, long sequence)
    {
        return Apply(session: session, sequence: sequence, kind: "camp-recruit",
                prepare: (current, _) => Accepted(current: current, subject: "event-" + sequence));
    }

    private static PreparedCampAction Accepted(RunPublication current, string subject)
    {
        return new PreparedCampAction(status: CampActionStatus.Accepted, candidate: new CampCandidate(
                camp: current.Camp.WithEvent(kind: CampEventKind.Payment, at: current.ElapsedMilliseconds,
                        subject: subject)));
    }

    private static IEnumerable<string[]> MemberPaths(JsonNode node, string[] prefix)
    {
        if (node is JsonObject record)
        {
            foreach ((string key, JsonNode? value) in record)
            {
                string[] path = [.. prefix, key];
                yield return path;
                if (value is not null)
                {
                    foreach (string[] inner in MemberPaths(node: value, prefix: path))
                    {
                        yield return inner;
                    }
                }
            }
        }
        else if (node is JsonArray rows)
        {
            for (int index = 0; index < rows.Count; index++)
            {
                foreach (string[] inner in MemberPaths(node: rows[index].ShouldNotBeNull(),
                        prefix: [.. prefix, "#" + index]))
                {
                    yield return inner;
                }
            }
        }
    }

    private static JsonObject Parent(JsonObject root, string[] path)
    {
        JsonNode current = Camp(root: root);
        foreach (string segment in path[..^1])
        {
            current = segment.StartsWith(value: '#')
                    ? current.AsArray()[int.Parse(s: segment[1..],
                            provider: System.Globalization.CultureInfo.InvariantCulture)].ShouldNotBeNull()
                    : current[segment].ShouldNotBeNull();
        }

        return current.AsObject();
    }

    private static void SeedPeople(JsonObject root)
    {
        JsonArray items = Member(root: root, path: ["Inventory", "Items"]).AsArray();
        long first = items[0].ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<long>();
        long second = items[1].ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<long>();
        long stack = items.Select(selector: item => item.ShouldNotBeNull()).First(predicate: item =>
                item["Quantity"].ShouldNotBeNull().GetValue<int>() >= 2)["Id"].ShouldNotBeNull().GetValue<long>();
        JsonObject people = Section(root: root, name: "People");
        people["Activities"] = JsonNode.Parse(json: FormattableString.Invariant(formattable: $$"""
                [{"SurvivorId":"survivor-02","Kind":11,"TargetId":"left.wall.1","Stage":1,"Reason":null,
                "Cargo":[{{first}},{{second}}],"DecidedAt":750.25},
                {"SurvivorId":"survivor-03","Kind":3,"TargetId":null,"Stage":0,"Reason":1,"Cargo":[],
                "DecidedAt":null}]
                """));
        people["Intents"] = JsonNode.Parse(json: """[{"SurvivorId":"survivor-04","Direction":-1}]""");
        people["Reservations"] = JsonNode.Parse(json: FormattableString.Invariant(formattable: $$"""
                [{"ItemId":{{stack}},"SurvivorId":"survivor-02","Quantity":1},
                {"ItemId":{{stack}},"SurvivorId":"survivor-03","Quantity":1}]
                """));
        JsonObject resources = Section(root: root, name: "Resources");
        resources["Plants"] = AuthoredPlants();
        resources["PlantDay"] = 1;
        resources["Animals"] = new JsonArray(SeededDeer());
        SeedSlot(root: root);
    }

    private static JsonNode Member(JsonObject root, string[] path)
    {
        JsonNode current = root;
        foreach (string key in path)
        {
            current = current[key].ShouldNotBeNull();
        }

        return current;
    }

    private static JsonArray People(JsonObject root, string name)
    {
        return Rows(root: root, section: "People", name: name);
    }

    private static JsonArray Resource(JsonObject root, string name)
    {
        return Rows(root: root, section: "Resources", name: name);
    }

    private static JsonArray Structures(JsonObject root)
    {
        return Rows(root: root, section: "Sites", name: "Structures");
    }

    private static JsonNode Structure(JsonObject root, int index)
    {
        return Structures(root: root)[index].ShouldNotBeNull();
    }

    private static JsonNode WallOrder(JsonObject root)
    {
        return Structure(root: root, index: 1)["Order"].ShouldNotBeNull();
    }

    private static JsonNode Clearing(JsonObject root, int index)
    {
        return Rows(root: root, section: "Territory", name: "Clearings")[index].ShouldNotBeNull();
    }

    private static JsonArray Events(JsonObject root)
    {
        return Camp(root: root)["Events"].ShouldNotBeNull().AsArray();
    }

    private static JsonArray Receipts(JsonObject root)
    {
        return root["CampReceipts"].ShouldNotBeNull().AsArray();
    }

    private static JsonArray Receipts(byte[] data)
    {
        return Receipts(root: JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject());
    }

    /// <summary>Spells a restore diagnostic: RUN_ plus a world code, or RUN_SNAPSHOT_CAMP_ plus a camp rule.</summary>
    private static string Problem(string code)
    {
        return code.StartsWith(value: "WORLD_", comparisonType: StringComparison.Ordinal) ? "RUN_" + code
                : "RUN_SNAPSHOT_CAMP_" + code;
    }

    /// <summary>Rejects the edit atomically like <see cref="RejectEdit"/>, naming the problem it reports.</summary>
    private static void RejectFor(FoundationSession session, byte[] baseline, string problem,
            Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        RunPublication before = Root(session: session);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changes.ToJsonString()), error: out string? error)
                .ShouldBeFalse(customMessage: problem);
        error.ShouldNotBeNull().ShouldContain(expected: "RUN_SNAPSHOT_CAMP_" + problem);
        Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>Restores the edited snapshot into a fresh session, which then captures the edited bytes.</summary>
    private static void Restores(byte[] baseline, Func<FoundationSession> fresh, Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        byte[] data = Encoding.UTF8.GetBytes(s: changes.ToJsonString());
        FoundationSession restored = fresh();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>Captures the session, restores into a fresh session and captures the same bytes again.</summary>
    private static void RoundTrips(FoundationSession session, Func<FoundationSession> fresh)
    {
        Restores(baseline: session.CaptureRunSnapshot(), fresh: fresh, edit: _ => { });
    }

    /// <summary>Steps at most 60 s at a time so the session lands exactly on the instant.</summary>
    private static void StepTo(FoundationSession session, long instant)
    {
        for (long elapsed = Root(session: session).ElapsedMilliseconds; elapsed < instant;
                elapsed = Root(session: session).ElapsedMilliseconds)
        {
            session.Step(elapsedMilliseconds: Math.Min(val1: 60_000, val2: instant - elapsed));
        }
    }

    /// <summary>Starts a camp-mode fixture session as the camp fixture tests start it.</summary>
    private static FoundationSession Fixture()
    {
        return FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                secret: "camp", read: SurvivorsLoadTests.Resource, fixture: "camp");
    }

    private static IEnumerable<string> Processed(JsonObject root)
    {
        return [.. Section(root: root, name: "Clock")["Processed"].ShouldNotBeNull().AsArray().Select(
                selector: item => item.ShouldNotBeNull().GetValue<string>())];
    }

    private static JsonArray Ordered(IEnumerable<string> ids)
    {
        return new JsonArray(items: [.. ids.Distinct(comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal).Select(selector: id => (JsonNode?)id)]);
    }

    /// <summary>Removes one processed ID from the captured clock.</summary>
    private static void Drop(JsonObject root, string id)
    {
        Section(root: root, name: "Clock")["Processed"] = Ordered(ids: Processed(root: root).Where(predicate: item =>
                !StringComparer.Ordinal.Equals(x: item, y: id)));
    }

    /// <summary>
    /// Gives one animal a new ID and zone together with every item located on its body, keeping the capture order.
    /// </summary>
    private static void Rename(JsonObject root, string from, string to, string zone)
    {
        JsonArray animals = Rows(root: root, section: "Resources", name: "Animals");
        JsonNode animal = animals.Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), y: from)).ShouldNotBeNull();
        animal["Id"] = to;
        animal["Zone"] = zone;
        JsonNode[] sorted = [.. animals.Select(selector: row => row.ShouldNotBeNull().DeepClone()).OrderBy(
                keySelector: row => row["Id"].ShouldNotBeNull().GetValue<string>(), comparer: StringComparer.Ordinal)];
        Section(root: root, name: "Resources")["Animals"] = new JsonArray(items: sorted);
        int moved = 0;
        foreach (JsonNode? item in Member(root: root, path: ["Inventory", "Items"]).AsArray())
        {
            JsonNode location = item.ShouldNotBeNull()["Location"].ShouldNotBeNull();
            if (location["TargetId"]?.GetValue<string>() is { } target && StringComparer.Ordinal.Equals(x: target,
                    y: from))
            {
                location["TargetId"] = to;
                moved++;
            }
        }

        moved.ShouldBe(expected: 1);
    }
}
