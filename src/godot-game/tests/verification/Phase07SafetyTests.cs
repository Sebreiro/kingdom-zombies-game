using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the camp NPC safety policy: flight, self-defense, nightfall retreat, leases and edges.</summary>
[Trait("Tier", "1")]
public sealed class Phase07SafetyTests
{
    /// <summary>A threatened exterior worker flees home with its cargo, commits one event, ends idle inside.</summary>
    [Fact]
    public void SafetyTracer_ThreatenedExteriorWorker_FleesHomeWithCargo()
    {
        FoundationSession session = Camp();
        (long cargo, long reserved) = SeedWorker(session: session, x: 30_000);
        Threat(session: session, id: "hostile-1", x: 40_000);
        RunWorld.Point hostile = Root(session: session).World.Hostiles.Single().Contact;
        session.Step(elapsedMilliseconds: 1000);
        JsonElement person = Person(session: session, id: Worker);
        person.GetProperty(propertyName: "Activity").GetString().ShouldBe(expected: "Fleeing");
        person.GetProperty(propertyName: "Reason").GetString().ShouldBe(expected: "Danger");
        ExpectInterruptions(session: session, kind: "InterruptedDanger", at: Root(session: session)
                .ElapsedMilliseconds, subjects: [Worker]);
        RunCampPeople.State people = Root(session: session).Camp.People;
        people.Reservations.ShouldBeEmpty();
        people.ActivityOf(survivorId: Worker).ShouldNotBeNull().Cargo.ShouldBe(expected: [cargo]);
        session.Inventory.PathTo(itemId: cargo).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        session.Inventory.Find(itemId: reserved).ShouldNotBeNull();
        Intent(session: session, id: Worker).ShouldBe(expected: -1);
        decimal x = Position(session: session, id: Worker);
        while (x > 12_000)
        {
            session.Step(elapsedMilliseconds: 1000);
            Position(session: session, id: Worker).ShouldBe(expected: x - 3000);
            x = Position(session: session, id: Worker);
        }

        RunCampPeople.Activity ended = Root(session: session).Camp.People.ActivityOf(survivorId: Worker)
                .ShouldNotBeNull();
        ended.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        ended.Reason.ShouldBeNull();
        ended.Cargo.ShouldBe(expected: [cargo]);
        Intent(session: session, id: Worker).ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1000);
        Position(session: session, id: Worker).ShouldBe(expected: x);
        ExpectInterruptions(session: session, kind: "InterruptedDanger", at: 2000, subjects: [Worker]);
        Root(session: session).World.Hostiles.Single().Contact.ShouldBe(expected: hostile);
        Position(session: session, id: "hostile-1").ShouldBe(expected: 40_000);
    }

    /// <summary>A stand-in over 12 u from a clearing worker leaves it, its order and its claims alone.</summary>
    [Fact]
    public void SafetyTracer_DistantThreat_LeavesTheWorkerAlone()
    {
        FoundationSession session = Camp();
        _ = SeedWorker(session: session, x: 50_000, order: true);
        Threat(session: session, id: "hostile-1", x: 62_001);
        RunCampPeople.State seeded = Root(session: session).Camp.People;
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            RunCampPeople.State people = Root(session: session).Camp.People;
            people.ActivityOf(survivorId: Worker).ShouldBe(expected: seeded.ActivityOf(survivorId: Worker));
            people.Reservations.ShouldBe(expected: seeded.Reservations);
            Position(session: session, id: Worker).ShouldBe(expected: 50_000);
            Events(session: session).ShouldBeEmpty();
        }

        Root(session: session).Camp.Territory.Clearings.Single(predicate: row => Same(left: row.Id,
                right: "right.clearing.1")).Order.ShouldNotBeNull().Contributors.ShouldBe(expected: [Worker]);
    }

    /// <summary>A plain session runs no policy: its seeded worker keeps everything beside a stand-in.</summary>
    [Fact]
    public void SafetyTracer_PlainSession_RunsNoPolicy()
    {
        var session = new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation);
        session.Step(elapsedMilliseconds: 1000);
        _ = SeedWorker(session: session, x: 30_000, step: false);
        Threat(session: session, id: "hostile-1", x: 40_000);
        RunCampPeople.State seeded = Root(session: session).Camp.People;
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Root(session: session).Camp.People.ShouldBeSameAs(expected: seeded);
            Position(session: session, id: Worker).ShouldBe(expected: 30_000);
            Events(session: session).ShouldBeEmpty();
        }
    }

    /// <summary>A leased survivor is never decided; leasing drops its camp intent and reservations only.</summary>
    [Fact]
    public void SafetyLease_LeasedSurvivor_IsNeverDecided()
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 1000);
        long reserved = StashItem(session: session);
        Seed(session: session, edit: root =>
        {
            Move(root: root, id: Owner, x: 30_000);
            Activities(root: root).Add(item: ActivityRow(id: Owner, kind: RunCampPeople.ActivityKind.Hauling,
                    target: null, cargo: []));
            People(root: root, name: "Intents").Add(item: JsonNode.Parse(json: """
                    {"SurvivorId":"survivor-01","Direction":1}
                    """));
            People(root: root, name: "Reservations").Add(item: ReservationRow(item: reserved, id: Owner));
        });
        Threat(session: session, id: "hostile-1", x: 40_000);
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.State people = Root(session: session).Camp.People;
        people.ActivityOf(survivorId: Owner).ShouldNotBeNull().Kind.ShouldBe(
                expected: RunCampPeople.ActivityKind.Hauling);
        people.Intents.ShouldBeEmpty();
        people.Reservations.ShouldBeEmpty();
        Events(session: session).ShouldBeEmpty();
        Position(session: session, id: Owner).ShouldBe(expected: 30_000);
    }

    /// <summary>Dead survivors lose every row, vanished cargo is pruned, unrelated publishes keep the camp.</summary>
    [Fact]
    public void SafetyReconcile_StaleReferences_ArePruned()
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 1000);
        RunInventory.Item first = Phase06InventoryTests.Seed(session: session, definitionId: "IT-10");
        RunInventory.Item second = Phase06InventoryTests.Seed(session: session, definitionId: "IT-10");
        long reserved = StashItem(session: session);
        Seed(session: session, edit: root =>
        {
            Activities(root: root).Add(item: ActivityRow(id: "survivor-03", kind: RunCampPeople.ActivityKind.Hauling,
                    target: null, cargo: []));
            Activities(root: root).Add(item: ActivityRow(id: "survivor-04", kind: RunCampPeople.ActivityKind.Hauling,
                    target: null, cargo: [first.Id, second.Id]));
            People(root: root, name: "Intents").Add(item: JsonNode.Parse(json: """
                    {"SurvivorId":"survivor-03","Direction":-1}
                    """));
            People(root: root, name: "Reservations").Add(item: ReservationRow(item: reserved, id: "survivor-03"));
        });
        RunCamp camp = Root(session: session).Camp;
        session.TryUpdateVitals(survivorId: Owner, health: 50, stamina: 50).ShouldBeTrue();
        Root(session: session).Camp.ShouldBeSameAs(expected: camp);
        Phase06InventoryTests.Merge(session: session, source: Phase06InventoryTests.Find(session: session,
                id: first.Id), target: Phase06InventoryTests.Find(session: session, id: second.Id)).ShouldBeTrue();
        session.Inventory.Find(itemId: first.Id).ShouldBeNull();
        Root(session: session).Camp.People.ActivityOf(survivorId: "survivor-04").ShouldNotBeNull().Cargo
                .ShouldBe(expected: [second.Id]);
        Seed(session: session, edit: root => Move(root: root, id: "survivor-03", x: -7800));
        Phase06MeleeTests.Enemy(session: session, id: "hostile-1", x: -7500);
        session.TryUpdateVitals(survivorId: "survivor-03", health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "hostile-1", sequence: 1).Hits.Count(predicate: hit => hit.Lethal)
                .ShouldBeGreaterThanOrEqualTo(expected: 1);
        RunCampPeople.State people = Root(session: session).Camp.People;
        people.ActivityOf(survivorId: "survivor-03").ShouldBeNull();
        people.Intents.ShouldBeEmpty();
        people.Reservations.ShouldBeEmpty();
    }

    /// <summary>A snapshot giving a Hostile stand-in a camp intent, activity or reservation is rejected.</summary>
    [Fact]
    public void SafetyHostiles_StandInRows_AreRejected()
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 1000);
        long reserved = StashItem(session: session);
        Threat(session: session, id: "hostile-1", x: 40_000);
        byte[] baseline = session.CaptureRunSnapshot();
        Phase07CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                People(root: root, name: "Intents").Add(item: JsonNode.Parse(json: """
                        {"SurvivorId":"hostile-1","Direction":-1}
                        """)));
        Phase07CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                Activities(root: root).Add(item: ActivityRow(id: "hostile-1", kind: RunCampPeople.ActivityKind.Idle,
                        target: null, cargo: [])));
        Phase07CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                People(root: root, name: "Reservations").Add(item: ReservationRow(item: reserved, id: "hostile-1")));
    }

    /// <summary>A civilian blocked both ways defends against the nearest stand-in; an open side: flee.</summary>
    [Fact]
    public void SafetyEscape_BlockedEitherWay_Defends()
    {
        FoundationSession blocked = Camp();
        _ = SeedWorker(session: blocked, x: 30_000);
        Threat(session: blocked, id: "hostile-2", x: 20_000);
        Threat(session: blocked, id: "hostile-1", x: 40_000);
        blocked.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity defending = Root(session: blocked).Camp.People.ActivityOf(survivorId: Worker)
                .ShouldNotBeNull();
        defending.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        defending.Reason.ShouldBe(expected: RunCampPeople.Interruption.Danger);
        defending.TargetId.ShouldBe(expected: "hostile-1");
        Intent(session: blocked, id: Worker).ShouldBe(expected: 0);
        FoundationSession open = Camp();
        _ = SeedWorker(session: open, x: 30_000);
        Threat(session: open, id: "hostile-2", x: 20_000);
        RunCampSafety.Escape(world: Root(session: open).World, x: 30_000).ShouldBe(
                expected: new RunCampSafety.Flight(direction: 1, destination: 32_001));
        open.Step(elapsedMilliseconds: 1000);
        Root(session: open).Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull().Kind.ShouldBe(
                expected: RunCampPeople.ActivityKind.Fleeing);
        Intent(session: open, id: Worker).ShouldBe(expected: 1);
    }

    /// <summary>A blocked civilian kills the blocking stand-in inside the step, then flees once escape opens.</summary>
    [Fact]
    public void SelfDefense_EscapeBlocked_StrikesUntilTheEscapeOpens()
    {
        FoundationSession session = Camp();
        _ = SeedWorker(session: session, x: 98_500);
        Threat(session: session, id: "hostile-1", x: 97_800, health: 8, facing: 1);
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Root(session: session);
        RunCampPeople.Activity defending = root.Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull();
        defending.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        defending.TargetId.ShouldBe(expected: "hostile-1");
        Find(root: root, id: Worker).Facing.ShouldBe(expected: -1);
        RunDamage.Hit hit = root.Combat.FatalHits.Single();
        hit.SourceId.ShouldBe(expected: Worker);
        hit.TargetId.ShouldBe(expected: "hostile-1");
        hit.Damage.ShouldBe(expected: 8);
        Find(root: root, id: "hostile-1").Health.ShouldBe(expected: 0);
        RunDeathAndLoot.Death death = root.Loot.Deaths["hostile-1"];
        root.World.Anchors.ShouldContain(elementPredicate: anchor => Same(left: anchor.Id, right: death.CorpseId));
        root.World.Hostiles.ShouldBeEmpty();
        int events = Events(session: session).Length;
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull().Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        Events(session: session).Length.ShouldBe(expected: events);
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>A threatened civilian with an open home route flees and never strikes.</summary>
    [Fact]
    public void SelfDefense_EscapeOpen_NeverStrikes()
    {
        FoundationSession session = Camp();
        _ = SeedWorker(session: session, x: 30_000);
        Threat(session: session, id: "hostile-1", x: 40_000);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            FoundationSession.RunPublication root = Root(session: session);
            root.Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull().Kind
                    .ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
            Find(root: root, id: Worker).StrikeAt.ShouldBeNull();
            Find(root: root, id: Worker).AttackAvailableAt.ShouldBeNull();
            root.Combat.FatalHits.ShouldBeEmpty();
            Find(root: root, id: "hostile-1").Health.ShouldBe(expected: 100);
        }
    }

    /// <summary>A stand-in's club strike between steps hurts a fleeing civilian by the ordinary damage.</summary>
    [Fact]
    public void SelfDefense_FleeingCivilian_StaysDamageable()
    {
        FoundationSession session = Camp();
        _ = SeedWorker(session: session, x: 30_000);
        Threat(session: session, id: "hostile-1", x: 30_500);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: "hostile-1");
        session.Step(elapsedMilliseconds: 1000);
        decimal before = Find(root: Root(session: session), id: Worker).Health;
        RunCombat.Outcome outcome = session.AttackUncontrolled(survivorId: "hostile-1", sequence: 1);
        outcome.Status.ShouldBe(expected: RunCombat.Status.Accepted);
        RunDamage.Hit hit = outcome.Hits.Single();
        hit.TargetId.ShouldBe(expected: Worker);
        hit.Raw.ShouldBe(expected: session.Definitions.Combat.Weapons["IT-04"].Damage);
        hit.Damage.ShouldBeGreaterThan(expected: 0);
        Find(root: Root(session: session), id: Worker).Health.ShouldBe(expected: before - hit.Damage);
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull().Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
    }

    /// <summary>At nightfall an exterior civilian retreats with one event; an interior gatherer keeps on.</summary>
    [Fact]
    public void Nightfall_ExteriorCivilian_RetreatsWhileInteriorTaskContinues()
    {
        FoundationSession session = Camp();
        (long cargo, _) = SeedWorker(session: session, x: 30_000, kind: RunCampPeople.ActivityKind.Gathering,
                role: "gatherer");
        Seed(session: session, edit: root => SeedRole(root: root, id: "survivor-03", x: 5000, role: "gatherer",
                kind: RunCampPeople.ActivityKind.Gathering));
        StepTo(session: session, elapsed: 599_000);
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.State people = Root(session: session).Camp.People;
        RunCampPeople.Activity retreating = people.ActivityOf(survivorId: Worker).ShouldNotBeNull();
        retreating.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Retreating);
        retreating.Reason.ShouldBe(expected: RunCampPeople.Interruption.Nightfall);
        retreating.Cargo.ShouldBe(expected: [cargo]);
        people.Reservations.ShouldBeEmpty();
        Intent(session: session, id: Worker).ShouldBe(expected: -1);
        ExpectInterruptions(session: session, kind: "InterruptedNightfall", at: 600_000, subjects: [Worker]);
        people.ActivityOf(survivorId: "survivor-03").ShouldNotBeNull().Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        WalkHome(session: session, limit: 12_000);
        RunCampPeople.Activity ended = Root(session: session).Camp.People.ActivityOf(survivorId: Worker)
                .ShouldNotBeNull();
        ended.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        ended.Reason.ShouldBeNull();
    }

    /// <summary>At night a stand-in inside the borders still makes an interior civilian flee.</summary>
    [Fact]
    public void Nightfall_Breach_InteriorCivilianStillFlees()
    {
        FoundationSession session = Camp();
        StepTo(session: session, elapsed: 601_000);
        Root(session: session).Camp.Clock.Night.ShouldBeTrue();
        Threat(session: session, id: "hostile-1", x: 2000);
        RunCampSafety.Escape(world: Root(session: session).World, x: -8000)
                .ShouldBe(expected: new RunCampSafety.Flight(direction: -1, destination: -10_001));
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity fleeing = Root(session: session).Camp.People.ActivityOf(survivorId: Worker)
                .ShouldNotBeNull();
        fleeing.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        fleeing.Reason.ShouldBe(expected: RunCampPeople.Interruption.Danger);
        Intent(session: session, id: Worker).ShouldBe(expected: -1);
        session.Step(elapsedMilliseconds: 1000);
        Position(session: session, id: Worker).ShouldBe(expected: -11_000);
        Root(session: session).Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull().Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        RunCampSafety.Interior(world: Root(session: session).World, x: -11_000).ShouldBeTrue();
    }

    /// <summary>Warriors never flee or retreat: night stops exterior hauling and danger makes them defend.</summary>
    [Fact]
    public void Warriors_DangerAndNightfall_KeepCombatDuty()
    {
        FoundationSession night = Camp();
        (long cargo, _) = SeedWorker(session: night, x: 30_000, id: "survivor-04",
                kind: RunCampPeople.ActivityKind.Hauling, role: "melee-warrior");
        StepTo(session: night, elapsed: 600_000);
        RunCampPeople.Activity stopped = Root(session: night).Camp.People.ActivityOf(survivorId: "survivor-04")
                .ShouldNotBeNull();
        stopped.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        stopped.Cargo.ShouldBe(expected: [cargo]);
        Root(session: night).Camp.People.Reservations.ShouldBeEmpty();
        Intent(session: night, id: "survivor-04").ShouldBe(expected: 0);
        ExpectInterruptions(session: night, kind: "InterruptedNightfall", at: 600_000, subjects: []);
        FoundationSession day = Camp();
        _ = SeedWorker(session: day, x: 30_000, id: "survivor-04", kind: RunCampPeople.ActivityKind.Hauling,
                role: "melee-warrior");
        Threat(session: day, id: "hostile-1", x: 30_500);
        day.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Root(session: day);
        RunCampPeople.Activity defending = root.Camp.People.ActivityOf(survivorId: "survivor-04").ShouldNotBeNull();
        defending.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        defending.Reason.ShouldBe(expected: RunCampPeople.Interruption.Danger);
        defending.TargetId.ShouldBe(expected: "hostile-1");
        root.Camp.People.Reservations.ShouldBeEmpty();
        ExpectInterruptions(session: day, kind: "InterruptedDanger", at: 0, subjects: []);
        Find(root: root, id: "survivor-04").StrikeAt.ShouldBe(expected: root.ElapsedMilliseconds);
        Find(root: root, id: "hostile-1").Health.ShouldBe(expected: 100 - root.Definitions.Combat.Fists.Damage);
    }

    /// <summary>Each step raises the revision by one; with no defender the action phase keeps every instance.</summary>
    [Fact]
    public void ActionPhase_NoDefender_KeepsStepShape()
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Root(session: session);
        RunCamp.Bundle acted = RunCampPolicy.Act(root: root, interval: new RunCamp.Interval(
                previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds, definitions: root.Definitions));
        acted.Camp.ShouldBeSameAs(expected: root.Camp);
        acted.Population.ShouldBeSameAs(expected: root.Population);
        acted.Inventory.ShouldBeSameAs(expected: root.Inventory);
        acted.World.ShouldBeSameAs(expected: root.World);
        acted.Combat.ShouldBeSameAs(expected: root.Combat);
        RunPublicationCheck(session: session);
        FoundationSession blocked = Camp();
        _ = SeedWorker(session: blocked, x: 98_500);
        Threat(session: blocked, id: "hostile-1", x: 97_800, facing: 1);
        RunPublicationCheck(session: blocked);
        var plain = new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation);
        RunCampPeople.State people = Root(session: plain).Camp.People;
        RunPublicationCheck(session: plain);
        Root(session: plain).Camp.People.ShouldBeSameAs(expected: people);
        Root(session: plain).Population.Survivors.ShouldAllBe(elementPredicate: survivor =>
                survivor.PositionSubunitsExact == RunPopulation.StartingPosition);
    }

    internal const string Owner = "survivor-01";
    internal const string Worker = "survivor-02";

    internal static FoundationSession Camp(RunWorld? world = null, IEnumerable<string>? destroyedPortals = null)
    {
        return new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: world ?? RunWorld.Foundation, authoredCamp: true, destroyedPortals: destroyedPortals);
    }

    internal static RunItemActions.Controller Control()
    {
        return new RunItemActions.Controller(sessionId: "safety", bindingId: "local", generation: 1);
    }

    internal static void Seed(FoundationSession session, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        edit(obj: root);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
    }

    internal static void Threat(FoundationSession session, string id, decimal x, decimal health = 100,
            int facing = -1)
    {
        session.TryAddHostile(id: id, position: x, facing: facing, health: health).ShouldBeTrue();
    }

    internal static JsonElement Person(FoundationSession session, string id)
    {
        return World(session: session).GetProperty(propertyName: "People").EnumerateArray().Single(predicate: row =>
                Same(left: row.GetProperty(propertyName: "Id").GetString(), right: id));
    }

    internal static ImmutableArray<JsonElement> Events(FoundationSession session)
    {
        return [.. World(session: session).GetProperty(propertyName: "CampEvents").EnumerateArray()];
    }

    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    internal static decimal Position(FoundationSession session, string id)
    {
        return Root(session: session).Population.Survivors.Single(predicate: row => Same(left: row.Id, right: id))
                .PositionSubunitsExact;
    }

    internal static int Intent(FoundationSession session, string id)
    {
        return Root(session: session).Camp.IntentFor(survivorId: id)?.Direction ?? 0;
    }

    internal static string? Kind(JsonElement row)
    {
        return row.GetProperty(propertyName: "Kind").GetString();
    }

    internal static void ExpectInterruptions(FoundationSession session, string kind, long at,
            IEnumerable<string> subjects)
    {
        ImmutableArray<JsonElement> rows = [.. Events(session: session).Where(predicate: row =>
                Kind(row: row) is "InterruptedDanger" or "InterruptedNightfall")];
        rows.Select(selector: row => Kind(row: row)).ShouldAllBe(elementPredicate: value =>
                Same(left: value, right: kind));
        rows.Select(selector: row => row.GetProperty(propertyName: "At").GetInt64()).ShouldAllBe(
                elementPredicate: value => value == at);
        rows.Select(selector: row => row.GetProperty(propertyName: "Subject").GetString() ?? string.Empty).ShouldBe(
                expected: subjects);
    }

    /// <summary>Seeds a worker at x with an activity, one carried cargo item and a stash reservation.</summary>
    internal static (long cargo, long reserved) SeedWorker(FoundationSession session, decimal x, bool order = false,
            bool step = true, string id = Worker, RunCampPeople.ActivityKind kind = RunCampPeople.ActivityKind.Clearing,
            string? role = null)
    {
        if (step)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        long cargo = session.Inventory.CarriedBy(survivorId: id).Min(selector: item => item.Id);
        long reserved = StashItem(session: session);
        Seed(session: session, edit: root =>
        {
            Move(root: root, id: id, x: x);
            if (role is not null)
            {
                Survivor(root: root, id: id)["Role"] = role;
            }

            Activities(root: root).Add(item: ActivityRow(id: id, kind: kind,
                    target: kind == RunCampPeople.ActivityKind.Clearing ? "right.clearing.1" : null, cargo: [cargo]));
            People(root: root, name: "Reservations").Add(item: ReservationRow(item: reserved, id: id));
            if (order)
            {
                Clearing(root: root, id: "right.clearing.1")["Order"] = JsonNode.Parse(json: FormattableString
                        .Invariant(formattable: $$"""
                        {"Kind":4,"TargetTier":1,"Paid":5,"WorkTotal":20,"WorkDone":2.5,"Contributors":["{{id}}"],
                        "AcceptedAt":500}
                        """));
            }
        });
        return (cargo, reserved);
    }

    internal static long StashItem(FoundationSession session)
    {
        RunInventory.Item? stash = session.Inventory.Items.FirstOrDefault(predicate: item =>
                item.Location is RunInventory.StashCell);
        return (stash ?? Phase06InventoryTests.Seed(session: session, definitionId: "IT-10", quantity: 3)).Id;
    }

    internal static JsonObject Survivor(JsonObject root, string id)
    {
        return root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    internal static void Move(JsonObject root, string id, decimal x)
    {
        Survivor(root: root, id: id)["Position"] = x;
    }

    internal static JsonArray People(JsonObject root, string name)
    {
        return Phase07CampSeamTests.Rows(root: root, section: "People", name: name);
    }

    internal static JsonArray Activities(JsonObject root)
    {
        return People(root: root, name: "Activities");
    }

    internal static JsonObject Clearing(JsonObject root, string id)
    {
        return Phase07CampSeamTests.Rows(root: root, section: "Territory", name: "Clearings")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    internal static JsonNode ActivityRow(string id, RunCampPeople.ActivityKind kind, string? target,
            IEnumerable<long> cargo)
    {
        return new JsonObject
        {
            ["SurvivorId"] = id,
            ["Kind"] = (int)kind,
            ["TargetId"] = target,
            ["Stage"] = 0,
            ["Reason"] = null,
            ["Cargo"] = new JsonArray(items: [.. cargo.Select(selector: value => (JsonNode)value)]),
            ["DecidedAt"] = null,
        };
    }

    internal static JsonNode ReservationRow(long item, string id)
    {
        return JsonNode.Parse(json: FormattableString.Invariant(formattable:
                $$"""{"ItemId":{{item}},"SurvivorId":"{{id}}","Quantity":1}""")).ShouldNotBeNull();
    }

    internal static RunPopulation.Survivor Find(FoundationSession.RunPublication root, string id)
    {
        return root.Population.Survivors.Single(predicate: row => Same(left: row.Id, right: id));
    }

    internal static void StepTo(FoundationSession session, long elapsed)
    {
        session.Step(elapsedMilliseconds: elapsed - Root(session: session).ElapsedMilliseconds);
    }

    /// <summary>Steps 1 000 ms at a time, checking the walk speed, until the worker reaches limit.</summary>
    internal static void WalkHome(FoundationSession session, decimal limit, string id = Worker)
    {
        decimal x = Position(session: session, id: id);
        while (x > limit)
        {
            session.Step(elapsedMilliseconds: 1000);
            Position(session: session, id: id).ShouldBe(expected: x - 3000);
            x = Position(session: session, id: id);
        }
    }

    internal static void SeedRole(JsonObject root, string id, decimal x, string role, RunCampPeople.ActivityKind kind)
    {
        Move(root: root, id: id, x: x);
        Survivor(root: root, id: id)["Role"] = role;
        Activities(root: root).Add(item: ActivityRow(id: id, kind: kind, target: null, cargo: []));
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static void RunPublicationCheck(FoundationSession session)
    {
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        session.Step(elapsedMilliseconds: 0);
        session.Snapshot.Revision.ShouldBe(expected: revision + 2);
    }

    private static JsonElement World(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world;
    }
}
