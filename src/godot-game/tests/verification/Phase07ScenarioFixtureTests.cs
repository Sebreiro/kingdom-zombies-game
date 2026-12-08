using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Network;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Verifies the DEBUG fixture capabilities that the Phase 7 headless scenarios need: the camp-name fixture-attack
/// trigger, whose ranged stand-in strikes a named or local survivor through a production hostile arrow, and the
/// paid-works camp mode. These are fixture rules only; the Phase 7 rule edges live in their owning classes.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07ScenarioFixtureTests
{
    /// <summary>Without a Survivor member the ranged stand-in shoots the local survivor's contact.</summary>
    [Fact]
    public void CampTrigger_RangedDefaultAim_ShootsLocalSurvivor()
    {
        FoundationSession session = Camp(mode: "camp");
        Phase07RecruitTests.Place(session: session, id: RunCombatFixture.Owner, position: Westmost);
        decimal before = Health(session: session, id: RunCombatFixture.Owner);
        long revision = session.Snapshot.Revision;
        Trigger(session: session, request: new { Target = RunCombatFixture.CampRanged }, sequence: 1)
                .ShouldBe(expected: ("Accepted", false, revision + 1));
        RunProjectiles.Arrow arrow = Phase07RecruitTests.Root(session: session).Combat.Arrows.ShouldHaveSingleItem();
        arrow.SourceId.ShouldBe(expected: RunCombatFixture.CampRanged);
        arrow.Hostile.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Hit(session: session, id: RunCombatFixture.Owner);
        impact.ArrowId.ShouldBe(expected: arrow.Id);
        impact.Damage.ShouldBe(expected: session.Definitions.Combat.Weapons["IT-07"].Damage);
        (before - Health(session: session, id: RunCombatFixture.Owner)).ShouldBe(expected: impact.Damage);
    }

    /// <summary>A Survivor member names the living ordinary survivor whose contact the arrow aims at.</summary>
    [Fact]
    public void CampTrigger_NamedSurvivor_AimsAtThatSurvivor()
    {
        FoundationSession session = Camp(mode: "camp");
        Phase07RecruitTests.Place(session: session, id: Named, position: Westmost);
        decimal named = Health(session: session, id: Named);
        decimal local = Health(session: session, id: RunCombatFixture.Owner);
        long revision = session.Snapshot.Revision;
        Trigger(session: session, request: new { Target = RunCombatFixture.CampRanged, Survivor = Named }, sequence: 1)
                .ShouldBe(expected: ("Accepted", false, revision + 1));
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Hit(session: session, id: Named);
        impact.Damage.ShouldBe(expected: session.Definitions.Combat.Weapons["IT-07"].Damage);
        (named - Health(session: session, id: Named)).ShouldBe(expected: impact.Damage);
        Health(session: session, id: RunCombatFixture.Owner).ShouldBe(expected: local);
    }

    /// <summary>
    /// Unknown, dead, hostile and non-string Survivor members, and a Survivor sent with the melee stand-in, reject
    /// with no arrow and no revision. A guest binding or a non-positive sequence is AccessLost before the request is
    /// read.
    /// </summary>
    [Theory]
    [InlineData("unknown")]
    [InlineData("dead")]
    [InlineData("hostile")]
    [InlineData("number")]
    [InlineData("null")]
    [InlineData("melee")]
    public void CampTrigger_InvalidRequests_RejectWithoutChange(string invalid)
    {
        FoundationSession session = Camp(mode: "camp");
        if (invalid is "dead")
        {
            Kill(session: session, id: Named);
        }

        JsonElement request = invalid switch
        {
            "unknown" => Json(value: new { Target = RunCombatFixture.CampRanged, Survivor = "survivor-99" }),
            "dead" => Json(value: new { Target = RunCombatFixture.CampRanged, Survivor = Named }),
            "hostile" => Json(value: new
            {
                Target = RunCombatFixture.CampRanged,
                Survivor = RunCombatFixture.CampMelee,
            }),
            "number" => Json(value: new { Target = RunCombatFixture.CampRanged, Survivor = 5 }),
            "null" => Json(value: new { Target = RunCombatFixture.CampRanged, Survivor = (string?)null }),
            _ => Json(value: new { Target = RunCombatFixture.CampMelee, Survivor = Named }),
        };
        long revision = session.Snapshot.Revision;
        long arrow = Phase07RecruitTests.Root(session: session).Combat.LastArrowId;
        Dispatch(session: session, request: request, sequence: 100).ShouldBe(expected: ("InvalidAction", false,
                revision));
        Phase07RecruitTests.Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrow);
        JsonElement unread = Json(value: new { Survivor = Named });
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        var guest = new RunItemActions.Controller(sessionId: session.Snapshot.SessionId, bindingId: "guest-1",
                generation: 1);
        var local = new RunItemActions.Controller(sessionId: session.Snapshot.SessionId, bindingId: "local",
                generation: 1);
        RunCombatFixture.Trigger(session: session, root: root, controller: guest, sequence: 101, request: unread)
                .ShouldBe(expected: ("AccessLost", false));
        RunCombatFixture.Trigger(session: session, root: root, controller: local, sequence: 0, request: unread)
                .ShouldBe(expected: ("AccessLost", false));
        session.Snapshot.Revision.ShouldBe(expected: revision);
    }

    /// <summary>
    /// The Phase 6 names keep their Phase 6 results in field, bow and life; a camp name in a Phase 6 mode is
    /// InvalidAction; the camp melee name strikes exactly as AttackUncontrolled with a null aim does.
    /// </summary>
    [Fact]
    public void CampTrigger_PhaseSixModes_KeepTheirTriggers()
    {
        foreach ((string mode, string target) in new[] { ("field", RunCombatFixture.First),
                ("bow", RunCombatFixture.Bowman), ("life", RunCombatFixture.First) })
        {
            FoundationSession session = Phase6(mode: mode);
            long revision = session.Snapshot.Revision;
            Trigger(session: session, request: new { Target = target }, sequence: 1).status
                    .ShouldBe(expected: "Accepted", customMessage: mode);
            session.Snapshot.Revision.ShouldBe(expected: revision + 1, customMessage: mode);
        }

        foreach (string name in new[] { RunCombatFixture.CampRanged, RunCombatFixture.CampMelee })
        {
            FoundationSession bow = Phase6(mode: "bow");
            long revision = bow.Snapshot.Revision;
            Trigger(session: bow, request: new { Target = name }, sequence: 1)
                    .ShouldBe(expected: ("InvalidAction", false, revision));
        }

        FoundationSession camp = Camp(mode: "camp");
        FoundationSession direct = Camp(mode: "camp");
        RunCombat.Outcome expected = direct.AttackUncontrolled(survivorId: RunCombatFixture.CampMelee, sequence: 1,
                aim: null);
        Trigger(session: camp, request: new { Target = RunCombatFixture.CampMelee }, sequence: 1).status
                .ShouldBe(expected: expected.Status.ToString());
        camp.Snapshot.Revision.ShouldBe(expected: direct.Snapshot.Revision);
    }

    /// <summary>A repeated sequence replays the first outcome and launches a single arrow.</summary>
    [Fact]
    public void CampTrigger_DuplicateSequence_ResolvesOnce()
    {
        FoundationSession session = Camp(mode: "camp");
        Phase07RecruitTests.Place(session: session, id: Named, position: Westmost);
        long revision = session.Snapshot.Revision;
        var request = new { Target = RunCombatFixture.CampRanged, Survivor = Named };
        Trigger(session: session, request: request, sequence: 7).ShouldBe(expected: ("Accepted", false, revision + 1));
        Trigger(session: session, request: request, sequence: 7).ShouldBe(expected: ("Accepted", true, revision + 1));
        Phase07RecruitTests.Root(session: session).Combat.Arrows.Length.ShouldBe(expected: 1);
        Phase07RecruitTests.Root(session: session).Combat.LastArrowId.ShouldBe(expected: 1);
    }

    /// <summary>
    /// camp-works is the authored camp with every portal active, the stand-in pair mirrored right at the camp-portal
    /// station and ten extra full money stacks minted into the stash; everything else matches the camp mode.
    /// </summary>
    [Fact]
    public void CampWorks_Start_PlacesRightPairAndFunds()
    {
        FoundationSession works = Camp(mode: "camp-works");
        FoundationSession camp = Camp(mode: "camp");
        FoundationSession portal = Camp(mode: "camp-portal");
        works.FixtureMode.ShouldBe(expected: "camp-works");
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: works);
        root.Camp.Territory.Portals.Length.ShouldBe(expected: 6);
        root.Camp.Territory.Portals.ShouldAllBe(elementPredicate: row => row.Active);
        root.World.SurvivorBarriers.Length.ShouldBe(expected: 6);
        FoundationSession.RunPublication mirrored = Phase07RecruitTests.Root(session: portal);
        foreach (string id in new[] { RunCombatFixture.CampMelee, RunCombatFixture.CampRanged })
        {
            RunPopulation.Survivor standIn = Phase06MeleeTests.Survivor(session: works, id: id);
            RunPopulation.Survivor expected = Phase06MeleeTests.Survivor(session: portal, id: id);
            (standIn.PositionSubunitsExact, standIn.Facing, standIn.Health)
                    .ShouldBe(expected: (expected.PositionSubunitsExact, -1, expected.Health));
            standIn.Hostile.ShouldBeTrue();
        }

        mirrored.Population.Survivors.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: RunCombatFixture.CampRanged))
                .PositionSubunitsExact.ShouldBeGreaterThan(expected: RunWorld.Foundation.MainBuilding.X);
        FoundationSession.RunPublication plain = Phase07RecruitTests.Root(session: camp);
        int stack = works.Definitions.Items["IT-01"].MaxStack;
        RunStash.StashQuantity(inventory: root.Inventory, definitionId: "IT-01").ShouldBe(expected:
                RunStash.StashQuantity(inventory: plain.Inventory, definitionId: "IT-01") + 10 * stack);
        root.Inventory.Items.Where(predicate: item => item.Id < plain.Inventory.NextItemId)
                .ShouldBe(expected: plain.Inventory.Items);
        RunInventory.Item[] minted = [.. root.Inventory.Items.Where(predicate: item =>
                item.Id >= plain.Inventory.NextItemId)];
        minted.Length.ShouldBe(expected: 10);
        minted.ShouldAllBe(elementPredicate: item =>
                StringComparer.Ordinal.Equals(x: item.DefinitionId, y: "IT-01") && item.Quantity == stack
                        && item.Location is RunInventory.StashCell);
        root.Population.Survivors.Where(predicate: row => !row.Hostile)
                .ShouldBe(expected: plain.Population.Survivors.Where(predicate: row => !row.Hostile));
        root.Population.FindLease(bindingId: "local")
                .ShouldBe(expected: plain.Population.FindLease(bindingId: "local"));
    }

    /// <summary>
    /// With every survivor at its starting position, the right stand-in's production arrow reaches the main building
    /// and lowers its health by exactly the bow damage.
    /// </summary>
    [Fact]
    public void CampWorks_StructureAttack_ReachesMainBuilding()
    {
        FoundationSession session = Camp(mode: "camp-works");
        decimal before = MainBuilding(session: session).Health;
        long revision = session.Snapshot.Revision;
        session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, 1), kind: "fixture-structure-attack",
                request: Json(value: new { Attacker = RunCombatFixture.CampRanged, Target = RunCampSites.MainId }))
                .ShouldBe(expected: ("Accepted", false, revision + 1));
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Phase07RecruitTests.Root(session: session).Combat.Impacts.Single(
                predicate: row => StringComparer.Ordinal.Equals(x: row.TargetId, y: RunCampSites.MainId));
        impact.Kind.ShouldBe(expected: RunProjectiles.Kind.Defense);
        impact.Damage.ShouldBe(expected: session.Definitions.Combat.Weapons["IT-07"].Damage);
        (before - MainBuilding(session: session).Health).ShouldBe(expected: impact.Damage);
    }

    /// <summary>
    /// The camp-works public world passes guest validation, and its snapshot restores and re-captures byte for byte
    /// (a fixture codec check only).
    /// </summary>
    [Fact]
    public void CampWorks_PublicWorld_ValidatesAndRoundTrips()
    {
        FoundationSession session = Camp(mode: "camp-works");
        FoundationProtocol.ValidateWorld(body: session.ReadRunPublic().ShouldNotBeNull().world).ShouldBeTrue();
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = Camp(mode: "camp-works");
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        restored.FixtureMode.ShouldBe(expected: "camp-works");
        RunStash.StashQuantity(inventory: Phase07RecruitTests.Root(session: restored).Inventory, definitionId: "IT-01")
                .ShouldBe(expected: RunStash.StashQuantity(inventory: Phase07RecruitTests.Root(session: session)
                        .Inventory, definitionId: "IT-01"));
    }

    // West of every starting survivor and 13 u east of the camp stand-ins: the first survivor on the arrow's path.
    private const long Westmost = -27_000;
    private const string Named = "survivor-03";

    private static FoundationSession Camp(string mode)
    {
        return FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                read: Phase06LoadTests.Resource, fixture: mode);
    }

    private static FoundationSession Phase6(string mode)
    {
        return RunCombatFixture.Create(mode: mode, sessionId: "combat", playerId: "host", actorId: "actor",
                definitions: RunDefinitions.Default);
    }

    private static JsonElement Json(object value)
    {
        return JsonSerializer.SerializeToElement(value: value);
    }

    private static (string status, bool replayed, long revision) Trigger(FoundationSession session, object request,
            long sequence)
    {
        return Dispatch(session: session, request: Json(value: request), sequence: sequence);
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session,
            JsonElement request, long sequence)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, sequence), kind: "fixture-attack", request: request);
    }

    private static decimal Health(FoundationSession session, string id)
    {
        return Phase07RecruitTests.Root(session: session).Population.Survivors.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: id)).Health;
    }

    private static RunWorld.Defense MainBuilding(FoundationSession session)
    {
        return Phase07RecruitTests.Root(session: session).World.Defenses.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: RunCampSites.MainId));
    }

    private static RunProjectiles.Impact Hit(FoundationSession session, string id)
    {
        return Phase07RecruitTests.Root(session: session).Combat.Impacts.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.TargetId, y: id));
    }

    // Kills a survivor through production arrows from the ranged stand-in, one per bow interval.
    private static void Kill(FoundationSession session, string id)
    {
        Phase07RecruitTests.Place(session: session, id: id, position: Westmost);
        long interval = decimal.ToInt64(d: session.Definitions.Combat.Weapons["IT-07"].Interval);
        for (long sequence = 1; sequence <= 10 && Health(session: session, id: id) > 0; sequence++)
        {
            Trigger(session: session, request: new { Target = RunCombatFixture.CampRanged, Survivor = id },
                    sequence: sequence).status.ShouldBe(expected: "Accepted");
            session.Step(elapsedMilliseconds: interval);
        }

        session.Step(elapsedMilliseconds: 1000);
        Health(session: session, id: id).ShouldBe(expected: 0);
    }
}
