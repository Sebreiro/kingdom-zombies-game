using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigFightSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the blow of the hostile stand-in of a test. It strikes as a person does, at once and without a wind-up, so
/// its blow is drawn and heard. A zombie with a strike and no wind-up had its blow cancelled, and shows and sounds
/// nothing.
/// </summary>
[Trait("Tier", "1")]
public sealed class StandInBlowTests
{
    /// <summary>The drawn blow of a stand-in is the one of a person with the same weapon, frame by frame.</summary>
    [Fact]
    public void Strike_OfAStandIn_IsDrawnAsThatOfAPerson()
    {
        Dictionary<long, RigFrame> standIn = Show(hostile: true, fight: _ => Fighter(hostile: true, standIn: true,
                right: Bat, strike: Start));
        Dictionary<long, RigFrame> person = Show(fight: _ => Fighter(right: Bat, strike: Start));
        person[Start + 100].Act.ShouldNotBeNull();
        foreach (long time in new[] { Start + 50, Start + 100, Start + 300, Start + 600 })
        {
            standIn[time].Act.ShouldBe(expected: person[time].Act);
            standIn[time].ActSeek.ShouldBe(expected: person[time].ActSeek, tolerance: 0.001);
            standIn[time].WindUp.ShouldBe(expected: 0);
        }
    }

    /// <summary>A zombie with the same strike and no wind-up shows no blow: the host cancelled it.</summary>
    [Fact]
    public void Strike_OfAZombieWithoutAWindUp_ShowsNoBlow()
    {
        Dictionary<long, RigFrame> zombie = Show(hostile: true, fight: _ => Fighter(hostile: true, right: Bat,
                strike: Start));
        zombie.Where(predicate: frame => frame.Key >= Start).ShouldAllBe(elementPredicate: frame =>
                frame.Value.Act == null);
    }

    /// <summary>
    /// The swing of a stand-in sounds once and its hit sounds once on the victim; a zombie without a wind-up is silent.
    /// </summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void Strike_OfAStandIn_SwingsAndHits(bool standIn, int times)
    {
        var stage = new SoundStage(seed: 5);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, right: "IT-04", hostile: true, body: "CH-02",
                standIn: standIn);
        _ = stage.Play(milliseconds: 200);
        _ = stage.Take();
        double start = stage.Elapsed + 1;
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, right: "IT-04", hostile: true, body: "CH-02",
                strikeAt: start, interval: 900, standIn: standIn);
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, flinchAt: start);
        _ = stage.Play(milliseconds: 900);
        string[] heard = [.. stage.Heard.Select(selector: item => item.Play.Cue)];
        heard.Count(predicate: cue => cue is "swing.club.right").ShouldBe(expected: times);
        heard.Count(predicate: cue => cue is "hit.flesh.blunt").ShouldBe(expected: times);
    }
}
