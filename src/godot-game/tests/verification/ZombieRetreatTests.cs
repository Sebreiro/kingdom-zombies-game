using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the zombies go home at dawn, leave the run through a living portal with everything they carry, and
/// attack again from their place at dusk or when the last portal falls. All places are world places. The origin of the
/// world is at 8,000, so a wrong coordinate shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class ZombieRetreatTests
{
    /// <summary>
    /// An archer that a tower aims at, and that this tower remembers, walks home at dawn and is gone in one
    /// publication, with the money in its trousers. Its arrow still flies and still hits. The publications of the exit
    /// and of the hit can be saved.
    /// </summary>
    [Fact]
    public void Retreat_Tracer_ZombieLeavesWithItsBelongings()
    {
        FoundationSession session = Archer(at: 90_000);
        Raise(session: session, at: 82_000);
        long money = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 3, owner: First,
                slot: "legs").Id;
        SetClock(session: session, at: Dawn - 1000);
        session.Step(elapsedMilliseconds: 0);
        session.Step(elapsedMilliseconds: 100);
        session.Step(elapsedMilliseconds: 800);
        Root(session: session).Camp.Guards.Attackers.ShouldHaveSingleItem().SurvivorId.ShouldBe(expected: First);
        Record(session: session).Mode.ShouldBe(expected: ZombieMode.Attack);

        session.Step(elapsedMilliseconds: 100);
        Ordered(session: session).ShouldBe(expected: (ZombieMode.Retreat, Near, null, 1, 100_000));
        Standing(session: session).ShouldBe(expected: 90_000);
        session.Step(elapsedMilliseconds: 7000);
        Standing(session: session).ShouldBe(expected: 99_800);
        session.AttackUncontrolled(survivorId: First, sequence: 1, aim: new CombatAim(x: 82_000, y: 1250)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        long arrow = Combat(session: session).LastArrowId;
        RunPublication before = Root(session: session);
        before.Camp.Guards.Slots.ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
        before.Camp.Guards.Attackers.ShouldHaveSingleItem().SurvivorId.ShouldBe(expected: First);
        long[] carried = [.. before.Inventory.CarriedBy(survivorId: First).Select(selector: item => item.Id)];
        carried.ShouldContain(expected: money);
        InventoryItem[] others = [.. before.Inventory.Items.Where(predicate: item => !carried.Contains(
                value: item.Id))];

        session.Step(elapsedMilliseconds: 142);
        Standing(session: session).ShouldBeLessThan(expected: 100_000);
        session.Step(elapsedMilliseconds: 16);
        RunPublication gone = Root(session: session);
        Gone(root: gone, id: First);
        gone.Campaign.LastZombie.ShouldBe(expected: 1);
        gone.Loot.Targets.ShouldBeEmpty();
        gone.Inventory.Items.ShouldBe(expected: others);
        gone.Inventory.NextItemId.ShouldBe(expected: before.Inventory.NextItemId);
        gone.Inventory.Items.Zip(second: others).ShouldAllBe(elementPredicate: pair => ReferenceEquals(
                objA: pair.First, objB: pair.Second));
        gone.Combat.Arrows.Select(selector: row => row.Id).ShouldContain(expected: arrow);
        CampOrderTests.RoundTrip(session: session);

        decimal health = Health(session: session, id: Tower);
        for (int step = 0; step < 100 && Health(session: session, id: Tower) == health; step++)
        {
            session.Step(elapsedMilliseconds: 16);
        }

        ProjectileImpact impact = Combat(session: session).Impacts.Single(predicate: row => row.ArrowId == arrow);
        (impact.SourceId, impact.TargetId, impact.Kind).ShouldBe(expected: (First, Tower, ProjectileKind.Defense));
        Health(session: session, id: Tower).ShouldBe(expected: health - impact.Damage);
        Root(session: session).Camp.Guards.Attackers.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// An arrow hits the zombie in the step in which it arrives and does not kill it. The zombie leaves, only the
    /// picture of the arrow end stays, and this publication can be saved.
    /// </summary>
    [Fact]
    public void Exit_HitInTheSameStep_Restores()
    {
        FoundationSession session = Shambler(at: 99_990);
        Raise(session: session, at: 90_000);
        Reach(session: session, at: Dawn);
        Standing(session: session).ShouldBeLessThan(expected: 100_000);
        ProjectileArrow arrow = Combat(session: session).Arrows.ShouldHaveSingleItem();
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = Root(session: session);
        Gone(root: root, id: First);
        ProjectileMark mark = root.Combat.Marks.ShouldHaveSingleItem();
        (mark.ArrowId, mark.TargetId, mark.Kind).ShouldBe(expected: (arrow.Id, First, ProjectileKind.Survivor));
        root.Combat.Impacts.ShouldBeEmpty();
        root.Loot.Deaths.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A saved arrow, arrow end or hit may name a zombie that is gone, but only by a number that this run gave out, and
    /// only as a hostile source. The target of a hit must still have a row.
    /// </summary>
    [Fact]
    public void Snapshot_ForgedLeaver_IsRefused()
    {
        FoundationSession session = Archer(at: 99_900);
        SpitAndAcidTests.Place(session: session, id: Person, at: 80_000);
        SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 200_000).ShouldBe(expected: Second);
        Reach(session: session, at: Dawn);
        session.AttackUncontrolled(survivorId: First, sequence: 1, aim: new CombatAim(x: 80_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        FoundationSession flying = Copy(session: session);
        flying.Step(elapsedMilliseconds: 100);
        Gone(root: Root(session: flying), id: First);
        Combat(session: flying).Arrows.ShouldHaveSingleItem();
        Forge(session: flying, list: "Arrows", problem: "ARROW", edit: (row, id) => row["SourceId"] = id);
        CampSeamTests.RejectEdit(session: flying, baseline: flying.CaptureRunSnapshot(), edit: root =>
                Row(root: root, list: "Arrows")["Hostile"] = false, problem: "RUN_SNAPSHOT_ARROW");

        session.TryUpdateVitals(survivorId: Person, health: 1, stamina: 100).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Gone(root: Root(session: session), id: First);
        CampOrderTests.RoundTrip(session: session);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        impact.Hit.ShouldNotBeNull().ShouldBe(expected: Combat(session: session).FatalHits.ShouldHaveSingleItem());
        (impact.SourceId, impact.TargetId).ShouldBe(expected: (First, Person));
        Forge(session: session, list: "Impacts", problem: "ARROW_IMPACT", edit: (row, id) =>
        {
            row["SourceId"] = id;
            row["Hit"].ShouldNotBeNull()["SourceId"] = id;
        });
        Forge(session: session, list: "FatalHits", problem: "FATAL_HIT", edit: (row, id) => row["SourceId"] = id,
                clear: true);
        CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
        {
            JsonObject hit = Row(root: root, list: "FatalHits");
            root["Combat"].ShouldNotBeNull()["Impacts"] = new JsonArray();
            hit["TargetId"] = First;
        }, problem: "RUN_SNAPSHOT_FATAL_HIT");
        CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
        {
            JsonObject row = Row(root: root, list: "Impacts");
            row["Kind"] = (int)ProjectileKind.Wildlife;
            row["Hit"] = null;
        }, problem: "RUN_SNAPSHOT_ARROW_IMPACT");
        foreach (ProjectileKind kind in new[] { ProjectileKind.Defense, ProjectileKind.Terrain })
        {
            CampGuardTests.Accept(session: Copy(session: session), baseline: session.CaptureRunSnapshot(), edit: root =>
            {
                JsonObject row = Row(root: root, list: "Impacts");
                row["Kind"] = (int)kind;
                row["Damage"] = 0;
                row["Hit"] = null;
            });
        }
    }

    /// <summary>
    /// E087: the nearest living portal of the side of a zombie is its way home, and equal distances are decided by the
    /// ID. Without one on its side it is the nearest anywhere, and without a living portal nobody gets an order.
    /// </summary>
    [Theory]
    [InlineData(145_000, "", Near)]
    [InlineData(145_001, "", "right.portal.2")]
    [InlineData(-145_000, "", "left.portal.1")]
    [InlineData(1, "", Near)]
    [InlineData(-1, "", "left.portal.1")]
    [InlineData(90_000, "right.portal.1", "right.portal.2")]
    [InlineData(-90_000, "left.portal.1,left.portal.2,left.portal.3", Near)]
    [InlineData(200_000, "right.portal.1,right.portal.2,right.portal.3", "left.portal.1")]
    [InlineData(145_000, "all", null)]
    public void Phase08_E087_NearestLivingPortal_IsTheWayHome(long at, string destroyed, string? expected)
    {
        FoundationSession session = Run(destroyed: destroyed is "all" ? All : destroyed);
        Add(session: session, archetype: "shambler", at: at, source: "right.portal.3");
        Reach(session: session, at: Dawn);
        ZombieRecord record = Record(session: session);
        (record.Mode, record.DestinationId).ShouldBe(expected: (expected is null ? ZombieMode.Attack
                : ZombieMode.Retreat, expected));
        record.Direction.ShouldNotBe(expected: 0);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>E087: a zombie exactly at the main building has no side, so it takes the side of its source.</summary>
    [Theory]
    [InlineData("left.portal.3", "left.portal.1")]
    [InlineData("right.portal.3", Near)]
    public void MainBuilding_ZombieInTheMiddle_GoesToTheSideOfItsSource(string source, string expected)
    {
        FoundationSession session = Run();
        Add(session: session, archetype: "shambler", at: Root(session: session).World.MainBuilding.X, source: source);
        SetClock(session: session, at: Dawn - 1);
        CampaignFrame frame = RunCampaign.Settle(moment: ReleaseQueueTests.MomentOf(root: Root(session: session),
                now: Dawn));
        frame.Campaign.Zombies.ShouldHaveSingleItem().DestinationId.ShouldBe(expected: expected);
    }

    /// <summary>
    /// E088: a zombie that reaches its portal exactly at nightfall leaves. One that is 1 subunit short stays there with
    /// everything it has, attacks again and gets a new order at the next dawn.
    /// </summary>
    [Fact]
    public void Phase08_E088_ArrivalAtNightfall_IsInTime()
    {
        FoundationSession session = Shambler(at: 98_500);
        Add(session: session, archetype: "shambler", at: 98_499).ShouldBe(expected: Second);
        Homeward(session: session, at: Dusk - 1000);
        string[] items = RegularWaveTests.Belongings(inventory: Root(session: session).Inventory, id: Second);
        decimal health = SpitAndAcidTests.Body(session: session, id: Second).Health;
        session.Step(elapsedMilliseconds: 1000);
        Gone(root: Root(session: session), id: First);
        Standing(session: session, id: Second).ShouldBe(expected: 99_999);
        ZombieRecord stays = Record(session: session, id: Second);
        (stays.Mode, stays.DestinationId, stays.Direction).ShouldBe(expected: (ZombieMode.Attack, null, -1));
        CampOrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Standing(session: session, id: Second).ShouldBe(expected: 98_499);
        Reach(session: session, at: 2 * Dawn);
        Ordered(session: session, id: Second).ShouldBe(expected: (ZombieMode.Retreat, Near, null, 1, 100_000));
        RegularWaveTests.Belongings(inventory: Root(session: session).Inventory, id: Second).ShouldBe(
                expected: items);
        SpitAndAcidTests.Body(session: session, id: Second).Health.ShouldBe(expected: health);
        Gone(root: Root(session: session), id: First);
    }

    /// <summary>
    /// E089: when the last portal falls, nobody leaves, also not a zombie that stands on the ruin. Every zombie attacks
    /// again from its place.
    /// </summary>
    [Fact]
    public void Phase08_E089_NoLivingPortal_EndsEveryRetreat()
    {
        FoundationSession session = Run(destroyed: Others);
        foreach (long at in new[] { 100_000, 60_000, 190_000 })
        {
            _ = Add(session: session, archetype: "shambler", at: at);
        }

        Homeward(session: session, at: Dawn + 5000);
        RunPublication before = Root(session: session);
        RunPublication after = PortalDefenseTests.Struck(root: before, now: Dawn + 5016, hits: PortalDefenseTests.Hit(
                portal: Near, damage: 9000));
        after.Campaign.Zombies.Length.ShouldBe(expected: 3);
        after.Campaign.Zombies.ShouldAllBe(elementPredicate: row => row.Mode == ZombieMode.Attack
                && row.DestinationId == null && row.Direction == -1);
        after.Population.Survivors.ShouldBe(expected: before.Population.Survivors);
        FoundationSession next = Continue(root: after);
        next.Step(elapsedMilliseconds: 1000);
        new[] { First, Second, Third }.Select(selector: id => Standing(session: next, id: id)).ShouldBe(
                expected: [98_500, 58_500, 188_500]);
        Reach(session: next, at: 2 * Dawn);
        Root(session: next).Campaign.Zombies.ShouldAllBe(elementPredicate: row => row.Mode == ZombieMode.Attack);
    }

    /// <summary>
    /// E090: in one moment the destruction comes before the exit, the exit before nightfall, and the orders of a dawn
    /// last. When the last portal falls in the moment of an arrival, the zombie stays with the same items, and neither
    /// a corpse nor an exit is recorded.
    /// </summary>
    [Fact]
    public void Phase08_E090_DestructionExitAndBoundary_HaveOneOrder()
    {
        FoundationSession session = Shambler(at: 100_000);
        Homeward(session: session, at: Dawn + 5000);
        RunPublication root = Root(session: session);
        PortalHit hit = PortalDefenseTests.Hit(portal: Near, damage: 9000);
        RunPublication other = PortalDefenseTests.Struck(root: root, now: Dawn + 5016, hits: hit);
        ZombieRecord turned = other.Campaign.Zombies[0];
        (turned.Mode, turned.DestinationId, turned.Direction).ShouldBe(expected: (ZombieMode.Retreat,
                "right.portal.2", 1));
        other.Population.Survivors[0].ShouldBeSameAs(expected: root.Population.Survivors[0]);
        other.Population.Survivors.ShouldContain(expected: SpitAndAcidTests.Body(session: session));
        RegularWaveTests.Belongings(inventory: other.Inventory, id: First).ShouldBe(
                expected: RegularWaveTests.Belongings(inventory: root.Inventory, id: First));
        Gone(root: PortalDefenseTests.Struck(root: root, now: Dawn + 5016), id: First);

        Homeward(session: session, at: Dusk - 16);
        root = Root(session: session);
        Gone(root: PortalDefenseTests.Struck(root: root, now: Dusk), id: First);
        Gone(root: PortalDefenseTests.Struck(root: root, now: Dusk + 4), id: First);

        FoundationSession last = Zombie(archetype: "shambler", at: 100_000, destroyed: Others);
        Homeward(session: last, at: Dawn + 5000);
        root = Root(session: last);
        RunPublication ended = PortalDefenseTests.Struck(root: root, now: Dawn + 5016, hits: hit);
        ended.Campaign.Outcome.VictoryAt.ShouldBe(expected: Dawn + 5016);
        ended.Campaign.Zombies.ShouldHaveSingleItem().Mode.ShouldBe(expected: ZombieMode.Attack);
        ended.Population.Survivors.ShouldBe(expected: root.Population.Survivors);
        ended.Inventory.Items.ShouldBe(expected: root.Inventory.Items);
        (ended.Loot.Deaths.Count, ended.Loot.Targets.Count).ShouldBe(expected: (0, 0));
        _ = Continue(root: ended);

        FoundationSession morning = Shambler(at: 100_000);
        SetClock(session: morning, at: Dawn - 10);
        RunPublication ordered = PortalDefenseTests.Struck(root: Root(session: morning), now: Dawn + 6);
        ZombieRecord order = ordered.Campaign.Zombies.ShouldHaveSingleItem();
        (order.Mode, order.DestinationId, order.Direction).ShouldBe(expected: (ZombieMode.Retreat, Near, 0));
        Gone(root: PortalDefenseTests.Struck(root: ordered, now: Dawn + 7), id: First);
    }

    /// <summary>
    /// E091: arrival is the exact place of the portal. A zombie under a load of 25 kg walks at 1.3 u/s with the factor
    /// 0.85 and leaves at the same time in steps of 16 ms and of 100 ms.
    /// </summary>
    [Theory]
    [InlineData(98_674, true)]
    [InlineData(98_673, false)]
    public void Phase08_E091_Arrival_IsExactForEveryStep(long at, bool arrives)
    {
        FoundationSession session = Loaded(at: at);
        Homeward(session: session, at: Dawn);
        foreach (int length in new[] { 16, 100, 400 })
        {
            FoundationSession run = Copy(session: session);
            for (int passed = 0; passed < 800; passed += length)
            {
                run.Step(elapsedMilliseconds: length);
            }

            Standing(session: run).ShouldBe(expected: at + 884);
            for (int passed = 0; passed < 400; passed += length)
            {
                run.Step(elapsedMilliseconds: length);
            }

            if (arrives)
            {
                Gone(root: Root(session: run), id: First);
            }
            else
            {
                Standing(session: run).ShouldBe(expected: 99_999);
            }
        }
    }

    /// <summary>
    /// E091: one long step across nightfall lets out exactly the zombies that arrived by nightfall. The others go on to
    /// the portal in the same step, but they attack from there.
    /// </summary>
    [Fact]
    public void Nightfall_InsideALongStep_KeepsTheLateOnes()
    {
        FoundationSession session = Loaded(at: 98_895);
        foreach ((string archetype, long at) in new[]
        {
            ("shambler", 98_500L), ("shambler", 98_499), ("runner", 97_300), ("runner", 97_299), ("brute", 100_000),
        })
        {
            _ = Add(session: session, archetype: archetype, at: at);
        }

        Homeward(session: session, at: Dusk - 1000);
        session.Step(elapsedMilliseconds: 5000);
        RunPublication root = Root(session: session);
        foreach (string id in new[] { First, Second, "zombie-000004", "zombie-000006" })
        {
            Gone(root: root, id: id);
        }

        foreach (string id in new[] { Third, "zombie-000005" })
        {
            Standing(session: session, id: id).ShouldBe(expected: 100_000);
            Record(session: session, id: id).Mode.ShouldBe(expected: ZombieMode.Attack);
        }

        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// E092: a step of 0 ms, a command at the same time, a second settlement and a restore give one exit, and only time
    /// gives it. The zombie never comes back, and its number is not used again.
    /// </summary>
    [Fact]
    public void Phase08_E092_Exit_HappensOnce()
    {
        FoundationSession session = Shambler(at: 100_000);
        Homeward(session: session, at: Dawn + 5000);
        session.Step(elapsedMilliseconds: 0);
        session.TryUpdateVitals(survivorId: Person, health: 90, stamina: 100).ShouldBeTrue();
        _ = Record(session: session);
        session = Copy(session: session);
        session.Step(elapsedMilliseconds: 0);
        _ = Record(session: session);
        RunPublication before = Root(session: session);
        CampaignFrame first = RunCampaign.Settle(moment: ReleaseQueueTests.MomentOf(root: before, now: Dawn + 5016));
        RunPublication settled = ReleaseQueueTests.Publish(root: before, frame: first, now: Dawn + 5016);
        Gone(root: settled, id: First);
        ReleaseQueueTests.Same(first: settled, second: PortalDefenseTests.Struck(root: settled, now: Dawn + 5016));
        CampaignFrame second = RunCampaign.Settle(moment: new CampaignMoment(previous: before,
                interval: first.Moment.Interval, campaign: first.Campaign, candidate: first.Candidate,
                loot: first.Loot));
        ReleaseQueueTests.Same(first: settled, second: ReleaseQueueTests.Publish(root: before, frame: second,
                now: Dawn + 5016));

        session.Step(elapsedMilliseconds: 1);
        Gone(root: Root(session: session), id: First);
        foreach (FoundationSession run in new[] { session, Copy(session: session) })
        {
            run.Step(elapsedMilliseconds: 1000);
            run.Step(elapsedMilliseconds: 0);
            Gone(root: Root(session: run), id: First);
            Root(session: run).Campaign.LastZombie.ShouldBe(expected: 1);
            Add(session: run, archetype: "shambler", at: 60_000).ShouldBe(expected: Second);
        }
    }

    /// <summary>
    /// E093: an arrow kills the zombie in the step in which it arrives. It leaves a corpse with its items and does not
    /// exit.
    /// </summary>
    [Fact]
    public void Phase08_E093_KilledAtItsArrival_LeavesACorpse()
    {
        FoundationSession session = Zombie(archetype: "shambler", at: 99_990, health: 5);
        long money = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 3, owner: First,
                slot: "legs").Id;
        Raise(session: session, at: 90_000);
        Reach(session: session, at: Dawn);
        long[] items = [.. Root(session: session).Inventory.CarriedBy(survivorId: First).Select(selector: item =>
                item.Id)];
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = Root(session: session);
        (Standing(session: session), SpitAndAcidTests.Body(session: session).Health).ShouldBe(
                expected: (100_000, 0));
        _ = Record(session: session);
        root.Loot.Deaths.Keys.ShouldHaveSingleItem().ShouldBe(expected: First);
        root.Loot.Targets.Count.ShouldBe(expected: 1);
        root.Inventory.CarriedBy(survivorId: First).ShouldBeEmpty();
        items.ShouldContain(expected: money);
        items.ShouldBeSubsetOf(expected: root.Inventory.Items.Select(selector: item => item.Id));
        CampOrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 1000);
        _ = Record(session: session);
        Root(session: session).Loot.Targets.Count.ShouldBe(expected: 1);
    }

    /// <summary>
    /// When the portal falls while the zombie walks to it, the zombie turns in the same moment, from its place: to the
    /// next one of its side, or when this side has none left, to the other side.
    /// </summary>
    [Theory]
    [InlineData("", "right.portal.2", 1, 190_000, 61_500)]
    [InlineData("right.portal.2,right.portal.3", "left.portal.1", -1, -100_000, 58_500)]
    public void Destination_FallsOnTheWay_GivesTheNextOne(string destroyed, string next, int direction, long stop,
            long later)
    {
        FoundationSession session = Zombie(archetype: "shambler", at: 58_500, destroyed: destroyed);
        Homeward(session: session, at: Dawn);
        session.Step(elapsedMilliseconds: 1000);
        Ordered(session: session).ShouldBe(expected: (ZombieMode.Retreat, Near, null, 1, 100_000));
        RunPublication root = PortalDefenseTests.Struck(root: Root(session: session), now: Dawn + 1016,
                hits: PortalDefenseTests.Hit(portal: Near, damage: 9000));
        FoundationSession run = Continue(root: root);
        Ordered(session: run).ShouldBe(expected: (ZombieMode.Retreat, next, null, direction, stop));
        Standing(session: run).ShouldBe(expected: 60_000);
        run.Step(elapsedMilliseconds: 1000);
        Standing(session: run).ShouldBe(expected: later);
    }

    /// <summary>
    /// AC-07 and AC-32: a loaded brute needs longer than the day for its way. It attacks at nightfall with the same
    /// items and health, and the next dawn sends it home again. A replay of the dawn and a restore in the middle of the
    /// day order nobody a second time.
    /// </summary>
    [Fact]
    public void Retreat_AcrossTwoDays_OrdersOncePerDawn()
    {
        FoundationSession session = Run(destroyed: "left.portal.1,left.portal.2,right.portal.1,right.portal.2,"
                + "right.portal.3");
        SpitAndAcidTests.Place(session: session, id: Person, at: 90_000);
        _ = Add(session: session, archetype: "brute", at: 60_000, source: "right.portal.1");
        Burden(session: session, meat: 13);
        SetClock(session: session, at: Dawn - 1);
        RunPublication before = Root(session: session);
        session.Step(elapsedMilliseconds: 1);
        Ordered(session: session).ShouldBe(expected: (ZombieMode.Retreat, "left.portal.3", null, -1, -280_000));
        RunCampaign campaign = Root(session: session).Campaign;
        RunCampaign attacking = campaign.WithZombies(zombies: [campaign.Zombies[0] with
        {
            Mode = ZombieMode.Attack,
            DestinationId = null,
        }]);
        ReleaseQueueTests.Settle(root: before, now: Dawn, campaign: attacking).Campaign.Zombies.ShouldHaveSingleItem()
                .Mode.ShouldBe(expected: ZombieMode.Attack);

        string[] items = RegularWaveTests.Belongings(inventory: Root(session: session).Inventory, id: First);
        decimal health = SpitAndAcidTests.Body(session: session).Health;
        CampSafetyTests.StepTo(session: session, elapsed: Dawn + 300_000);
        ReleaseQueueTests.Settle(root: Root(session: session), now: Dawn + 300_001, campaign: Root(session: session)
                .Campaign.WithZombies(zombies: attacking.Zombies)).Campaign.Zombies.ShouldHaveSingleItem().Mode
                .ShouldBe(expected: ZombieMode.Attack);
        session = Copy(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        decimal night = Standing(session: session);
        night.ShouldBeInRange(from: -279_999, to: -200_000);
        (Record(session: session).Mode, Record(session: session).DestinationId).ShouldBe(
                expected: (ZombieMode.Attack, null));
        session.Step(elapsedMilliseconds: 1000);
        Standing(session: session).ShouldBeGreaterThan(expected: night);
        Reach(session: session, at: 2 * Dawn);
        (Record(session: session).Mode, Record(session: session).DestinationId).ShouldBe(
                expected: (ZombieMode.Retreat, "left.portal.3"));
        RegularWaveTests.Belongings(inventory: Root(session: session).Inventory, id: First).ShouldBe(expected: items);
        SpitAndAcidTests.Body(session: session).Health.ShouldBe(expected: health);
    }

    /// <summary>
    /// A zombie of a defense wave whose spawn is due exactly at dawn comes after the orders of this dawn, and one that
    /// comes later too. Both attack until the next dawn. The one that was due 1 ms before the dawn goes home.
    /// </summary>
    [Fact]
    public void Defender_SpawnedAfterDawn_WaitsForTheNextDawn()
    {
        RunPublication root = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: Dawn - 10), waves:
        [
            ReleaseQueueTests.Wave(kind: WaveKind.Defense, trigger: 1, count: 2, window: 2000, day: 1,
                    at: Dawn - 1000) with { StartedAt = Dawn - 1000, Released = 1 },
            ReleaseQueueTests.Wave(kind: WaveKind.Defense, trigger: 2, count: 2, window: 2000, day: 1,
                    at: Dawn - 1, source: "right.portal.2") with { StartedAt = Dawn - 1 },
        ]);
        RunPublication dawn = ReleaseQueueTests.Settle(root: root, now: Dawn + 6);
        dawn.Campaign.Zombies.Select(selector: row => (row.SourceId, row.Mode)).ShouldBe(expected:
        [
            ("right.portal.2", ZombieMode.Retreat), (Near, ZombieMode.Attack),
        ]);
        RunPublication day = ReleaseQueueTests.Settle(root: dawn, now: Dusk - 1);
        day.Campaign.Zombies.Select(selector: row => row.Mode).ShouldBe(expected:
        [
            ZombieMode.Retreat, ZombieMode.Attack, ZombieMode.Attack,
        ]);
        RunPublication next = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Settle(root: day, now: Dusk),
                now: 2 * Dawn);
        next.Campaign.Zombies.Length.ShouldBeGreaterThan(expected: 3);
        next.Campaign.Zombies.ShouldAllBe(elementPredicate: row => row.Mode == ZombieMode.Retreat);
    }

    /// <summary>
    /// The step over a dawn sends three attacking zombies home. The same step with the last hit on the last portal is a
    /// victory and gives no order, and no later dawn gives one. After a defeat the run keeps its last root.
    /// </summary>
    [Fact]
    public void Retreat_AfterVictoryOrDefeat_GivesNoOrder()
    {
        FoundationSession session = Run(destroyed: Others);
        foreach (long at in new[] { 60_000, 70_000, 80_000 })
        {
            _ = Add(session: session, archetype: "shambler", at: at);
        }

        SetClock(session: session, at: Dawn - 10);
        RunPublication root = Root(session: session);
        PortalDefenseTests.Struck(root: root, now: Dawn + 6).Campaign.Zombies.Select(selector: row => (row.Mode,
                row.DestinationId)).ShouldBe(expected: Enumerable.Repeat(element: (ZombieMode.Retreat, (string?)Near),
                        count: 3));

        RunPublication won = PortalDefenseTests.Struck(root: root, now: Dawn + 6, hits: PortalDefenseTests.Hit(
                portal: Near, damage: 9000));
        (won.Campaign.Outcome.VictoryAt, won.Campaign.LastDawnDay).ShouldBe(expected: (Dawn + 6, 2));
        RunPublication later = ReleaseQueueTests.Settle(root: won, now: (2 * Dawn) + 6);
        later.Campaign.LastDawnDay.ShouldBe(expected: 3);
        foreach (RunPublication end in new[] { won, later })
        {
            end.Campaign.Zombies.Select(selector: row => (row.Mode, row.DestinationId)).ShouldBe(
                    expected: Enumerable.Repeat(element: (ZombieMode.Attack, (string?)null), count: 3));
        }

        SetClock(session: session, at: Dawn - 1000);
        CampDefeatTests.Batter(session: session, health: 0);
        RunPublication lost = Root(session: session);
        lost.Campaign.Outcome.DefeatAt.ShouldBe(expected: Dawn - 1000);
        foreach (long length in new[] { 990, 16, 900_000 })
        {
            session.Step(elapsedMilliseconds: length);
            Root(session: session).ShouldBeSameAs(expected: lost);
        }

        lost.Campaign.Zombies.Select(selector: row => row.Mode).ShouldBe(expected: Enumerable.Repeat(
                element: ZombieMode.Attack, count: 3));
    }

    /// <summary>
    /// AC-31: two zombies leave in one step and one died before. The next night starts above the highest number of all
    /// of them, and the corpse stays with its items.
    /// </summary>
    [Fact]
    public void LaterWave_AfterExits_UsesNewNumbers()
    {
        FoundationSession session = Zombie(archetype: "shambler", at: 70_000, health: 5);
        Kill(session: session, id: First);
        _ = Add(session: session, archetype: "shambler", at: 99_000);
        _ = Add(session: session, archetype: "runner", at: 98_000);
        Reach(session: session, at: Dawn);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = Root(session: session);
        root.Loot.Deaths.Keys.ShouldHaveSingleItem().ShouldBe(expected: First);
        Gone(root: root, id: Second);
        Gone(root: root, id: Third);
        InventoryItem[] left = [.. root.Inventory.Items];
        SetClock(session: session, at: Dusk - 1);
        session.Step(elapsedMilliseconds: 10_000);
        root = Root(session: session);
        root.Campaign.Zombies.Length.ShouldBeGreaterThan(expected: 1);
        root.Campaign.Zombies.Select(selector: row => row.Id).Take(count: 2).ShouldBe(
                expected: [First, "zombie-000004"]);
        root.Campaign.LastZombie.ShouldBe(expected: root.Campaign.Zombies.Length + 2);
        root.Loot.Targets.Count.ShouldBe(expected: 1);
        root.Inventory.Items.Take(count: left.Length).ShouldBe(expected: left);
    }

    /// <summary>
    /// A retreating zombie strikes a person in the reach of its hands. It stands still while it winds up a blow and
    /// walks on when the blow has landed. It passes a person at 5 u and an exposed tower without an attack and without
    /// a stop.
    /// </summary>
    [Fact]
    public void Retreat_SurvivorInContact_IsStruckOnTheWay()
    {
        FoundationSession session = Shambler(at: 60_000);
        Raise(session: session, at: 62_000);
        CampOrderTests.EditStructure(session: session, id: Tower, edit: row => row["CompletedTier"] = 0);
        Beside(session: session, at: 66_000);
        Homeward(session: session, at: Dawn + 5000);
        decimal tower = Health(session: session, id: Tower);
        for (long passed = 16; passed <= 3200; passed += 16)
        {
            session.Step(elapsedMilliseconds: 16);
            Standing(session: session).ShouldBe(expected: 60_000 + (1.5m * passed));
        }

        SpitAndAcidTests.Body(session: session, id: Person).Health.ShouldBe(expected: 100);
        long stood = 0;
        for (long passed = 3216; passed <= 6400; passed += 16)
        {
            stood += SpitAndAcidTests.Body(session: session).LandsAt.HasValue ? 16 : 0;
            session.Step(elapsedMilliseconds: 16);
            Standing(session: session).ShouldBe(expected: 60_000 + (1.5m * (passed - stood)));
        }

        stood.ShouldBeGreaterThan(expected: FightDriver.WindUp);

        SpitAndAcidTests.Body(session: session, id: Person).Health.ShouldBeInRange(from: 1, to: 99);
        Health(session: session, id: Tower).ShouldBe(expected: tower);
        decimal wounded = SpitAndAcidTests.Body(session: session, id: Person).Health;
        session.Step(elapsedMilliseconds: 2000);
        SpitAndAcidTests.Body(session: session, id: Person).Health.ShouldBe(expected: wounded);
        Record(session: session).TargetId.ShouldBeNull();
    }

    /// <summary>
    /// A zombie that winds up a blow at its portal lands it before it leaves. It leaves in the same step.
    /// </summary>
    [Fact]
    public void Exit_WithABlowInTheAir_LandsItFirst()
    {
        FoundationSession session = Shambler(at: 99_900);
        Beside(session: session, at: 98_950);
        Homeward(session: session, at: Dawn + 5000);
        session.Step(elapsedMilliseconds: 100);
        session.Step(elapsedMilliseconds: FightDriver.WindUp - 1);
        Standing(session: session).ShouldBe(expected: 100_000);
        SpitAndAcidTests.Body(session: session).LandsAt.ShouldNotBeNull();
        SpitAndAcidTests.Body(session: session, id: Person).Health.ShouldBe(expected: 100);
        session.Step(elapsedMilliseconds: 1);
        SpitAndAcidTests.Body(session: session, id: Person).Health.ShouldBe(expected: 92);
        Gone(root: Root(session: session), id: First);
    }

    /// <summary>
    /// The knife of a brute is ready before its blow lands, so the next blow begins in the step of the landing. That
    /// one does not hold the brute at its portal.
    /// </summary>
    [Fact]
    public void Exit_BlowAfterBlow_DoesNotHoldTheZombie()
    {
        FoundationSession session = Zombie(archetype: "brute", at: 99_900);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "right-hand", owner: First);
        Beside(session: session, at: 98_950);
        Homeward(session: session, at: Dawn + 5000);
        session.Step(elapsedMilliseconds: 200);
        session.Step(elapsedMilliseconds: 699);
        SpitAndAcidTests.Body(session: session).LandsAt.ShouldNotBeNull();
        session.Step(elapsedMilliseconds: 1);
        SpitAndAcidTests.Body(session: session, id: Person).Health.ShouldBe(expected: 86.5m);
        Gone(root: Root(session: session), id: First);
    }

    /// <summary>
    /// On its way home an archer shoots, and a spitter strikes, only a person in the reach of its hands. A person 1
    /// subunit farther away and an exposed tower are safe, although both are in the range of an attack at night.
    /// </summary>
    [Theory]
    [InlineData("archer", 1100, true)]
    [InlineData("archer", 1101, false)]
    [InlineData("spitter", 1100, true)]
    [InlineData("spitter", 1101, false)]
    public void Retreat_RangedZombie_AttacksOnlyInReach(string archetype, long way, bool attacks)
    {
        FoundationSession session = archetype is "archer" ? Archer(at: 60_000)
                : Zombie(archetype: archetype, at: 60_000);
        Raise(session: session, at: 64_000);
        Beside(session: session, at: 60_000 + way);
        Homeward(session: session, at: Dawn + 5000);
        CampBundle acted = FightDriver.Strike(session: session);
        bool shot = !acted.Combat.Arrows.IsEmpty;
        bool struck = acted.Population.Survivors.Single(predicate: row => !row.Hostile).Health < 100;
        (shot, struck).ShouldBe(expected: (attacks && archetype is "archer", attacks && archetype is "spitter"));
        SetClock(session: session, at: Dusk - 1);
        session.Step(elapsedMilliseconds: 1);
        CampBundle night = FightDriver.Strike(session: session);
        (!night.Combat.Arrows.IsEmpty || night.Population.Survivors.Single(predicate: row => !row.Hostile).Health
                < 100).ShouldBeTrue();
    }

    /// <summary>
    /// A wall that was completed behind the zombies stops them on its inner side. A shambler strikes it and an archer
    /// shoots at it from 12 u. When it falls, they go on to the portal.
    /// </summary>
    [Theory]
    [InlineData("shambler")]
    [InlineData("archer")]
    public void Retreat_WallInTheWay_IsBroken(string archetype)
    {
        FoundationSession session = archetype is "archer" ? Archer(at: 10_000)
                : Zombie(archetype: archetype, at: 10_000);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall() with { Health = 40 }]);
        string wall = SpitAndAcidTests.Wall().Id;
        decimal reach = archetype is "archer" ? 12_000 : 1100;
        Homeward(session: session, at: Dawn + 5000);
        decimal inner = NearThreats.Box(definitions: session.Definitions, defense: SpitAndAcidTests.Wall()).Left;
        Ordered(session: session).ShouldBe(expected: (ZombieMode.Retreat, Near, wall, 1, inner - reach));
        bool struck = false;
        for (int step = 0; step < 400 && Health(session: session, id: wall) > 0; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            struck |= Health(session: session, id: wall) is > 0 and < 40;
            Standing(session: session).ShouldBeLessThan(expected: inner);
        }

        struck.ShouldBeTrue();
        Health(session: session, id: wall).ShouldBe(expected: 0);
        Ordered(session: session).ShouldBe(expected: (ZombieMode.Retreat, Near, null, 1, 100_000));
        decimal place = Standing(session: session);
        session.Step(elapsedMilliseconds: 20_000);
        Standing(session: session).ShouldBeGreaterThan(expected: inner + 4000);
        Standing(session: session).ShouldBeGreaterThan(expected: place);
    }

    /// <summary>
    /// U-08: a dead zombie keeps its row, record, death and fatal hit while its corpse has an item. After the corpse
    /// was empty for its time and is gone, the next step removes all four. The person that this zombie killed keeps
    /// its death with the same source. Every publication can be saved. The person lies on the ground, so it cannot
    /// step away from the blow.
    /// </summary>
    [Fact]
    public void FallenRow_CorpseGone_LeavesTheState()
    {
        FoundationSession session = Run(people: 2);
        SpitAndAcidTests.Place(session: session, id: "survivor-02", at: 60_500);
        session.TryUpdateVitals(survivorId: "survivor-02", health: 1, stamina: 100).ShouldBeTrue();
        _ = Add(session: session, archetype: "shambler", at: 60_000, health: 65);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-12", slot: "legs", owner: First);
        SetClock(session: session, at: Dawn + 5000);
        FightDriver.Throw(session: session, id: "survivor-02");
        for (int step = 0; step < 20 && Root(session: session).Loot.Deaths.IsEmpty; step++)
        {
            session.Step(elapsedMilliseconds: 100);
        }

        Root(session: session).Loot.Deaths.Keys.ShouldHaveSingleItem().ShouldBe(expected: "survivor-02");
        session.TryUpdateVitals(survivorId: First, health: 5, stamina: 100).ShouldBeTrue();
        Kill(session: session, id: First);
        string corpse = Root(session: session).Loot.Deaths[key: First].CorpseId;
        session.Step(elapsedMilliseconds: 200_000);
        Kept(session: session, id: First);
        CampOrderTests.RoundTrip(session: session);

        Empty(session: session, corpses: corpse);
        session.Step(elapsedMilliseconds: 179_999);
        Kept(session: session, id: First);
        Root(session: session).Loot.Targets.ContainsKey(key: corpse).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).Loot.Targets.ContainsKey(key: corpse).ShouldBeFalse();
        Kept(session: session, id: First);
        CampOrderTests.RoundTrip(session: session);

        session.Step(elapsedMilliseconds: 0);
        Kept(session: session, id: First);
        session.Step(elapsedMilliseconds: 1);
        RunPublication root = Root(session: session);
        Gone(root: root, id: First);
        root.Campaign.LastZombie.ShouldBe(expected: 1);
        root.Loot.Deaths.Keys.ShouldHaveSingleItem().ShouldBe(expected: "survivor-02");
        DamageHit hit = root.Combat.FatalHits.ShouldHaveSingleItem();
        (hit.SourceId, hit.TargetId).ShouldBe(expected: (First, "survivor-02"));
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A dead person and a dead body without a zombie record keep their rows, deaths and fatal hits after their corpses
    /// are gone.
    /// </summary>
    [Fact]
    public void FallenRow_PeopleAndStandIns_Stay()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 1);
        CampDefeatTests.Slay(session: session, victims: "survivor-04");
        SurvivorsMeleeTests.Enemy(session: session, id: "stand-in", x: -1000);
        session.TryUpdateVitals(survivorId: "stand-in", health: 1, stamina: 100).ShouldBeTrue();
        Kill(session: session, id: "stand-in");
        string[] dead = ["stand-in", "survivor-04"];
        Root(session: session).Loot.Deaths.Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: dead);
        Empty(session: session, corpses: [.. Root(session: session).Loot.Deaths.Values.Select(selector: death =>
                death.CorpseId)]);
        session.Step(elapsedMilliseconds: 1);
        session.Step(elapsedMilliseconds: 180_000);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 16);
        RunPublication root = Root(session: session);
        root.Loot.Targets.ShouldBeEmpty();
        root.Loot.Deaths.Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: dead);
        root.Combat.FatalHits.Select(selector: hit => hit.TargetId).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: dead);
        root.Population.Survivors.Count(predicate: row => row.Health == 0 && dead.Contains(value: row.Id,
                comparer: StringComparer.Ordinal)).ShouldBe(expected: 2);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// Of 60 dead zombies 20 are looted. Only these 20 leave the state, and no item goes but the loot that was taken.
    /// </summary>
    [Fact]
    public void FallenRow_ManyDead_KeepsEveryItem()
    {
        FoundationSession session = Fallen(count: 60);
        RunPublication before = Root(session: session);
        before.Loot.Targets.Count.ShouldBe(expected: 60);
        string[] looted = [.. before.Campaign.Zombies.Select(selector: row => row.Id).Where(predicate: (_, index) =>
                index % 3 == 1)];
        int taken = Empty(session: session, corpses: [.. looted.Select(selector: id => before.Loot.Deaths[key: id]
                .CorpseId)]);
        taken.ShouldBe(expected: 20);
        InventoryItem[] items = [.. Root(session: session).Inventory.Items];
        items.Length.ShouldBe(expected: before.Inventory.Items.Length - taken);
        session.Step(elapsedMilliseconds: 1);
        session.Step(elapsedMilliseconds: 180_000);
        session.Step(elapsedMilliseconds: 16);
        RunPublication root = Root(session: session);
        root.Campaign.Zombies.Select(selector: row => row.Id).ShouldBe(expected: before.Campaign.Zombies.Select(
                selector: row => row.Id).Except(second: looted, comparer: StringComparer.Ordinal));
        (root.Loot.Targets.Count, root.Loot.Deaths.Count, root.Combat.FatalHits.Length).ShouldBe(
                expected: (40, 40, 40));
        root.Population.Survivors.Count(predicate: row => row.Hostile).ShouldBe(expected: 40);
        root.Inventory.Items.ShouldBe(expected: items);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// Sets the time of a run, as if it had come there by play: every earlier dusk and dawn acted. At a dusk or dawn
    /// itself, that one acted too.
    /// </summary>
    internal static void SetClock(FoundationSession session, long at)
    {
        long dawn = at / Dawn * Dawn;
        bool night = at >= dawn + 600_000;
        int day = (int)(at / Dawn) + 1;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            root["Elapsed"] = at;
            JsonObject clock = CampSeamTests.Section(root: root, name: "Clock");
            clock["Day"] = day;
            clock["Night"] = night;
            clock["PhaseStartedAt"] = night ? dawn + 600_000 : dawn;
            clock["PhaseEndsAt"] = dawn + (night ? Dawn : 600_000);
            clock["Processed"] = new JsonArray();
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["LastNightDay"] = night ? day : day - 1;
            campaign["LastDawnDay"] = day;
        });
    }

    /// <summary>
    /// Gives a run in which an archer shot at the survivor at 80,000 and walked into its portal at 100,000. Its arrow
    /// still flies.
    /// </summary>
    internal static FoundationSession Leaving()
    {
        FoundationSession session = Archer(at: 99_900);
        SpitAndAcidTests.Place(session: session, id: Person, at: 80_000);
        Reach(session: session, at: Dawn);
        session.AttackUncontrolled(survivorId: First, sequence: 1, aim: new CombatAim(x: 80_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        Gone(root: Root(session: session), id: First);
        return session;
    }

    private const string First = SpitAndAcidTests.First;
    private const string Second = "zombie-000002";
    private const string Third = "zombie-000003";
    private const string Person = SpitAndAcidTests.Person;
    private const string Near = "right.portal.1";
    private const string Tower = "right.tower.2";

    /// <summary>All portals but the first of the right side.</summary>
    private const string Others = "left.portal.1,left.portal.2,left.portal.3,right.portal.2,right.portal.3";

    /// <summary>All six portals. It is too long for a test argument, whose name must stay in ASCII.</summary>
    private const string All = Others + "," + Near;

    /// <summary>The dawn of day 2.</summary>
    private const long Dawn = 900_000;

    /// <summary>The dusk of day 2.</summary>
    private const long Dusk = 1_500_000;

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    private static CombatState Combat(FoundationSession session)
    {
        return Root(session: session).Combat;
    }

    private static decimal Standing(FoundationSession session, string id = First)
    {
        return SpitAndAcidTests.Standing(session: session, id: id);
    }

    private static decimal Health(FoundationSession session, string id)
    {
        return CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull().Health;
    }

    private static ZombieRecord Record(FoundationSession session, string id = First)
    {
        return Root(session: session).Campaign.Zombies.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                right: id));
    }

    /// <summary>Gets everything that a record says about the way of the zombie. The stop is a world place.</summary>
    private static (ZombieMode mode, string? destination, string? target, int direction, decimal? stop) Ordered(
            FoundationSession session, string id = First)
    {
        ZombieRecord record = Record(session: session, id: id);
        return (record.Mode, record.DestinationId, record.TargetId, record.Direction, record.StopX + 8000);
    }

    /// <summary>
    /// Gives a run whose only survivor stands far away on the left side, with one zombie of the type that has a lot of
    /// health and trousers.
    /// </summary>
    private static FoundationSession Zombie(string archetype, decimal at, string destroyed = "",
            decimal health = 1000)
    {
        FoundationSession session = Run(destroyed: destroyed);
        Add(session: session, archetype: archetype, at: at, health: health).ShouldBe(expected: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-12", slot: "legs", owner: First);
        return session;
    }

    /// <summary>Builds the completed tower and moves its site to the same x, so its archer stands there.</summary>
    private static void Raise(FoundationSession session, long at)
    {
        _ = SpitAndAcidTests.Raise(session: session, id: Tower, at: at);
        CampOrderTests.EditStructure(session: session, id: Tower, edit: row => row["X"] = at);
    }

    /// <summary>
    /// Gives a run with so many dead zombies in trousers, each killed by the survivor. Their corpses lie side by side.
    /// </summary>
    private static FoundationSession Fallen(int count)
    {
        FoundationSession session = Run();
        SetClock(session: session, at: Dawn + 5000);
        for (int number = 1; number <= count; number++)
        {
            string id = Add(session: session, archetype: "shambler", at: 140_000 + (number * 100), health: 5);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-12", slot: "legs", owner: id);
            Kill(session: session, id: id, sequence: number);
            session.Step(elapsedMilliseconds: 2000);
        }

        return session;
    }

    /// <summary>Gives a run of 1 ms with the survivor on the left side and these destroyed portals.</summary>
    private static FoundationSession Run(string destroyed = "", int people = 1)
    {
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: CampOrderTests.Shifted(contactX: 0),
                definitions: CampSafetyTests.Small(count: people).Definitions, authoredCamp: true,
                destroyedPortals: destroyed.Split(separator: ',', options: StringSplitOptions.RemoveEmptyEntries));
        SpitAndAcidTests.Place(session: session, id: Person, at: -30_000);
        session.Step(elapsedMilliseconds: 1);
        return session;
    }

    private static string Add(FoundationSession session, string archetype, decimal at, string? source = null,
            decimal? health = null)
    {
        return ZombieArchetypeTests.Zombie(session: session, archetype: archetype, x: SpitAndAcidTests.Local(at: at),
                health: health, source: source);
    }

    /// <summary>Gives an armored zombie with exactly 25 kg, which walks at 1.105 u/s.</summary>
    private static FoundationSession Loaded(decimal at)
    {
        FoundationSession session = Run();
        Add(session: session, archetype: "armored", at: at).ShouldBe(expected: First);
        Burden(session: session, meat: 7);
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-08", quantity: 2, owner: First, slot: "backpack",
                x: 3, y: 2);
        RunLocomotion.Load(inventory: Root(session: session).Inventory, definitions: session.Definitions,
                survivorId: First).Weight.ShouldBe(expected: 25);
        return session;
    }

    /// <summary>
    /// Gives the first zombie 11.2 kg of clothes and armor and this many stacks of meat of 2 kg in its backpack. The
    /// seventh stack holds 4 pieces.
    /// </summary>
    private static void Burden(FoundationSession session, int meat)
    {
        foreach ((string item, string slot) in new[]
        {
            ("IT-12", "legs"), ("IT-24", "backpack"), ("IT-20", "body-armor"), ("IT-18", "headwear"),
            ("IT-17", "boots"),
        })
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: item, slot: slot, owner: First);
        }

        for (int stack = 0; stack < meat; stack++)
        {
            _ = CampSaleTests.Carry(session: session, definitionId: "IT-10", quantity: stack == 6 ? 4 : 5,
                    owner: First, slot: "backpack", x: stack % 5, y: stack / 5 * 2);
        }
    }

    private static FoundationSession Shambler(decimal at)
    {
        return Zombie(archetype: "shambler", at: at);
    }

    /// <summary>Adds a bow and 30 arrows in the hands of an archer.</summary>
    private static FoundationSession Archer(decimal at)
    {
        FoundationSession session = Zombie(archetype: "archer", at: at);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: First, quantity: 30);
        return session;
    }

    /// <summary>Lets the dawn act in a step of 1 ms that ends at it.</summary>
    private static void Reach(FoundationSession session, long at)
    {
        SetClock(session: session, at: at - 1);
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: at);
    }

    /// <summary>
    /// Sets the time of a run in the day and sends every zombie home to the nearest portal, as a dawn did before.
    /// </summary>
    private static void Homeward(FoundationSession session, long at)
    {
        SetClock(session: session, at: at);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? row in CampaignRootTests.Rows(root: root, name: "Zombies"))
            {
                row.ShouldNotBeNull()["Mode"] = (int)ZombieMode.Retreat;
                row["DestinationId"] = Near;
            }
        });
        session.Step(elapsedMilliseconds: 0);
    }

    /// <summary>Puts the survivor at a place.</summary>
    private static void Beside(FoundationSession session, decimal at)
    {
        SpitAndAcidTests.Place(session: session, id: Person, at: at);
    }

    /// <summary>Asserts that a dead zombie still has its row, record, death and fatal hit.</summary>
    private static void Kept(FoundationSession session, string id)
    {
        RunPublication root = Root(session: session);
        root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id, right: id)).Health
                .ShouldBe(expected: 0);
        _ = Record(session: session, id: id);
        root.Loot.Deaths.ContainsKey(key: id).ShouldBeTrue();
        root.Combat.FatalHits.Count(predicate: hit => CampOrderTests.Same(left: hit.TargetId, right: id)).ShouldBe(
                expected: 1);
    }

    /// <summary>Takes everything out of the corpses and gives the number of the items.</summary>
    private static int Empty(FoundationSession session, params string[] corpses)
    {
        int before = session.Inventory.Items.Length;
        session.TryEditInventory(edit: (inventory, _, _) =>
        {
            InventoryItem[] roots = [.. inventory.Items.Where(predicate: item => item.Location is CorpseEquipment worn
                    && corpses.Contains(value: worn.CorpseId, comparer: StringComparer.Ordinal))];
            long[] taken = [.. roots.Select(selector: item => item.Id)];
            return inventory.WithItems(items: inventory.Items.RemoveAll(match: item => taken.Contains(value: item.Id)
                    || item.Location is ContainerCell inside && taken.Contains(value: inside.ContainerId)),
                    nextItemId: inventory.NextItemId);
        }).ShouldBeTrue();
        return before - session.Inventory.Items.Length;
    }

    /// <summary>
    /// Lets the survivor kill a zombie that has little health with one blow, as the first act of the player. Then the
    /// survivor is far away again.
    /// </summary>
    private static void Kill(FoundationSession session, string id, long sequence = 1)
    {
        decimal place = Standing(session: session, id: id) - 8500;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Person, x: place);
            CampSafetyTests.Survivor(root: root, id: Person)["Facing"] = 1;
        });
        DamageHit hit = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence).Hits
                .ShouldHaveSingleItem();
        (hit.TargetId, hit.Lethal).ShouldBe(expected: (id, true));
        SpitAndAcidTests.Place(session: session, id: Person, at: -30_000);
    }

    /// <summary>Gives a second session with the same run.</summary>
    private static FoundationSession Copy(FoundationSession session)
    {
        return Load(data: session.CaptureRunSnapshot());
    }

    /// <summary>Goes on in a session from a root that a test settled by hand.</summary>
    private static FoundationSession Continue(RunPublication root)
    {
        return Load(data: ReleaseQueueTests.Bytes(root: root));
    }

    private static FoundationSession Load(byte[] data)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: -30_000);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    /// <summary>Asserts that nothing in the run names the zombie as somebody who is still there or who died.</summary>
    private static void Gone(RunPublication root, string id)
    {
        bool Named(string? other)
        {
            return CampOrderTests.Same(left: other, right: id);
        }

        root.Population.Survivors.Any(predicate: row => Named(other: row.Id)).ShouldBeFalse();
        root.Campaign.Zombies.Any(predicate: row => Named(other: row.Id)).ShouldBeFalse();
        root.World.Hostiles.Any(predicate: row => Named(other: row.Id)).ShouldBeFalse();
        root.Inventory.CarriedBy(survivorId: id).ShouldBeEmpty();
        root.Camp.Guards.Slots.Any(predicate: row => Named(other: row.TargetId)).ShouldBeFalse();
        root.Camp.Guards.Attackers.Any(predicate: row => Named(other: row.SurvivorId)).ShouldBeFalse();
        root.Loot.Deaths.ContainsKey(key: id).ShouldBeFalse();
        root.Combat.FatalHits.Any(predicate: row => Named(other: row.TargetId)).ShouldBeFalse();
        RegularWaveTests.Valid(root: root);
    }

    private static JsonObject Row(JsonObject root, string list)
    {
        return root["Combat"].ShouldNotBeNull()[list].ShouldNotBeNull().AsArray().ShouldHaveSingleItem()
                .ShouldNotBeNull().AsObject();
    }

    /// <summary>Tries every ID that cannot be a zombie of this run as the source of the only row of a list.</summary>
    private static void Forge(FoundationSession session, string list, string problem, Action<JsonObject, string> edit,
            bool clear = false)
    {
        foreach (string id in new[]
        {
            "zombie-7", "zombie-1", "zombie-000000", "zombie-000003", "zombie-0000001", "zombie-+00001",
            "zombie-", "zombie", "Zombie-000001", "zombie-000001 ", "survivor-77", "hostile-a",
        })
        {
            CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
            {
                edit(arg1: Row(root: root, list: list), arg2: id);
                if (clear)
                {
                    root["Combat"].ShouldNotBeNull()["Impacts"] = new JsonArray();
                }
            }, problem: "RUN_SNAPSHOT_" + problem);
        }
    }
}
