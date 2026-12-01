using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves unassigned worker dispatch for paid work (R14, NPC-07): DT-07 ranks, nearest then ordinal ID, at most three
/// claims per task, overrides first, replacement on the same order, the fireside return and the site waiting reason.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07WorkerTests
{
    /// <summary>A paid wall frame is staffed, built, completed and left by exactly three unassigned NPCs.</summary>
    [Fact]
    public void WorkerTracer_PaidFrame_IsBuiltByThreeUnassigned()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Buy(session: session, site: Wall, x: -25_000).ShouldBe(expected: RunCamp.Status.Accepted);
        FoundationSession.RunPublication bought = Phase07SafetyTests.Root(session: session);
        Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
        Advance(session: session);
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Building", Wall, -1, -8_000m));
        }

        Untouched(session: session);
        Order(session: session).WorkDone.ShouldBe(expected: 0);
        int step = 1;
        decimal done = 0;
        while (Phase07OrderTests.Defense(session: session, id: Wall).ShouldNotBeNull() is { Completed: false })
        {
            decimal before = Position(session: session, id: Crew[0]);
            Advance(session: session);
            step++;
            bool arrived = Crew.All(predicate: id => Math.Abs(value: Position(session: session, id: id) + 25_000)
                    <= 3_000);
            Position(session: session, id: Crew[1]).ShouldBe(expected: Position(session: session, id: Crew[0]));
            (arrived ? before : Position(session: session, id: Crew[0])).ShouldBe(expected: arrived ? before
                    : before - 3_000);
            done = Math.Min(val1: 20, val2: done + (arrived ? 3 : 0));
            if (step < 12)
            {
                Order(session: session).WorkDone.ShouldBe(expected: done);
                Site(session: session, id: Wall).ShouldBe(expected: arrived ? ("Construction", 3, null)
                        : ("Construction", 0, "Worker"));
            }

            Untouched(session: session);
        }

        step.ShouldBe(expected: 12, customMessage: "six walking Steps, then 3 worker-seconds per Step to 20");
        Completed(session: session, bought: bought);
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Returning", null, 1, -23_000m));
        }

        WalkHome(session: session);
    }

    /// <summary>Gatherers, warriors and the leased player never take a claim; three unassigned NPCs do.</summary>
    [Fact]
    public void WorkerTracer_AssignedAndLeased_NeverWork()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07SafetyTests.Survivor(root: root, id: "survivor-02")["Role"] = "gatherer";
            Phase07SafetyTests.Survivor(root: root, id: "survivor-03")["Role"] = "melee-warrior";
        });
        Buy(session: session, site: Wall, x: -25_000).ShouldBe(expected: RunCamp.Status.Accepted);
        for (int step = 0; step < 12; step++)
        {
            Advance(session: session);
            foreach (string id in (string[])[Phase07SafetyTests.Owner, "survivor-02", "survivor-03"])
            {
                Same(left: Record(session: session, id: id).activity, right: "Building").ShouldBeFalse();
            }

            foreach (string id in (string[])["survivor-04", "survivor-05", "survivor-06"])
            {
                Record(session: session, id: id).target.ShouldBe(expected: step < 11 ? Wall : null);
            }
        }
    }

    /// <summary>A plain session runs no dispatch: a seeded frame order keeps everyone where they are.</summary>
    [Fact]
    public void WorkerTracer_PlainSession_DispatchesNothing()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07OrderTests.Frame(root: root, id: Wall,
                x: -25_000, health: 62.5m, maximum: 250, done: 0));
        string before = People(session: session);
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            People(session: session).ShouldBe(expected: before);
        }

        Order(session: session).WorkDone.ShouldBe(expected: 0);
        Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
    }

    /// <summary>Without a paid order no NPC moves, decides work or shows a waiting reason.</summary>
    [Fact]
    public void WorkerTracer_NoOrder_LeavesEveryoneAlone()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        string before = People(session: session);
        for (int step = 0; step < 10; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            People(session: session).ShouldBe(expected: before);
        }

        Sites(session: session).Where(predicate: row => !Same(left: Text(row: row, name: "Kind"), right: "Clearing"))
                .ShouldAllBe(elementPredicate: row =>
                        row.GetProperty(propertyName: "Waiting").ValueKind == JsonValueKind.Null);
    }

    /// <summary>Seeded orders are taken in the configured DT-07 rank order, whatever their distance.</summary>
    [Fact]
    public void Priority_SeededOrders_FollowConfiguredRanks()
    {
        FoundationSession session = RankCamp();
        Next(session: session).ShouldBe(expected: (RunCampPeople.ActivityKind.Repairing, RunCampSites.MainId));
        Phase07SafetyTests.Seed(session: session, edit: root => Structure(root: root, id: RunCampSites.MainId)
                ["Order"] = null);
        Next(session: session).ShouldBe(expected: (RunCampPeople.ActivityKind.Repairing, OuterWall));
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            JsonObject defense = Defense(root: root, id: OuterWall);
            defense["Living"] = false;
            defense["Health"] = 0;
        });
        Next(session: session).ShouldBe(expected: (RunCampPeople.ActivityKind.Repairing, Wall));
        Phase07OrderTests.OrderEvents(session: session).ShouldContain(expected: (RunCamp.EventKind.OrderEnded,
                OuterWall));
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        Phase07SafetyTests.Seed(session: session, edit: root => Structure(root: root, id: Wall)["Order"] = null);
        Next(session: session).ShouldBe(expected: (RunCampPeople.ActivityKind.Repairing, Tower));
        Phase07SafetyTests.Seed(session: session, edit: root => Structure(root: root, id: Tower)["Order"] = null);
        Next(session: session).ShouldBe(expected: (RunCampPeople.ActivityKind.Building, RightWall));
        Phase07SafetyTests.Seed(session: session, edit: root => Structure(root: root, id: RightWall)["Order"] = null);
        Next(session: session).ShouldBe(expected: (RunCampPeople.ActivityKind.Clearing, RightClearing));
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07SafetyTests.Clearing(root: root,
                id: RightClearing)["Order"] = null);
        (RunCampPeople.ActivityKind kind, string? target) home = Next(session: session);
        FoundationSession.RunPublication current = Phase07SafetyTests.Root(session: session);
        home.ShouldBe(expected: (RunCampDuty.Roles.AtStash(world: current.World,
                survivor: Phase07SafetyTests.Find(root: current, id: Worker)) ? RunCampPeople.ActivityKind.Idle
                : RunCampPeople.ActivityKind.Returning, null));
    }

    /// <summary>Within one rank the nearest task wins by exact subunits, then the ordinal target ID.</summary>
    [Fact]
    public void Priority_EqualRank_NearestThenTargetId()
    {
        FoundationSession towers = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: towers, edit: root => Phase07SafetyTests.Move(root: root, id: Worker, x: 0));
        towers.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Seed(session: towers, edit: root =>
        {
            SeedFrame(root: root, id: Tower);
            SeedFrame(root: root, id: "right.tower.1");
        });
        towers.Step(elapsedMilliseconds: 1000);
        Decision(session: towers, id: Worker).ShouldBe(expected: (RunCampPeople.ActivityKind.Building, Tower));
        Decision(session: towers, id: "survivor-05").ShouldBe(expected: (RunCampPeople.ActivityKind.Building,
                "right.tower.1"));
        FoundationSession probes = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: probes, edit: root =>
        {
            Probe(root: root, id: "probe.b", x: -18_000);
            Probe(root: root, id: "probe.a", x: 2_001);
        });
        probes.Step(elapsedMilliseconds: 1000);
        Decision(session: probes, id: Worker).ShouldBe(expected: (RunCampPeople.ActivityKind.Building, "probe.b"));
        Decision(session: probes, id: "survivor-05").ShouldBe(expected: (RunCampPeople.ActivityKind.Building,
                "probe.a"));
    }

    /// <summary>Paid work outranks corpse hauling: a hauling worker keeps its cargo when taking a paid task.</summary>
    [Fact]
    public void Priority_HaulingWorker_YieldsToPaidWork()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        (long cargo, _) = Phase07SafetyTests.SeedWorker(session: session, x: -8_000,
                kind: RunCampPeople.ActivityKind.Hauling);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07SafetyTests.SeedRole(root: root,
                id: "survivor-03", x: -8_000, role: "melee-warrior", kind: RunCampPeople.ActivityKind.Hauling));
        DecideNow(session: session, id: Worker).ShouldBeNull();
        DecideNow(session: session, id: "survivor-03").ShouldBeNull();
        session.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Activity(session: session).Kind.ShouldNotBe(expected: RunCampPeople.ActivityKind.Building);
        Carried(session: session, item: cargo).ShouldBeTrue();
        Phase07SafetyTests.Seed(session: session, edit: root => SeedFrame(root: root, id: RightWall));
        RunCampPeople.Activity before = Phase07SafetyTests.Activity(session: session);
        RunCampPolicy.Outcome decided = DecideNow(session: session, id: Worker).ShouldNotBeNull();
        (decided.Activity.Kind, decided.Activity.TargetId,
                decided.Activity.Cargo.SequenceEqual<long>(second: before.Cargo))
                .ShouldBe(expected: (RunCampPeople.ActivityKind.Building, RightWall, true));
        DecideNow(session: session, id: "survivor-03").ShouldBeNull();
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity after = Phase07SafetyTests.Activity(session: session);
        (after.Kind, after.TargetId, after.Cargo.Contains(item: cargo))
                .ShouldBe(expected: (RunCampPeople.ActivityKind.Building, RightWall, true));
        Carried(session: session, item: cargo).ShouldBeTrue();
    }

    /// <summary>Incumbents keep claims against a lower newcomer; an over-subscribed seed keeps the lowest.</summary>
    [Fact]
    public void Claims_IncumbentsAndOverSubscribedSeed_KeepLowestThree()
    {
        FoundationSession held = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: held, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            foreach (string id in (string[])["survivor-05", "survivor-06", "survivor-07"])
            {
                Phase07OrderTests.Work(root: root, survivor: id, position: 25_000, target: RightWall);
            }
        });
        held.Step(elapsedMilliseconds: 1000);
        foreach (string id in (string[])["survivor-05", "survivor-06", "survivor-07"])
        {
            Decision(session: held, id: id).ShouldBe(expected: (RunCampPeople.ActivityKind.Building, RightWall));
        }

        Record(session: held, id: Worker).ShouldBe(expected: ("Idle", null, 0, -8_000m));
        Site(session: held, id: RightWall).ShouldBe(expected: ("Construction", 3, null));
        FoundationSession crowded = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: crowded, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            foreach (string id in (string[])["survivor-02", "survivor-03", "survivor-04", "survivor-05"])
            {
                Phase07OrderTests.Work(root: root, survivor: id, position: 25_000, target: RightWall);
            }
        });
        crowded.Step(elapsedMilliseconds: 1000);
        foreach (string id in Crew)
        {
            Decision(session: crowded, id: id).ShouldBe(expected: (RunCampPeople.ActivityKind.Building, RightWall));
        }

        Decision(session: crowded, id: "survivor-05").ShouldBe(expected: (RunCampPeople.ActivityKind.Returning,
                null));
        Site(session: crowded, id: RightWall).ShouldBe(expected: ("Construction", 3, null));
    }

    /// <summary>Structure rows explain why paid work waits; clearing rows keep 07-21's value.</summary>
    [Fact]
    public void Waiting_BlockedOrders_ReportRouteNightDanger()
    {
        Danger(threat: 37_000).ShouldBe(expected: ("Danger", "Danger"));
        Danger(threat: 37_001).ShouldBe(expected: ("Worker", "Worker"));
        FoundationSession route = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: route, edit: root =>
        {
            SeedFrame(root: root, id: "left.wall.3");
            Phase07SafetyTests.Clearing(root: root, id: "left.clearing.1")["Order"] = ClearingOrder(ordinal: 1);
        });
        Site(session: route, id: "left.wall.3").waiting.ShouldBe(expected: "Route");
        Site(session: route, id: Wall).waiting.ShouldBeNull();
        Site(session: route, id: "left.clearing.1").waiting.ShouldBe(expected: RunCampTerritory.ClearingRows(
                root: Phase07SafetyTests.Root(session: route)).Single(predicate: row => Same(left: row.Id,
                        right: "left.clearing.1")).Waiting?.ToString());
        FoundationSession night = Phase07SafetyTests.Camp();
        night.Step(elapsedMilliseconds: 599_000);
        Phase07SafetyTests.Seed(session: night, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            SeedRepair(root: root, id: RunCampSites.MainId, health: 300);
        });
        Site(session: night, id: RightWall).waiting.ShouldBe(expected: "Worker");
        night.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Root(session: night).Camp.Clock.Night.ShouldBeTrue();
        Site(session: night, id: RightWall).ShouldBe(expected: ("Construction", 0, "Night"));
        for (int step = 0; step < 3; step++)
        {
            night.Step(elapsedMilliseconds: 1000);
        }

        Site(session: night, id: RunCampSites.MainId).ShouldBe(expected: ("Repair", 3, null));
        Site(session: night, id: RightWall).ShouldBe(expected: ("Construction", 0, "Night"));
    }

    /// <summary>A job change frees the worker's claim for the next idle unassigned NPC on the same order.</summary>
    [Fact]
    public void Reassignment_JobChange_FreesTheSlot()
    {
        FoundationSession session = Upgrading();
        RunCampSites.Order order = Order(session: session, id: RunCampSites.MainId);
        Phase07RecruitTests.Place(session: session, id: Phase07SafetyTests.Owner, position: 0);
        _ = Phase07RecruitTests.Fund(session: session, amount: 8);
        FoundationSession.RunPublication changed = Phase07SafetyTests.Root(session: session);
        Phase07RoleChangeTests.Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer",
                price: 8, controller: Phase07SafetyTests.Control())
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        decimal done = Order(session: session, id: RunCampSites.MainId).WorkDone;
        session.Step(elapsedMilliseconds: 1000);
        Decision(session: session, id: "survivor-05").ShouldBe(expected: (RunCampPeople.ActivityKind.Building,
                RunCampSites.MainId));
        Record(session: session, id: "survivor-03").ShouldBe(expected: ("Idle", null, 0,
                Position(session: session, id: "survivor-03")));
        Order(session: session, id: RunCampSites.MainId).Contributors.Contains(item: "survivor-03",
                equalityComparer: StringComparer.Ordinal).ShouldBeFalse();
        bool gathering = false;
        for (int step = 0; step < 8; step++)
        {
            RunCampSites.Order current = Order(session: session, id: RunCampSites.MainId);
            (current.Paid, current.AcceptedAt, current.WorkTotal).ShouldBe(expected: (200, order.AcceptedAt,
                    (decimal?)90m));
            current.WorkDone.ShouldBeGreaterThanOrEqualTo(expected: done);
            done = current.WorkDone;
            session.Step(elapsedMilliseconds: 1000);
            gathering |= Decision(session: session, id: "survivor-03").kind == RunCampPeople.ActivityKind.Gathering;
        }

        gathering.ShouldBeTrue();
        Phase07RecruitTests.NewEvents(before: changed, after: Phase07SafetyTests.Root(session: session))
                .ShouldNotContain(expected: (RunCamp.EventKind.OrderAccepted, RunCampSites.MainId));
    }

    internal const string Wall = "left.wall.1";

    internal const string OuterWall = "left.wall.2";

    internal const string Tower = "left.tower.1";

    internal const string RightClearing = "right.clearing.1";

    internal const string Worker = "survivor-02";

    internal const string RightWall = "right.wall.1";

    /// <summary>Gets the three lowest unassigned NPCs, the first claimants of any task.</summary>
    internal static ImmutableArray<string> Crew { get; } = ["survivor-02", "survivor-03", "survivor-04"];

    /// <summary>Gets the four unassigned NPCs beyond the claim cap.</summary>
    internal static ImmutableArray<string> Idlers { get; } =
            ["survivor-05", "survivor-06", "survivor-07", "survivor-08"];

    /// <summary>Places and funds the local player at the world x and buys the site with one camp-build.</summary>
    internal static RunCamp.Status Buy(FoundationSession session, string site, long x)
    {
        Phase07RecruitTests.Place(session: session, id: Phase07SafetyTests.Owner,
                position: Phase07OrderTests.Relative(session: session, x: x));
        _ = Phase07RecruitTests.Fund(session: session, amount: 20);
        RunCamp.Status status = Phase07OrderTests.Build(session: session, sequence: 1, site: site, price: 20).status;
        return status;
    }

    /// <summary>Reads one survivor's public activity and target, its camp intent and its exact position.</summary>
    internal static (string? activity, string? target, int intent, decimal position) Record(FoundationSession session,
            string id)
    {
        JsonElement row = Phase07SafetyTests.Person(session: session, id: id);
        return (Text(row: row, name: "Activity"), Text(row: row, name: "TargetId"),
                Phase07SafetyTests.Intent(session: session, id: id), Position(session: session, id: id));
    }

    /// <summary>Reads the order kind, Workers and Waiting of one public Sites row.</summary>
    internal static (string? order, int workers, string? waiting) Site(FoundationSession session, string id)
    {
        JsonElement row = Phase07OrderTests.Row(session: session, id: id);
        return (Text(row: row, name: "Order"), row.GetProperty(propertyName: "Workers").GetInt32(),
                Text(row: row, name: "Waiting"));
    }

    /// <summary>Gets the survivor's exact contact x in world subunits.</summary>
    internal static decimal Position(FoundationSession session, string id)
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: session);
        return root.World.Origin.X + Phase07SafetyTests.Position(session: session, id: id);
    }

    /// <summary>Reads the committed order of a structure.</summary>
    internal static RunCampSites.Order Order(FoundationSession session, string id = Wall)
    {
        return Phase07OrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull();
    }

    /// <summary>Lists every survivor's public People row, position and camp intent as one comparable text.</summary>
    internal static string People(FoundationSession session)
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: session);
        return string.Join(separator: '\n', values: root.Population.Survivors.Select(selector: survivor =>
        {
            int intent = root.Camp.IntentFor(survivorId: survivor.Id)?.Direction ?? 0;
            RunCampPeople.Activity? activity = root.Camp.People.ActivityOf(survivorId: survivor.Id);
            return FormattableString.Invariant(
                    formattable: $"{survivor.Id}|{survivor.PositionSubunitsExact}|{intent}|{activity}");
        }));
    }

    /// <summary>Reads every public Sites row.</summary>
    internal static ImmutableArray<JsonElement> Sites(FoundationSession session)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Sites")
                .EnumerateArray()];
    }

    internal static string? Text(JsonElement row, string name)
    {
        return Phase07OrderTests.Text(row: row, name: name);
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>Steps 1 000 ms and checks that the Step raised the revision by exactly one.</summary>
    private static void Advance(FoundationSession session)
    {
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Site(session: session, id: Wall).workers.ShouldBeLessThanOrEqualTo(expected: 3);
    }

    /// <summary>Checks that every NPC beyond the claim cap is still Idle at its start with no camp intent.</summary>
    private static void Untouched(FoundationSession session)
    {
        foreach (string id in Idlers)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Idle", null, 0, -8_000m));
        }
    }

    /// <summary>Checks the completed frame and that only one OrderCompleted followed the purchase.</summary>
    private static void Completed(FoundationSession session, FoundationSession.RunPublication bought)
    {
        RunWorld.Defense wall = Phase07OrderTests.Defense(session: session, id: Wall).ShouldNotBeNull();
        (wall.Completed, wall.Health, wall.Maximum).ShouldBe(expected: (true, 250m, (decimal?)250m));
        Phase07OrderTests.Structure(session: session, id: Wall).Order.ShouldBeNull();
        Phase07RecruitTests.NewEvents(before: bought, after: Phase07SafetyTests.Root(session: session))
                .ShouldBe(expected: [(RunCamp.EventKind.OrderCompleted, Wall)]);
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
    }

    /// <summary>Walks the returning crew home 3 u per Step until a decision finds them in the stash reach.</summary>
    private static void WalkHome(FoundationSession session)
    {
        decimal x = -23_000;
        while (x < -4_000)
        {
            Advance(session: session);
            x += 3_000;
            foreach (string id in Crew)
            {
                Record(session: session, id: id).ShouldBe(expected: x < -4_000 ? ("Returning", null, 1, x)
                        : ("Idle", null, 0, x));
            }

            Untouched(session: session);
        }

        Advance(session: session);
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Idle", null, 0, x));
        }
    }

    /// <summary>Steps 1 000 ms and reads survivor-02's decision.</summary>
    private static (RunCampPeople.ActivityKind kind, string? target) Next(FoundationSession session)
    {
        session.Step(elapsedMilliseconds: 1000);
        return Decision(session: session, id: Worker);
    }

    /// <summary>Reads a survivor's committed activity kind and target; no record reads as Idle.</summary>
    private static (RunCampPeople.ActivityKind kind, string? target) Decision(FoundationSession session, string id)
    {
        RunCampPeople.Activity? activity = Phase07SafetyTests.Root(session: session).Camp.People
                .ActivityOf(survivorId: id);
        return (activity?.Kind ?? RunCampPeople.ActivityKind.Idle, activity?.TargetId);
    }

    /// <summary>Runs Build.Decide for one survivor over the current root with a 1 000 ms interval.</summary>
    private static RunCampPolicy.Outcome? DecideNow(FoundationSession session, string id)
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: session);
        long now = root.ElapsedMilliseconds;
        var context = new RunCampPolicy.Context(candidate: RunCampPolicy.Of(root: root),
                interval: new RunCamp.Interval(previous: now, now: checked(now + 1000), definitions: root.Definitions),
                night: root.Camp.Clock.Night, nightfallAt: null);
        return RunCampDuty.Build.Decide(context: context, survivor: Phase07SafetyTests.Find(root: root, id: id),
                activity: root.Camp.People.ActivityOf(survivorId: id).ShouldNotBeNull());
    }

    private static bool Carried(FoundationSession session, long item)
    {
        return session.Inventory.PathTo(itemId: item)?.IsCarriedBy(survivorId: Worker) == true;
    }

    /// <summary>
    /// Seeds the DT-07 rank fixture: every NPC but survivor-02 a gatherer, survivor-02 beside left.tower.1, a main
    /// repair at 300 of 600, damaged completed left.wall.2 (the border wall), left.wall.1 and left.tower.1 with repair
    /// orders, a right.wall.1 frame and a right.clearing.1 Clearing order.
    /// </summary>
    private static FoundationSession RankCamp()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            foreach (int ordinal in Enumerable.Range(start: 3, count: 6))
            {
                Phase07SafetyTests.Survivor(root: root, id: RunPopulation.SurvivorId(ordinal: ordinal))["Role"] =
                        "gatherer";
            }

            Phase07SafetyTests.Move(root: root, id: Worker, x: -21_000);
            SeedRepair(root: root, id: RunCampSites.MainId, health: 300);
            SeedRepair(root: root, id: OuterWall, health: 10);
            SeedRepair(root: root, id: Wall, health: 10);
            SeedRepair(root: root, id: Tower, health: 10);
            SeedFrame(root: root, id: RightWall);
            Phase07SafetyTests.Clearing(root: root, id: RightClearing)["Order"] = ClearingOrder(ordinal: 1);
        });
        return session;
    }

    /// <summary>Starts an authored camp with a staffed paid main Upgrade (tier 2, 200 paid, 90 seconds).</summary>
    private static FoundationSession Upgrading()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: session, edit: root => Structure(root: root, id: RunCampSites.MainId)
                ["Order"] = JsonNode.Parse(json: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade,
                        tier: 2, paid: 200, total: 90, done: 0)));
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Site(session: session, id: RunCampSites.MainId).ShouldBe(expected: ("Upgrade", 3, null));
        return session;
    }

    /// <summary>Seeds a right.wall.1 frame and a stand-in and reads Waiting before and after a Step.</summary>
    private static (string? before, string? after) Danger(long threat)
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Phase07SafetyTests.Seed(session: session, edit: root => SeedFrame(root: root, id: RightWall));
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: threat);
        string? before = Site(session: session, id: RightWall).waiting;
        session.Step(elapsedMilliseconds: 1000);
        Decision(session: session, id: Worker).ShouldBe(expected: threat <= 37_000
                ? (RunCampPeople.ActivityKind.Idle, null) : (RunCampPeople.ActivityKind.Building, RightWall));
        return (before, Site(session: session, id: RightWall).waiting);
    }

    /// <summary>Finds one structure record in a captured snapshot.</summary>
    private static JsonObject Structure(JsonObject root, string id)
    {
        return Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    /// <summary>Finds one world Defense row in a captured snapshot.</summary>
    private static JsonObject Defense(JsonObject root, string id)
    {
        return root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    /// <summary>Seeds a paid tier-1 Construction frame at a quarter of the maximum on an authored site.</summary>
    private static void SeedFrame(JsonObject root, string id)
    {
        JsonObject row = Structure(root: root, id: id);
        bool wall = row["Kind"].ShouldNotBeNull().GetValue<int>() == (int)RunCampSites.SiteKind.Wall;
        decimal maximum = wall ? 250 : 300;
        row["Order"] = JsonNode.Parse(json: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Construction,
                tier: 1, paid: wall ? 20 : 40, total: wall ? 20 : 30, done: 0));
        Body(root: root, id: id, x: row["X"].ShouldNotBeNull().GetValue<long>(), completed: false, wall: wall,
                health: maximum / 4, maximum: maximum);
    }

    /// <summary>
    /// Seeds a completed tier-1 structure with a Completed, Living Defense at the health below its tier-1 maximum and
    /// a paid Repair order with the DT-10 fee, TargetTier 1 and no WorkTotal.
    /// </summary>
    private static void SeedRepair(JsonObject root, string id, decimal health)
    {
        JsonObject row = Structure(root: root, id: id);
        var kind = (RunCampSites.SiteKind)row["Kind"].ShouldNotBeNull().GetValue<int>();
        (decimal maximum, int fee) = kind switch
        {
            RunCampSites.SiteKind.Main => (600m, 50),
            RunCampSites.SiteKind.Wall => (250m, 10),
            _ => (300m, 20),
        };
        row["CompletedTier"] = 1;
        row["LastCompletedTier"] = 1;
        row["Order"] = JsonNode.Parse(json: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Repair, tier: 1,
                paid: fee, total: null, done: 0));
        Body(root: root, id: id, x: row["X"].ShouldNotBeNull().GetValue<long>(), completed: true,
                wall: kind == RunCampSites.SiteKind.Wall, health: health, maximum: maximum);
    }

    /// <summary>Replaces any Defense row of the ID with one living row.</summary>
    private static void Body(JsonObject root, string id, long x, bool completed, bool wall, decimal health,
            decimal maximum)
    {
        JsonArray defenses = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray();
        JsonNode? existing = defenses.FirstOrDefault(predicate: row => Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
        if (existing is not null)
        {
            _ = defenses.Remove(item: existing);
        }

        Phase07OrderTests.Body(root: root, id: id, x: x, completed: completed, wall: wall, health: health,
                maximum: maximum);
    }

    /// <summary>Seeds an unauthored tower frame with a paid Construction order at the world x.</summary>
    private static void Probe(JsonObject root, string id, long x)
    {
        Phase07OrderTests.Frame(root: root, id: id, x: x, health: 75, maximum: 300, done: 0, total: 30,
                kind: RunCampSites.SiteKind.Tower);
    }

    /// <summary>Builds a DT-10 Clearing order for the clearing ordinal, as 07-21's E103 states it.</summary>
    private static JsonNode? ClearingOrder(int ordinal)
    {
        (int paid, decimal total) = ordinal switch
        {
            1 => (15, 30m),
            2 => (25, 45m),
            _ => (35, 60m),
        };
        return JsonNode.Parse(json: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Clearing, tier: ordinal,
                paid: paid, total: total, done: 0));
    }
}
