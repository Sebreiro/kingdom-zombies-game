using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks that only the job that owns a kind of work goes on with it. Every other survivor with such a record is free
/// in the next step and loses nothing (specification 17.9, Jobs and Night shelter).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampRecordOwnerTests
{
    /// <summary>
    /// Each kind of record has the jobs of the table as its owners. Every other job makes it Idle with the same goods.
    /// The table needs a line for every kind, so a new kind needs a decision.
    /// </summary>
    [Fact]
    public void Record_OfAnotherJob_BecomesIdleWithItsGoods()
    {
        FoundationSession session = Camp();
        long goods = Goods(session: session, id: Second);
        CampPolicyContext context = CampHuntTests.Context(session: session);
        CampBundle bundle = context.Candidate;
        CampPolicyContext marked = context with
        {
            Candidate = bundle.WithCamp(camp: bundle.Camp.WithPeople(people: RunCampPeople.WithJobChange(
                    state: bundle.Camp.People, survivorId: Second))),
        };
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session, id: Second);
        foreach (CampActivityKind kind in Enum.GetValues<CampActivityKind>())
        {
            (string owners, string changing) = _owners[kind];
            foreach (JobRole role in session.Definitions.Camp.Jobs.Roles)
            {
                Decided(context: context, survivor: survivor with { Role = role.Id }, kind: kind, goods: goods,
                        owners: owners);
                Decided(context: marked, survivor: survivor with { Role = role.Id }, kind: kind, goods: goods,
                        owners: changing);
            }
        }
    }

    /// <summary>
    /// In a running camp a gatherer with the record of a worker is free after one step: it holds its goods and does
    /// not walk on. Then it brings the goods to the stash.
    /// </summary>
    [Fact]
    public void Step_GathererWithTheRecordOfAWorker_IsFreeAndBringsItsGoods()
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: 9000, role: "gatherer");
        long goods = Goods(session: session, id: Second);
        int stock = Stock(session: session, definition: Scraps);
        Record(session: session, id: Second, kind: CampActivityKind.Building, target: Main, cargo: goods);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Idle, null, 0));
        CampSafetyTests.Intent(session: session, id: Second).ShouldBe(expected: 0);
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [goods]);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Scraps) == stock + 2,
                limit: 10);
    }

    private const string All = Civilians + ",melee-warrior,warrior-archer";
    private const string Civilians = "unassigned,gatherer,hunter,worker,lumberjack,workshop-master";
    private const string Producers = "gatherer,hunter,lumberjack";

    /// <summary>The owners of each kind of record: without and with an open job change.</summary>
    private static readonly Dictionary<CampActivityKind, (string owners, string changing)> _owners = new()
    {
        [CampActivityKind.Gathering] = ("gatherer", "gatherer"),
        [CampActivityKind.Foraging] = ("gatherer", "gatherer"),
        [CampActivityKind.Hunting] = ("hunter", "hunter"),
        [CampActivityKind.Sawing] = ("lumberjack", "lumberjack"),
        [CampActivityKind.Crafting] = ("workshop-master", "workshop-master"),
        [CampActivityKind.Delivering] = (Producers, Producers),
        [CampActivityKind.Building] = ("worker", "worker"),
        [CampActivityKind.Repairing] = ("worker", "worker"),
        [CampActivityKind.Clearing] = ("worker", "worker"),
        [CampActivityKind.Returning] = ("unassigned,worker", All),
        [CampActivityKind.Depositing] = (string.Empty, All),
        [CampActivityKind.Fleeing] = (Civilians, Civilians),
        [CampActivityKind.Retreating] = (Civilians, Civilians),
        [CampActivityKind.Idle] = (All, All),
        [CampActivityKind.Hauling] = (All, All),
        [CampActivityKind.Eating] = (All, All),
        [CampActivityKind.RestockingFood] = (All, All),
        [CampActivityKind.RestockingArrows] = (All, All),
        [CampActivityKind.CollectingEquipment] = (All, All),
        [CampActivityKind.WaitingForEquipment] = (All, All),
        [CampActivityKind.Guarding] = (All, All),
        [CampActivityKind.Defending] = (All, All),
        [CampActivityKind.Sheltering] = (All, All),
        [CampActivityKind.Mustering] = (All, All),

        // The campaign owns these two: it leads each member of an order and makes everybody else idle, for every job.
        [CampActivityKind.Assaulting] = (All, All),
        [CampActivityKind.AssaultReturning] = (All, All),
    };

    private static void Decided(CampPolicyContext context, RunSurvivor survivor, CampActivityKind kind, long goods,
            string owners)
    {
        CampPolicyOutcome? outcome = RecordOwner.Decide(context: context, survivor: survivor,
                activity: new CampActivity(survivorId: Second, kind: kind, targetId: "test", stage: 0, reason: null,
                        cargo: [goods], decidedAt: 7));
        string row = kind + " " + survivor.Role;
        if (owners.Split(separator: ',').Contains(value: survivor.Role, comparer: StringComparer.Ordinal))
        {
            outcome.ShouldBeNull(customMessage: row);
            return;
        }

        CampActivity ended = outcome.ShouldNotBeNull(customMessage: row).Activity;
        (ended.Kind, ended.TargetId, ended.Stage, ended.DecidedAt, outcome.TargetX).ShouldBe(
                expected: (CampActivityKind.Idle, null, 0, 7L, null), customMessage: row);
        ended.Cargo.ShouldBe(expected: [goods]);
    }
}
