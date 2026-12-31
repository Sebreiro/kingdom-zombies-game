using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the start of the fights that the scenarios of the living fights play.</summary>
[Trait("Tier", "1")]
public sealed class FightFixtureTests
{
    /// <summary>Nobody reaches anybody at the start, so a driver begins each fight itself. Nothing walks.</summary>
    [Theory]
    [InlineData(FightFixture.Brute, "brute", 1)]
    [InlineData(FightFixture.Group, "shambler", 5)]
    [InlineData(FightFixture.Club, "shambler", 1)]
    public void Start_OfEachFight_IsStill(string mode, string archetype, int zombies)
    {
        FoundationSession session = Start(mode: mode);
        RunSurvivor[] bodies = Zombies(session: session);
        bodies.Length.ShouldBe(expected: zombies);
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        foreach (RunSurvivor body in bodies)
        {
            RunSurvivor later = SurvivorsMeleeTests.Survivor(session: session, id: body.Id);
            (later.PositionSubunitsExact, later.Health, later.StrikeAt, later.Role).ShouldBe(
                    expected: (body.PositionSubunitsExact, body.Health, null, archetype));
            FightSight.Seen(session: session, id: body.Id).WindUp.ShouldBeNull();
        }

        SurvivorsMeleeTests.Survivor(session: session).Health.ShouldBe(expected: 100);
    }

    /// <summary>A fight plays by the files that it was started with, and names them as its own.</summary>
    [Fact]
    public void Start_WithEditedFiles_NamesThem()
    {
        RunDocuments edited = RunSettingsTests.Edited(edits: ("content/config/time.json", "daylightSeconds", "61"));
        var session = FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host", actorId: "actor",
                secret: "combat", read: edited.Bytes, fixture: FightFixture.Brute);
        RunSettings.From(documents: session.Documents).DaySeconds.ShouldBe(expected: 61);
        session.Definitions.Camp.Time.DaylightMilliseconds.ShouldBe(expected: 61_000m);
    }

    /// <summary>In reach of its hands a zombie of a fight strikes by the rules: it winds up and then lands.</summary>
    [Fact]
    public void Brute_WithASurvivorInReach_WindsUpAndThrowsDown()
    {
        FoundationSession session = Start(mode: FightFixture.Brute);
        FightDriver.Change(session: session, id: RunCombatFixture.Owner, edit: row => row with
        {
            PositionSubunitsExact = row.PositionSubunitsExact + 600,
        });
        session.Step(elapsedMilliseconds: 10);
        Zombies(session: session).Single().LandsAt.ShouldBe(expected: 710);
        session.Step(elapsedMilliseconds: 699);
        SurvivorsMeleeTests.Survivor(session: session).LastHit.ShouldBeNull();
        session.Step(elapsedMilliseconds: 1);
        SurvivorsMeleeTests.Survivor(session: session).LastHit.ShouldNotBeNull()
                .Effect.ShouldBe(expected: HitEffect.Down);
    }

    /// <summary>The bat and the kick reach the group from the start, and the bare hands of the group do not.</summary>
    [Fact]
    public void Group_FromTheStart_IsInReachOfTheKick()
    {
        FoundationSession session = Start(mode: FightFixture.Group);
        session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 0, y: 1000))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        Zombies(session: session).Select(selector: row => row.LastHit?.Effect).ShouldBe(
                expected: [HitEffect.Stagger, HitEffect.Stagger, HitEffect.Stagger, null, null]);
    }

    private static FoundationSession Start(string mode)
    {
        return RunCombatFixture.Create(mode: mode, sessionId: "combat", playerId: "host", actorId: "actor",
                definitions: RunDefinitions.Default);
    }

    private static RunSurvivor[] Zombies(FoundationSession session)
    {
        return [.. session.Population.Survivors.Where(predicate: row => row.Hostile)];
    }
}
