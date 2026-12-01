using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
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

    internal const string Wall = "left.wall.1";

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
}
