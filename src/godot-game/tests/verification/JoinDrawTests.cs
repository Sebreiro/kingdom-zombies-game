using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a join draws its survivor from the saved stream of the run, and that this moves nothing else.
/// </summary>
[Trait("Tier", "1")]
public sealed class JoinDrawTests
{
    /// <summary>Every free survivor can be the one, and each draw moves the saved position of the stream.</summary>
    [Fact]
    public void Draw_TwoHundredRuns_ChoosesEachFreeSurvivor()
    {
        var chosen = new HashSet<string>(comparer: StringComparer.Ordinal);
        for (int run = 0; run < 200; run++)
        {
            FoundationSession session = LateJoinBench.Run(secret: "run-" + run);
            session.Population.Candidates().Length.ShouldBe(expected: 5);
            string survivor = LateJoinBench.Come(session: session, player: "guest", kind: EntryKind.Assigned);
            _ = chosen.Add(item: survivor);
            session.Publication.Succession.DrawPosition.ShouldBeGreaterThanOrEqualTo(expected: 1);
        }

        chosen.Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: ["survivor-02", "survivor-03", "survivor-04", "survivor-05", "survivor-06"]);
    }

    /// <summary>
    /// The same run draws the same survivors for the same players, also when it was saved and loaded between two joins.
    /// </summary>
    [Fact]
    public void Draw_SameRunSavedOrNot_GivesTheSameSurvivors()
    {
        for (int run = 0; run < 20; run++)
        {
            FoundationSession one = LateJoinBench.Run(secret: "run-" + run);
            FoundationSession two = LateJoinBench.Run(secret: "run-" + run);
            string first = LateJoinBench.Come(session: one, player: "a", kind: EntryKind.Assigned);
            LateJoinBench.Come(session: two, player: "a", kind: EntryKind.Assigned).ShouldBe(expected: first);
            FoundationSession opened = RunResumeTests.Open(session: two);
            opened.Publication.Succession.DrawPosition.ShouldBe(expected: one.Publication.Succession.DrawPosition);
            one.RemoveParticipant(bindingId: "a").ShouldBeTrue();
            string second = LateJoinBench.Come(session: one, player: "b", kind: EntryKind.Assigned);
            LateJoinBench.Come(session: opened, player: "b", kind: EntryKind.Assigned).ShouldBe(expected: second);
        }
    }

    /// <summary>Nothing is drawn when only one survivor is free, or when the player gets its own one back.</summary>
    [Fact]
    public void Draw_OneFreeOrTheOwnSurvivor_LeavesThePosition()
    {
        FoundationSession session = LateJoinBench.Camp(living: 2).Host.Session.ShouldNotBeNull();
        LateJoinBench.Come(session: session, player: "only", kind: EntryKind.Assigned).ShouldBe(
                expected: "survivor-02");
        session.Publication.Succession.DrawPosition.ShouldBe(expected: 0);

        session = LateJoinBench.Run(secret: "own");
        string own = LateJoinBench.Come(session: session, player: "guest", kind: EntryKind.Assigned);
        long position = session.Publication.Succession.DrawPosition;
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Population.Candidates().Length.ShouldBe(expected: 5);
        session.AddParticipant(bindingId: "again", playerId: "guest", actorId: "again", label: "guest").ShouldBeTrue();
        session.Population.FindLease(bindingId: "again").ShouldNotBeNull().SurvivorId.ShouldBe(expected: own);
        session.Publication.Succession.DrawPosition.ShouldBe(expected: position);
    }

    /// <summary>
    /// A join moves only its own stream. A run in which somebody came and went finds the same loot and wildlife and
    /// plans the same waves as a run that stayed alone.
    /// </summary>
    [Fact]
    public void Draw_AJoin_MovesNoOtherStream()
    {
        FoundationSession alone = LateJoinBench.Run(secret: "streams");
        FoundationSession visited = LateJoinBench.Run(secret: "streams");
        _ = LateJoinBench.Come(session: visited, player: "guest", kind: EntryKind.Assigned);
        visited.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        visited.Publication.Succession.DrawPosition.ShouldBeGreaterThan(expected: 0);
        alone.Publication.Succession.DrawPosition.ShouldBe(expected: 0);
        foreach (FoundationSession session in new[] { alone, visited })
        {
            for (int step = 0; step < 130; step++)
            {
                session.Step(elapsedMilliseconds: 10_000);
            }
        }

        RunPublication late = alone.Publication;
        (late.Camp.Clock.Day, late.Camp.Resources.WildlifeDraw > 0, late.Campaign.NextTrigger > 0).ShouldBe(
                expected: (2, true, true));
        World(session: visited).ShouldBe(expected: World(session: alone));
    }

    /// <summary>The parts of a saved run that hold the world.</summary>
    private static readonly string[] _parts = ["World", "Inventory", "Combat", "Loot", "Camp", "Campaign"];

    /// <summary>Gives all that belongs to the world of a run, without its players.</summary>
    private static string World(FoundationSession session)
    {
        JsonObject run = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        return string.Join(separator: "\n", values: _parts.Select(
                selector: part => run[part].ShouldNotBeNull().ToJsonString()));
    }
}
