using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a warrior defends its side before it carries loot (specification 7.3): while a living zombie attacks its
/// side on explored ground it starts no trip, and a trip without cargo ends. The main building stands at 0, and
/// positions are world positions in subunits. The warrior of the left side is an archer at the edge of the refuge.
/// </summary>
[Trait("Tier", "1")]
public sealed class WarriorHaulTests
{
    /// <summary>
    /// A warrior at its post stays there only for a living zombie in Attack on explored ground of its own side. A
    /// zombie on the other side, on unexplored ground, dead or on its way home does not count, and neither does a wave
    /// that waits at a portal: the warriors must not tell the player of it. While the other side is attacked, a zombie
    /// on the own side goes home.
    /// </summary>
    [Theory]
    [InlineData("attack", false)]
    [InlineData("nobody", true)]
    [InlineData("other side", true)]
    [InlineData("unexplored", true)]
    [InlineData("dead", true)]
    [InlineData("retreat", true)]
    [InlineData("no record", true)]
    [InlineData("waiting wave", true)]
    public void Post_OnlyAnAttackOnTheOwnSide_StopsTheTrip(string kind, bool hauls)
    {
        FoundationSession session = Posted();
        Explore(session: session, from: Same(left: kind, right: "unexplored") ? -60_000 : -120_000);
        switch (kind)
        {
            case "nobody":
                break;
            case "no record":
                CampSafetyTests.Threat(session: session, id: "hostile-1", x: Far);
                break;
            case "waiting wave":
                Await(session: session);
                break;
            case "other side":
                Send(session: session, id: Attacker(session: session, x: Far), home: true);
                _ = Attacker(session: session, x: -Far);
                break;
            default:
                string id = Attacker(session: session, x: Far);
                if (Same(left: kind, right: "dead"))
                {
                    Kill(session: session, id: id);
                }

                Send(session: session, id: id, home: Same(left: kind, right: "retreat"));
                break;
        }

        CampHuntTests.Stepped(session: session);
        Kind(session: session).ShouldBe(expected: hauls ? CampActivityKind.Hauling : CampActivityKind.Guarding);
        CampHuntTests.Reservations(session: session).Length.ShouldBe(expected: hauls ? 2 : 0);
        if (!hauls)
        {
            Kinds(session: session, steps: 10).ShouldBe(expected: [CampActivityKind.Guarding]);
            CampSafetyTests.Position(session: session, id: Left).ShouldBe(expected: CampRolesTests.LeftRefuge);
        }
    }

    /// <summary>With an attack on the left side the warrior of the left side stays, and the other one hauls.</summary>
    [Fact]
    public void Post_AttackOnOneSide_LeavesTheOtherSideFree()
    {
        FoundationSession session = Posted();
        Archer(session: session, id: Right, x: CampRolesTests.RightRefuge);
        Explore(session: session);
        _ = Attacker(session: session, x: Far);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Root(session: session).Campaign.Warriors.Select(selector: row => (row.SurvivorId, row.Side))
                .ShouldBe(expected: [(Left, SiteSide.Left), (Right, SiteSide.Right)]);
        Kind(session: session).ShouldBe(expected: CampActivityKind.Guarding);
        Kind(session: session, id: Right).ShouldBe(expected: CampActivityKind.Hauling);
        CampHuntTests.Reservations(session: session).ShouldAllBe(elementPredicate: row => Same(left: row.survivor,
                right: Right));
    }

    /// <summary>
    /// A trip without cargo ends in the first step with an attack, also right beside the pile. It leaves no reservation
    /// and no picked item, and the warrior walks back to its post and stays there.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    public void Trip_WithoutCargo_EndsAndTheWarriorGoesBack(int steps)
    {
        FoundationSession session = Posted();
        Explore(session: session);
        (long id, int quantity)[] pile = CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile);
        for (int step = 0; step < steps; step++)
        {
            CampHuntTests.Stepped(session: session);
        }

        CampActivity trip = CampHuntTests.Activity(session: session, survivorId: Left);
        (trip.Kind, trip.Stage).ShouldBe(expected: (CampActivityKind.Hauling, 0));
        CampHuntTests.Reservations(session: session).ShouldNotBeEmpty();
        _ = Attacker(session: session, x: Far);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        Kinds(session: session, steps: 16).Where(predicate: kind => kind != CampActivityKind.Idle)
                .ShouldBe(expected: [CampActivityKind.Guarding]);
        CampSafetyTests.Position(session: session, id: Left).ShouldBeLessThanOrEqualTo(
                expected: CampRolesTests.LeftRefuge + 3000);
        CampSafetyTests.Intent(session: session, id: Left).ShouldBe(expected: 0);
        CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile).ShouldBe(expected: pile);
    }

    /// <summary>
    /// A warrior with cargo brings it to the stash, also when its trip still had a reservation. It takes nothing more,
    /// and then it goes to its post.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Trip_WithCargo_EndsAtTheStash(int stage)
    {
        FoundationSession session = Posted();
        Explore(session: session);
        CampReservesTests.Place(session: session, survivorId: Left, x: 29_000);
        long meat = CampReservesTests.Carry(session: session, survivorId: Left, definitionId: CampHaulTests.Meat,
                quantity: 3);
        (long id, int quantity)[] pile = CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile);
        CampHuntTests.Record(session: session, survivorId: Left, kind: CampActivityKind.Hauling,
                target: stage == 0 ? CampHaulTests.TestPile : RunWorld.StashId, stage: stage, cargo: [meat],
                reserved: stage == 0 ? [pile[0]] : []);
        _ = Attacker(session: session, x: Far);
        int stored = CampHaulTests.Stored(session: session, definitionId: CampHaulTests.Meat);
        CampHuntTests.Stepped(session: session);
        CampActivity trip = CampHuntTests.Activity(session: session, survivorId: Left);
        (trip.Kind, trip.Stage, trip.TargetId).ShouldBe(expected: (CampActivityKind.Hauling, 1, RunWorld.StashId));
        trip.Cargo.ShouldBe(expected: [meat]);
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        Kinds(session: session, steps: 20).Where(predicate: kind => kind != CampActivityKind.Idle)
                .ShouldBe(expected: [CampActivityKind.Hauling, CampActivityKind.Guarding]);
        CampHaulTests.Stored(session: session, definitionId: CampHaulTests.Meat).ShouldBe(expected: stored + 3);
        CampHuntTests.Activity(session: session, survivorId: Left).Cargo.ShouldBeEmpty();
        CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile).ShouldBe(expected: pile);
    }

    /// <summary>
    /// A warrior that already stands at its post with cargo keeps it while its side is attacked. So a stash that takes
    /// nothing cannot send it to and fro. Without an attack it brings the cargo to the stash.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Post_WithCargo_KeepsItUntilTheAttackIsOver(bool attacked)
    {
        FoundationSession session = Posted();
        Explore(session: session);
        long meat = CampReservesTests.Carry(session: session, survivorId: Left, definitionId: CampHaulTests.Meat,
                quantity: 3);
        CampHuntTests.Record(session: session, survivorId: Left, kind: CampActivityKind.Guarding, target: null,
                cargo: [meat]);
        if (attacked)
        {
            _ = Attacker(session: session, x: Far);
        }

        CampHuntTests.Stepped(session: session);
        CampActivity activity = CampHuntTests.Activity(session: session, survivorId: Left);
        activity.Cargo.ShouldBe(expected: [meat]);
        (activity.Kind, activity.TargetId).ShouldBe(expected: attacked ? (CampActivityKind.Guarding, null)
                : (CampActivityKind.Hauling, RunWorld.StashId));
    }

    /// <summary>
    /// People of the other roles do the same with an attack as with the same zombie on its way home: they go on with
    /// their trip up to the stash and go out again.
    /// </summary>
    [Theory]
    [InlineData("unassigned")]
    [InlineData("gatherer")]
    [InlineData("hunter")]
    public void Trip_OfACivilian_GoesOn(string role)
    {
        List<CampActivityKind> kinds = Civilian(role: role, attacked: true);
        kinds.ShouldContain(expected: CampActivityKind.Hauling);
        kinds.ShouldBe(expected: Civilian(role: role, attacked: false));
    }

    /// <summary>
    /// A zombie that comes over the edge of the explored ground turns the warrior round once. The ground stays
    /// explored, so the warrior does not leave again before the fight.
    /// </summary>
    [Fact]
    public void Edge_ZombieThatWalksIn_TurnsTheWarriorOnce()
    {
        FoundationSession session = Posted();
        Explore(session: session, from: -60_000);
        (long id, int quantity)[] pile = CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile);
        _ = Attacker(session: session, x: -61_500);
        CampActivityKind[] expected = [CampActivityKind.Hauling, CampActivityKind.Idle, CampActivityKind.Guarding,
            CampActivityKind.Defending];
        Kinds(session: session, steps: 60, last: CampActivityKind.Defending).ShouldBe(expected: expected);
        CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile).ShouldBe(expected: pile);
    }

    /// <summary>When the last attacker is dead, the warrior hauls again. The records of the dead still exist.</summary>
    [Fact]
    public void Attack_LastZombieDies_HaulingStartsAgain()
    {
        FoundationSession session = Posted();
        Explore(session: session);
        string[] ids = [Attacker(session: session, x: Far), Attacker(session: session, x: Far - 5000)];
        CampHuntTests.Stepped(session: session);
        Kill(session: session, id: ids[0]);
        CampHuntTests.Stepped(session: session);
        Kind(session: session).ShouldBe(expected: CampActivityKind.Guarding);
        Kill(session: session, id: ids[1], sequence: 2);
        CampHuntTests.Stepped(session: session);
        Kind(session: session).ShouldBe(expected: CampActivityKind.Hauling);
        CampHuntTests.Root(session: session).Campaign.Zombies.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A run that is saved during a trip while the attack begins goes on after the restore exactly like the run that
    /// was not saved: the trip ends in the same step, and every later save is the same.
    /// </summary>
    [Fact]
    public void Restore_WithATripAndAnAttack_GoesOnTheSame()
    {
        FoundationSession session = Posted();
        Explore(session: session);
        CampHuntTests.Stepped(session: session);
        _ = Attacker(session: session, x: Far);
        byte[] saved = session.CaptureRunSnapshot();
        FoundationSession restored = CampHuntTests.Hunting();
        restored.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        Kind(session: restored).ShouldBe(expected: CampActivityKind.Hauling);
        for (int step = 0; step < 12; step++)
        {
            restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
            CampHuntTests.Stepped(session: session);
            CampHuntTests.Stepped(session: restored);
        }

        Kind(session: restored).ShouldBe(expected: CampActivityKind.Guarding);
    }

    /// <summary>
    /// The side of an attack ends at the main building. A zombie exactly there attacks both sides. The first and the
    /// last subunit of the explored ground count. A run without a campaign is never attacked.
    /// </summary>
    [Theory]
    [InlineData(-1, true, false)]
    [InlineData(0, true, true)]
    [InlineData(1, false, true)]
    [InlineData(-40_000, true, false)]
    [InlineData(-40_001, false, false)]
    [InlineData(40_000, false, true)]
    [InlineData(40_001, false, false)]
    public void Attack_Borders_AreInclusive(int x, bool left, bool right)
    {
        FoundationSession session = Camp();
        _ = Attacker(session: session, x: x);
        Explore(session: session, from: -40_000, to: 40_000);
        RunPublication root = CampHuntTests.Root(session: session);
        CampBundle bundle = RunCampPolicy.Of(root: root);
        SideAttacks.Of(campaign: root.Campaign, candidate: bundle).ShouldBe(expected: (left, right));
        SideAttacks.Of(campaign: null, candidate: bundle).ShouldBe(expected: (false, false));
        SideAttacks.Of(campaign: RunCampaign.Empty, candidate: bundle).ShouldBe(expected: (false, false));
    }

    /// <summary>Makes one span of the ground explored.</summary>
    internal static void Explore(FoundationSession session, int from = -120_000, int to = 120_000)
    {
        CampSafetyTests.Seed(session: session, edit: root => CampaignRootTests.Section(root: root)["Explored"] =
                new JsonArray(items: [new JsonObject { ["From"] = from, ["To"] = to }]));
    }

    /// <summary>Adds a weak shambler that attacks, and gives its ID.</summary>
    internal static string Attacker(FoundationSession session, int x)
    {
        return ZombieArchetypeTests.Zombie(session: session, archetype: "shambler", x: x, health: 1);
    }

    /// <summary>Sends the zombie to the first left portal, or leaves it as it is.</summary>
    internal static void Send(FoundationSession session, string id, bool home)
    {
        if (home)
        {
            CampSafetyTests.Seed(session: session, edit: root =>
            {
                JsonNode record = CampaignRootTests.Rows(root: root, name: "Zombies").Single(predicate: row => Same(
                        left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id))
                        .ShouldNotBeNull();
                record["Mode"] = (int)ZombieMode.Retreat;
                record["DestinationId"] = "left.portal.1";
            });
        }
    }

    private const string Left = CampSafetyTests.Worker;
    private const string Right = "survivor-03";

    /// <summary>A place on the left side that a zombie needs about a minute to leave for the camp.</summary>
    private const int Far = -100_000;

    /// <summary>Starts a camp with a pile of money 30 u right of the main building and everybody far away.</summary>
    private static FoundationSession Camp()
    {
        FoundationSession session = CampHuntTests.Hunting();
        CampHuntTests.Park(session: session, keep: [Left]);
        _ = CampHaulTests.Pile(session: session, pileId: CampHaulTests.TestPile, x: 30_000, items:
                [(CampHaulTests.Money, 25), (CampHaulTests.Boots, 1)]);
        return session;
    }

    /// <summary>Starts the camp with an archer that guards the left post.</summary>
    private static FoundationSession Posted()
    {
        FoundationSession session = Camp();
        Archer(session: session, id: Left, x: CampRolesTests.LeftRefuge);
        return session;
    }

    /// <summary>
    /// Lists what a survivor of the role does in 25 s with a zombie on the left side that attacks or goes home.
    /// </summary>
    private static List<CampActivityKind> Civilian(string role, bool attacked)
    {
        FoundationSession session = Camp();
        if (Same(left: role, right: "hunter"))
        {
            _ = CampHuntTests.Hunter(session: session, survivorId: Left, x: CampRolesTests.LeftRefuge);
        }
        else
        {
            CampHaulTests.Hauler(session: session, survivorId: Left, x: CampRolesTests.LeftRefuge, role: role);
        }

        Explore(session: session);
        long money = CampHuntTests.Pile(session: session, pileId: CampHaulTests.TestPile)[0].id;
        CampHuntTests.Record(session: session, survivorId: Left, kind: CampActivityKind.Hauling,
                target: CampHaulTests.TestPile, reserved: [(money, 25)]);
        Send(session: session, id: Attacker(session: session, x: Far), home: !attacked);
        return Kinds(session: session, steps: 25);
    }

    /// <summary>
    /// Makes a guard with a bow, half of its arrow reserve and food, so it wants nothing from the stash.
    /// </summary>
    private static void Archer(FoundationSession session, string id, long x)
    {
        CampHaulTests.Hauler(session: session, survivorId: id, x: x, role: "warrior-archer");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: id);
        _ = SurvivorsMeleeTests.Equip(session: session, id: CampHaulTests.Arrow, slot: "right-hand", owner: id,
                quantity: 30);
        _ = CampReservesTests.Carry(session: session, survivorId: id, definitionId: CampReservesTests.Berries,
                quantity: 3);
        CampHuntTests.Record(session: session, survivorId: id, kind: CampActivityKind.Guarding, target: null);
    }

    /// <summary>Lets the player kill the zombie with one blow and go back to the camp.</summary>
    private static void Kill(FoundationSession session, string id, long sequence = 1)
    {
        decimal place = CampSafetyTests.Position(session: session, id: id) - 500;
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: CampSafetyTests.Owner, x: place);
            CampSafetyTests.Survivor(root: root, id: CampSafetyTests.Owner)["Facing"] = 1;
        });
        session.Attack(controller: CampSafetyTests.Control(), sequence: sequence).Hits.ShouldHaveSingleItem()
                .TargetId.ShouldBe(expected: id);
        CampSafetyTests.Find(root: CampHuntTests.Root(session: session), id: id).Health.ShouldBe(expected: 0);
        CampReservesTests.Place(session: session, survivorId: CampSafetyTests.Owner, x: 0);
    }

    /// <summary>Puts a defense wave into the first left portal that comes out in ten minutes.</summary>
    private static void Await(FoundationSession session)
    {
        RunPublication root = CampHuntTests.Root(session: session);
        CampaignWave wave = ReleaseQueueTests.Wave(kind: WaveKind.Defense, trigger: root.Campaign.NextTrigger,
                count: 5, window: 1000, ready: 600_000, source: "left.portal.1", at: root.ElapsedMilliseconds);
        ImmutableArray<CampaignPortal> portals = [.. root.Campaign.Portals.Select(selector: portal =>
                Same(left: portal.Id, right: wave.SourceId) ? portal with { Defenses = 1 } : portal)];
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: root.World,
                population: root.Population, inventory: root.Inventory, combat: root.Combat, loot: root.Loot,
                camp: root.Camp, campaign: root.Campaign.WithPortals(portals: portals).WithWaves(waves: [wave])
                        .WithIssued(nextTrigger: wave.Trigger + 1, lastZombie: root.Campaign.LastZombie,
                                lastOrder: root.Campaign.LastOrder)).ShouldBeTrue();
    }

    private static CampActivityKind Kind(FoundationSession session, string id = Left)
    {
        return CampHuntTests.Activity(session: session, survivorId: id).Kind;
    }

    /// <summary>
    /// Lists what the survivor does in these steps of one second, without repeats. It ends early with the last kind.
    /// </summary>
    private static List<CampActivityKind> Kinds(FoundationSession session, int steps, CampActivityKind? last = null)
    {
        List<CampActivityKind> kinds = [];
        for (int step = 0; step < steps && (kinds.Count == 0 || kinds[^1] != last); step++)
        {
            CampHuntTests.Stepped(session: session);
            CampActivityKind kind = Kind(session: session);
            if (kinds.Count == 0 || kinds[^1] != kind)
            {
                kinds.Add(item: kind);
            }
        }

        return kinds;
    }

    private static bool Same(string? left, string? right)
    {
        return CampSafetyTests.Same(left: left, right: right);
    }
}
