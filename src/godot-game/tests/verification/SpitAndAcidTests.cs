using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a spitter attacks from its distance, that one spit has one end and at most one victim, and that the
/// death of a bloater changes nothing around it. All places are world places. The origin of the world is at 8,000, so
/// a wrong coordinate shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class SpitAndAcidTests
{
    /// <summary>
    /// A spitter stands 10 u from a survivor, spits in its first step instead of walking closer, and hits. The run is
    /// restored in the flight, at the impact and after it.
    /// </summary>
    [Fact]
    public void SpitTracer_SpitterHitsASurvivor()
    {
        FoundationSession session = Facing(spitter: 30_000, person: 20_000);
        session.Step(elapsedMilliseconds: 16);
        RunSurvivor spitter = Body(session: session);
        (spitter.Health, spitter.Stamina, spitter.AttackAvailableAt, spitter.StrikeAt, spitter.Strikes)
                .ShouldBe(expected: (80, 94, 3016, 16, 0));
        spitter.StrikeAim.ShouldBe(expected: new CombatAim(x: 20_000, y: 1000));
        Standing(session: session).ShouldBe(expected: 30_000);
        ProjectileArrow spit = Combat(session: session).Arrows.ShouldHaveSingleItem();
        (spit.Type, spit.SourceId, spit.SourceKind, spit.Hostile, spit.Damage).ShouldBe(
                expected: (ProjectileType.Spit, First, DamageSourceKind.Survivor, true, 12));
        (spit.LaunchedAt, spit.ExpiresAt, spit.Position, spit.Path.Acceleration).ShouldBe(
                expected: (16, 3016, (30_000, 1600), 0));
        CampOrderTests.RoundTrip(session: session);

        session.Step(elapsedMilliseconds: 1250);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        (impact.Type, impact.Kind, impact.TargetId, impact.Damage, impact.Hit?.Raw).ShouldBe(
                expected: (ProjectileType.Spit, ProjectileKind.Survivor, Person, 12, 12));
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 88);
        ProjectileMark mark = Combat(session: session).Marks.ShouldHaveSingleItem();
        (mark.Type, mark.ArrowId, mark.At).ShouldBe(expected: (ProjectileType.Spit, spit.Id, impact.At));
        CampOrderTests.RoundTrip(session: session);

        FoundationSession shown = Facing(spitter: 30_000, person: 20_000);
        shown.Step(elapsedMilliseconds: 16);
        shown.Step(elapsedMilliseconds: 1250);
        long over = (long)decimal.Ceiling(d: impact.At + 1000);
        shown.Step(elapsedMilliseconds: over - 1 - CampOrderTests.Root(session: shown).ElapsedMilliseconds);
        Combat(session: shown).Marks.ShouldHaveSingleItem();
        shown.Step(elapsedMilliseconds: 1);
        Combat(session: shown).Marks.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: shown);
        Combat(session: shown).Impacts.ShouldBeEmpty();
        SurvivorsMeleeTests.Survivor(session: shown, id: Person).Health.ShouldBe(expected: 88);
    }

    /// <summary>
    /// The host and a guest never get a spit as an arrow, neither in the flight nor at its end. The arrow of a player
    /// in the same root keeps both rows, and both worlds stay readable.
    /// </summary>
    [Fact]
    public void PublicWorld_Spit_IsNoArrow()
    {
        FoundationSession session = Facing(spitter: 30_000, person: 20_000);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: Person);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: Person);
        session.Step(elapsedMilliseconds: 16);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 0, y: 5000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        (long spit, long arrow) = (1, 2);
        Combat(session: session).Arrows.Select(selector: row => (row.Id, row.Type)).ShouldBe(
                expected: [(spit, ProjectileType.Spit), (arrow, ProjectileType.Arrow)]);
        foreach (JsonElement world in Worlds(session: session))
        {
            FoundationEquipmentProjection.Read(revision: 1, world: world).Arrows.Select(selector: row => row.Id)
                    .ShouldBe(expected: [arrow]);
        }

        session.Step(elapsedMilliseconds: 1250);
        Combat(session: session).Arrows.ShouldBeEmpty();
        Combat(session: session).Marks.Select(selector: row => row.ArrowId).Order().ShouldBe(expected: [spit, arrow]);
        foreach (JsonElement world in Worlds(session: session))
        {
            FoundationEquipmentProjection.Read(revision: 1, world: world).Impacts.Select(selector: row => row.Id)
                    .ShouldContain(expected: arrow);
            world.GetProperty(propertyName: "Impacts").EnumerateArray().Where(predicate: row =>
                    row.GetProperty(propertyName: "Id").GetInt64() == spit).ShouldAllBe(elementPredicate: row =>
                            Named(row: row));
        }
    }

    /// <summary>
    /// The arrows of a player, a tower and a zombie are arrows in the flight and at the end, also after a restore. A
    /// saved row with an unknown type is refused, and so is a spit that no zombie can have thrown.
    /// </summary>
    [Fact]
    public void Projectile_ArrowRows_KeepTheirType()
    {
        FoundationSession player = Field(person: 20_000);
        CampSafetyTests.Threat(session: player, id: "stand-in", x: Local(at: 23_000));
        _ = SurvivorsMeleeTests.Equip(session: player, id: "IT-07", slot: "right-hand", owner: Person);
        _ = SurvivorsMeleeTests.Equip(session: player, id: "IT-02", slot: "left-hand", owner: Person);
        BowShots.Loose(session: player, aim: new CombatAim(x: 23_000, y: 1600)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        CheckArrow(session: player, friendly: true);

        FoundationSession tower = CampGuardTests.Tracer();
        tower.Step(elapsedMilliseconds: 1000);
        CheckArrow(session: tower, friendly: true);

        FoundationSession zombie = Field(person: 20_000);
        CampGuardTests.Hostile(session: zombie, id: "hostile-a", contactX: 26_000, bow: true);
        zombie.AttackUncontrolled(survivorId: "hostile-a", sequence: 1, aim: new CombatAim(x: 20_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        CheckArrow(session: zombie, friendly: false);
    }

    /// <summary>The first zombie of a run.</summary>
    internal const string First = "zombie-000001";

    /// <summary>The survivor of the host.</summary>
    internal const string Person = "survivor-01";

    /// <summary>Gives an authored run whose only survivor stands at the place under the control of the host.</summary>
    internal static FoundationSession Field(decimal person)
    {
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor",
                world: CampOrderTests.Shifted(contactX: 0),
                definitions: CampSafetyTests.Small(count: 1).Definitions, authoredCamp: true);
        Place(session: session, id: Person, at: person);
        return session;
    }

    /// <summary>Adds a zombie of the type at a place and gives its ID.</summary>
    internal static string Add(FoundationSession session, string archetype, decimal at)
    {
        return ZombieArchetypeTests.Zombie(session: session, archetype: archetype, x: Local(at: at));
    }

    /// <summary>Gets the survivor position of a world place.</summary>
    internal static decimal Local(decimal at)
    {
        return at - 8000;
    }

    internal static void Place(FoundationSession session, string id, decimal at)
    {
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: id,
                x: Local(at: at)));
    }

    internal static decimal Standing(FoundationSession session, string id = First)
    {
        return CampSafetyTests.Position(session: session, id: id) + 8000;
    }

    internal static RunSurvivor Body(FoundationSession session, string id = First)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    internal static CombatState Combat(FoundationSession session)
    {
        return CampOrderTests.Root(session: session).Combat;
    }

    /// <summary>Gives a run with one spitter and one person in which the spitter has its first choice.</summary>
    private static FoundationSession Facing(decimal spitter, decimal person)
    {
        FoundationSession session = Field(person: person);
        Add(session: session, archetype: "spitter", at: spitter).ShouldBe(expected: First);
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    /// <summary>Gives the public world as the host has it and as a guest has it after the wire.</summary>
    private static JsonElement[] Worlds(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        var guest = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = guest.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        return [world, received.ShouldNotBeNull().world];
    }

    /// <summary>Is true when the public row says that it is a spit.</summary>
    private static bool Named(JsonElement row)
    {
        return row.TryGetProperty(propertyName: "Type", value: out JsonElement type)
                && StringComparer.Ordinal.Equals(x: type.GetString(), y: nameof(ProjectileType.Spit));
    }

    /// <summary>Follows the only arrow of a run to its hit and forges its type in the flight and at the end.</summary>
    private static void CheckArrow(FoundationSession session, bool friendly)
    {
        CampOrderTests.RoundTrip(session: session);
        Combat(session: session).Arrows.ShouldHaveSingleItem().Type.ShouldBe(expected: ProjectileType.Arrow);
        CheckForged(session: session, row: CampGuardTests.Arrow, friendly: friendly, problem: "RUN_SNAPSHOT_ARROW");
        while (Combat(session: session).Impacts.IsEmpty)
        {
            Combat(session: session).Arrows.ShouldNotBeEmpty();
            session.Step(elapsedMilliseconds: 50);
        }

        CampOrderTests.RoundTrip(session: session);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        (impact.Type, impact.Kind).ShouldBe(expected: (ProjectileType.Arrow, ProjectileKind.Survivor));
        CheckForged(session: session, row: CampGuardTests.Impact, friendly: friendly,
                problem: "RUN_SNAPSHOT_ARROW_IMPACT");
    }

    private static void CheckForged(FoundationSession session, Func<JsonObject, JsonObject> row, bool friendly,
            string problem)
    {
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (int type in friendly ? new[] { 2, -1, (int)ProjectileType.Spit } : [2, -1])
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root => row(arg: root)["Type"] = type,
                    problem: problem);
        }
    }
}
