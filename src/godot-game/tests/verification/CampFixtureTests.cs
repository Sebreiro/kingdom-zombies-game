using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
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

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the DEBUG camp fixture family and its structure-attack trigger: the authored production camp with two
/// stationary hostile stand-ins, and one production hostile arrow per accepted trigger.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampFixtureTests
{
    /// <summary>The camp name starts the authored production camp with only the two kitted stand-ins added.</summary>
    [Fact]
    public void CampFixture_ResourceStart_SeedsAuthoredCampAndStandIns()
    {
        FoundationSession session = Camp(mode: "camp");
        session.FixtureMode.ShouldBe(expected: "camp");
        RunPublication root = Root(session: session);
        root.Camp.Territory.Portals.Length.ShouldBe(expected: 6);
        root.Camp.Territory.Portals.All(predicate: portal => portal.Active).ShouldBeTrue();
        root.World.SurvivorBarriers.Length.ShouldBe(expected: 6);
        Structures(root: root).Select(selector: row => row.State).ShouldAllBe(
                elementPredicate: state => state == SiteState.Unbuilt);
        Structures(root: root).Length.ShouldBe(expected: 16);
        RunSurvivor[] hostiles = [.. root.Population.Survivors.Where(predicate: row => row.Hostile)];
        hostiles.Select(selector: row => row.Id).ShouldBe(expected: _standIns, ignoreOrder: true);
        hostiles.Select(selector: row => row.PositionSubunitsExact).Distinct().Count().ShouldBe(expected: 1);
        foreach (RunSurvivor hostile in hostiles)
        {
            Point(root: root, id: hostile.Id).ShouldBe(expected: root.World.ActorContact(survivor: hostile));
        }

        Held(root: root, owner: RunCombatFixture.CampRanged, slot: "left-hand").ShouldBe(expected: ("IT-07", 1));
        Held(root: root, owner: RunCombatFixture.CampRanged, slot: "right-hand")
                .ShouldBe(expected: ("IT-02", root.Definitions.Items["IT-02"].MaxStack));
        Held(root: root, owner: RunCombatFixture.CampMelee, slot: "left-hand").ShouldBe(expected: ("IT-04", 1));
        root.Population.Survivors.Count(predicate: row => !row.Hostile).ShouldBe(expected: 6);
        root.Population.FindLease(bindingId: "local").ShouldNotBeNull().SurvivorId
                .ShouldBe(expected: SurvivorsMeleeTests.Owner);
        var ordinary = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host",
                actorId: "actor", secret: "camp", read: SurvivorsLoadTests.Resource);
        root.Inventory.Items.Where(predicate: item => !StandInItem(item: item))
                .ShouldBe(expected: ordinary.Inventory.Items);
        root.Inventory.Items.Count(predicate: StandInItem).ShouldBe(expected: 3);
    }

    /// <summary>A local trigger makes the ranged stand-in fire one real arrow that damages the named defense.</summary>
    [Fact]
    public void StructureAttack_RangedStandIn_DamagesDefenseThroughProductionArrow()
    {
        FoundationSession session = Camp(mode: "camp");
        RunDefinitions definitions = session.Definitions;
        decimal health = definitions.Camp.Structures.Tier(kind: StructureKind.Wall, tier: 1)
                .MaximumHealth;
        AddDefense(session: session, id: TargetWall, x: Site(sites: definitions.Camp.Sites.Walls,
                side: MapSide.Left, ordinal: 1), isWall: true, health: health);
        WarriorHaulTests.Explore(session: session);
        long revision = session.Snapshot.Revision;
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1)
                .ShouldBe(expected: ("Accepted", false, revision + 1));
        ProjectileArrow arrow = Root(session: session).Combat.Arrows.ShouldHaveSingleItem();
        arrow.SourceId.ShouldBe(expected: RunCombatFixture.CampRanged);
        arrow.Hostile.ShouldBeTrue();
        Arrows(session: session).ShouldBe(expected: 1);
        Held(root: Root(session: session), owner: RunCombatFixture.CampRanged, slot: "right-hand").quantity
                .ShouldBe(expected: definitions.Items["IT-02"].MaxStack - 1);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication after = Root(session: session);
        ProjectileImpact impact = after.Combat.Impacts.ShouldHaveSingleItem();
        impact.Kind.ShouldBe(expected: ProjectileKind.Defense);
        impact.TargetId.ShouldBe(expected: TargetWall);
        impact.ArrowId.ShouldBe(expected: arrow.Id);
        impact.Damage.ShouldBe(expected: definitions.Combat.Weapons["IT-07"].Damage);
        (health - Defense(root: after, id: TargetWall).Health).ShouldBe(expected: impact.Damage);
        Arrows(session: session).ShouldBe(expected: 0);
    }

    /// <summary>A Phase 6 fixture mode keeps the reserved Unavailable status and changes nothing.</summary>
    [Fact]
    public void StructureAttack_PhaseSixMode_ReturnsUnavailable()
    {
        FoundationSession session = RunCombatFixture.Create(mode: "bow", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        long revision = session.Snapshot.Revision;
        int ammo = Held(root: Root(session: session), owner: RunCombatFixture.Bowman, slot: "right-hand").quantity;
        Strike(session: session, attacker: RunCombatFixture.Bowman, target: "fixture.living-wall", sequence: 1)
                .ShouldBe(expected: ("Unavailable", false, revision));
        Root(session: session).Combat.Arrows.ShouldBeEmpty();
        Held(root: Root(session: session), owner: RunCombatFixture.Bowman, slot: "right-hand").quantity
                .ShouldBe(expected: ammo);
    }

    /// <summary>Each mode places both stand-ins at the content-derived x and facing that its witnesses need.</summary>
    [Theory]
    [InlineData("camp", -40_000L, 1)]
    [InlineData("camp-breach", 6_000L, -1)]
    [InlineData("camp-portal", 40_000L, -1)]
    public void CampFixture_EveryMode_PlacesStandInsAtDerivedPositions(string mode, long packaged, int facing)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        long expected = ExpectedX(mode: mode, definitions: definitions);
        expected.ShouldBe(expected: packaged);
        RunPublication root = Root(session: Camp(mode: mode));
        foreach (RunSurvivor standIn in StandIns(root: root))
        {
            standIn.PositionSubunitsExact.ShouldBe(expected: expected);
            standIn.Facing.ShouldBe(expected: facing);
        }

        long danger = definitions.Ranges.DangerUnits * RunWorld.SubunitsPerUnit;
        if (mode is "camp-breach")
        {
            WorldPoint contact = Point(root: root, id: RunCombatFixture.CampRanged);
            root.World.Safety(actor: contact).insideCamp.ShouldBeTrue();
            long stash = root.World.Anchors.Single(predicate: anchor =>
                    StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)).Contact.X;
            Math.Abs(value: expected - stash).ShouldBeLessThanOrEqualTo(expected: danger);
            Math.Abs(value: expected - RunPopulation.StartingPosition).ShouldBeGreaterThan(expected: danger);
            return;
        }

        MapSide side = mode is "camp" ? MapSide.Left : MapSide.Right;
        SiteMap sites = definitions.Camp.Sites;
        long tower = Site(sites: sites.Towers, side: side, ordinal: 1);
        long wall = Site(sites: sites.Walls, side: side, ordinal: 1);
        long clearing = sites.Clearings.Single(predicate: row => row.Side == side && row.Ordinal == 1).XSubunits;
        Math.Abs(value: expected - tower).ShouldBeLessThanOrEqualTo(
                expected: definitions.Camp.Guards.Profile(tier: 1).RangeSubunits);
        Math.Abs(value: expected - wall).ShouldBeGreaterThan(expected: danger);
        Math.Abs(value: expected - tower).ShouldBeGreaterThan(expected: danger);
        Math.Abs(value: expected - clearing).ShouldBeLessThanOrEqualTo(expected: danger);
        decimal reach = definitions.Combat.Arrow.Speed * definitions.Combat.Arrow.Lifetime;
        foreach (int ordinal in new[] { 1, 2 })
        {
            ((decimal)Math.Abs(value: expected - Site(sites: sites.Walls, side: side, ordinal: ordinal)))
                    .ShouldBeLessThanOrEqualTo(expected: reach);
            ((decimal)Math.Abs(value: expected - Site(sites: sites.Towers, side: side, ordinal: ordinal)))
                    .ShouldBeLessThanOrEqualTo(expected: reach);
        }

        Math.Abs(value: expected).ShouldBeGreaterThan(
                expected: definitions.Ranges.RefugeUnits * RunWorld.SubunitsPerUnit);
    }

    /// <summary>
    /// Only camp-portal destroys a portal, only left.portal.1; every wall and tower stays unbuilt. Nobody has seen a
    /// portal at the start. A camp survivor beside left.portal.1 makes this one public.
    /// </summary>
    [Fact]
    public void CampFixture_PortalMode_DestroysOnlyTheFirstLeftPortal()
    {
        foreach (string mode in _modes)
        {
            FoundationSession session = Camp(mode: mode);
            RunPublication root = Root(session: session);
            string[] inactive = mode is "camp-portal" ? ["left.portal.1"] : [];
            root.Camp.Territory.Portals.Length.ShouldBe(expected: 6);
            root.Camp.Territory.Portals.Where(predicate: portal => !portal.Active).Select(selector: portal => portal.Id)
                    .ShouldBe(expected: inactive);
            root.World.SurvivorBarriers.Length.ShouldBe(expected: 6 - inactive.Length);
            root.World.SurvivorBarriers.Select(selector: barrier => barrier.Id)
                    .ShouldBe(expected: root.Camp.Territory.Portals.Where(predicate: portal => portal.Active)
                            .Select(selector: portal => portal.Id), ignoreOrder: true);
            Portals(session: session).ShouldBeEmpty();
            CampOrderTests.Seed(session: session, edit: snapshot => CampSafetyTests.Move(root: snapshot,
                    id: "survivor-02", x: CampOrderTests.Relative(session: session, x: -98_000)));
            session.Step(elapsedMilliseconds: 0);
            Portals(session: session).ShouldBe(expected: [("left.portal.1", inactive.Length > 0)]);
            Structures(root: root).Length.ShouldBe(expected: 16);
            Structures(root: root).ShouldAllBe(elementPredicate: row => row.State == SiteState.Unbuilt);
        }
    }

    /// <summary>Steps through daylight, nightfall and the next dawn leave both stand-ins where they stood.</summary>
    [Theory]
    [InlineData("camp")]
    [InlineData("camp-breach")]
    [InlineData("camp-portal")]
    public void CampFixture_LongSteps_StandInsStayStationary(string mode)
    {
        FoundationSession session = Camp(mode: mode);
        (string id, decimal x, int facing, WorldPoint contact)[] before = Stations(root: Root(session: session));
        foreach (long step in new long[] { 1000, 1000, 1000, 1000, 1000, 180_000, 180_000, 180_000, 180_000, 180_000 })
        {
            session.Step(elapsedMilliseconds: step);
        }

        RunPublication root = Root(session: session);
        root.ElapsedMilliseconds.ShouldBe(expected: 905_000);
        Stations(root: root).ShouldBe(expected: before);
        foreach (RunSurvivor standIn in StandIns(root: root))
        {
            standIn.Health.ShouldBeGreaterThan(expected: 0);
            Point(root: root, id: standIn.Id).ShouldBe(expected: root.World.ActorContact(survivor: standIn));
        }
    }

    /// <summary>Stand-ins never appear among ordinary survivors, successors, people rows or the population.</summary>
    [Theory]
    [InlineData("camp")]
    [InlineData("camp-breach")]
    [InlineData("camp-portal")]
    public void CampFixture_StandIns_StayOutsideOrdinaryCounts(string mode)
    {
        FoundationSession session = Camp(mode: mode);
        RunPublication root = Root(session: session);
        string[] ids =
        [
            .. root.Population.Ordinary().Select(selector: row => row.Id),
            .. root.Population.Candidates().Select(selector: row => row.Id),
            .. RunCampPeople.Rows(root: root).Select(selector: row => row.SurvivorId),
        ];
        ids.ShouldNotBeEmpty();
        ids.ShouldNotContain(elementPredicate: id => FixtureId(id: id));
        int ordinary = root.Population.Survivors.Count(predicate: row => !row.Hostile);
        ordinary.ShouldBe(expected: 6);
        RunCampPeople.Counts(root: root).Population.ShouldBe(expected: ordinary);
        session.ReadRunPublic().ShouldNotBeNull();
    }

    /// <summary>The codec restores every camp mode with an arrow in flight and re-captures it byte for byte.</summary>
    [Theory]
    [InlineData("camp")]
    [InlineData("camp-breach")]
    [InlineData("camp-portal")]
    public void CampFixture_SnapshotRoundTrip_RestoresByteIdentical(string mode)
    {
        FoundationSession session = Camp(mode: mode);
        Shoot(session: session);
        byte[] data = session.CaptureRunSnapshot();
        RunPublication source = Root(session: session);
        FoundationSession restored = Camp(mode: mode);
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        restored.FixtureMode.ShouldBe(expected: mode);
        RunPublication root = Root(session: restored);
        Stations(root: root).ShouldBe(expected: Stations(root: source));
        root.Camp.Territory.Portals.Select(selector: portal => (portal.Id, portal.Active))
                .ShouldBe(expected: source.Camp.Territory.Portals.Select(selector: portal =>
                        (portal.Id, portal.Active)));
        ProjectileArrow arrow = root.Combat.Arrows.ShouldHaveSingleItem();
        arrow.ShouldBe(expected: source.Combat.Arrows.Single());
        arrow.SourceId.ShouldBe(expected: RunCombatFixture.CampRanged);
    }

    /// <summary>
    /// The guest wire accepts every camp mode's public world at start and with an arrow in flight over explored ground.
    /// </summary>
    [Theory]
    [InlineData("camp")]
    [InlineData("camp-breach")]
    [InlineData("camp-portal")]
    public void CampFixture_PublicWorld_PassesGuestValidation(string mode)
    {
        FoundationSession session = Camp(mode: mode);
        JsonElement start = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: start).ShouldBeTrue();
        start.GetProperty(propertyName: "Actors").EnumerateArray()
                .Select(selector: row => row.GetProperty(propertyName: "Id").GetString())
                .Where(predicate: id => FixtureId(id: id))
                .ShouldBe(expected: _standIns, ignoreOrder: true);
        WarriorHaulTests.Explore(session: session);
        Shoot(session: session);
        JsonElement flight = session.ReadRunPublic().ShouldNotBeNull().world;
        flight.GetProperty(propertyName: "Arrows").GetArrayLength().ShouldBe(expected: 1);
        FoundationProtocol.ValidateWorld(body: flight).ShouldBeTrue();
    }

    /// <summary>Ordinary startup carries no fixture state, and lookalike camp names are rejected.</summary>
    [Fact]
    public void CampFixture_OrdinaryStart_HasNoFixtureState()
    {
        var ordinary = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                secret: "camp", read: SurvivorsLoadTests.Resource);
        ordinary.FixtureMode.ShouldBeNull();
        RunPublication root = Root(session: ordinary);
        root.Population.Survivors.ShouldNotContain(elementPredicate: row => row.Hostile);
        root.World.Hostiles.ShouldBeEmpty();
        root.World.Defenses.Select(selector: row => row.Id).ShouldBe(expected: [RunCampSites.MainId]);
        string[] ids =
        [
            .. root.Population.Survivors.Select(selector: row => row.Id),
            .. root.World.Defenses.Select(selector: row => row.Id),
            .. root.World.Blockers.Select(selector: row => row.Id),
            .. root.World.Hostiles.Select(selector: row => row.Id),
            .. root.World.Anchors.Select(selector: row => row.Id),
            .. root.World.SurvivorBarriers.Select(selector: row => row.Id),
        ];
        ids.ShouldNotContain(elementPredicate: id => FixtureId(id: id));
        foreach (string mode in new[] { "Camp", "camp-x", "camp-portals" })
        {
            Should.Throw<InvalidDataException>(actual: () => RunCombatFixture.Create(mode: mode, sessionId: "camp",
                    playerId: "host", actorId: "actor", definitions: RunDefinitions.Default))
                    .Message.ShouldBe(expected: "FIXTURE_MODE");
        }
    }

    /// <summary>Every malformed request shape is InvalidAction with no revision, arrow or ammunition change.</summary>
    [Theory]
    [InlineData("""[]""")]
    [InlineData("""{}""")]
    [InlineData("""{"Target":"@W"}""")]
    [InlineData("""{"Attacker":"@R"}""")]
    [InlineData("""{"Attacker":7,"Target":"@W"}""")]
    [InlineData("""{"Attacker":"@R","Target":null}""")]
    [InlineData("""{"Attacker":"@R","Target":"@W","Target":"@W"}""")]
    [InlineData("""{"attacker":"@R","target":"@W"}""")]
    [InlineData("""{"Attacker":" ","Target":"@W"}""")]
    [InlineData("""{"Attacker":"@L","Target":"@W"}""")]
    public void StructureAttack_MalformedRequest_RejectsWithoutChange(string text)
    {
        FoundationSession session = Armed();
        string json = text.Replace(oldValue: "@L", newValue: new string(c: 'a', count: 129),
                comparisonType: StringComparison.Ordinal)
                .Replace(oldValue: "@R", newValue: RunCombatFixture.CampRanged,
                        comparisonType: StringComparison.Ordinal)
                .Replace(oldValue: "@W", newValue: TargetWall, comparisonType: StringComparison.Ordinal);
        using var document = JsonDocument.Parse(json: json);
        Unchanged(session: session, act: () => Dispatch(session: session, request: document.RootElement,
                sequence: 1));
    }

    /// <summary>The automation envelope's action, sequence and nonce members are ignored.</summary>
    [Fact]
    public void StructureAttack_AutomationEnvelope_IgnoresExtraMembers()
    {
        FoundationSession session = Armed();
        long revision = session.Snapshot.Revision;
        JsonElement request = JsonSerializer.SerializeToElement(value: new Dictionary<string, object>(
                comparer: StringComparer.Ordinal)
        {
            ["action"] = "fixture-structure-attack",
            ["sequence"] = 1,
            ["nonce"] = "fixture-nonce-1",
            ["Attacker"] = RunCombatFixture.CampRanged,
            ["Target"] = TargetWall,
        });
        Dispatch(session: session, request: request, sequence: 1).ShouldBe(expected: ("Accepted", false,
                revision + 1));
        Root(session: session).Combat.Arrows.ShouldHaveSingleItem().SourceId
                .ShouldBe(expected: RunCombatFixture.CampRanged);
    }

    /// <summary>Unarmed, ordinary or lookalike attackers and unbuilt, broken, anchor or unknown targets fail.</summary>
    [Theory]
    [InlineData(RunCombatFixture.CampMelee, TargetWall)]
    [InlineData("survivor-02", TargetWall)]
    [InlineData(Lookalike, TargetWall)]
    [InlineData(RunCombatFixture.CampRanged, "left.wall.1")]
    [InlineData(RunCombatFixture.CampRanged, BrokenWall)]
    [InlineData(RunCombatFixture.CampRanged, RunWorld.StashId)]
    [InlineData(RunCombatFixture.CampRanged, "fixture.camp.unknown")]
    public void StructureAttack_IneligibleAttackerOrTarget_RejectsWithoutChange(string attacker, string target)
    {
        FoundationSession session = Armed();
        AddDefense(session: session, id: BrokenWall, x: -30_000, isWall: true, health: 0, living: false);
        string named = attacker is Lookalike ? _cyrillicRanged : attacker;
        StringComparer.Ordinal.Equals(x: _cyrillicRanged, y: RunCombatFixture.CampRanged).ShouldBeFalse();
        _cyrillicRanged.Length.ShouldBe(expected: RunCombatFixture.CampRanged.Length);
        Unchanged(session: session, act: () => Strike(session: session, attacker: named, target: target,
                sequence: 1));
    }

    /// <summary>Ordinary, guest, stale and Phase 6 requests stop at the access guards without a change.</summary>
    [Fact]
    public void StructureAttack_AccessGuards_RejectBeforeReadingRequest()
    {
        FoundationSession ordinary = SurvivorsMeleeTests.Start();
        long revision = ordinary.Snapshot.Revision;
        Strike(session: ordinary, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1)
                .ShouldBe(expected: ("AccessLost", false, revision));
        FoundationSession session = Armed();
        revision = session.Snapshot.Revision;
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Attacker = RunCombatFixture.CampRanged,
            Target = TargetWall,
        });
        var guest = new ItemActionController(sessionId: session.Snapshot.SessionId, bindingId: "guest-2",
                generation: 1);
        CampCombatFixture.TriggerStructure(session: session, root: Root(session: session), controller: guest,
                sequence: 1, request: request).ShouldBe(expected: ("AccessLost", false));
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 0)
                .ShouldBe(expected: ("StaleRequest", false, revision));
        session.Snapshot.Revision.ShouldBe(expected: revision);
        Root(session: session).Combat.Arrows.ShouldBeEmpty();
        FoundationSession field = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        long fieldRevision = field.Snapshot.Revision;
        Strike(session: field, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1)
                .ShouldBe(expected: ("Unavailable", false, fieldRevision));
    }

    /// <summary>Two concurrent dispatches with one key launch one arrow and replay one result.</summary>
    [Fact]
    public async Task StructureAttack_DuplicateDispatch_ResolvesOnce()
    {
        FoundationSession session = Armed();
        long revision = session.Snapshot.Revision;
        Task<(string status, bool replayed, long revision)> first = Task.Run(function: () => Strike(
                session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1));
        Task<(string status, bool replayed, long revision)> second = Task.Run(function: () => Strike(
                session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1));
        (string status, bool replayed, long revision)[] results = await Task.WhenAll(first, second);
        results.All(predicate: reply => reply.status is "Accepted").ShouldBeTrue();
        results.Count(predicate: reply => reply.replayed).ShouldBe(expected: 1);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Root(session: session).Combat.Arrows.Length.ShouldBe(expected: 1);
        Ammo(session: session).ShouldBe(expected: session.Definitions.Items["IT-02"].MaxStack - 1);
    }

    /// <summary>A shot inside the bow interval is the production Cooldown; after it the next one is accepted.</summary>
    [Fact]
    public void StructureAttack_RepeatedShots_FollowProductionCooldown()
    {
        FoundationSession session = Armed();
        int stack = session.Definitions.Items["IT-02"].MaxStack;
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1).status
                .ShouldBe(expected: "Accepted");
        long arrow = Root(session: session).Combat.LastArrowId;
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 2).status
                .ShouldBe(expected: "Cooldown");
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrow);
        Root(session: session).Combat.Arrows.Length.ShouldBe(expected: 1);
        Ammo(session: session).ShouldBe(expected: stack - 1);
        session.Step(elapsedMilliseconds: decimal.ToInt64(
                d: session.Definitions.Combat.Weapons["IT-07"].Interval));
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 3).status
                .ShouldBe(expected: "Accepted");
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrow + 1);
        Ammo(session: session).ShouldBe(expected: stack - 2);
    }

    /// <summary>A tower impact joined with its launched arrow names the ranged stand-in as the attacker.</summary>
    [Fact]
    public void StructureAttack_TowerTarget_RecordsAttackerImpact()
    {
        FoundationSession session = Camp(mode: "camp-breach");
        RunDefinitions definitions = session.Definitions;
        decimal health = definitions.Camp.Structures.Tier(kind: StructureKind.Tower, tier: 1)
                .MaximumHealth;
        AddDefense(session: session, id: TargetTower, x: Site(sites: definitions.Camp.Sites.Towers,
                side: MapSide.Right, ordinal: 1), isWall: false, health: health);
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetTower, sequence: 1).status
                .ShouldBe(expected: "Accepted");
        ImmutableArray<ProjectileArrow> launched = Root(session: session).Combat.Arrows;
        launched.ShouldHaveSingleItem().SourceId.ShouldBe(expected: RunCombatFixture.CampRanged);
        session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Arrows").EnumerateArray()
                .Single().GetProperty(propertyName: "Id").GetInt64().ShouldBe(expected: launched[0].Id);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication after = Root(session: session);
        ProjectileImpact impact = after.Combat.Impacts.Single(predicate: row =>
                row.Kind == ProjectileKind.Defense
                        && StringComparer.Ordinal.Equals(x: row.TargetId, y: TargetTower));
        impact.ArrowId.ShouldBe(expected: launched[0].Id);
        launched.Single(predicate: row => row.Id == impact.ArrowId).SourceId
                .ShouldBe(expected: RunCombatFixture.CampRanged);
        (health - Defense(root: after, id: TargetTower).Health)
                .ShouldBe(expected: definitions.Combat.Weapons["IT-07"].Damage);
    }

    private const string TargetWall = "fixture.camp.target-wall";
    private const string TargetTower = "fixture.camp.target-tower";
    private const string BrokenWall = "fixture.camp.broken-wall";
    private const string FixturePrefix = "fixture.";

    // The theory names the lookalike case in ASCII so test display names stay ASCII; the request uses the ranged
    // stand-in's ID spelled with a Cyrillic a (U+0430), built in _cyrillicRanged.
    private const string Lookalike = "lookalike-ranged";

    private static readonly string[] _modes = ["camp", "camp-breach", "camp-portal"];

    private static readonly string _cyrillicRanged = "fixture.camp."
            + "ranged".Replace(oldChar: 'a', newChar: (char)0x0430);

    private static readonly string[] _standIns = [RunCombatFixture.CampMelee, RunCombatFixture.CampRanged];

    /// <summary>Gets the public portals, each with whether it has a time of destruction.</summary>
    private static (string? id, bool destroyed)[] Portals(FoundationSession session)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Portals").EnumerateArray()
                .Select(selector: row => (row.GetProperty(propertyName: "Id").GetString(),
                        row.GetProperty(propertyName: "DestroyedAt").ValueKind is JsonValueKind.Number))];
    }

    private static FoundationSession Camp(string mode)
    {
        return FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                secret: "camp", read: SurvivorsLoadTests.Resource, fixture: mode);
    }

    private static long ExpectedX(string mode, RunDefinitions definitions)
    {
        if (mode is "camp-breach")
        {
            return RunWorld.Foundation.MainBuilding.X + definitions.Ranges.RefugeUnits * RunWorld.SubunitsPerUnit / 2;
        }

        long inside = definitions.Camp.Guards.Profile(tier: 1).RangeSubunits - RunWorld.SubunitsPerUnit;
        return mode is "camp"
                ? Site(sites: definitions.Camp.Sites.Towers, side: MapSide.Left, ordinal: 1) - inside
                : Site(sites: definitions.Camp.Sites.Towers, side: MapSide.Right, ordinal: 1) + inside;
    }

    private static RunSurvivor[] StandIns(RunPublication root)
    {
        RunSurvivor[] rows = [.. root.Population.Survivors.Where(predicate: row => row.Hostile)
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)];
        rows.Select(selector: row => row.Id).ShouldBe(expected: _standIns);
        return rows;
    }

    private static (string id, decimal x, int facing, WorldPoint contact)[] Stations(
            RunPublication root)
    {
        return [.. StandIns(root: root).Select(selector: row =>
                (row.Id, row.PositionSubunitsExact, row.Facing, Point(root: root, id: row.Id)))];
    }

    private static void Shoot(FoundationSession session)
    {
        RunSurvivor ranged = SurvivorsMeleeTests.Survivor(session: session, id: RunCombatFixture.CampRanged);
        long x = decimal.ToInt64(d: ranged.PositionSubunitsExact);
        long away = x > RunPopulation.StartingPosition ? 40_000 : -40_000;
        AddDefense(session: session, id: TargetWall, x: x + away, isWall: true,
                health: session.Definitions.Camp.Structures.Tier(kind: StructureKind.Wall, tier: 1)
                        .MaximumHealth);
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1).status
                .ShouldBe(expected: "Accepted");
    }

    private static FoundationSession Armed()
    {
        FoundationSession session = Camp(mode: "camp");
        RunDefinitions definitions = session.Definitions;
        AddDefense(session: session, id: TargetWall, x: Site(sites: definitions.Camp.Sites.Walls,
                side: MapSide.Left, ordinal: 1), isWall: true,
                health: definitions.Camp.Structures.Tier(kind: StructureKind.Wall, tier: 1)
                        .MaximumHealth);
        return session;
    }

    private static void Unchanged(FoundationSession session,
            Func<(string status, bool replayed, long revision)> act)
    {
        long revision = session.Snapshot.Revision;
        int ammo = Ammo(session: session);
        act().ShouldBe(expected: ("InvalidAction", false, revision));
        session.Snapshot.Revision.ShouldBe(expected: revision);
        Root(session: session).Combat.Arrows.ShouldBeEmpty();
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: 0);
        Ammo(session: session).ShouldBe(expected: ammo);
        ammo.ShouldBe(expected: session.Definitions.Items["IT-02"].MaxStack);
    }

    private static int Ammo(FoundationSession session)
    {
        return Held(root: Root(session: session), owner: RunCombatFixture.CampRanged, slot: "right-hand").quantity;
    }

    private static RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    private static void AddDefense(FoundationSession session, string id, long x, bool isWall, decimal health,
            bool living = true)
    {
        RunWorld world = Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(
                item: new WorldDefense(id: id, contact: new WorldPoint(x: x, y: 0), completed: true,
                        living: living, isWall: isWall, health: health)))).ShouldBeTrue();
    }

    private static (string status, bool replayed, long revision) Strike(FoundationSession session, string attacker,
            string target, long sequence)
    {
        return Dispatch(session: session, request: JsonSerializer.SerializeToElement(
                value: new { Attacker = attacker, Target = target }), sequence: sequence);
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session,
            JsonElement request, long sequence)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, sequence), kind: "fixture-structure-attack", request: request);
    }

    private static long Site(ImmutableArray<StructureSite> sites, MapSide side,
            int ordinal)
    {
        return sites.Single(predicate: site => site.Side == side && site.Ordinal == ordinal).XSubunits;
    }

    private static ImmutableArray<CampSiteRow> Structures(RunPublication root)
    {
        return [.. CampSiteRecords.Rows(root: root).Where(predicate: row =>
                row.Kind is SiteKind.Wall or SiteKind.Tower)];
    }

    private static WorldPoint Point(RunPublication root, string id)
    {
        return root.World.Hostiles.Single(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: id)).Contact;
    }

    private static WorldDefense Defense(RunPublication root, string id)
    {
        return root.World.Defenses.Single(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }

    private static (string? id, int quantity) Held(RunPublication root, string owner, string slot)
    {
        InventoryItem? item = root.Inventory.Equipped(survivorId: owner, slot: slot);
        return (item?.DefinitionId, item?.Quantity ?? 0);
    }

    private static bool StandInItem(InventoryItem item)
    {
        return item.Location is Equipment equipment
                && _standIns.Contains(value: equipment.SurvivorId, comparer: StringComparer.Ordinal);
    }

    private static bool FixtureId(string? id)
    {
        return id is not null && id.StartsWith(value: FixturePrefix, comparisonType: StringComparison.Ordinal);
    }

    private static int Arrows(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Arrows").GetArrayLength();
    }
}
