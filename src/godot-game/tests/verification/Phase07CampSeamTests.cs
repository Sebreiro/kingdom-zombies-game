using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the camp root seam: publication, step tick, receipt-fenced commands and snapshot.</summary>
[Trait("Tier", "1")]
public sealed class Phase07CampSeamTests
{
    /// <summary>
    /// Every root carries a camp: the first step changes only the clock, and an unrelated publish keeps the same camp.
    /// </summary>
    [Fact]
    public void CampSeam_EveryPublication_CarriesTheCamp()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        RunCamp initial = Root(session: session).Camp.ShouldNotBeNull();
        initial.Events.ShouldBeEmpty();
        initial.NextEventSequence.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 100);
        FoundationSession.RunPublication stepped = Root(session: session);
        RunCamp camp = stepped.Camp.ShouldNotBeNull();
        camp.Territory.ShouldBeSameAs(expected: initial.Territory);
        camp.Sites.ShouldBeSameAs(expected: initial.Sites);
        camp.People.ShouldBeSameAs(expected: initial.People);
        camp.Resources.ShouldBeSameAs(expected: initial.Resources);
        camp.Guards.ShouldBeSameAs(expected: initial.Guards);
        camp.Events.ShouldBeEmpty();
        camp.NextEventSequence.ShouldBe(expected: 1);
        RunCampClock.Header(camp: camp).ShouldBe(expected: new RunCampClock.HeaderRow(day: 1, night: false,
                phaseStartedAt: 0, phaseEndsAt: RunCampClock.Duration(definitions: stepped.Definitions,
                        night: false)));
        camp.Clock.Processed.ShouldBe(expected: [.. stepped.Definitions.Camp.Time.DawnEvents.Select(
                selector: item => RunCampClock.DawnEventId(day: 1, dawnEvent: item))
                .Order(comparer: StringComparer.Ordinal)]);
        session.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 50, stamina: 50).ShouldBeTrue();
        Root(session: session).Camp.ShouldBeSameAs(expected: camp);
        FoundationSession restored = Load(data: session.CaptureRunSnapshot());
        Root(session: restored).Camp.ShouldNotBeNull().NextEventSequence.ShouldBe(expected: 1);
    }

    /// <summary>One step raises the revision once and drops events older than the retention window.</summary>
    [Fact]
    public void CampSeam_Step_TicksOnceAndExpiresOldEvents()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        session.Step(elapsedMilliseconds: 500);
        Accept(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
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
        Accept(session: session, sequence: 2).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Root(session: session).Camp.Events.Single().Sequence.ShouldBe(expected: 2);
    }

    /// <summary>A repeated command replays its receipt without running the handler again.</summary>
    [Fact]
    public void CampSeam_RepeatedCommand_CommitsOnceAndReplaysItsReceipt()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        int calls = 0;
        RunCamp.Prepared Prepare(FoundationSession.RunPublication current, RunPopulation.Survivor actor)
        {
            calls++;
            actor.Id.ShouldBe(expected: Phase06MeleeTests.Owner);
            return Accepted(current: current, subject: "sale");
        }

        long revision = session.Snapshot.Revision;
        Apply(session: session, sequence: 3, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        FoundationSession.RunPublication committed = Root(session: session);
        committed.Camp.Events.Single().Subject.ShouldBe(expected: "sale");
        Apply(session: session, sequence: 3, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Apply(session: session, sequence: 2, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        Apply(session: session, sequence: 3, kind: "camp-build", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        calls.ShouldBe(expected: 1);
        Root(session: session).ShouldBeSameAs(expected: committed);
    }

    /// <summary>Lost access, a non-positive sequence and an unknown kind record nothing and run nothing.</summary>
    [Fact]
    public void CampSeam_StaleOrForeignRequests_ChangeNothing()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        FoundationSession.RunPublication before = Root(session: session);
        int calls = 0;
        RunCamp.Prepared Prepare(FoundationSession.RunPublication current, RunPopulation.Survivor actor)
        {
            calls++;
            return Accepted(current: current, subject: actor.Id);
        }

        var stale = new RunItemActions.Controller(sessionId: "combat", bindingId: "local", generation: 99);
        session.ApplyCampAction(controller: guest, sequence: 1, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.AccessLost, false));
        session.ApplyCampAction(controller: stale, sequence: 1, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.AccessLost, false));
        Apply(session: session, sequence: 0, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        Apply(session: session, sequence: 1, kind: "camp-bogus", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        calls.ShouldBe(expected: 0);
        Root(session: session).ShouldBeSameAs(expected: before);
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 0);
    }

    /// <summary>Rejected, empty, invalid and throwing candidates change nothing and record their status.</summary>
    [Fact]
    public void CampSeam_RejectedOrInvalidCandidates_ChangeNothing()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        FoundationSession.RunPublication before = Root(session: session);
        (long sequence, RunCamp.Status expected, Func<FoundationSession.RunPublication, RunCamp.Prepared> prepare)[]
                cases =
                [
                    (1, RunCamp.Status.Unavailable, current => new RunCamp.Prepared(status: RunCamp.Status.Unavailable,
                            candidate: Accepted(current: current, subject: "unused").Candidate)),
                    (2, RunCamp.Status.Rejected, _ => new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                            candidate: null)),
                    (3, RunCamp.Status.Rejected, current => new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                            candidate: new RunCamp.Candidate(camp: current.Camp, inventory: current.Inventory.WithItems(
                                    items: current.Inventory.Items, nextItemId: current.Inventory.NextItemId - 1)))),
                    (4, RunCamp.Status.InvalidAction, _ => throw new InvalidDataException(message: "BAD")),
                ];
        foreach ((long sequence, RunCamp.Status expected, Func<FoundationSession.RunPublication,
                RunCamp.Prepared> prepare) in cases)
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
        FoundationSession session = Phase06MeleeTests.Start();
        session.Step(elapsedMilliseconds: 250);
        Accept(session: session, sequence: 5).ShouldBe(expected: (RunCamp.Status.Accepted, false));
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
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>Every removed or nulled camp member and each malformed event or receipt rejects atomically.</summary>
    [Fact]
    public void CampSeam_MalformedCampData_RejectsAtomically()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        session.Step(elapsedMilliseconds: 10);
        Accept(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Accept(session: session, sequence: 2).ShouldBe(expected: (RunCamp.Status.Accepted, false));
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
        FoundationSession session = Phase06MeleeTests.Start();
        var before = session.Population.Survivors.ToDictionary(
                keySelector: survivor => survivor.Id, elementSelector: survivor => survivor.PositionSubunitsExact,
                comparer: StringComparer.Ordinal);
        session.TryAcceptMotion(controller: Phase06MeleeTests.Control(), sequence: 1,
                input: new RunLocomotion.Input(right: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        foreach (RunPopulation.Survivor survivor in session.Population.Survivors)
        {
            bool leased = StringComparer.Ordinal.Equals(x: survivor.Id, y: Phase06MeleeTests.Owner);
            (survivor.PositionSubunitsExact != before[survivor.Id]).ShouldBe(expected: leased,
                    customMessage: survivor.Id);
        }
    }

    /// <summary>A fresh camp starts on day 1 in daylight with no territory or structures.</summary>
    [Fact]
    public void CampSeam_FreshSession_StartsOnDayOneWithoutSites()
    {
        FoundationSession.RunPublication root = Root(session: Phase06MeleeTests.Start());
        RunCampClock.HeaderRow header = RunCampClock.Header(camp: root.Camp);
        header.ShouldBe(expected: new RunCampClock.HeaderRow(day: 1, night: false, phaseStartedAt: 0,
                phaseEndsAt: null));
        root.Camp.Clock.Processed.ShouldBeEmpty();
        root.Camp.Territory.Portals.ShouldBeEmpty();
        root.Camp.Territory.Clearings.ShouldBeEmpty();
        root.Camp.Sites.Structures.ShouldBeEmpty();
        RunCampSites.Rows(root: root).ShouldBeEmpty();
    }

    /// <summary>Seeded clock, portal, clearing and structure records restore and capture byte for byte.</summary>
    [Fact]
    public void CampSeam_SeededSites_RoundTripByteIdentical()
    {
        (FoundationSession session, byte[] seeded) = Seeded(seed: SeedSites);
        FoundationSession.RunPublication root = Root(session: session);
        root.Camp.Clock.Processed.ShouldBe(expected: ["dawn-001"]);
        root.Camp.Territory.Portals.Select(selector: portal => (portal.Id, portal.Active))
                .ShouldBe(expected: [("left.portal.1", true), ("right.portal.1", false)]);
        RunCampSites.Structure wall = root.Camp.Sites.Structures.Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: "left.wall.1"));
        wall.Order.ShouldNotBeNull().Contributors.ShouldBe(expected: ["survivor-02", "survivor-03"]);
        root.Camp.Sites.Structures.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: "left.tower.1")).LastCompletedTier.ShouldBe(expected: 2);
        Load(data: seeded).CaptureRunSnapshot().ShouldBe(expected: seeded);
        RunCampTerritory.PortalRows(root: root).Select(selector: row => row.X).ShouldBe(expected: [-40000, 40000]);
        ImmutableArray<RunCampSites.Row> clearings = RunCampTerritory.ClearingRows(root: root);
        clearings.Select(selector: row => (row.Id, row.Kind, row.State, row.Order)).ShouldBe(expected:
        [
            ("left.clearing.1", RunCampSites.SiteKind.Clearing, RunCampSites.SiteState.Completed, null),
            ("right.clearing.1", RunCampSites.SiteKind.Clearing, RunCampSites.SiteState.Unbuilt,
                    (RunCampSites.OrderKind?)RunCampSites.OrderKind.Clearing),
        ]);
    }

    /// <summary>Site rows take their state and health from the matching world defense.</summary>
    [Fact]
    public void CampSeam_SiteRows_FollowWorldDefenses()
    {
        (FoundationSession session, _) = Seeded(seed: SeedSites);
        foreach (RunCampSites.Row row in RunCampSites.Rows(root: Root(session: session)))
        {
            row.State.ShouldBe(expected: RunCampSites.SiteState.Unbuilt);
            row.Health.ShouldBeNull();
        }

        RunWorld world = Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses:
        [
            new RunWorld.Defense(id: "left.tower.1", contact: new RunWorld.Point(x: -20000, y: 0), completed: true,
                    living: false, isWall: false),
            new RunWorld.Defense(id: "left.wall.1", contact: new RunWorld.Point(x: -15000, y: 0), completed: false,
                    living: true, isWall: true, health: 40),
            new RunWorld.Defense(id: "right.tower.1", contact: new RunWorld.Point(x: 20000, y: 0), completed: true,
                    living: true, isWall: false, health: 75),
        ])).ShouldBeTrue();
        ImmutableArray<RunCampSites.Row> rows = RunCampSites.Rows(root: Root(session: session));
        rows.Select(selector: row => (row.Id, row.State, row.Health)).ShouldBe(expected:
        [
            ("left.tower.1", RunCampSites.SiteState.Destroyed, 0m),
            ("left.wall.1", RunCampSites.SiteState.Frame, 40m),
            ("right.tower.1", RunCampSites.SiteState.Completed, 75m),
            ("right.wall.1", RunCampSites.SiteState.Unbuilt, (decimal?)null),
        ]);
        foreach (RunCampSites.Row row in rows)
        {
            row.Maximum.ShouldBeNull();
            row.Waiting.ShouldBeNull();
        }

        RunCampSites.Row wall = rows[1];
        (wall.Order, wall.OrderTier, wall.WorkDone, wall.WorkTotal, wall.Workers)
                .ShouldBe(expected: (RunCampSites.OrderKind.Construction, 1, 4.5m, 30m, 2));
        rows[2].Tier.ShouldBe(expected: 1);
    }

    /// <summary>Malformed clock, territory and structure data each reject atomically.</summary>
    [Fact]
    public void CampSeam_MalformedSites_RejectAtomically()
    {
        (FoundationSession session, byte[] baseline) = Seeded(seed: SeedSites);
        Action<JsonObject>[] edits =
        [
            root => Section(root: root, name: "Clock")["Day"] = 0,
            root =>
            {
                Section(root: root, name: "Clock")["PhaseStartedAt"] = 500;
                Section(root: root, name: "Clock")["PhaseEndsAt"] = 400;
            },
            root => Section(root: root, name: "Clock")["PhaseStartedAt"] = 1001,
            root => Section(root: root, name: "Clock")["Processed"] = new JsonArray("dawn-001", "dawn-001"),
            root => Section(root: root, name: "Clock")["Processed"] = new JsonArray("dawn-002", "dawn-001"),
            root => Structures(root: root).Add(item: Structures(root: root)[0].ShouldNotBeNull().DeepClone()),
            root => Structure(root: root, index: 0)["LastCompletedTier"] = 4,
            root => Structure(root: root, index: 2)["LastCompletedTier"] = 0,
            root => Structure(root: root, index: 0)["Kind"] = 3,
            root => Structure(root: root, index: 0)["Kind"] = 9,
            root => Structure(root: root, index: 0)["Side"] = 9,
            root => WallOrder(root: root)["TargetTier"] = 4,
            root => WallOrder(root: root)["WorkDone"] = 31,
            root => WallOrder(root: root)["Contributors"] = new JsonArray("survivor-02", "nobody"),
            root => WallOrder(root: root)["Contributors"] = new JsonArray("survivor-02", "survivor-02"),
            root => WallOrder(root: root)["AcceptedAt"] = 1001,
            root => WallOrder(root: root)["Kind"] = 9,
            root => Clearing(root: root, index: 0)["Order"] = WallOrder(root: root).DeepClone(),
            root => Rows(root: root, section: "Territory", name: "Portals").Add(
                    item: Rows(root: root, section: "Territory", name: "Portals")[0].ShouldNotBeNull().DeepClone()),
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            RejectEdit(session: session, baseline: baseline, edit: edit);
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
        RunPopulation.Survivor owner = Phase06MeleeTests.Survivor(session: session);
        RunPopulation.Survivor walker = Phase06MeleeTests.Survivor(session: session, id: "survivor-02");
        session.TryAcceptMotion(controller: Phase06MeleeTests.Control(), sequence: 1,
                input: new RunLocomotion.Input(right: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        RunPopulation.Survivor walked = Phase06MeleeTests.Survivor(session: session, id: "survivor-02");
        walked.PositionSubunitsExact.ShouldBeGreaterThan(expected: walker.PositionSubunitsExact);
        walked.SprintFence.ShouldBeNull();
        walked.MovementPose.ShouldBe(expected: "walk");
        Phase06MeleeTests.Survivor(session: session).PositionSubunitsExact
                .ShouldBeGreaterThan(expected: owner.PositionSubunitsExact);
        Phase06MeleeTests.Survivor(session: session, id: "survivor-03").PositionSubunitsExact
                .ShouldBe(expected: walker.PositionSubunitsExact);
        session.CaptureRunSnapshot().ShouldBe(expected: Load(data: session.CaptureRunSnapshot()).CaptureRunSnapshot());
    }

    /// <summary>A fresh camp has the next recruit ordinal, empty people and resources, and its own seed.</summary>
    [Fact]
    public void CampSeam_FreshSession_HasEmptyPeopleAndResources()
    {
        FoundationSession.RunPublication root = Root(session: Phase06MeleeTests.Start());
        RunCamp camp = root.Camp;
        camp.People.NextRecruitOrdinal.ShouldBe(expected: root.Definitions.SurvivorCount + 1);
        camp.People.NextRecruitOrdinal.ShouldBe(expected: 9);
        camp.People.Activities.ShouldBeEmpty();
        camp.People.Intents.ShouldBeEmpty();
        camp.People.Reservations.ShouldBeEmpty();
        camp.Resources.Plants.ShouldBeEmpty();
        camp.Resources.Animals.ShouldBeEmpty();
        camp.Resources.WildlifeDraw.ShouldBe(expected: 0);
        camp.Resources.WildlifeSeed.ShouldNotBe(expected: root.Succession.Seed);
        camp.Guards.Slots.ShouldBeEmpty();
        RunCampPeople.Capacity(root: root).ShouldBe(expected: new RunCampPeople.Limits(fireside: 7, firesideLimit: 8,
                population: 8, populationCap: 100));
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
        camp.Resources.Plants.Single().Stock.ShouldBe(expected: 3);
        camp.Resources.Animals.Single().X.ShouldBe(expected: -45000.5m);
        RunCampGuards.Rows(root: Root(session: session)).Single().StructureId.ShouldBe(expected: "left.tower.1");
        Load(data: seeded).CaptureRunSnapshot().ShouldBe(expected: seeded);
        RunCampPeople.Rows(root: Root(session: session)).Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.SurvivorId, y: "survivor-02")).Activity
                .ShouldBe(expected: RunCampPeople.ActivityKind.Hauling);
    }

    /// <summary>People rows list living non-hostile survivors in ordinal order with presence and control.</summary>
    [Fact]
    public void CampSeam_PeopleRows_ListLivingSurvivorsInOrdinalOrder()
    {
        (FoundationSession session, _) = Seeded(seed: root => Member(root: root, path: ["Population", "Survivors"])
                .AsArray()[1].ShouldNotBeNull()["Position"] = -3000);
        session.TryAddHostile(id: "zombie-1", position: 30000, facing: -1, health: 50).ShouldBeTrue();
        FoundationSession.RunPublication root = Root(session: session);
        ImmutableArray<RunCampPeople.Row> rows = RunCampPeople.Rows(root: root);
        rows.Select(selector: row => row.SurvivorId).ShouldBe(expected: [.. Enumerable.Range(start: 1, count: 8)
                .Select(selector: ordinal => FormattableString.Invariant(formattable: $"survivor-{ordinal:D2}"))]);
        foreach (RunCampPeople.Row row in rows)
        {
            bool owner = StringComparer.Ordinal.Equals(x: row.SurvivorId, y: Phase06MeleeTests.Owner);
            row.ControllerSlot.ShouldBe(expected: owner ? 1 : null);
            row.AtMainBuilding.ShouldBe(expected: StringComparer.Ordinal.Equals(x: row.SurvivorId, y: "survivor-02"));
            row.Role.ShouldBe(expected: root.Definitions.InitialRole);
            row.Activity.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
            row.TargetId.ShouldBeNull();
            row.Reason.ShouldBeNull();
        }

        RunCampPeople.Capacity(root: root).ShouldBe(expected: new RunCampPeople.Limits(fireside: 7, firesideLimit: 8,
                population: 8, populationCap: 100));
    }

    /// <summary>Malformed people, resource and guard data each reject atomically.</summary>
    [Fact]
    public void CampSeam_MalformedPeopleAndResources_RejectAtomically()
    {
        (FoundationSession session, byte[] baseline) = Seeded(seed: root =>
        {
            SeedSites(root: root);
            SeedPeople(root: root);
        });
        Action<JsonObject>[] edits =
        [
            root => People(root: root, name: "Intents").Add(item: JsonNode.Parse(
                    json: """{"SurvivorId":"ghost","Direction":0}""")),
            root => People(root: root, name: "Intents")[0].ShouldNotBeNull()["Direction"] = 2,
            root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["SurvivorId"] = "ghost",
            root => People(root: root, name: "Activities")[1].ShouldNotBeNull()["SurvivorId"] = "survivor-02",
            root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["Kind"] = 99,
            root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["Cargo"] = new JsonArray(999999),
            root => People(root: root, name: "Activities")[0].ShouldNotBeNull()["Cargo"] =
                    new JsonArray(1, 1),
            root => People(root: root, name: "Reservations")[0].ShouldNotBeNull()["Quantity"] = 1000,
            root => People(root: root, name: "Reservations")[0].ShouldNotBeNull()["SurvivorId"] = "ghost",
            root => Section(root: root, name: "People")["NextRecruitOrdinal"] = 8,
            root => Resource(root: root, name: "Plants").Add(item: Resource(root: root, name: "Plants")[0]
                    .ShouldNotBeNull().DeepClone()),
            root => Resource(root: root, name: "Plants")[0].ShouldNotBeNull()["Stock"] = -1,
            root => Resource(root: root, name: "Animals").Add(item: Resource(root: root, name: "Animals")[0]
                    .ShouldNotBeNull().DeepClone()),
            root => Resource(root: root, name: "Animals")[0].ShouldNotBeNull()["Day"] = 2,
            root => Resource(root: root, name: "Animals")[0].ShouldNotBeNull()["Facing"] = 0,
            root => Resource(root: root, name: "Animals")[0].ShouldNotBeNull()["Health"] = 0,
            root => Section(root: root, name: "Resources")["WildlifeDraw"] = 1_000_001L,
            root => Section(root: root, name: "Resources")["RuntimeContract"] = "other",
            root => Rows(root: root, section: "Guards", name: "Slots")[0].ShouldNotBeNull()["StructureId"] = "none",
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            RejectEdit(session: session, baseline: baseline, edit: edit);
        }
    }

    /// <summary>Every stub camp kind routes to its handler and reports Unavailable without effect.</summary>
    [Fact]
    public void CampSeam_EveryActionKind_ReportsUnavailableWithoutEffect()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        FoundationSession.RunPublication before = Root(session: session);
        long sequence = 0;
        foreach (string kind in StubKinds)
        {
            sequence++;
            Submit(session: session, sequence: sequence, kind: kind)
                    .ShouldBe(expected: (RunCamp.Status.Unavailable, false), customMessage: kind);
            Submit(session: session, sequence: sequence, kind: kind)
                    .ShouldBe(expected: (RunCamp.Status.Unavailable, true), customMessage: kind);
            Root(session: session).ShouldBeSameAs(expected: before);
        }

        session.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision);
        RunCamp.ActionKinds.Length.ShouldBe(expected: 8);
    }

    /// <summary>Non-object requests and unknown kinds are invalid, and a removed binding has no access.</summary>
    [Fact]
    public void CampSeam_InvalidSubmissions_RecordNothing()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        FoundationSession.RunPublication before = Root(session: session);
        Submit(session: session, sequence: 1, kind: "camp-clear", request: "[1]")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        Submit(session: session, sequence: 1, kind: "camp-clear", request: "7")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 0);
        Submit(session: session, sequence: 1, kind: "camp-clear")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        Submit(session: session, sequence: 2, kind: "camp-bogus")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        Submit(session: session, sequence: 2, kind: "camp-clear")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        using var request = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: guest, sequence: 3, kind: "camp-clear",
                request: request.RootElement).ShouldBe(expected: (RunCamp.Status.AccessLost, false));
        Root(session: session).ShouldBeSameAs(expected: before);
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 1);
    }

    /// <summary>The eligibility stubs list one Unavailable row per stub camp kind in kind order.</summary>
    [Fact]
    public void CampSeam_Eligibilities_ListEveryKindUnavailable()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        FoundationSession.RunPublication root = Root(session: session);
        ImmutableArray<RunCampActions.Eligibility> rows = RunCampActions.Eligibilities(root: root,
                actor: Phase06MeleeTests.Survivor(session: session));
        RunCampActions.Eligibility[] stubs = [.. rows.Where(predicate: row => StubKinds.Contains(item: row.Kind,
                equalityComparer: StringComparer.Ordinal))];
        stubs.Select(selector: row => row.Kind).ShouldBe(expected: StubKinds);
        foreach (RunCampActions.Eligibility row in stubs)
        {
            row.TargetId.ShouldBeNull();
            row.Price.ShouldBeNull();
            row.Status.ShouldBe(expected: RunCamp.Status.Unavailable);
        }
    }

    /// <summary>A submitted command's receipt travels through the snapshot and replays after restore.</summary>
    [Fact]
    public void CampSeam_SubmittedReceipt_ReplaysAfterRestore()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        Submit(session: session, sequence: 4, kind: "camp-clear")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        byte[] data = session.CaptureRunSnapshot();
        JsonNode receipt = Receipts(data: data).Single().ShouldNotBeNull();
        receipt["Kind"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "camp-clear");
        receipt["Sequence"].ShouldNotBeNull().GetValue<long>().ShouldBe(expected: 4);
        FoundationSession restored = Load(data: data);
        Submit(session: restored, sequence: 4, kind: "camp-clear")
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, true));
        Submit(session: restored, sequence: 3, kind: "camp-clear")
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    internal static FoundationSession Load(byte[] data)
    {
        FoundationSession restored = Phase06InventoryTests.Start();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return restored;
    }

    internal static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        byte[] data = Encoding.UTF8.GetBytes(s: changes.ToJsonString());
        FoundationSession.RunPublication before = Root(session: session);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeFalse(
                customMessage: changes.ToJsonString());
        error.ShouldNotBeNullOrEmpty();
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
            if (Parent(root: parsed, path: path)[path[^1]] is not null
                    && !path.SequenceEqual(second: ClockPhaseEnd, comparer: StringComparer.Ordinal))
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
        FoundationSession source = Phase06MeleeTests.Start();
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
        Section(root: root, name: "Clock")["Processed"] = new JsonArray("dawn-001");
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
    }

    internal static (RunCamp.Status, bool) Apply(FoundationSession session, long sequence, string kind,
            Func<FoundationSession.RunPublication, RunPopulation.Survivor, RunCamp.Prepared> prepare)
    {
        return session.ApplyCampAction(controller: Phase06MeleeTests.Control(), sequence: sequence, kind: kind,
                prepare: prepare);
    }

    /// <summary>Gets the phase-end path whose null is a valid open phase; plan 07-26 re-adds its null case.</summary>
    private static ImmutableArray<string> ClockPhaseEnd { get; } = ["Clock", "PhaseEndsAt"];

    /// <summary>
    /// Gets the camp kinds whose handlers are still stubs; the economy tests own the economy kinds, the order
    /// tests own camp-build, the repair, upgrade and rebuild tests own the structure care kinds and the clearing
    /// tests own camp-clear, so no stub kind remains.
    /// </summary>
    private static ImmutableArray<string> StubKinds { get; } = [.. RunCamp.ActionKinds.Where(predicate: kind =>
            kind is not ("camp-sell" or "camp-recruit" or "camp-role" or "camp-build" or "camp-upgrade"
                    or "camp-repair" or "camp-rebuild" or "camp-clear"))];

    private static (RunCamp.Status, bool) Submit(FoundationSession session, long sequence, string kind,
            string request = "{}")
    {
        using var document = JsonDocument.Parse(json: request);
        return RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: sequence,
                kind: kind, request: document.RootElement);
    }

    private static (RunCamp.Status, bool) Accept(FoundationSession session, long sequence)
    {
        return Apply(session: session, sequence: sequence, kind: "camp-recruit",
                prepare: (current, _) => Accepted(current: current, subject: "event-" + sequence));
    }

    private static RunCamp.Prepared Accepted(FoundationSession.RunPublication current, string subject)
    {
        return new RunCamp.Prepared(status: RunCamp.Status.Accepted, candidate: new RunCamp.Candidate(
                camp: current.Camp.WithEvent(kind: RunCamp.EventKind.Payment, at: current.ElapsedMilliseconds,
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
        resources["Plants"] = JsonNode.Parse(json: """
                [{"Id":"plant.berry.1","Food":"IT-10","X":-25000,"Stock":3}]
                """);
        resources["Animals"] = JsonNode.Parse(json: """
                [{"Id":"animal.1","Species":"deer","Zone":"left.forest","Day":1,"X":-45000.5,"Facing":-1,
                "Health":40}]
                """);
        Section(root: root, name: "Guards")["Slots"] = JsonNode.Parse(json: """
                [{"Id":"guard.left.tower.1","StructureId":"left.tower.1","ReadyAt":250.5,"TargetId":null}]
                """);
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
}
