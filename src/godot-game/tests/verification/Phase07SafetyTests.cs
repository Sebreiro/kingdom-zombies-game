using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the camp NPC safety policy: flight, self-defense, nightfall retreat, leases and edges.</summary>
[Trait("Tier", "1")]
public sealed class Phase07SafetyTests
{
    /// <summary>
    /// A threatened exterior worker flees home with its cargo, commits one event and ends its flight inside, where
    /// 07-19 hauling carries the kept cargo on to the stash.
    /// </summary>
    [Fact]
    public void SafetyTracer_ThreatenedExteriorWorker_FleesHomeWithCargo()
    {
        FoundationSession session = Seated();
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
        (ended.Kind, ended.TargetId, ended.Stage).ShouldBe(expected: (RunCampPeople.ActivityKind.Hauling,
                RunWorld.StashId, 1));
        ended.Reason.ShouldBeNull();
        ended.Cargo.ShouldBe(expected: [cargo]);
        Intent(session: session, id: Worker).ShouldBe(expected: -1);
        session.Step(elapsedMilliseconds: 1000);
        Position(session: session, id: Worker).ShouldBe(expected: x - 3000);
        ExpectInterruptions(session: session, kind: "InterruptedDanger", at: 2000, subjects: [Worker]);
        Root(session: session).World.Hostiles.Single().Contact.ShouldBe(expected: hostile);
        Position(session: session, id: "hostile-1").ShouldBe(expected: 40_000);
    }

    /// <summary>
    /// A stand-in over 12 u from a clearing worker leaves it, its order and its claims alone. The worker stands within
    /// the clearing's reach, so its seeded record is the working stage (Stage 1) the dispatcher keeps it at.
    /// </summary>
    [Fact]
    public void SafetyTracer_DistantThreat_LeavesTheWorkerAlone()
    {
        FoundationSession session = Seated();
        _ = SeedWorker(session: session, x: 50_000, order: true);
        Seed(session: session, edit: root => Activities(root: root).Single(predicate: row => Same(
                left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: Worker))
                .ShouldNotBeNull()["Stage"] = 1);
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
        FoundationSession session = Seated();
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
        AtFire(session: session);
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
        FoundationSession session = Seated();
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
        FoundationSession blocked = Seated();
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
        FoundationSession open = Seated();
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
        FoundationSession session = Seated();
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
        FoundationSession session = Seated();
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
        FoundationSession session = Seated();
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
        FoundationSession session = Seated();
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

    /// <summary>
    /// At night a stand-in inside the borders still makes an interior civilian flee. The civilian is an idle gatherer
    /// in a barren camp, which stays at its −8 u start (an idle unassigned NPC walks to the fire, D-25).
    /// </summary>
    [Fact]
    public void Nightfall_Breach_InteriorCivilianStillFlees()
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 0);
        Phase07GatherTests.Barren(session: session);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: -8000, role: "gatherer");
        AtFire(session: session);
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

    /// <summary>
    /// Warriors never flee or retreat: night stops exterior hauling without a nightfall return, and danger makes them
    /// defend. The weaponless warrior then starts the 07-15 acquisition trip for a stash club (AC-17), not a retreat.
    /// </summary>
    [Fact]
    public void Warriors_DangerAndNightfall_KeepCombatDuty()
    {
        FoundationSession night = Seated();
        (long cargo, _) = SeedWorker(session: night, x: 30_000, id: "survivor-04",
                kind: RunCampPeople.ActivityKind.Hauling, role: "melee-warrior");
        StepTo(session: night, elapsed: 600_000);
        RunCampPeople.Activity stopped = Root(session: night).Camp.People.ActivityOf(survivorId: "survivor-04")
                .ShouldNotBeNull();
        stopped.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.CollectingEquipment);
        stopped.Reason.ShouldBeNull();
        stopped.TargetId.ShouldBe(expected: RunWorld.StashId);
        stopped.Cargo.ShouldBe(expected: [cargo]);
        Root(session: night).Camp.People.Reservations.ShouldBeEmpty();
        Intent(session: night, id: "survivor-04").ShouldBe(expected: -1);
        ExpectInterruptions(session: night, kind: "InterruptedNightfall", at: 600_000, subjects: []);
        FoundationSession day = Seated();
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
        FoundationSession session = Seated();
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
        FoundationSession blocked = Seated();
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

    /// <summary>E082: 12 000 against 12 001 subunits, a 12 u work spot, the nightfall instant and the faces.</summary>
    [Fact]
    public void Phase07_E082_TwelveUnitsNightfallAndFacesAreInclusive()
    {
        FoundationSession near = Gatherer(threat: 42_000);
        near.Step(elapsedMilliseconds: 1000);
        Activity(session: near).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        Activity(session: near).Reason.ShouldBe(expected: RunCampPeople.Interruption.Danger);
        ExpectInterruptions(session: near, kind: "InterruptedDanger",
                at: Root(session: near).ElapsedMilliseconds, subjects: [Worker]);
        FoundationSession far = Gatherer(threat: 42_001, role: Inert);
        RunCampPeople.State kept = Root(session: far).Camp.People;
        far.Step(elapsedMilliseconds: 1000);
        Root(session: far).Camp.People.ShouldBeSameAs(expected: kept);
        Position(session: far, id: Worker).ShouldBe(expected: 30_000);
        FoundationSession.RunPublication root = Root(session: far);
        RunWorld spot = root.World.WithHostiles(hostiles: [new RunWorld.Hostile(id: "spot",
                contact: new RunWorld.Point(x: 42_000, y: 0))]);
        RunCampSafety.Permit(camp: root.Camp, world: spot, fromX: 0, toX: 30_000)
                .ShouldBe(expected: RunCampSites.Waiting.Danger);
        RunCampSafety.Permit(camp: root.Camp, world: spot, fromX: 0, toX: 29_999).ShouldBeNull();
        StepTo(session: far, elapsed: 599_999);
        Activity(session: far).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        far.Step(elapsedMilliseconds: 1);
        Activity(session: far).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Retreating);
        Activity(session: far).Reason.ShouldBe(expected: RunCampPeople.Interruption.Nightfall);
        ExpectInterruptions(session: far, kind: "InterruptedNightfall", at: 600_000, subjects: [Worker]);
        FaceStop(root: root, from: 98_999, direction: 1, expected: 99_000);
        FaceStop(root: root, from: 99_000, direction: 1, expected: 99_000);
        FaceStop(root: root, from: -98_999, direction: -1, expected: -99_000);
        FaceStop(root: root, from: -99_000, direction: -1, expected: -99_000);
    }

    /// <summary>E083: neighbours split at the 12 u limit, the spot, the face, the border and the rest rule.</summary>
    [Fact]
    public void Phase07_E083_NeighboursSplitAtTheirOwnLimits()
    {
        FoundationSession pair = Gatherer(threat: 42_000, neighbour: 29_999);
        pair.Step(elapsedMilliseconds: 1000);
        Activity(session: pair).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        Activity(session: pair, id: "survivor-03").Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        FoundationSession spot = Gatherer(threat: 43_000);
        spot.Step(elapsedMilliseconds: 1000);
        Activity(session: spot).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        FoundationSession.RunPublication root = Root(session: spot);
        RunCampSafety.Permit(camp: root.Camp, world: root.World, fromX: 30_000, toX: 31_000)
                .ShouldBe(expected: RunCampSites.Waiting.Danger);
        RunWorld world = Root(session: Camp()).World;
        RunCampTerritory.Passable(world: world, fromX: 98_000, toX: 99_000).ShouldBeTrue();
        RunCampSafety.Permit(camp: root.Camp, world: world, fromX: 98_000, toX: 99_001)
                .ShouldBe(expected: RunCampSites.Waiting.Route);
        RunWorld open = Root(session: Camp(destroyedPortals: ["right.portal.1"])).World;
        RunCampSafety.Permit(camp: root.Camp, world: open, fromX: 98_000, toX: 99_001).ShouldBeNull();
        FoundationSession border = Gatherer(threat: null, x: 12_000, neighbour: 12_001);
        StepTo(session: border, elapsed: 600_000);
        Activity(session: border).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        Activity(session: border, id: "survivor-03").Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Retreating);
        RunCampSafety.Permit(camp: Root(session: Camp()).Camp, world: world, fromX: 0, toX: 30_000).ShouldBeNull();
        world.SafeGroundRest(x: 30_000).ShouldBeFalse();
    }

    /// <summary>E084: no hostile, empty claims, no barrier, no wall, no civilian and plain sessions.</summary>
    [Fact]
    public void Phase07_E084_EmptyThreatsCargoAndPortalsStayValid()
    {
        FoundationSession quiet = Gatherer(threat: null, role: Inert);
        RunCamp camp = Root(session: quiet).Camp;
        for (int step = 0; step < 3; step++)
        {
            quiet.Step(elapsedMilliseconds: 1000);
            Root(session: quiet).Camp.People.ShouldBeSameAs(expected: camp.People);
            Root(session: quiet).Camp.Events.ShouldBe(expected: camp.Events);
        }

        FoundationSession empty = Seated();
        empty.Step(elapsedMilliseconds: 1000);
        long reserved = StashItem(session: empty);
        Seed(session: empty, edit: root =>
        {
            SeedRole(root: root, id: Worker, x: 30_000, role: "gatherer", kind: RunCampPeople.ActivityKind.Gathering);
            People(root: root, name: "Reservations").Add(item: ReservationRow(item: reserved, id: "survivor-03"));
        });
        Threat(session: empty, id: "hostile-1", x: 40_000);
        empty.Step(elapsedMilliseconds: 1000);
        Activity(session: empty).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        Activity(session: empty).Cargo.ShouldBeEmpty();
        Root(session: empty).Camp.People.Reservations.Single().SurvivorId.ShouldBe(expected: "survivor-03");
        RunCampTerritory.Passable(world: RunWorld.Foundation, fromX: -RunWorld.TravelLimitSubunits,
                toX: RunWorld.TravelLimitSubunits).ShouldBeTrue();
        RunCampTerritory.Passable(world: RunWorld.Foundation, fromX: 0, toX: RunWorld.TravelLimitSubunits + 1)
                .ShouldBeFalse();
        RunWorld authored = Root(session: Camp()).World;
        authored.CampBorders.ShouldBe(expected: (-12_000L, 12_000L));
        RunCampSafety.Interior(world: authored, x: 12_000).ShouldBeTrue();
        RunCampSafety.Interior(world: authored, x: 12_001).ShouldBeFalse();
        NoInterruptions(session: Warriors(), threat: -3000);
        NoInterruptions(session: Small(count: 1), threat: -3000);
        FoundationSession plain = Plain();
        Seed(session: plain, edit: root => SeedRole(root: root, id: Worker, x: 30_000, role: "gatherer",
                kind: RunCampPeople.ActivityKind.Defending));
        Threat(session: plain, id: "hostile-1", x: 30_500);
        RunCamp before = Root(session: plain).Camp;
        plain.Step(elapsedMilliseconds: 1000);
        Root(session: plain).Camp.People.ShouldBeSameAs(expected: before.People);
        Find(root: Root(session: plain), id: Worker).StrikeAt.ShouldBeNull();
        Find(root: Root(session: plain), id: "hostile-1").Health.ShouldBe(expected: 100);
    }

    /// <summary>E085: escape before defense, danger before nightfall, home first, event and permit order.</summary>
    [Fact]
    public void Phase07_E085_EscapeBeforeFightAndDangerBeforeNightfall()
    {
        RunDefinitions.Default.Camp.Jobs.Work.OverridePriority.ShouldBe(expected:
                ["safety-escape", "immediate-self-defense", "necessary-food", "essential-restocking"]);
        FoundationSession open = Gatherer(threat: 40_000);
        open.Step(elapsedMilliseconds: 1000);
        Activity(session: open).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        Find(root: Root(session: open), id: Worker).StrikeAt.ShouldBeNull();
        FoundationSession blocked = Gatherer(threat: 97_800, x: 98_500);
        blocked.Step(elapsedMilliseconds: 1000);
        Activity(session: blocked).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        Find(root: Root(session: blocked), id: Worker).StrikeAt.ShouldBe(
                expected: Root(session: blocked).ElapsedMilliseconds);
        FoundationSession dusk = Gatherer(threat: null, role: Inert);
        StepTo(session: dusk, elapsed: 599_000);
        Threat(session: dusk, id: "hostile-1", x: 40_000);
        dusk.Step(elapsedMilliseconds: 1000);
        Activity(session: dusk).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        ExpectInterruptions(session: dusk, kind: "InterruptedDanger", at: 600_000, subjects: [Worker]);
        RunWorld world = Root(session: Camp()).World;
        RunCampSafety.Escape(world: world.WithHostiles(hostiles: [Stand(x: 40_000)]), x: 30_000).ShouldNotBeNull()
                .Direction.ShouldBe(expected: -1);
        RunCampSafety.Escape(world: world.WithHostiles(hostiles: [Stand(x: 20_000)]), x: 30_000).ShouldNotBeNull()
                .Direction.ShouldBe(expected: 1);
        FoundationSession pair = Gatherer(threat: 40_000, neighbour: 31_000);
        pair.Step(elapsedMilliseconds: 1000);
        ImmutableArray<JsonElement> rows = Events(session: pair);
        rows.Select(selector: row => row.GetProperty(propertyName: "Subject").GetString() ?? string.Empty)
                .ShouldBe(expected: [Worker, "survivor-03"]);
        (rows[1].GetProperty(propertyName: "Id").GetInt64() - rows[0].GetProperty(propertyName: "Id").GetInt64())
                .ShouldBe(expected: 1);
        RunCamp night = Night(camp: Root(session: pair).Camp);
        RunWorld everything = world.WithHostiles(hostiles: [Stand(x: 100_000)]);
        RunCampSafety.Permit(camp: night, world: everything, fromX: 0, toX: 100_000)
                .ShouldBe(expected: RunCampSites.Waiting.Night);
        RunCampSafety.Permit(camp: Root(session: pair).Camp, world: everything, fromX: 0, toX: 100_000)
                .ShouldBe(expected: RunCampSites.Waiting.Route);
        RunCampSafety.Permit(camp: Root(session: pair).Camp, world: everything, fromX: 0, toX: 90_000)
                .ShouldBe(expected: RunCampSites.Waiting.Danger);
    }

    /// <summary>E086: exact distances, the −10 001 refuge, the 600 000 instant and the live walk speed.</summary>
    [Fact]
    public void Phase07_E086_ExactDistancesInstantsAndWalkSpeed()
    {
        RunWorld origin = RunWorld.Foundation.WithHostiles(hostiles: [Stand(x: 0)]);
        RunCampSafety.Clear(world: origin, x: 12_000).ShouldBeFalse();
        RunCampSafety.Clear(world: origin, x: 12_000.0001m).ShouldBeTrue();
        RunWorld breach = Root(session: Camp()).World.WithHostiles(hostiles: [Stand(x: 2000)]);
        RunCampSafety.Escape(world: breach, x: -8000)
                .ShouldBe(expected: new RunCampSafety.Flight(direction: -1, destination: -10_001));
        FoundationSession span = Gatherer(threat: null);
        StepTo(session: span, elapsed: 599_500);
        span.Step(elapsedMilliseconds: 1000);
        ExpectInterruptions(session: span, kind: "InterruptedNightfall", at: 600_000, subjects: [Worker]);
        ExpectWalk(session: span, steps: 3);
        FoundationSession flee = Gatherer(threat: 40_000);
        flee.Step(elapsedMilliseconds: 1000);
        ExpectWalk(session: flee, steps: 3);
    }

    /// <summary>E087: an interruption commits once through Step(0), publishes and restore; work is kept.</summary>
    [Fact]
    public void Phase07_E087_InterruptionsCommitOnce()
    {
        FoundationSession session = Gatherer(threat: 40_000, neighbourReservation: true);
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.State people = Root(session: session).Camp.People;
        ImmutableArray<RunCamp.Event> events = Root(session: session).Camp.Events;
        session.Step(elapsedMilliseconds: 0);
        session.TryUpdateVitals(survivorId: Owner, health: 50, stamina: 50).ShouldBeTrue();
        Root(session: session).Camp.People.ShouldBeSameAs(expected: people);
        Root(session: session).Camp.Events.ShouldBe(expected: events);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession twin = Seated();
        twin.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        twin.CaptureRunSnapshot().ShouldBe(expected: data);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            twin.Step(elapsedMilliseconds: 1000);
            twin.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        }

        Root(session: session).Camp.Events.ShouldBe(expected: events);
        Root(session: session).Camp.People.Reservations.Single().SurvivorId.ShouldBe(expected: "survivor-03");
        FoundationSession blocked = Gatherer(threat: 97_800, x: 98_500);
        ExpectSingleInterruption(session: blocked, kind: RunCampPeople.ActivityKind.Defending);
        FoundationSession dusk = Gatherer(threat: null);
        StepTo(session: dusk, elapsed: 599_000);
        ExpectSingleInterruption(session: dusk, kind: RunCampPeople.ActivityKind.Retreating);
        FoundationSession order = Seated();
        _ = SeedWorker(session: order, x: 50_000, order: true);
        Threat(session: order, id: "hostile-1", x: 55_000);
        order.Step(elapsedMilliseconds: 1000);
        Activity(session: order).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        RunCampSites.Order kept = Root(session: order).Camp.Territory.Clearings.Single(predicate: row =>
                Same(left: row.Id, right: "right.clearing.1")).Order.ShouldNotBeNull();
        (kept.Kind, kept.TargetTier, kept.Paid, kept.WorkTotal, kept.AcceptedAt).ShouldBe(
                expected: (RunCampSites.OrderKind.Clearing, 1, 5, (decimal?)20m, 500L),
                customMessage: "the same paid order");
        kept.WorkDone.ShouldBe(expected: 2.5m);
        kept.Contributors.ShouldBeEmpty(customMessage: "the workers counted in the latest tick; the only one flees");
    }

    /// <summary>E088: both host orders of respawn and threat converge; two civilians get one event each.</summary>
    [Fact]
    public void Phase07_E088_ControlRacesAndSimultaneousThreatsConverge()
    {
        FoundationSession threatFirst = Small(count: 2);
        long cargo = SeedWorker(session: threatFirst, x: 30_000, kind: RunCampPeople.ActivityKind.Gathering,
                role: "gatherer").cargo;
        Threat(session: threatFirst, id: "hostile-1", x: 40_000);
        threatFirst.Step(elapsedMilliseconds: 1000);
        Activity(session: threatFirst).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        Respawn(session: threatFirst);
        RunCampPeople.Activity leased = Activity(session: threatFirst);
        leased.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        leased.Cargo.ShouldBe(expected: [cargo]);
        decimal held = Position(session: threatFirst, id: Worker);
        threatFirst.Step(elapsedMilliseconds: 1000);
        Position(session: threatFirst, id: Worker).ShouldBe(expected: held);
        FoundationSession leaseFirst = Small(count: 2);
        _ = SeedWorker(session: leaseFirst, x: 30_000, kind: RunCampPeople.ActivityKind.Gathering, role: "gatherer");
        Respawn(session: leaseFirst);
        Threat(session: leaseFirst, id: "hostile-1", x: 40_000);
        leaseFirst.Step(elapsedMilliseconds: 1000);
        Activity(session: leaseFirst).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        ExpectInterruptions(session: leaseFirst, kind: "InterruptedDanger", at: 0, subjects: []);
        foreach (FoundationSession session in new[] { threatFirst, leaseFirst })
        {
            FoundationSession.RunPublication root = Root(session: session);
            root.Population.FindLease(bindingId: "local").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Worker);
            root.Inventory.CarriedBy(survivorId: Worker).Select(selector: item => item.Id).Order()
                    .ShouldBe(expected: Root(session: leaseFirst).Inventory.CarriedBy(survivorId: Worker)
                            .Select(selector: item => item.Id).Order());
            root.Camp.People.Reservations.ShouldBeEmpty();
            root.Camp.People.Intents.ShouldBeEmpty();
        }

        FoundationSession pair = Gatherer(threat: 40_000, neighbour: 31_000);
        pair.Step(elapsedMilliseconds: 1000);
        ExpectInterruptions(session: pair, kind: "InterruptedDanger", at: Root(session: pair).ElapsedMilliseconds,
                subjects: [Worker, "survivor-03"]);
    }

    /// <summary>Stand-ins are never decided and stay put through night and dawn; plain NPCs never move.</summary>
    [Fact]
    public void Dispatcher_PlainAndHostile_RunNothing()
    {
        FoundationSession session = Seated();
        session.Step(elapsedMilliseconds: 1000);
        Seed(session: session, edit: root =>
        {
            Move(root: root, id: Worker, x: 25_000);
            Move(root: root, id: "survivor-03", x: -25_000);
        });
        Threat(session: session, id: "fixture.camp.melee", x: 30_000);
        Threat(session: session, id: "fixture.camp.ranged", x: -30_000, facing: 1);
        FoundationSession.RunPublication start = Root(session: session);
        foreach (long step in new long[] { 1000, 1000, 600_000, 300_000, 1000 })
        {
            session.Step(elapsedMilliseconds: step);
            FoundationSession.RunPublication root = Root(session: session);
            foreach (string id in new[] { "fixture.camp.melee", "fixture.camp.ranged" })
            {
                Find(root: root, id: id).PositionSubunitsExact.ShouldBe(
                        expected: Find(root: start, id: id).PositionSubunitsExact);
                Find(root: root, id: id).Facing.ShouldBe(expected: Find(root: start, id: id).Facing);
                root.Camp.People.ActivityOf(survivorId: id).ShouldBeNull();
                root.Camp.IntentFor(survivorId: id).ShouldBeNull();
                root.Camp.People.Reservations.ShouldNotContain(elementPredicate: row => Same(left: row.SurvivorId,
                        right: id));
            }

            root.World.Hostiles.ShouldBe(expected: start.World.Hostiles);
            World(session: session).GetProperty(propertyName: "People").EnumerateArray().ShouldNotContain(
                    elementPredicate: row => (row.GetProperty(propertyName: "Id").GetString() ?? string.Empty)
                            .StartsWith(value: "fixture", comparisonType: StringComparison.Ordinal));
        }

        Root(session: session).Camp.Clock.Day.ShouldBe(expected: 2);
        FoundationSession plain = Plain();
        Threat(session: plain, id: "hostile-1", x: -5000);
        plain.Step(elapsedMilliseconds: 5000);
        Root(session: plain).Population.Ordinary().ShouldAllBe(elementPredicate: survivor =>
                survivor.PositionSubunitsExact == RunPopulation.StartingPosition);
    }

    internal const string Owner = "survivor-01";
    internal const string Worker = "survivor-02";

    /// <summary>A civilian role without gather-food work, which leaves a seeded Gathering record unchanged.</summary>
    internal const string Inert = "unassigned";

    /// <summary>Where an opening survivor's D-25 walk ends: −2 u, inside the 4 u stash reach.</summary>
    internal const decimal FireX = -2000;

    internal static FoundationSession Camp(RunWorld? world = null, IEnumerable<string>? destroyedPortals = null)
    {
        return new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: world ?? RunWorld.Foundation, authoredCamp: true, destroyedPortals: destroyedPortals);
    }

    /// <summary>
    /// Starts an authored camp whose unassigned bystanders already wait at the fire (<see cref="AtFire"/>), so a
    /// safety test sees only the survivors it seeds; idle opening survivors otherwise walk there first (D-25).
    /// </summary>
    internal static FoundationSession Seated()
    {
        FoundationSession session = Camp();
        AtFire(session: session);
        return session;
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

    /// <summary>
    /// Seeds a worker at x with an activity, one carried cargo item and a stash reservation; the seeded activity row
    /// replaces any row the survivor already has (for example an upkeep record from the opening Step).
    /// </summary>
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

            JsonArray activities = Activities(root: root);
            JsonNode? previous = activities.FirstOrDefault(predicate: row => Same(
                    left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: id));
            if (previous is not null)
            {
                _ = activities.Remove(item: previous);
            }

            activities.Add(item: ActivityRow(id: id, kind: kind,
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

    /// <summary>
    /// Seats every unleased unassigned ordinary survivor except the kept ones at <see cref="FireX"/> without a walk
    /// record or camp intent: where D-25 brings an idle opening survivor, so these bystanders wait at the fire and
    /// take no part in what the test measures.
    /// </summary>
    internal static void AtFire(FoundationSession session, params string[] keep)
    {
        FoundationSession.RunPublication root = Root(session: session);
        string[] seated = [.. root.Population.Ordinary().Where(predicate: survivor => Same(left: survivor.Role,
                right: root.Definitions.InitialRole)
                && !keep.Contains(value: survivor.Id, comparer: StringComparer.Ordinal)
                && !root.Population.Leases.Any(predicate: lease => Same(left: lease.SurvivorId, right: survivor.Id)))
                .Select(selector: survivor => survivor.Id)];
        Seed(session: session, edit: json =>
        {
            foreach (string id in seated)
            {
                Move(root: json, id: id, x: FireX);
                Phase07ReservesTests.DropWalk(root: json, survivorId: id);
            }
        });
    }

    /// <summary>
    /// Drops every survivor's D-25 walk to the fire (<see cref="Phase07ReservesTests.DropWalk"/>), for a test that
    /// moves the stash to where the opening survivors stand: they are already at the fire and wait there.
    /// </summary>
    internal static void DropWalks(FoundationSession session)
    {
        string[] ids = [.. Root(session: session).Population.Ordinary().Select(selector: survivor => survivor.Id)];
        Seed(session: session, edit: json =>
        {
            foreach (string id in ids)
            {
                Phase07ReservesTests.DropWalk(root: json, survivorId: id);
            }
        });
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

    /// <summary>
    /// Starts an authored camp with a gathering worker and, optionally, a stand-in and a neighbour. A worker seeded
    /// with <see cref="Inert"/> is a civilian whose DT-07 work list has no gather-food, so its seeded Gathering record
    /// stays put for the safety witnesses instead of following 07-16's real gathering.
    /// </summary>
    internal static FoundationSession Gatherer(long? threat, decimal x = 30_000, decimal? neighbour = null,
            bool neighbourReservation = false, string role = "gatherer")
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 1000);
        long reserved = neighbourReservation
                ? Phase06InventoryTests.Seed(session: session, definitionId: "IT-09", quantity: 2).Id : 0;
        AtFire(session: session);
        _ = SeedWorker(session: session, x: x, step: false, kind: RunCampPeople.ActivityKind.Gathering,
                role: role);
        Seed(session: session, edit: root =>
        {
            if (neighbour is { } other)
            {
                SeedRole(root: root, id: "survivor-03", x: other, role: "gatherer",
                        kind: RunCampPeople.ActivityKind.Gathering);
            }

            if (neighbourReservation)
            {
                People(root: root, name: "Reservations").Add(item: ReservationRow(item: reserved, id: "survivor-03"));
            }
        });
        if (threat is { } hostile)
        {
            Threat(session: session, id: "hostile-1", x: hostile);
        }

        return session;
    }

    internal static FoundationSession Plain()
    {
        var session = new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    /// <summary>Starts an authored camp with a custom survivor count; survivor-01 is the local player's.</summary>
    internal static FoundationSession Small(int count)
    {
        RunDefinitions baseline = RunDefinitions.Default;
        var start = new RunDefinitions.Start(survivorCount: count, playerLimit: 4, role: baseline.InitialRole,
                outfit: baseline.StartingOutfit, stash: []);
        var vitals = new RunDefinitions.SurvivorSettings(maximumHealth: 100, maximumStamina: 100,
                refugeUnits: 12, dangerUnits: 12);
        var inventory = new RunDefinitions.InventorySettings(stashGrid: baseline.StashGrid,
                maximumContainerLevels: 3, quickSlotCount: 4, localUnits: 3, stashUnits: 4);
        var definitions = new RunDefinitions(start: start, survivors: vitals, inventory: inventory,
                items: baseline.Items, food: baseline.Food, combat: baseline.Combat);
        return new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation, definitions: definitions, authoredCamp: true);
    }

    internal static FoundationSession Warriors()
    {
        FoundationSession session = Camp();
        session.Step(elapsedMilliseconds: 1000);
        Seed(session: session, edit: root =>
        {
            foreach (int ordinal in Enumerable.Range(start: 2, count: 7))
            {
                Survivor(root: root, id: RunPopulation.SurvivorId(ordinal: ordinal))["Role"] = "melee-warrior";
            }
        });
        return session;
    }

    internal static RunCampPeople.Activity Activity(FoundationSession session, string id = Worker)
    {
        return Root(session: session).Camp.People.ActivityOf(survivorId: id).ShouldNotBeNull();
    }

    internal static RunWorld.Hostile Stand(long x)
    {
        return new RunWorld.Hostile(id: "stand-" + x.ToString(provider: CultureInfo.InvariantCulture),
                contact: new RunWorld.Point(x: x, y: 0));
    }

    internal static RunCamp Night(RunCamp camp)
    {
        return camp.WithClock(clock: new RunCampClock.State(day: 1, night: true, phaseStartedAt: 0, phaseEndsAt: null,
                processed: []));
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

    private static void FaceStop(FoundationSession.RunPublication root, decimal from, int direction, decimal expected)
    {
        var walker = new RunPopulation.Survivor(id: "walker", positionSubunits: 0, facing: direction, health: 100,
                stamina: 100, role: "unassigned")
        {
            PositionSubunitsExact = from,
        };
        RunLocomotion.Advance(survivor: walker, definitions: root.Definitions, inventory: root.Inventory,
                world: root.World, intent: new FoundationHeldIntent(sequence: 1, direction: direction), generation: 0,
                previous: 0, current: 1000).PositionSubunitsExact.ShouldBe(expected: expected);
    }

    private static void NoInterruptions(FoundationSession session, long threat)
    {
        Threat(session: session, id: "hostile-1", x: threat);
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        ExpectInterruptions(session: session, kind: "InterruptedDanger", at: 0, subjects: []);
    }

    private static void ExpectWalk(FoundationSession session, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            FoundationSession.RunPublication before = Root(session: session);
            decimal speed = before.Definitions.Locomotion.WalkSpeed * RunLocomotion.Load(inventory: before.Inventory,
                    definitions: before.Definitions, survivorId: Worker).Speed;
            session.Step(elapsedMilliseconds: 1000);
            RunPopulation.Survivor after = Find(root: Root(session: session), id: Worker);
            (Find(root: before, id: Worker).PositionSubunitsExact - after.PositionSubunitsExact)
                    .ShouldBe(expected: speed * 1000);
            after.SprintFence.ShouldBeNull();
            after.MovementPose.ShouldBeOneOf(expected: ["walk", "idle"]);
        }
    }

    private static void ExpectSingleInterruption(FoundationSession session, RunCampPeople.ActivityKind kind)
    {
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session).Kind.ShouldBe(expected: kind);
        RunCamp.Event[] first = [.. Root(session: session).Camp.Events.Where(predicate: item =>
                item.Kind is RunCamp.EventKind.InterruptedDanger or RunCamp.EventKind.InterruptedNightfall)];
        first.Length.ShouldBe(expected: 1);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Root(session: session).Camp.Events.Count(predicate: item => item.Kind
                    is RunCamp.EventKind.InterruptedDanger or RunCamp.EventKind.InterruptedNightfall)
                    .ShouldBe(expected: 1);
        }
    }

    private static void Respawn(FoundationSession session)
    {
        RunPopulation.Survivor owner = Find(root: Root(session: session), id: Owner);
        Threat(session: session, id: "killer", x: owner.PositionSubunitsExact + 500);
        session.TryUpdateVitals(survivorId: Owner, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        RunSuccession.View view = session.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        var request = new RunSuccession.Request(sessionId: "safety", bindingId: "local",
                deathGeneration: view.DeathGeneration.GetValueOrDefault(), sequence: 1);
        session.RequestRespawns(requests: [request]).Single().Status.ShouldBe(expected: RunSuccession.Status.Assigned);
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
