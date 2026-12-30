using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the shove of a player: what it costs, whom it reaches, what it does to a body and who may use it.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightShoveTests
{
    /// <summary>
    /// A shove of force 5 pushes 0.4 u and delays 0.15 s for each point above the weight of the kind. It takes no
    /// health and never throws down, also not at the margin that does so for a blow. The record says "kick" also when
    /// the body does not move.
    /// </summary>
    [Theory]
    [InlineData("runner", 1600, 600)]
    [InlineData("shambler", 1200, 450)]
    [InlineData("armored", 800, 300)]
    [InlineData("bloater", 400, 150)]
    [InlineData("brute", 0, 0)]
    public void Shove_OnEveryKind_FollowsItsWeight(string kind, int push, int stagger)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500);
        decimal health = Body(session: session, id: zombie).Health;
        CombatOutcome outcome = Shove(session: session);
        (outcome.Status, outcome.Hits.Length).ShouldBe(expected: (CombatStatus.Accepted, 0));
        RunSurvivor hit = Body(session: session, id: zombie);
        (hit.Health, hit.FlinchAt, hit.DownAt, hit.ActsAt).ShouldBe(expected: (health, null, null, null));
        hit.StaggerUntil.ShouldBe(expected: stagger == 0 ? null : stagger);
        SpitAndAcidTests.Standing(session: session, id: zombie).ShouldBe(expected: 20_500 + push);
        hit.LastHit.ShouldBe(expected: new BodyHit(at: 0, by: RunImpact.Kick, side: -1,
                effect: push == 0 ? HitEffect.None : HitEffect.Stagger, push: push));
        CampOrderTests.Root(session: session).World.Hostiles.Single().Contact.ShouldBe(
                expected: CampOrderTests.Root(session: session).World.ActorContact(survivor: hit));
        RunSurvivor kicker = Body(session: session);
        (kicker.Stamina, kicker.ShoveAt, kicker.StrikeAt, kicker.AttackAvailableAt, kicker.LastHit).ShouldBe(
                expected: (92, 0, null, null, null));
    }

    /// <summary>
    /// A body without breath, which every blow throws down, only staggers. One that lies gets the record alone.
    /// </summary>
    [Fact]
    public void Shove_OnASpentOrFallenBody_ThrowsNobodyDown()
    {
        FoundationSession session = Facing();
        FightDriver.Change(session: session, id: Enemy, edit: row => row with { Stamina = 0 });
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor spent = Body(session: session, id: Enemy);
        (spent.StaggerUntil, spent.ActsAt).ShouldBe(expected: (450, null));

        FoundationSession lying = Facing();
        FightDriver.Throw(session: lying, id: Enemy);
        Shove(session: lying).Status.ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor fallen = Body(session: lying, id: Enemy);
        (fallen.PositionSubunitsExact, fallen.StaggerUntil).ShouldBe(expected: (-7500, null));
        fallen.LastHit.ShouldBe(expected: new BodyHit(at: 0, by: RunImpact.Kick, side: -1, effect: HitEffect.None,
                push: 0));
    }

    /// <summary>
    /// It reaches 1.2 u in front and hits at most the three nearest enemies. Farther ones, a dead one and one behind
    /// the survivor stay untouched.
    /// </summary>
    [Fact]
    public void Shove_HitsTheThreeNearestInFront()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        foreach ((string id, decimal x) in new[] { ("a", -6800m), ("b", -6900), ("c", -7000), ("d", -7900),
            ("behind", -8100) })
        {
            SurvivorsMeleeTests.Enemy(session: session, id: id, x: x);
        }

        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Population.Survivors.Where(predicate: row => row.LastHit is not null).Select(selector: row => row.Id)
                .ShouldBe(expected: ["b", "c", "d"], ignoreOrder: true);
    }

    /// <summary>At exactly the reach it hits. One subunit farther it hits nobody, but it costs and waits.</summary>
    [Theory]
    [InlineData(-6800, true)]
    [InlineData(-6799, false)]
    public void Shove_AtItsReach_Hits(int place, bool hits)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: place);
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        (Body(session: session, id: Enemy).LastHit is not null).ShouldBe(expected: hits);
        (Body(session: session).Stamina, Body(session: session).ShoveAt).ShouldBe(expected: (92, 0));
        Shove(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.Cooldown);
    }

    /// <summary>Terrain hides an enemy from the kick.</summary>
    [Fact]
    public void Shove_BehindTerrain_HitsNobody()
    {
        RunWorld world = RunWorld.Foundation;
        FoundationSession session = SurvivorsMeleeTests.Start(world: new RunWorld(origin: world.Origin,
                groundContactSubunits: world.GroundContactSubunits, mainBuilding: world.MainBuilding,
                ranges: world.Settings, defenses: world.Defenses, blockers: [new WorldBlocker(id: "rock",
                        minimum: new WorldPoint(x: world.Origin.X - 7800, y: -5000),
                        maximum: new WorldPoint(x: world.Origin.X - 7700, y: 5000))], hostiles: world.Hostiles,
                anchors: world.Anchors, survivorBarriers: world.SurvivorBarriers));
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session, id: Enemy).LastHit.ShouldBeNull();
    }

    /// <summary>The kick goes to the side of the aim.</summary>
    [Fact]
    public void Shove_TurnsToTheAim()
    {
        FoundationSession session = Facing();
        SurvivorsMeleeTests.Enemy(session: session, id: "behind", x: -8500);
        Shove(session: session, aim: new CombatAim(x: -30_000, y: 1000)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Body(session: session).Facing.ShouldBe(expected: -1);
        Body(session: session, id: Enemy).LastHit.ShouldBeNull();
        Body(session: session, id: "behind").PositionSubunitsExact.ShouldBe(expected: -9700);
    }

    /// <summary>
    /// A kick takes the blow of a zombie back that is in the air. A brute is too heavy for it, and its blow lands.
    /// </summary>
    [Theory]
    [InlineData("shambler", 450, true)]
    [InlineData("brute", 700, false)]
    public void Shove_DuringAWindUp_InterruptsIt(string kind, int windUp, bool interrupted)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500);
        session.Step(elapsedMilliseconds: 16);
        Body(session: session, id: zombie).LandsAt.ShouldBe(expected: 16 + windUp);
        session.Step(elapsedMilliseconds: 100);
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session, id: zombie).LandsAt.ShouldBe(expected: interrupted ? null : 16 + windUp);
        session.Step(elapsedMilliseconds: windUp - 100);
        (Body(session: session).Health < 100).ShouldBe(expected: !interrupted);
    }

    /// <summary>
    /// The wait of 0.9 s is that of the shove alone: the hands strike meanwhile, and a hand that waits does not hold
    /// the kick back. A heavy blow in the air goes on.
    /// </summary>
    [Fact]
    public void Shove_HasItsOwnWait()
    {
        FoundationSession session = Facing();
        ItemActionController host = SurvivorsMeleeTests.Control();
        session.Attack(controller: host, sequence: 1, hand: CombatHand.Right, heavy: true).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Shove(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).LandsAt.ShouldBe(expected: 400);
        session.Attack(controller: host, sequence: 3, hand: CombatHand.Left).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 899);
        Shove(session: session, sequence: 4).Status.ShouldBe(expected: CombatStatus.Cooldown);
        RunShove.ReadyAt(definitions: session.Definitions, survivor: Body(session: session)).ShouldBe(expected: 900);
        session.Step(elapsedMilliseconds: 1);
        Shove(session: session, sequence: 5).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).ShoveAt.ShouldBe(expected: 900);
    }

    /// <summary>
    /// It needs no free hand: with a weapon and a raised shield the survivor kicks, the shield stays up and nothing
    /// wears.
    /// </summary>
    [Fact]
    public void Shove_WithFullHands_KeepsTheShieldUp()
    {
        FoundationSession session = Facing();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-31", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        session.Postures.Guard(controller: SurvivorsMeleeTests.Control(), sequence: 1, hand: CombatHand.Left,
                raised: true).ShouldBe(expected: CombatStatus.Accepted);
        RunInventory before = session.Inventory;
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).LeftShieldUp.ShouldBeTrue();
        session.Inventory.Items.ShouldBe(expected: before.Items);
        Body(session: session, id: Enemy).LastHit.ShouldNotBeNull();
    }

    /// <summary>
    /// An accepted kick lets the string of the bow down, and an older request does not draw it again. A refused one
    /// leaves the bow drawn.
    /// </summary>
    [Fact]
    public void Shove_WithADrawnBow_EndsTheDraw()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        InventoryItem arrows = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand",
                quantity: 3);
        Draw(session: session, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        Shove(session: session, sequence: 3).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).Draw.ShouldBeNull();
        Draw(session: session, sequence: 2).ShouldBe(expected: CombatStatus.StaleRequest);
        Draw(session: session, sequence: 4).ShouldBe(expected: CombatStatus.Accepted);
        Shove(session: session, sequence: 5).Status.ShouldBe(expected: CombatStatus.Cooldown);
        Body(session: session).Draw.ShouldNotBeNull();
        session.Inventory.Find(itemId: arrows.Id).ShouldBeSameAs(expected: arrows);
    }

    /// <summary>An accepted kick closes the open bag.</summary>
    [Fact]
    public void Shove_WithAnOpenBag_ClosesIt()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).BagOpen.ShouldBeFalse();
    }

    /// <summary>
    /// A survivor that is tired, staggers or is down does not kick, and an aim outside the world is invalid. Nothing of
    /// that costs or changes anything.
    /// </summary>
    [Theory]
    [InlineData("tired", CombatStatus.InsufficientStamina)]
    [InlineData("stagger", CombatStatus.Cooldown)]
    [InlineData("down", CombatStatus.Rejected)]
    [InlineData("aim", CombatStatus.InvalidAim)]
    public void Shove_ThatCannotBegin_ChangesNothing(string reason, object status)
    {
        FoundationSession session = Facing();
        if (reason is "tired")
        {
            FightDriver.Change(session: session, id: Person, edit: row => row with { Stamina = 7.9m });
        }
        else if (reason is "stagger")
        {
            FightDriver.Stagger(session: session, id: Person, milliseconds: 100);
        }
        else if (reason is "down")
        {
            FightDriver.Throw(session: session, id: Person);
        }

        FoundationSnapshot before = session.Snapshot;
        Shove(session: session, aim: reason is "aim" ? new CombatAim(x: double.NaN, y: 0) : null).Status.ShouldBe(
                expected: (CombatStatus)status);
        session.Snapshot.ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// Only the survivor of a player outside a building kicks: a person of the camp, a hostile and a survivor inside
    /// are refused.
    /// </summary>
    [Fact]
    public void Shove_WithoutAPlayer_IsRejected()
    {
        FoundationSession session = Facing();
        RunPublication root = CampOrderTests.Root(session: session);
        foreach (RunSurvivor row in new[] { Body(session: session, id: "survivor-02"),
            Body(session: session, id: Enemy),
            Body(session: session) with { InsideId = "main" } })
        {
            RunShove.Prepare(current: root, survivor: row, aim: _ahead).ShouldBe(
                    expected: (CombatStatus.Rejected, null), customMessage: row.Id);
        }

        session.Shove(controller: new ItemActionController(sessionId: "combat", bindingId: "nobody", generation: 1),
                sequence: 1, aim: _ahead).Status.ShouldBe(expected: CombatStatus.AccessLost);
    }

    /// <summary>The stamina of a kick grows with the carried load, as that of a strike does.</summary>
    [Fact]
    public void Shove_UnderALoad_CostsMoreStamina()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem pack = SurvivorsMeleeTests.Equip(session: session, id: "IT-24", slot: "backpack");
        foreach (int column in new[] { 0, 1 })
        {
            ItemDefinition wood = session.Definitions.Items["IT-27"];
            var stack = new InventoryItem(id: session.Inventory.NextItemId, definitionId: wood.Id, quantity: 10,
                    condition: null, location: RunItemTransfer.Container(definition: wood, containerId: pack.Id,
                            x: column, y: 0), storageGrid: null);
            session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items:
                    inventory.Items.Add(item: stack), nextItemId: checked(stack.Id + 1))).ShouldBeTrue();
        }

        decimal cost = RunLocomotion.Load(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: Person).ActionCost;
        cost.ShouldBeGreaterThan(expected: 1.05m);
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).Stamina.ShouldBe(expected: 100 - (8 * cost));
    }

    /// <summary>
    /// The request holds the aim and nothing else. The same request again gets the same answer and kicks nobody.
    /// </summary>
    [Fact]
    public void Request_Shove_HoldsTheAim()
    {
        FoundationSession session = Facing();
        foreach (object invalid in new object[] { new { AimX = 0 }, new { AimX = (int?)null, AimY = 0 },
            new { AimX = 0, AimY = 0, Hand = "left" } })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: 1, kind: "shove", request: invalid).ShouldBe(
                    expected: "InvalidAction");
        }

        foreach (int _ in new[] { 1, 2 })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: 1, kind: "shove", request: new
            {
                AimX = 0,
                AimY = 0,
            }).ShouldBe(expected: "Accepted");
        }

        Body(session: session).Stamina.ShouldBe(expected: 92);
        SurvivorsFacingTests.Submit(session: session, sequence: 2, kind: "shove", request: new { AimX = 0, AimY = 0 })
                .ShouldBe(expected: "Cooldown");
    }

    /// <summary>The time of the kick is not saved, so a loaded survivor can kick at once.</summary>
    [Fact]
    public void Save_WaitOfTheShove_IsNotInTheFile()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Shove(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        byte[] saved = session.CaptureRunSnapshot();
        FightDriver.Change(session: session, id: Person, edit: row => row with { ShoveAt = null });
        FightImpactTests.WithoutRevision(saved: session.CaptureRunSnapshot()).ShouldBe(
                expected: FightImpactTests.WithoutRevision(saved: saved));
        FoundationSession loaded = SurvivorsMeleeTests.Start();
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        Body(session: loaded).ShoveAt.ShouldBeNull();
        Shove(session: loaded).Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    private const string Person = SurvivorsMeleeTests.Owner;
    private const string Enemy = "enemy";

    private static readonly CombatAim _ahead = new(x: 100_000, y: SurvivorsMeleeTests.LevelAim);

    /// <summary>Gives a run with one enemy 0.5 u in front of the player.</summary>
    private static FoundationSession Facing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        return session;
    }

    private static CombatOutcome Shove(FoundationSession session, long sequence = 1, CombatAim? aim = null)
    {
        return session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: aim ?? _ahead);
    }

    private static CombatStatus Draw(FoundationSession session, long sequence)
    {
        return session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: sequence, drawn: true,
                aim: _ahead);
    }

    private static RunSurvivor Body(FoundationSession session, string id = Person)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }
}
