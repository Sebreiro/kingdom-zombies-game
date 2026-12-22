using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what every client can see of a survivor's posture and of the end of an arrow: the public rows, their wire
/// checks, the requests that change them and what a saved run keeps.
/// </summary>
[Trait("Tier", "1")]
public sealed class SurvivorsPostureTests
{
    /// <summary>
    /// A running draw shows its start, its full time and its own aim, also while the last shot recovers.
    /// </summary>
    [Fact]
    public void Draw_Running_ShowsItsTimesAndAim()
    {
        FoundationSession session = Archer();
        EquipmentProjectionSubject rest = Owner(session: session);
        (rest.DrawAt, rest.DrawUntil, rest.Aim).ShouldBe(expected: (null, null, null));
        session.Step(elapsedMilliseconds: 50);
        Submit(session: session, sequence: 1, kind: "draw", request: new { Drawn = true, AimX = -20000.5, AimY = 4000 })
                .ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 50);
        EquipmentProjectionSubject drawn = Owner(session: session);
        (drawn.DrawAt, drawn.DrawUntil, drawn.Aim, drawn.Facing, drawn.StrikeAt).ShouldBe(
                expected: (50, 850, (-20000.5, 4000), -1, null));
        Submit(session: session, sequence: 2, kind: "attack", request: new { AimX = 10000, AimY = 1600 })
                .ShouldBe(expected: "Accepted");
        EquipmentProjectionSubject shot = Owner(session: session);
        (shot.DrawAt, shot.DrawUntil, shot.Aim, shot.StrikeAt, shot.StrikeUntil).ShouldBe(
                expected: (null, null, (10000, 1600), 100, 1300));
        Submit(session: session, sequence: 3, kind: "draw", request: new { Drawn = true, AimX = 9000, AimY = 1700 })
                .ShouldBe(expected: "Accepted");
        EquipmentProjectionSubject again = Owner(session: session);
        (again.DrawAt, again.DrawUntil, again.Aim, again.StrikeAt).ShouldBe(expected: (700, 1500, (9000, 1700), 100));
        Submit(session: session, sequence: 4, kind: "draw", request: new { Drawn = false }).ShouldBe(
                expected: "Accepted");
        Owner(session: session).DrawAt.ShouldBeNull();
        Owner(session: session).Aim.ShouldBe(expected: (10000, 1600));
    }

    /// <summary>The bag shows the time of its last change, and nothing before its first use.</summary>
    [Fact]
    public void Bag_Opened_ShowsTheTimeOfTheChange()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        (Owner(session: session).BagAt, Owner(session: session).BagOpen).ShouldBe(expected: (null, false));
        session.Step(elapsedMilliseconds: 70);
        Submit(session: session, sequence: 1, kind: "bag", request: new { Open = true }).ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 5000);
        (Owner(session: session).BagAt, Owner(session: session).BagOpen).ShouldBe(expected: (70, true));
        Submit(session: session, sequence: 2, kind: "bag", request: new { Open = false }).ShouldBe(
                expected: "Accepted");
        (Owner(session: session).BagAt, Owner(session: session).BagOpen).ShouldBe(expected: (5070, false));
    }

    /// <summary>
    /// Eating shows for 1 s, and reaching for 0.6 s after a selection and a pickup but not after a drop.
    /// </summary>
    [Fact]
    public void Gestures_EatAndReach_ShowForTheirTime()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController host = SurvivorsMeleeTests.Control();
        session.Step(elapsedMilliseconds: 10);
        _ = SurvivorsSnapshotTests.ConsumeOne(source: session, controller: host);
        session.Step(elapsedMilliseconds: 999);
        Owner(session: session).EatAt.ShouldBe(expected: 10);
        session.Step(elapsedMilliseconds: 1);
        Owner(session: session).EatAt.ShouldBeNull();
        long shirt = session.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner, slot: "torso-clothing")
                .ShouldNotBeNull().Id;
        session.ItemActions.Submit(controller: host, sequence: 8, request: new DropItemRequest(
                expected: Path(session: session, itemId: shirt), pileId: null)).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        Owner(session: session).ReachAt.ShouldBeNull();
        string pile = CampSeamTests.Root(session: session).World.Anchors.Single(predicate: anchor =>
                anchor.Kind == WorldAccess.Pile).Id;
        session.ItemActions.Submit(controller: host, sequence: 9, request: new SelectTargetRequest(
                target: new ExternalAccessTarget(kind: WorldAccess.Pile, id: pile))).Status
                .ShouldBe(expected: ItemActionStatus.Ready);
        Owner(session: session).ReachAt.ShouldBe(expected: 1010);
        session.Step(elapsedMilliseconds: 599);
        Owner(session: session).ReachAt.ShouldBe(expected: 1010);
        session.Step(elapsedMilliseconds: 1);
        Owner(session: session).ReachAt.ShouldBeNull();
        long revision = session.Snapshot.Revision;
        session.ItemActions.Submit(controller: host, sequence: 10, request: new PlaceItemRequest(
                expected: Path(session: session, itemId: shirt), token: 9, destination: new Equipment(
                        survivorId: SurvivorsMeleeTests.Owner, slot: "torso-clothing"))).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        Owner(session: session).ReachAt.ShouldBe(expected: 1610);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
    }

    /// <summary>
    /// Every accepted melee strike counts one up, so that every computer shows the same hand. A refused strike and a
    /// shot do not count. A saved run keeps the count, one saved before it existed starts at none, and the highest
    /// count goes on far below zero.
    /// </summary>
    [Fact]
    public void Strikes_Accepted_CountUp()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var aim = new { AimX = 9000, AimY = 1600 };
        Owner(session: session).Strike.ShouldBe(expected: 0);
        Submit(session: session, sequence: 1, kind: "attack", request: aim).ShouldBe(expected: "Accepted");
        Submit(session: session, sequence: 2, kind: "attack", request: aim).ShouldBe(expected: "Cooldown");
        Owner(session: session).Strike.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 2000);
        Owner(session: session).Strike.ShouldBe(expected: 1);
        Submit(session: session, sequence: 3, kind: "attack", request: aim).ShouldBe(expected: "Accepted");
        byte[] saved = session.CaptureRunSnapshot();
        Owner(session: Load(data: saved)).Strike.ShouldBe(expected: 2);
        JsonObject edited = JsonNode.Parse(utf8Json: saved).ShouldNotBeNull().AsObject();
        JsonObject survivor = edited["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull()[0]
                .ShouldNotBeNull().AsObject();
        survivor["Strikes"] = int.MaxValue;
        FoundationSession last = Load(data: Encoding.UTF8.GetBytes(s: edited.ToJsonString()));
        last.Step(elapsedMilliseconds: 2000);
        Submit(session: last, sequence: 4, kind: "attack", request: aim).ShouldBe(expected: "Accepted");
        Owner(session: Load(data: last.CaptureRunSnapshot())).Strike.ShouldBe(expected: int.MinValue);
        survivor.Remove(propertyName: "Strikes").ShouldBeTrue();
        Owner(session: Load(data: Encoding.UTF8.GetBytes(s: edited.ToJsonString()))).Strike.ShouldBe(expected: 0);
        FoundationSession archer = Archer();
        BowShots.Loose(session: archer, aim: Aim(x: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
        Owner(session: archer).Strike.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Everybody sees how tired a survivor is only from half the stamina down, in steps of 10 percent, and 100 only
    /// for an exhausted one. The stamina itself is not in the public world.
    /// </summary>
    [Theory]
    [InlineData(99.5, 0)]
    [InlineData(50.001, 0)]
    [InlineData(50, 50)]
    [InlineData(49.9, 50)]
    [InlineData(40, 60)]
    [InlineData(0.001, 90)]
    [InlineData(0, 100)]
    public void Fatigue_AnyStamina_ShowsStepsFromHalfDown(double stamina, int fatigue)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 100, stamina: (decimal)stamina)
                .ShouldBeTrue();
        JsonObject actor = Actor(root: JsonNode.Parse(json: World(session: session).GetRawText()).ShouldNotBeNull()
                .AsObject());
        actor["Fatigue"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: fatigue);
        actor.ContainsKey(propertyName: "Stamina").ShouldBeFalse();
        Owner(session: session).Stamina.ShouldBe(expected: 100 - fatigue);
    }

    /// <summary>
    /// An arrow in the ground stays known for 3 s with its last direction, and a hit on a body for 1 s.
    /// </summary>
    [Fact]
    public void Impacts_GroundAndBody_StayKnownForAWhile()
    {
        FoundationSession session = Archer();
        SurvivorsMeleeTests.Enemy(session: session, id: "target", x: -5000);
        BowShots.Loose(session: session, aim: Aim(x: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 500);
        EquipmentProjectionImpact hit = Frame(session: session).Impacts.Single();
        (hit.Id, hit.Kind, hit.Target, hit.Time).ShouldBe(expected: (1, "Survivor", "target", 910));
        hit.At.ShouldBe(expected: (-5250, 1600 - 67.76));
        session.Step(elapsedMilliseconds: 609);
        Frame(session: session).Impacts.Length.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1);
        Frame(session: session).Impacts.ShouldBeEmpty();
        BowShots.Loose(session: session, sequence: 2, aim: new CombatAim(x: -14000, y: 1600)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 1000);
        EquipmentProjectionFrame frame = Frame(session: session);
        frame.Arrows.ShouldBeEmpty();
        EquipmentProjectionImpact ground = frame.Impacts.Single();
        (ground.Id, ground.Kind, ground.Target).ShouldBe(expected: (2, "Terrain", RunProjectiles.GroundId));
        ground.At.y.ShouldBe(expected: 0, tolerance: 0.001);
        ground.Velocity.x.ShouldBe(expected: -25);
        ground.Velocity.y.ShouldBe(expected: -5.987, tolerance: 0.001);
        ground.At.x.ShouldBe(expected: -8000 - 25 * 534.522, tolerance: 0.02);
        FoundationSession loaded = Load(data: session.CaptureRunSnapshot());
        Frame(session: loaded).Impacts.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 2534);
        Frame(session: session).Impacts.Single().ShouldBe(expected: ground);
        session.Step(elapsedMilliseconds: 1);
        Frame(session: session).Impacts.ShouldBeEmpty();
    }

    /// <summary>The run keeps the newest arrow ends when more than its limit arrive.</summary>
    [Fact]
    public void Impacts_MoreThanTheLimit_KeepTheNewest()
    {
        ImmutableArray<ProjectileMark> marks = [];
        for (long id = 1; id <= ProjectileMark.Capacity + 3; id++)
        {
            var arrow = new ProjectileArrow(id: id, sourceId: "a", hostile: false, damage: 1, launchedAt: 0,
                    expiresAt: 4000, position: (0, 1600), velocity: (25, 0), aim: Aim(x: 9), gravity: 0.0112m);
            marks = ProjectileMark.Follow(marks: marks, added: [new ProjectileMark(contact: new ProjectileContact(
                    arrow: arrow, targetId: "ground", kind: ProjectileKind.Terrain, at: 100))], now: 100);
        }

        marks.Length.ShouldBe(expected: ProjectileMark.Capacity);
        marks[0].ArrowId.ShouldBe(expected: 4);
        marks[^1].Velocity.ShouldBe(expected: (25, -1.12m));
    }

    /// <summary>Malformed draw and bag requests change nothing.</summary>
    [Fact]
    public void Requests_Malformed_AreInvalid()
    {
        FoundationSession session = Archer();
        long revision = session.Snapshot.Revision;
        object[] draws =
        [
            new { }, new { Drawn = true }, new { Drawn = true, AimX = 1 }, new { Drawn = false, AimY = 1 },
            new { Drawn = 1, AimX = 1, AimY = 1 }, new { Drawn = true, AimX = 1, AimY = 1, Power = 1 },
        ];
        foreach (object request in draws)
        {
            Submit(session: session, sequence: 1, kind: "draw", request: request).ShouldBe(expected: "InvalidAction");
        }

        foreach (object request in new object[] { new { }, new { Open = "yes" }, new { Open = true, Id = 1 } })
        {
            Submit(session: session, sequence: 1, kind: "bag", request: request).ShouldBe(expected: "InvalidAction");
        }

        Submit(session: session, sequence: 0, kind: "bag", request: new { Open = true }).ShouldBe(
                expected: "StaleRequest");
        session.Snapshot.Revision.ShouldBe(expected: revision);
    }

    /// <summary>
    /// A guest looks, draws, shoots and opens its bag over the encoded wire, and sees it on its own copy.
    /// </summary>
    [Fact]
    public void GuestRequests_LookDrawAndBag_TraverseTheWire()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: survivor);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: survivor, quantity: 2);
        guest.SubmitRunMotion(direction: 1, sprint: false, jump: false, look: -1).ShouldBeTrue();
        guest.SubmitRunMotion(direction: 1, sprint: false, jump: false, look: 2).ShouldBeFalse();
        guest.SubmitDraw(aim: (-20000, 1600)).ShouldNotBeNull().status.ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        EquipmentProjectionSubject drawn = Seen(guest: guest, survivor: survivor);
        (drawn.Movement, drawn.Facing, drawn.DrawAt, drawn.DrawUntil).ShouldBe(expected: ("back", -1, 0, 800));
        guest.SubmitDraw(aim: null).ShouldNotBeNull();
        guest.SubmitRunMotion(direction: 0, sprint: false, jump: false).ShouldBeTrue();
        guest.SubmitBag(open: true).ShouldNotBeNull();
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        EquipmentProjectionSubject open = Seen(guest: guest, survivor: survivor);
        (open.DrawAt, open.BagOpen).ShouldBe(expected: (null, true));
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
    }

    /// <summary>A guest refuses a public world whose posture or impact values cannot be right.</summary>
    [Fact]
    public void PublicWorld_WrongPostureOrImpact_IsRejected()
    {
        FoundationSession session = Archer();
        Submit(session: session, sequence: 1, kind: "draw", request: new { Drawn = true, AimX = 0, AimY = 900 })
                .ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 500);
        Submit(session: session, sequence: 2, kind: "attack", request: new { AimX = 0, AimY = 900 })
                .ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 1000);
        Submit(session: session, sequence: 3, kind: "draw", request: new { Drawn = true, AimX = 0, AimY = 900 })
                .ShouldBe(expected: "Accepted");
        JsonElement world = World(session: session);
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        Action<JsonObject>[] edits =
        [
            root => Actor(root: root)["Movement"] = "sideways",
            root => Actor(root: root)["DrawAt"] = null,
            root => Actor(root: root)["DrawUntil"] = 0,
            root => Actor(root: root)["Fatigue"] = 101,
            root => Actor(root: root)["Fatigue"] = 40,
            root => Actor(root: root)["Fatigue"] = 55,
            root => Actor(root: root)["Stamina"] = 50,
            root => Actor(root: root)["BagOpen"] = null,
            root => Actor(root: root)["Strike"] = "one",
            root => Actor(root: root).Remove(propertyName: "Strike").ShouldBeTrue(),
            root => Actor(root: root)["EatAt"] = "now",
            root => Actor(root: root).Remove(propertyName: "ReachAt").ShouldBeTrue(),
            root => Impact(root: root)["Kind"] = "Cloud",
            root => Impact(root: root)["TargetId"] = null,
            root => Impact(root: root)["Damage"] = 1,
            root => root["Impacts"].ShouldNotBeNull().AsArray().Add(item: Impact(root: root).DeepClone()),
            root => root.Remove(propertyName: "Impacts").ShouldBeTrue(),
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            JsonObject changed = JsonNode.Parse(json: world.GetRawText()).ShouldNotBeNull().AsObject();
            edit(obj: changed);
            JsonElement body = JsonSerializer.SerializeToElement(value: changed);
            Exception failure = Should.Throw<Exception>(actual: () => FoundationProtocol.ValidateWorld(body: body));
            (failure is InvalidDataException or InvalidOperationException).ShouldBeTrue(
                    customMessage: failure.ToString());
        }
    }

    /// <summary>
    /// A saved run keeps the short gestures and the gravity of a flying arrow, lets go of the bow and the bag, and
    /// rejects a gesture from the future. An arrow saved before arrows fell flies on straight.
    /// </summary>
    [Fact]
    public void Snapshot_Postures_KeepGesturesAndReleaseHands()
    {
        FoundationSession session = Archer();
        _ = SurvivorsSnapshotTests.ConsumeOne(source: session, controller: SurvivorsMeleeTests.Control());
        session.Postures.Reach(survivorId: SurvivorsMeleeTests.Owner);
        BowShots.Loose(session: session, sequence: 8, aim: Aim(x: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        byte[] saved = session.CaptureRunSnapshot();
        FoundationSession loaded = Load(data: saved);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: loaded);
        (survivor.EatAt, survivor.ReachAt, survivor.BagAt, survivor.BagOpen, survivor.Draw).ShouldBe(
                expected: (0m, 0m, null, false, null));
        loaded.CaptureRunSnapshot().ShouldBe(expected: saved);
        CampSeamTests.Root(session: loaded).Combat.Arrows.ShouldBe(expected: CampSeamTests.Root(session: session)
                .Combat.Arrows);
        foreach (string gesture in new[] { "EatAt", "ReachAt" })
        {
            CampSeamTests.RejectEdit(session: loaded, baseline: saved, edit: root => root["Population"]
                    .ShouldNotBeNull()["Survivors"].ShouldNotBeNull()[0].ShouldNotBeNull()[gesture] = 901);
        }

        CampSeamTests.RejectEdit(session: loaded, baseline: saved, edit: root => Arrow(root: root)["Gravity"] = -1);
        JsonObject old = JsonNode.Parse(utf8Json: saved).ShouldNotBeNull().AsObject();
        Arrow(root: old).Remove(propertyName: "Gravity").ShouldBeTrue();
        FoundationSession straight = Load(data: Encoding.UTF8.GetBytes(s: old.ToJsonString()));
        straight.Step(elapsedMilliseconds: 1000);
        ProjectileArrow arrow = CampSeamTests.Root(session: straight).Combat.Arrows.Single();
        arrow.At(now: 1900).ShouldBe(expected: (-8000 + 25 * 1100, 1600));
    }

    private static FoundationSession Archer()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", quantity: 5);
        return session;
    }

    private static CombatAim Aim(double x)
    {
        return new CombatAim(x: x, y: SurvivorsMeleeTests.LevelAim);
    }

    private static ItemPath Path(FoundationSession session, long itemId)
    {
        return session.Inventory.PathTo(itemId: itemId).ShouldNotBeNull();
    }

    private static string Submit(FoundationSession session, long sequence, string kind, object request)
    {
        return SurvivorsFacingTests.Submit(session: session, sequence: sequence, kind: kind, request: request);
    }

    private static JsonElement World(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world;
    }

    private static EquipmentProjectionFrame Frame(FoundationSession session)
    {
        return FoundationEquipmentProjection.Read(revision: 1, world: World(session: session));
    }

    private static EquipmentProjectionSubject Owner(FoundationSession session)
    {
        return Frame(session: session).Actors.Single(predicate: actor => actor.Id is SurvivorsMeleeTests.Owner);
    }

    private static EquipmentProjectionSubject Seen(FoundationCoordinator guest, string survivor)
    {
        JsonElement world = guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull();
        return FoundationEquipmentProjection.Read(revision: 1, world: world).Actors.Single(predicate: actor =>
                StringComparer.Ordinal.Equals(x: actor.Id, y: survivor));
    }

    private static FoundationSession Load(byte[] data)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    private static JsonObject Actor(JsonObject root)
    {
        return root["Actors"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }

    private static JsonObject Impact(JsonObject root)
    {
        return root["Impacts"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }

    private static JsonObject Arrow(JsonObject root)
    {
        return root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }
}
