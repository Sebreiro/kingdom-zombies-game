using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the bell: who may ring it, who answers it, where the people stand, how they fight and when the alarm is
/// over (specification 17.9, Bell and End of the alarm). <see cref="CampBellWeaponTests"/> has the borrowed weapons and
/// <see cref="CampBellReturnTests"/> their way back.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBellTests
{
    /// <summary>
    /// A player at the main building rings for nothing: the alarm starts at that moment and the event names the main
    /// building. The row of the camp page has no price.
    /// </summary>
    [Fact]
    public void Ring_AtTheMainBuilding_StartsTheAlarmForNoMoney()
    {
        FoundationSession session = Camp();
        CampHuntTests.Stepped(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 5);
        CampActionEligibility row = CampRepairTests.Rows(session: session, kind: "camp-bell").ShouldHaveSingleItem();
        (row.TargetId, row.Price, row.Status).ShouldBe(expected: (Main, null, CampActionStatus.Accepted));
        Alarm(session: session);
        CampAlarm alarm = CampSafetyTests.Root(session: session).Camp.Works.Alarm.ShouldNotBeNull();
        (alarm.RungAt, alarm.QuietSince).ShouldBe(expected: (1000L, 1000L));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 5);
        Told(session: session, kind: CampEventKind.AlarmRung).ShouldBe(expected: [(1000L, Main)]);
    }

    /// <summary>
    /// A guest rings the bell as the host does, and the world that both players get has the sign and one ring. A ring
    /// of the host in the same alarm is refused. The end of the alarm is in that world too. The world tells an event
    /// for 10 seconds, so the ring is gone from it when the alarm ends after 20 seconds.
    /// </summary>
    [Fact]
    public void Ring_ByAGuest_BothPlayersGetTheAlarm()
    {
        FoundationSession session = Camp();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: 4001);
        Ring(session: session, controller: guest).ShouldBe(expected: (CampActionStatus.OutOfReach, false));
        Sign(session: session).ShouldBeFalse();
        CampReservesTests.Place(session: session, survivorId: Second, x: 2000);
        Ring(session: session, sequence: 2, controller: guest).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Sign(session: session).ShouldBeTrue();
        Heard(session: session).ShouldBe(expected: ["AlarmRung"]);
        Ring(session: session).ShouldBe(expected: (CampActionStatus.AlarmActive, false));
        Heard(session: session).ShouldBe(expected: ["AlarmRung"]);
        Calm(session: session);
        Sign(session: session).ShouldBeFalse();
        Heard(session: session).ShouldBe(expected: ["AlarmEnded"]);
    }

    /// <summary>Two players ring at the same moment: one of them starts the alarm, and the bell rings once.</summary>
    [Fact]
    public async Task Ring_ByTwoPlayersAtOnce_StartsOneAlarm()
    {
        FoundationSession session = Camp();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: 2000);
        Task<(CampActionStatus status, bool replayed)> host = Task.Run(function: () => Ring(session: session));
        Task<(CampActionStatus status, bool replayed)> other = Task.Run(function: () => Ring(session: session,
                controller: guest));
        (await Task.WhenAll(tasks: [host, other])).ShouldBe(expected: [(CampActionStatus.Accepted, false),
            (CampActionStatus.AlarmActive, false)], ignoreOrder: true);
        Heard(session: session).ShouldBe(expected: ["AlarmRung"]);
    }

    /// <summary>
    /// A second ring, a ring from too far away and a ring with a wrong request change nothing. The row of the camp
    /// page has the same answer.
    /// </summary>
    [Theory]
    [InlineData(-2000, true, "{}", nameof(CampActionStatus.AlarmActive))]
    [InlineData(4001, false, "{}", nameof(CampActionStatus.OutOfReach))]
    [InlineData(-4001, true, "{}", nameof(CampActionStatus.OutOfReach))]
    [InlineData(-2000, false, "{\"Site\":\"main\"}", nameof(CampActionStatus.InvalidAction))]
    [InlineData(-2000, false, "[]", nameof(CampActionStatus.InvalidAction))]
    public void Ring_NotPossible_ChangesNothing(int x, bool active, string request, string expected)
    {
        FoundationSession session = Camp();
        if (active)
        {
            Alarm(session: session);
        }

        CampReservesTests.Place(session: session, survivorId: Owner, x: x);
        RunPublication before = CampSafetyTests.Root(session: session);
        CampActionStatus status = Enum.Parse<CampActionStatus>(value: expected);
        Ring(session: session, sequence: 2, request: request).ShouldBe(expected: (status, false));
        CampSafetyTests.Root(session: session).ShouldBeSameAs(expected: before);
        if (status != CampActionStatus.InvalidAction)
        {
            CampRepairTests.Rows(session: session, kind: "camp-bell").Single().Status.ShouldBe(expected: status);
        }
    }

    /// <summary>
    /// The bell wakes everybody who sleeps: in the next step all are outside and answer it. The guards and the
    /// survivor of the player do what they did.
    /// </summary>
    [Fact]
    public void Ring_AtNight_EverySleeperGetsUp()
    {
        FoundationSession session = Asleep();
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBe(expected: Main, customMessage: id);
        }

        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
            Doing(session: session, id: id).ShouldBe(expected: (CampActivityKind.Mustering, null, 0),
                    customMessage: id);
        }

        CampSafetyTests.Root(session: session).Camp.People.ActivityOf(survivorId: Owner).ShouldBeNull();
    }

    /// <summary>
    /// By day the bell ends all work: a lumberjack leaves the sawmill, a hauler gives its pile free and turns back,
    /// and everybody without work comes too. A guard does not muster, because it guards already.
    /// </summary>
    [Fact]
    public void Ring_ByDay_EndsTheWorkOfEverybodyButTheGuards()
    {
        FoundationSession session = Camp();
        string sawmill = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Third);
        CampCrew.Employ(session: session, role: "worker", ids: Fifth);
        CampReservesTests.Place(session: session, survivorId: Third, x: 13_100);
        CampReservesTests.Place(session: session, survivorId: Fourth, x: -2000, role: "melee-warrior");
        _ = CampCrew.Give(session: session, survivorId: Fourth, item: "IT-04");
        _ = CampRolesTests.HaulingTrip(session: session, id: Second, role: "unassigned");
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Same(
                left: Inside(session: session, id: Third), right: sawmill), limit: 5);
        CampSafetyTests.Root(session: session).Camp.People.Reservations.Length.ShouldBe(expected: 1);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        foreach (string id in (string[])[Second, Third, Fifth, Sixth])
        {
            Doing(session: session, id: id).kind.ShouldBe(expected: CampActivityKind.Mustering, customMessage: id);
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
        }

        CampSafetyTests.Root(session: session).Camp.People.Reservations.ShouldBeEmpty();
        Doing(session: session, id: Fourth).kind.ShouldNotBe(expected: CampActivityKind.Mustering);
    }

    /// <summary>
    /// The people stand at the wall nearest to the zombie, on the inner side of it, as guards do. With no zombie on
    /// explored ground it is the wall nearest to themselves, here the left one. Without a wall they stand 9 u from the
    /// main building, on the same side.
    /// </summary>
    [Theory]
    [InlineData(45_000, true, "right.wall.1", 22_000)]
    [InlineData(-45_000, true, "left.wall.1", -22_000)]
    [InlineData(45_000, false, "left.wall.1", -22_000)]
    [InlineData(null, true, "left.wall.1", -22_000)]
    [InlineData(30_000, true, null, 9000)]
    [InlineData(-30_000, true, null, -9000)]
    [InlineData(30_000, false, null, -9000)]
    [InlineData(null, true, null, -9000)]
    public void Alarm_EverybodyStandsAtThePostNearestToTheKnownZombie(int? zombie, bool explored, string? wall,
            int post)
    {
        FoundationSession session = Camp();
        if (explored)
        {
            Explore(session: session, from: -120_000, to: 120_000);
        }

        foreach (string id in (string[])(wall is null ? [] : ["left.wall.1", "right.wall.1"]))
        {
            CampRepairTests.Completed(session: session, id: id, tier: 1);
        }

        if (zombie is { } x)
        {
            CampSafetyTests.Threat(session: session, id: "zombie", x: x);
        }

        Alarm(session: session);
        CampHuntTests.Until(session: session, done: () => _others.All(predicate: id => Math.Abs(
                value: CampSafetyTests.Position(session: session, id: id) - post) <= 3000), limit: 15);
        CampHuntTests.Stepped(session: session);
        foreach (string id in _others)
        {
            Doing(session: session, id: id).ShouldBe(expected: (CampActivityKind.Mustering, wall, 0),
                    customMessage: id);
        }
    }

    /// <summary>
    /// The bell does not show where a hidden zombie is. The one on the left is nearer, but nobody has seen the ground
    /// where it stands, so the people go to the right, toward the one that they know. As soon as the ground on the left
    /// is explored, they go there.
    /// </summary>
    [Fact]
    public void Alarm_NearerZombieOnUnexploredGround_DoesNotCount()
    {
        FoundationSession session = Camp();
        Explore(session: session, from: -26_000, to: 60_000);
        CampSafetyTests.Threat(session: session, id: "hidden", x: -36_000);
        CampSafetyTests.Threat(session: session, id: "known", x: 58_000);
        Alarm(session: session);
        CampHuntTests.Until(session: session, done: () => _others.All(predicate: id => Math.Abs(
                value: CampSafetyTests.Position(session: session, id: id) - 9000) <= 3000), limit: 15);
        CampHuntTests.Stepped(session: session);
        Explore(session: session, from: -60_000, to: 60_000);
        CampHuntTests.Until(session: session, done: () => _others.All(predicate: id => Math.Abs(
                value: CampSafetyTests.Position(session: session, id: id) + 9000) <= 3000), limit: 15);
    }

    /// <summary>
    /// A zombie within 12 u is attacked: the people walk to it and strike until it is dead. Nobody flees, and they
    /// go back to their post.
    /// </summary>
    [Fact]
    public void Alarm_ZombieNear_EverybodyAttacksIt()
    {
        FoundationSession session = Camp();
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 2000);
        CampHuntTests.Stepped(session: session);
        foreach (string id in _others)
        {
            Doing(session: session, id: id).ShouldBe(expected: (CampActivityKind.Defending, "zombie",
                    AlarmDuty.Answered), customMessage: id);
            CampSafetyTests.Intent(session: session, id: id).ShouldBe(expected: 1, customMessage: id);
        }

        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Root(session: session).World.Hostiles
                .IsEmpty, limit: 15);
        CampHuntTests.Stepped(session: session);
        foreach (string id in _others)
        {
            Doing(session: session, id: id).kind.ShouldBe(expected: CampActivityKind.Mustering, customMessage: id);
        }
    }

    /// <summary>
    /// A hungry survivor eats the food it carries during the alarm. Without food it does not go to the stash for
    /// some, but stays with the others. Rest heals 2 a second after five safe seconds, so in the sixth second it gains
    /// 2 health and nothing more.
    /// </summary>
    [Fact]
    public void Alarm_HungrySurvivor_EatsWhatItCarriesAndFetchesNothing()
    {
        FoundationSession session = Camp();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-10", quantity: 2);
        foreach (string id in (string[])[Second, Third])
        {
            session.TryUpdateVitals(survivorId: id, health: 40, stamina: 100).ShouldBeTrue();
        }

        int meat = Stock(session: session, definition: "IT-10");
        Alarm(session: session);
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: "IT-10")
                < 2, limit: 5);
        for (int step = 0; step < 5; step++)
        {
            Doing(session: session, id: Third).kind.ShouldBe(expected: CampActivityKind.Mustering);
            CampHuntTests.Stepped(session: session);
        }

        SurvivorsMeleeTests.Survivor(session: session, id: Third).Health.ShouldBe(expected: 42);
        Stock(session: session, definition: "IT-10").ShouldBe(expected: meat);
    }

    /// <summary>
    /// Nightfall does not end the alarm and sends nobody inside: the alarm ends 20 seconds after the ring, as by day.
    /// Then the people bring the weapons back and go to sleep in the same night.
    /// </summary>
    [Fact]
    public void Alarm_Nightfall_SendsNobodyInsideUntilItIsOver()
    {
        FoundationSession session = Camp();
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 5000);
        Alarm(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampSafetyTests.Root(session: session).Camp.Clock.Night.ShouldBeTrue();
        for (int step = 0; step < 15; step++)
        {
            Alarmed(session: session).ShouldBeTrue(customMessage: $"step {step}");
            foreach (string id in _others)
            {
                Inside(session: session, id: id).ShouldBeNull(customMessage: id);
            }

            CampHuntTests.Stepped(session: session);
        }

        Alarmed(session: session).ShouldBeFalse();
        Told(session: session, kind: CampEventKind.AlarmEnded).ShouldBe(expected: [(Dusk + 15_000L, Main)]);
        Sleep(session: session, ids: _others);
        foreach (string id in _others)
        {
            Hands(session: session, id: id).ShouldBeEmpty(customMessage: id);
        }
    }

    /// <summary>
    /// The alarm ends by itself 20 seconds after it was rung in a quiet camp, and the event names the main building.
    /// Everybody is free again as soon as its weapon is back in the stash.
    /// </summary>
    [Fact]
    public void Alarm_QuietCamp_EndsAfterTwentySeconds()
    {
        FoundationSession session = Camp();
        Alarm(session: session);
        for (int step = 0; step < 19; step++)
        {
            CampHuntTests.Stepped(session: session);
            Alarmed(session: session).ShouldBeTrue(customMessage: $"step {step}");
        }

        CampHuntTests.Stepped(session: session);
        Alarmed(session: session).ShouldBeFalse();
        Told(session: session, kind: CampEventKind.AlarmEnded).ShouldBe(expected: [(20_000L, Main)]);
        CampHuntTests.Until(session: session, done: () => _others.All(predicate: id => Doing(session: session, id: id)
                == (CampActivityKind.Idle, null, 0)), limit: 5);
        _others.ShouldAllBe(elementPredicate: id => Hands(session: session, id: id).Length == 0);

        Ring(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
    }

    /// <summary>
    /// The quiet time starts only when no zombie is in the camp or within 30 u of its borders, and a zombie that
    /// comes back starts it again. The borders are at 12 u here, so 42 u is still near.
    /// </summary>
    [Fact]
    public void Alarm_ZombieNearTheBorder_KeepsItGoing()
    {
        FoundationSession session = Camp();
        CampSafetyTests.Threat(session: session, id: "zombie", x: 42_000);
        Alarm(session: session);
        CampSafetyTests.Root(session: session).Camp.Works.Alarm.ShouldNotBeNull().QuietSince.ShouldBeNull();
        CampSafetyTests.StepTo(session: session, elapsed: 60_000);
        Alarmed(session: session).ShouldBeTrue();
        Leave(session: session, hostile: "zombie");
        CampSafetyTests.StepTo(session: session, elapsed: 61_000);
        CampWorksites.Go(session: session, seconds: 14);
        CampSafetyTests.Threat(session: session, id: "second", x: -42_000);
        CampHuntTests.Stepped(session: session);
        Leave(session: session, hostile: "second");
        CampSafetyTests.StepTo(session: session, elapsed: 77_000);
        CampWorksites.Go(session: session, seconds: 19);
        CampSafetyTests.StepTo(session: session, elapsed: 96_999);
        Alarmed(session: session).ShouldBeTrue();
        CampSafetyTests.StepTo(session: session, elapsed: 97_000);
        Alarmed(session: session).ShouldBeFalse();
    }

    /// <summary>
    /// The main building falls while the alarm is on. This is the defeat: the run stops at once with the alarm on and
    /// everybody at the defence, and no time passes any more. Its bell cannot ring, its row says why, and a ring is
    /// refused like every other action.
    /// </summary>
    [Fact]
    public void Alarm_MainBuildingFalls_StopsWithTheRun()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 1);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 42_000);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Root(session: session).Campaign.Ended.ShouldBeFalse();
        CampWorksites.Fall(session: session, id: RunCampSites.MainId);
        RunPublication lost = CampSafetyTests.Root(session: session);
        lost.Campaign.Outcome.ShouldBe(expected: CampDefeatTests.Lost(at: 1000, main: true, people: false));
        session.Step(elapsedMilliseconds: 60_000);
        CampRepairTests.Rows(session: session, kind: "camp-bell").ShouldHaveSingleItem().Status.ShouldBe(
                expected: CampActionStatus.Destroyed);
        Ring(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.AccessLost, false));
        CampSafetyTests.Root(session: session).ShouldBeSameAs(expected: lost);
        Alarmed(session: session).ShouldBeTrue();
        foreach (string id in _others)
        {
            Doing(session: session, id: id).kind.ShouldBe(expected: CampActivityKind.Mustering, customMessage: id);
        }

        Told(session: session, kind: CampEventKind.AlarmEnded).ShouldBeEmpty();
    }

    /// <summary>
    /// The alarm goes on while a zombie is near, and everybody defends. It ends after 20 quiet seconds, with one event.
    /// </summary>
    [Fact]
    public void Alarm_ZombieLeavesLate_EndsAfterTheQuietTime()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 1);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 42_000);
        Alarm(session: session);
        CampWorksites.Go(session: session, seconds: 30);
        Alarmed(session: session).ShouldBeTrue();
        foreach (string id in _others)
        {
            Doing(session: session, id: id).kind.ShouldBe(expected: CampActivityKind.Mustering, customMessage: id);
        }

        Leave(session: session, hostile: "zombie");
        CampSafetyTests.StepTo(session: session, elapsed: 31_000);
        CampWorksites.Go(session: session, seconds: 19);
        CampSafetyTests.StepTo(session: session, elapsed: 50_999);
        Alarmed(session: session).ShouldBeTrue();
        Told(session: session, kind: CampEventKind.AlarmEnded).ShouldBeEmpty();
        CampSafetyTests.StepTo(session: session, elapsed: 51_000);
        Alarmed(session: session).ShouldBeFalse();
        Told(session: session, kind: CampEventKind.AlarmEnded).ShouldBe(expected: [(51_000L, Main)]);
    }

    /// <summary>A zombie counts up to 30 u outside each border and not one step farther.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(42_000, true)]
    [InlineData(42_001, false)]
    [InlineData(-42_000, true)]
    [InlineData(-42_001, false)]
    public void Alarm_RangeOfThirtyUnits_IsInclusive(int x, bool near)
    {
        FoundationSession session = Camp();
        AlarmWatch.Threatened(world: CampSafetyTests.Root(session: session).World, definitions: session.Definitions)
                .ShouldBeFalse();
        CampSafetyTests.Threat(session: session, id: "zombie", x: x);
        AlarmWatch.Threatened(world: CampSafetyTests.Root(session: session).World, definitions: session.Definitions)
                .ShouldBe(expected: near);
    }

    /// <summary>A recruit that is bought during the alarm answers it too.</summary>
    [Fact]
    public void Alarm_NewRecruit_Answers()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        Alarm(session: session);
        CampRecruitTests.Recruit(session: session, sequence: 2).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: "survivor-07").kind.ShouldBe(expected: CampActivityKind.Mustering);
    }

    /// <summary>A record of an alarm that is over ends in the next step.</summary>
    [Fact]
    public void NoAlarm_LeftOverMusteringRecord_Ends()
    {
        FoundationSession session = Camp();
        Record(session: session, id: Second, kind: CampActivityKind.Mustering);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
    }

    /// <summary>
    /// By day a survivor with a full pack walks to the stash to make room for its goods. At night and during an
    /// alarm nobody makes this walk.
    /// </summary>
    [Fact]
    public void FullPack_AtNightAndInAnAlarm_NobodyWalksToMakeRoom()
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: 9000, role: "gatherer");
        _ = Goods(session: session, id: Second);
        CampBundle day = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        CampBundle night = day.WithCamp(camp: CampSafetyTests.Night(camp: day.Camp));
        CampBundle alarm = day.WithCamp(camp: day.Camp.WithWorks(works: day.Camp.Works.WithAlarm(
                alarm: new CampAlarm(rungAt: 0, quietSince: 0))));
        Room(session: session, bundle: day).Walk.ShouldNotBeNull().Activity.TargetId.ShouldBe(
                expected: RunWorld.StashId);
        foreach (CampBundle bundle in (CampBundle[])[night, alarm])
        {
            RoomPlan plan = Room(session: session, bundle: bundle);
            plan.Walk.ShouldBeNull();
            plan.Fits.ShouldBeFalse();
        }
    }

    private static readonly string[] _others = [Second, Third, Fourth, Fifth, Sixth];

    /// <summary>
    /// Makes this ground the explored one. The people add what they see around themselves, 24 u on both sides.
    /// </summary>
    private static void Explore(FoundationSession session, long from, long to)
    {
        CampSafetyTests.Seed(session: session, edit: root => CampaignRootTests.Section(root: root)["Explored"] =
                new JsonArray(items: [new JsonObject
                {
                    ["From"] = from,
                    ["To"] = to,
                }]));
    }

    /// <summary>Asks for room for something that fits only when the goods of survivor-02 are gone.</summary>
    private static RoomPlan Room(FoundationSession session, CampBundle bundle)
    {
        CampPolicyContext context = CampHuntTests.Context(session: session, night: bundle.Camp.Clock.Night) with
        {
            Candidate = bundle,
        };
        return PackRoom.Plan(context: context, survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second),
                activity: bundle.Camp.People.ActivityOf(survivorId: Second).ShouldNotBeNull(), goods: "test",
                fits: inventory => !inventory.CarriedBy(survivorId: Second).Any(predicate: item =>
                        CampSafetyTests.Same(left: item.DefinitionId, right: Scraps)));
    }

    /// <summary>Reads the sign of the alarm from the world that every player gets.</summary>
    private static bool Sign(FoundationSession session)
    {
        return Public(session: session, collection: "Works").Single(predicate: row => CampSafetyTests.Same(
                left: row.GetProperty(propertyName: "Id").GetString(), right: Main))
                .GetProperty(propertyName: "Alarm").GetBoolean();
    }

    /// <summary>Lists the events of the bell in the world that every player gets.</summary>
    private static string[] Heard(FoundationSession session)
    {
        return [.. Public(session: session, collection: "CampEvents").Select(selector: row => row.GetProperty(
                propertyName: "Kind").GetString().ShouldNotBeNull()).Where(predicate: kind => kind.StartsWith(
                        value: "Alarm", comparisonType: StringComparison.Ordinal))];
    }

    private static JsonElement[] Public(FoundationSession session, string collection)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: collection)
                .EnumerateArray()];
    }

    /// <summary>Lists the time and the subject of every event of the kind.</summary>
    private static (long at, string subject)[] Told(FoundationSession session, CampEventKind kind)
    {
        return [.. CampSafetyTests.Root(session: session).Camp.Events.Where(predicate: item => item.Kind == kind)
                .Select(selector: item => (item.At, item.Subject))];
    }
}
