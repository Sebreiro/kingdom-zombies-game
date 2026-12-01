using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves structure health and tiers: the Defense row as the single health authority with its maximum, the main
/// building as a real structure, three-tier progression from the completed main tier and the fireside limits.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07StructureTests
{
    /// <summary>New frames carry the destination tier maximum beside a quarter of it as health.</summary>
    [Fact]
    public void DefenseMaximum_NewFrames_CarryTierMaximum()
    {
        foreach ((long contact, string site, int price, decimal health, decimal maximum) in new[]
        {
            (-21_000L, "left.tower.1", 40, 75m, 300m), (-25_000L, Phase07OrderTests.Wall, 20, 62.5m, 250m),
        })
        {
            FoundationSession session = Phase07OrderTests.Authored(contactX: contact);
            _ = Phase07RecruitTests.Fund(session: session, amount: price);
            Phase07OrderTests.Build(session: session, sequence: 1, site: site, price: price)
                    .ShouldBe(expected: (RunCamp.Status.Accepted, false));
            RunWorld.Defense frame = Phase07OrderTests.Defense(session: session, id: site).ShouldNotBeNull();
            (frame.Health, frame.Maximum).ShouldBe(expected: (health, (decimal?)maximum));
            JsonElement row = Phase07OrderTests.Row(session: session, id: site);
            (Phase07OrderTests.Text(row: row, name: "State"), row.GetProperty(propertyName: "Health").GetDecimal(),
                    row.GetProperty(propertyName: "Maximum").GetDecimal()).ShouldBe(expected: ("Frame", health,
                            maximum));
        }
    }

    /// <summary>Snapshots keep a frame's health and maximum, and a non-camp defense keeps a null maximum.</summary>
    [Fact]
    public void DefenseMaximum_SnapshotRoundTrip_KeepsHealthAndMaximum()
    {
        FoundationSession session = Tower();
        Phase07OrderTests.AddDefense(session: session, defense: new RunWorld.Defense(id: "test.barricade",
                contact: new RunWorld.Point(x: 40_000, y: 0), completed: true, living: true, isWall: false));
        Phase07OrderTests.RoundTrip(session: session);
        JsonArray defenses = Defenses(root: Parse(data: session.CaptureRunSnapshot()));
        JsonNode frame = Find(defenses: defenses, id: "left.tower.1");
        (frame["Health"].ShouldNotBeNull().GetValue<decimal>(), frame["Maximum"].ShouldNotBeNull()
                .GetValue<decimal>()).ShouldBe(expected: (75m, 300m));
        JsonObject barricade = Find(defenses: defenses, id: "test.barricade").AsObject();
        barricade.ContainsKey(propertyName: "Maximum").ShouldBeTrue();
        barricade["Maximum"].ShouldBeNull();
        Phase07OrderTests.Defense(session: session, id: "test.barricade").ShouldNotBeNull().Maximum.ShouldBeNull();
    }

    /// <summary>Invalid maximum values and a mismatched wall flag reject the restore atomically.</summary>
    [Fact]
    public void DefenseMaximum_InvalidValues_RejectAtomically()
    {
        FoundationSession session = Tower();
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (decimal maximum in new[] { 0m, -1m, 70m })
        {
            RejectEdit(session: session, baseline: baseline, edit: root =>
                    Find(defenses: Defenses(root: root), id: "left.tower.1")["Maximum"] = maximum);
        }

        RejectEdit(session: session, baseline: baseline, edit: root =>
                Find(defenses: Defenses(root: root), id: "left.tower.1").AsObject().Remove(propertyName: "Maximum"));
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Find(defenses: Defenses(root: root), id: "left.tower.1")["IsWall"] = true);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        RunWorld world = before.World;
        var over = new RunWorld.Defense(id: "test.over", contact: new RunWorld.Point(x: 40_000, y: 0),
                completed: true, living: true, isWall: false, health: 301, maximum: 300);
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(item: over)))
                .ShouldBeFalse();
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>Six-argument defenses keep a null maximum, take hostile arrows as before and round-trip.</summary>
    [Fact]
    public void DefenseMaximum_DeliveredDefenses_KeepNullMaximum()
    {
        FoundationSession field = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        Phase07OrderTests.Root(session: field).World.Defenses.ShouldNotBeEmpty();
        Phase07OrderTests.Root(session: field).World.Defenses.ShouldAllBe(elementPredicate: defense =>
                defense.Maximum == null);
        Phase07OrderTests.RoundTrip(session: field);
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [new RunWorld.Defense(id: "wall",
                        contact: new RunWorld.Point(x: -5600, y: 0), completed: true, living: true, isWall: true,
                        health: 30)], blockers: [], hostiles: [], anchors: []);
        FoundationSession session = Phase06MeleeTests.Start(world: world);
        Archer(session: session, position: -2000, arrows: 1);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: -10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        session.Step(elapsedMilliseconds: 1200);
        RunProjectiles.Impact impact = Phase07OrderTests.Root(session: session).Combat.Impacts.Single();
        (impact.Kind, impact.TargetId, impact.Damage, impact.At).ShouldBe(expected: (RunProjectiles.Kind.Defense,
                "wall", 22m, 134m));
        RunWorld.Defense wall = Phase07OrderTests.Defense(session: session, id: "wall").ShouldNotBeNull();
        (wall.Health, wall.Living, wall.Maximum).ShouldBe(expected: (8m, true, (decimal?)null));
        Phase07OrderTests.RoundTrip(session: session);
        JsonElement row = session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Defenses")
                .EnumerateArray().Single();
        row.EnumerateObject().Select(selector: member => member.Name).ShouldBe(expected:
                ["Id", "X", "Y", "Living", "Completed", "IsWall"]);
    }

    /// <summary>A survivor held at an active portal face is traced where movement holds it, so arrows agree.</summary>
    [Fact]
    public void ArrowTrace_BarrierHeldTarget_MatchesStandingTarget()
    {
        (string target, decimal at, decimal damage, decimal position) held = FaceShot(held: true);
        held.ShouldBe(expected: FaceShot(held: false));
        (held.target, held.damage, held.position).ShouldBe(expected: (Phase06MeleeTests.Owner, 22m, 99_000m));
    }

    /// <summary>Arms a hostile stand-in with the IT-07 bow and IT-02 arrows at the relative position.</summary>
    internal static void Archer(FoundationSession session, decimal position, int arrows, string id = "archer")
    {
        Phase06MeleeTests.Enemy(session: session, id: id, x: position);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id, quantity: arrows);
    }

    private static (string target, decimal at, decimal damage, decimal position) FaceShot(bool held)
    {
        FoundationSession session = Phase07OrderTests.Authored(contactX: 99_000);
        if (held)
        {
            session.TryAcceptMotion(controller: Phase06MeleeTests.Control(), sequence: 1,
                    input: new RunLocomotion.Input(right: true)).accepted.ShouldBeTrue();
        }

        Phase07OrderTests.Shoot(session: session, from: 110_000, at: 99_000);
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Phase07OrderTests.Root(session: session);
        RunProjectiles.Impact impact = root.Combat.Impacts.Single(predicate: item =>
                item.Kind == RunProjectiles.Kind.Survivor);
        decimal position = root.World.Origin.X + Phase06MeleeTests.Survivor(session: session).PositionSubunitsExact;
        return (impact.TargetId, impact.At, impact.Damage, position);
    }

    private static FoundationSession Tower()
    {
        FoundationSession session = Phase07OrderTests.Authored(contactX: -21_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 40);
        Phase07OrderTests.Build(session: session, sequence: 1, site: "left.tower.1", price: 40)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        return session;
    }

    private static JsonObject Parse(byte[] data)
    {
        return JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
    }

    private static JsonArray Defenses(JsonObject root)
    {
        return root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray();
    }

    private static JsonNode Find(JsonArray defenses, string id)
    {
        return defenses.Single(predicate: row => Phase07OrderTests.Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id)).ShouldNotBeNull();
    }

    private static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject root = Parse(data: baseline);
        edit(obj: root);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }
}
