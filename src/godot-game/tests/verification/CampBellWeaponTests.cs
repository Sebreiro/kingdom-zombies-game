using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks which weapon a survivor fights with after the bell (specification 17.9, Weapons at the bell). The damage:
/// fists 8, knife 10, hammer 14, club 18, axe 22, bow 22, machete 26.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBellWeaponTests
{
    /// <summary>
    /// A survivor beside the stash takes a club when it does more damage than everything it has, else a bow with
    /// arrows, else nothing. Equal damage is not more, so a lumberjack keeps its axe. An own bow without arrows gets
    /// arrows and no second weapon. Nobody gives anything up for the weapon: it still has all its things.
    /// </summary>
    [Theory]
    [InlineData("unassigned", "", "", "", "IT-04", true)]
    [InlineData("unassigned", "IT-03", "", "", "IT-03,IT-04", true)]
    [InlineData("unassigned", "", "", "IT-04", "IT-02,IT-07", true)]
    [InlineData("unassigned", "", "", "IT-04,IT-02", "", false)]
    [InlineData("worker", "IT-25", "", "", "IT-04,IT-25", true)]
    [InlineData("worker", "IT-25", "", "IT-04", "IT-02,IT-07", true)]
    [InlineData("worker", "IT-25", "", "IT-04,IT-07", "IT-25", false)]
    [InlineData("lumberjack", "IT-26", "", "", "IT-26", false)]
    [InlineData("hunter", "IT-07", "", "", "IT-02,IT-07", true)]
    [InlineData("hunter", "IT-07", "IT-02", "", "IT-02,IT-07", false)]
    public void Bell_AtTheStash_GivesTheStrongestWeapon(string role, string left, string right, string missing,
            string hands, bool borrowed)
    {
        FoundationSession session = Ready(role: role, left: left, right: right, missing: missing);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        string.Join(separator: ',', values: Hands(session: session, id: Second)).ShouldBe(expected: hands);
        Borrower(session: session).ShouldBe(expected: borrowed);
        foreach (string own in (string[])[left, right])
        {
            if (own.Length > 0)
            {
                Carried(session: session, id: Second, definition: own).ShouldBeGreaterThan(expected: 0,
                        customMessage: own);
            }
        }
    }

    /// <summary>With a borrowed bow come 20 arrows.</summary>
    [Fact]
    public void Bell_BorrowedBow_ComesWithTwentyArrows()
    {
        FoundationSession session = Ready(role: "unassigned", missing: "IT-04");
        int arrows = Stock(session: session, definition: "IT-02");
        foreach (string id in (string[])[Third, Fourth, Fifth, Sixth])
        {
            CampReservesTests.Place(session: session, survivorId: id, x: -11_900);
        }

        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Carried(session: session, id: Second, definition: "IT-02").ShouldBe(expected: 20);
        Stock(session: session, definition: "IT-02").ShouldBe(expected: arrows - 20);
    }

    /// <summary>
    /// A stronger weapon in the own pack comes into the hand first. It is not borrowed, so nothing is taken from the
    /// stash and nothing goes there after the alarm.
    /// </summary>
    [Fact]
    public void Bell_StrongerWeaponInThePack_IsDrawnAndKept()
    {
        FoundationSession session = Ready(role: "gatherer", left: "IT-03");
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "backpack", definitionId: "IT-23");
        long machete = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-05",
                quantity: 1);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-03", "IT-05"]);
        Borrower(session: session).ShouldBeFalse();
        Calm(session: session);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Stepped(session: session);
        session.Inventory.PathTo(itemId: machete).ShouldNotBeNull().IsCarriedBy(survivorId: Second).ShouldBeTrue();
    }

    /// <summary>
    /// A weapon needs room for what the hands hold. A worker with two full hands and a full pack takes nothing and
    /// drops nothing.
    /// </summary>
    [Fact]
    public void Bell_NoRoomForTheOldThings_NothingIsTaken()
    {
        FoundationSession session = Ready(role: "worker", left: "IT-25", right: "IT-03");
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-03", "IT-25"]);
        Borrower(session: session).ShouldBeFalse();
        Carried(session: session, id: Second, definition: Scraps).ShouldBe(expected: 60);
    }

    /// <summary>A weapon that the survivor carries as goods of the camp is no weapon of its own.</summary>
    [Fact]
    public void Bell_WeaponInTheGoods_IsNotUsed()
    {
        FoundationSession session = Ready(role: "unassigned", missing: "IT-04,IT-07");
        long knife = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-03",
                quantity: 1);
        Record(session: session, id: Second, kind: CampActivityKind.Idle, cargo: knife);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Hands(session: session, id: Second).ShouldBeEmpty();
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [knife]);
    }

    /// <summary>
    /// A survivor away from the stash walks there for its weapon, takes it once and then goes to its post.
    /// </summary>
    [Fact]
    public void Bell_FarFromTheStash_FetchesTheWeaponFirst()
    {
        FoundationSession session = Ready(role: "unassigned", x: 11_000);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Mustering, RunWorld.StashId, 0));
        Borrower(session: session).ShouldBeFalse();
        CampHuntTests.Until(session: session, done: () => Borrower(session: session), limit: 6);
        for (int step = 0; step < 5; step++)
        {
            Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Mustering, null, 0));
            Hands(session: session, id: Second).ShouldBe(expected: ["IT-04"]);
            CampHuntTests.Stepped(session: session);
        }
    }

    /// <summary>
    /// When others have taken the last weapons before the survivor is at the stash, it goes to its post without one.
    /// It is no borrower, because it took nothing.
    /// </summary>
    [Fact]
    public void Bell_WeaponsGoneOnTheWay_GoesToThePostWithoutOne()
    {
        FoundationSession session = Ready(role: "unassigned", x: 11_000);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        CampRolesTests.Withdraw(session: session, definitions: ["IT-04", "IT-07"]);
        for (int step = 0; step < 6; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Mustering, null, 0));
        }

        Hands(session: session, id: Second).ShouldBeEmpty();
        Borrower(session: session).ShouldBeFalse();
    }

    /// <summary>
    /// Nobody walks to the stash when a zombie is near it. The survivor goes to its post at once with what it has.
    /// </summary>
    [Fact]
    public void Bell_WayToTheStashIsNotSafe_GoesToThePost()
    {
        FoundationSession session = Ready(role: "unassigned", x: -9000);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 11_500);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Mustering, null, 0));
        CampSafetyTests.Intent(session: session, id: Second).ShouldBe(expected: 1);
        Hands(session: session, id: Second).ShouldBeEmpty();
    }

    /// <summary>
    /// A survivor that has taken its weapon does not come to the stash a second time, also when the weapon breaks and
    /// the stash has bows that are better than its fists.
    /// </summary>
    [Fact]
    public void Bell_BorrowedWeaponBreaks_NobodyFetchesASecondOne()
    {
        FoundationSession session = Ready(role: "unassigned");
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: 11_000);
        long club = session.Inventory.CarriedBy(survivorId: Second).Single(predicate: item => CampSafetyTests.Same(
                left: item.DefinitionId, right: "IT-04")).Id;
        CampSafetyTests.Seed(session: session, edit: root => root["Inventory"].ShouldNotBeNull()["Items"]
                .ShouldNotBeNull().AsArray().Single(predicate: item => item.ShouldNotBeNull()["Id"].ShouldNotBeNull()
                        .GetValue<long>() == club).ShouldNotBeNull()["Condition"] = 0);
        Stock(session: session, definition: "IT-07").ShouldBeGreaterThan(expected: 0);
        for (int step = 0; step < 6; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Mustering, null, 0));
        }

        Hands(session: session, id: Second).ShouldBe(expected: ["IT-04"]);
    }

    /// <summary>
    /// A worker for which the stash has nothing better fights with its hammer, and the hammer wears from the hits.
    /// </summary>
    [Fact]
    public void Bell_WorkerWithoutABetterWeapon_FightsWithTheHammer()
    {
        FoundationSession session = Ready(role: "worker", left: "IT-25", missing: "IT-04,IT-07");
        Alarm(session: session);
        CampSafetyTests.Threat(session: session, id: "zombie", x: -1500);
        CampHuntTests.Until(session: session, done: () => session.Inventory.CarriedBy(survivorId: Second).Single(
                predicate: item => CampSafetyTests.Same(left: item.DefinitionId, right: "IT-25")).Condition < 150,
                limit: 5);
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-25"]);
    }

    /// <summary>
    /// The costly trial of a weapon runs once while nothing changes: not again for the same things, but again for a
    /// new thing, another job, other goods and after 20 seconds.
    /// </summary>
    [Fact]
    public void Trial_IsAskedAgainOnlyWhenSomethingChanged()
    {
        FoundationSession session = Ready(role: "unassigned");
        var trials = new CampTrials();
        int asked = 0;
        CampBundle bundle = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session, id: Second);
        void Ask(long now, int expected, RunSurvivor? who = null, CampBundle? on = null, params long[] cargo)
        {
            var interval = new CampInterval(previous: now - 1000, now: now, definitions: session.Definitions);
            _ = trials.Ask(context: new CampPolicyContext(candidate: on ?? bundle, interval: interval, night: false,
                    nightfallAt: null), survivor: who ?? survivor, activity: new CampActivity(survivorId: Second,
                            kind: CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: [.. cargo],
                            decidedAt: null), question: "test", trial: () => ++asked);
            asked.ShouldBe(expected: expected);
        }

        Ask(now: 1000, expected: 1);
        Ask(now: 2000, expected: 1);
        Ask(now: 3000, expected: 2, who: survivor with { Role = "gatherer" });
        Ask(now: 4000, expected: 3);
        Ask(now: 5000, expected: 4, cargo: 1);
        CampRolesTests.Stock(session: session, definition: "IT-04", quantity: 1);
        CampBundle stocked = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        Ask(now: 6000, expected: 5, on: stocked);
        for (long now = 7000; now < 26_000; now += 1000)
        {
            Ask(now: now, expected: 5, on: stocked);
        }

        Ask(now: 26_000, expected: 6, on: stocked);
    }

    /// <summary>Is true when survivor-02 is on the list of the borrowers.</summary>
    private static bool Borrower(FoundationSession session)
    {
        return CampSafetyTests.Root(session: session).Camp.Works.Borrowers.Contains(item: Second,
                equalityComparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Starts the camp with survivor-02 at x in the job with these things in its hands, and with a stash without the
    /// missing kinds. The others stand at the fire with nothing in their hands.
    /// </summary>
    private static FoundationSession Ready(string role, string left = "", string right = "", string missing = "",
            long x = -2000)
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: x, role: role);
        foreach ((string slot, string item) in new[] { ("left-hand", left), ("right-hand", right) })
        {
            if (item.Length > 0)
            {
                _ = SurvivorsMeleeTests.Equip(session: session, id: item, slot: slot, owner: Second);
            }
        }

        CampRolesTests.Withdraw(session: session, definitions: missing.Length == 0 ? [] : missing.Split(
                separator: ','));
        return session;
    }
}
