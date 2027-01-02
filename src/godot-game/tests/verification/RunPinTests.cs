using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a pin holds one moment of a run that may be saved.</summary>
[Trait("Tier", "1")]
public sealed class RunPinTests
{
    /// <summary>A closed session and a lost run give no pin, so nothing can save them.</summary>
    [Fact]
    public void Take_ClosedOrLostRun_GivesNothing()
    {
        FoundationSession lost = CampRolesTests.Camp();
        RunPin.Take(session: lost).ShouldNotBeNull();
        CampDefeatTests.Batter(session: lost, health: 0);
        lost.Ended.ShouldBeTrue();
        RunPin.Take(session: lost).ShouldBeNull();

        FoundationSession closed = CampRolesTests.Camp();
        RunPin.Look(session: closed).ShouldBe(expected: (1, false));
        closed.Close();
        RunPin.Take(session: closed).ShouldBeNull();
        RunPin.Look(session: closed).ShouldBeNull();
    }

    /// <summary>The run goes on for five seconds with a new command, and the pin still gives its own moment.</summary>
    [Fact]
    public void Take_WhileTheRunGoesOn_KeepsItsMoment()
    {
        FoundationSession session = CampRolesTests.Camp();
        byte[] moment = SavedRunTests.Body(session: session);
        RunPin pin = RunPin.Take(session: session).ShouldNotBeNull();
        RunResumeTests.Walk(session: session, sequence: 1).ShouldBeTrue();
        for (int second = 0; second < 5; second++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        SavedRunTests.Body(session: session).ShouldNotBe(expected: moment);
        pin.Build(settings: RunSettings.From(documents: session.Documents)).ToBody().ShouldBe(expected: moment);
        (pin.Day, pin.Night, pin.Victory).ShouldBe(expected: (1, false, false));
    }
}
