using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the side a survivor faces, the backward step and the sprint rule on the production host.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsFacingTests
{
    /// <summary>A look turns a standing survivor; without a look the survivor faces its direction of travel.</summary>
    [Fact]
    public void Look_StandingAndTravelling_DecidesTheFacing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Hold(session: session, sequence: 1, input: new LocomotionInput(look: -1));
        session.Step(elapsedMilliseconds: 1);
        Owner(session: session).Facing.ShouldBe(expected: -1);
        session.Actor.Facing.ShouldBe(expected: -1);
        Movement(session: session).ShouldBe(expected: "idle");
        Hold(session: session, sequence: 2, input: new LocomotionInput());
        session.Step(elapsedMilliseconds: 1);
        Owner(session: session).Facing.ShouldBe(expected: -1);
        Hold(session: session, sequence: 3, input: new LocomotionInput(right: true));
        session.Step(elapsedMilliseconds: 1);
        Owner(session: session).Facing.ShouldBe(expected: 1);
        Movement(session: session).ShouldBe(expected: "walk");
    }

    /// <summary>Travel against the look walks back at 2 u/s with its own pose and never sprints.</summary>
    [Fact]
    public void Look_AgainstTravel_WalksBackAndNeverSprints()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Hold(session: session, sequence: 1, input: new LocomotionInput(right: true, sprint: true, look: -1));
        session.Step(elapsedMilliseconds: 1000);
        RunSurvivor back = Owner(session: session);
        back.PositionSubunits.ShouldBe(expected: -6000);
        back.Facing.ShouldBe(expected: -1);
        back.Stamina.ShouldBe(expected: 100);
        back.SprintBlock.ShouldBe(expected: LocomotionBlock.None);
        Movement(session: session).ShouldBe(expected: "back");
        Hold(session: session, sequence: 2, input: new LocomotionInput(right: true, sprint: true, look: 1));
        session.Step(elapsedMilliseconds: 1000);
        RunSurvivor forward = Owner(session: session);
        forward.PositionSubunits.ShouldBe(expected: -1000);
        forward.Facing.ShouldBe(expected: 1);
        forward.Stamina.ShouldBe(expected: 90);
        Movement(session: session).ShouldBe(expected: "faster");
    }

    /// <summary>A jump against the look moves at the air share of the backward speed and keeps the look.</summary>
    [Fact]
    public void Look_JumpingBack_UsesTheBackwardSpeedInTheAir()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Hold(session: session, sequence: 1, input: new LocomotionInput(left: true, jump: true, look: 1));
        session.Step(elapsedMilliseconds: 800);
        RunSurvivor landed = Owner(session: session);
        landed.PositionSubunits.ShouldBe(expected: -9200);
        landed.Facing.ShouldBe(expected: 1);
        landed.JumpStartedAt.ShouldBeNull();
    }


    /// <summary>The predicted motion slices equal the real motion for every look, direction, sprint and jump.</summary>
    [Fact]
    public void Trace_EveryLook_MatchesAdvance()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        RunPublication root = session.Publication;
        foreach (FoundationHeldIntent intent in Intents())
        {
            foreach (long? jump in new long?[] { null, 0 })
            {
                RunSurvivor survivor = Owner(session: session) with { JumpStartedAt = jump };
                foreach (long until in new long[] { 250, 800, 1300 })
                {
                    RunSurvivor moved = RunLocomotion.Advance(survivor: survivor, definitions: root.Definitions,
                            inventory: root.Inventory, world: root.World, intent: intent, generation: 1, previous: 0,
                            current: until);
                    LocomotionMotion last = RunLocomotion.Trace(survivor: survivor, definitions: root.Definitions,
                            inventory: root.Inventory, intent: intent, generation: 1, previous: 0, until: until,
                            world: root.World).Last();
                    (last.X + last.Velocity * (last.To - last.From)).ShouldBe(expected: moved.PositionSubunitsExact);
                    last.To.ShouldBe(expected: until);
                }
            }
        }
    }

    /// <summary>The move request takes an optional look, rejects other values and passes it to the host.</summary>
    [Fact]
    public void MoveRequest_Look_IsOptionalAndChecked()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Submit(session: session, sequence: 1, kind: "move", request: new
        {
            Direction = 1,
            Sprint = false,
            Jump = false,
        }).ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 10);
        Owner(session: session).Facing.ShouldBe(expected: 1);
        Submit(session: session, sequence: 2, kind: "move", request: new
        {
            Direction = 1,
            Sprint = false,
            Jump = false,
            Look = -1,
        }).ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 10);
        Owner(session: session).Facing.ShouldBe(expected: -1);
        foreach (int look in new[] { -2, 2 })
        {
            Submit(session: session, sequence: 3, kind: "move", request: new
            {
                Direction = 1,
                Sprint = false,
                Jump = false,
                Look = look,
            }).ShouldBe(expected: "InvalidAction");
        }
    }

    /// <summary>A held look and the backward pose survive a save.</summary>
    [Fact]
    public void Look_SavedAndRestored_KeepsWalkingBack()
    {
        FoundationSession source = SurvivorsMeleeTests.Start();
        Hold(session: source, sequence: 1, input: new LocomotionInput(right: true, look: -1));
        source.Step(elapsedMilliseconds: 500);
        FoundationSession restored = SurvivorsInventoryTests.Start();
        byte[] data = source.CaptureRunSnapshot();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        Movement(session: restored).ShouldBe(expected: "back");
        restored.Step(elapsedMilliseconds: 500);
        Owner(session: restored).PositionSubunits.ShouldBe(expected: -6000);
        Owner(session: restored).Facing.ShouldBe(expected: -1);
    }

    internal static string Submit(FoundationSession session, long sequence, string kind, object request)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (SurvivorsMeleeTests.Owner, 1, sequence), kind: kind,
                request: JsonSerializer.SerializeToElement(value: request)).status;
    }

    private static IEnumerable<FoundationHeldIntent> Intents()
    {
        foreach (int direction in new[] { -1, 0, 1 })
        {
            foreach (int look in new[] { -1, 0, 1 })
            {
                foreach (bool sprint in new[] { false, true })
                {
                    yield return new FoundationHeldIntent(sequence: 1, direction: direction, sprint: sprint,
                            look: look);
                }
            }
        }
    }

    private static void Hold(FoundationSession session, long sequence, LocomotionInput input)
    {
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: sequence, input: input).accepted
                .ShouldBeTrue();
    }

    private static RunSurvivor Owner(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session);
    }

    private static string? Movement(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Actors").EnumerateArray()
                .Single(predicate: row => StringComparer.Ordinal.Equals(x: row.GetProperty(propertyName: "Id")
                        .GetString(), y: SurvivorsMeleeTests.Owner)).GetProperty(propertyName: "Movement").GetString();
    }
}
