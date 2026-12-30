using System;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a save in the middle of a fight goes on as if nothing had happened: a body that staggers or lies stays
/// so for the rest of its time, the blow of a zombie lands, and the shove still waits. No changed file can hold a body
/// for ever or start a blow.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightSaveTests
{
    /// <summary>
    /// The run is saved 100 ms after the state began. The loaded run has the same state and the same bytes, and both
    /// are still equal after each step until all states are over.
    /// </summary>
    [Theory]
    [InlineData("stagger")]
    [InlineData("fall")]
    [InlineData("stagger of the player")]
    [InlineData("fall of the player")]
    [InlineData("shove")]
    [InlineData("blow of a zombie")]
    public void Save_InTheMiddleOfAFight_GoesOnLikeTheRunBefore(string state)
    {
        (FoundationSession session, string id, FoundationSession loaded) = Fighting(state: state);
        byte[] saved = session.CaptureRunSnapshot();
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        State(session: session, id: id).ShouldNotBe(expected: (null, null, 0, null, null, null));
        State(session: loaded, id: id).ShouldBe(expected: State(session: session, id: id));
        loaded.CaptureRunSnapshot().ShouldBe(expected: saved);
        CampCoherenceTests.LockStep(first: session, second: loaded, steps: [1, 99, 100, 250, 250, 400, 700, 2000]);
        RunImpact.Refusal(survivor: Body(session: loaded, id: id), now: 3900).ShouldBeNull();
    }

    /// <summary>
    /// The same through the content of a real save, which another session opens: the zombie still lies and the player
    /// too, and both get up at their time.
    /// </summary>
    [Fact]
    public void SavedRun_BothLie_GetUpAtTheirTime()
    {
        (FoundationSession session, _, _) = Fighting(state: "fall");
        FightDriver.Throw(session: session, id: Person);
        FoundationSession opened = SavedRunTests.Again(session: session);
        (Body(session: opened, id: Enemy).ActsAt, Body(session: opened, id: Person).ActsAt).ShouldBe(
                expected: (1400, 1500));
        opened.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Status.ShouldNotBe(
                expected: CombatStatus.Accepted);
        opened.Step(elapsedMilliseconds: 1400);
        opened.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 2).Status.ShouldBe(
                expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// A value that the rules cannot give is refused, and the run stays as it is. The save is made at 100 ms; the blow
    /// of the zombie began at 16 ms and the other states at 0 ms.
    /// </summary>
    [Theory]
    [InlineData("stagger", "StaggerUntil", "-1")]
    [InlineData("stagger", "StaggerUntil", "851")]
    [InlineData("stagger", "DownSide", "1")]
    [InlineData("stagger", "ActsAt", "1400")]
    [InlineData("stagger", "LandsAt", "450")]
    [InlineData("stagger", "ShoveAt", "0")]
    [InlineData("fall", "DownAt", "101")]
    [InlineData("fall", "DownAt", "-1")]
    [InlineData("fall", "DownAt", "1")]
    [InlineData("fall", "DownAt", "null")]
    [InlineData("fall", "DownSide", "0")]
    [InlineData("fall", "DownSide", "2")]
    [InlineData("fall", "ActsAt", "1399")]
    [InlineData("fall", "ActsAt", "1401")]
    [InlineData("fall", "ActsAt", "null")]
    [InlineData("shove", "ShoveAt", "101")]
    [InlineData("shove", "ShoveAt", "-1")]
    [InlineData("shove", "LandsAt", "400")]
    [InlineData("blow of a zombie", "LandsAt", "465")]
    [InlineData("blow of a zombie", "LandsAt", "467")]
    [InlineData("blow of a zombie", "LandsAt", "600000")]
    [InlineData("blow of a zombie", "StaggerUntil", "300")]
    public void Load_ImpossibleFight_IsRefused(string state, string field, string value)
    {
        (FoundationSession session, string id, _) = Fighting(state: state);
        CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
        {
            JsonObject fight = Row(root: root, id: id)["Fight"].ShouldNotBeNull().AsObject();
            fight.ContainsKey(propertyName: field).ShouldBeTrue();
            fight[field] = JsonNode.Parse(json: value);
        });
    }

    /// <summary>The longest stagger of the rules is still accepted.</summary>
    [Fact]
    public void Load_LongestStagger_IsAccepted()
    {
        (FoundationSession session, string id, FoundationSession loaded) = Fighting(state: "stagger");
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        Row(root: root, id: id)["Fight"].ShouldNotBeNull()["StaggerUntil"] = 850;
        loaded.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        Body(session: loaded, id: id).StaggerUntil.ShouldBe(expected: 850);
    }

    /// <summary>
    /// Every row names the field, also when nothing ever happened to the body. A row without it, or a fight without
    /// one of its values, is refused.
    /// </summary>
    [Fact]
    public void Load_MissingField_IsRefused()
    {
        (FoundationSession session, string id, _) = Fighting(state: "fall");
        byte[] saved = session.CaptureRunSnapshot();
        JsonObject before = JsonNode.Parse(utf8Json: saved).ShouldNotBeNull().AsObject();
        JsonObject calm = Row(root: before, id: Person);
        calm.ContainsKey(propertyName: "Fight").ShouldBeTrue();
        calm["Fight"].ShouldBeNull();
        CampSeamTests.RejectEdit(session: session, baseline: saved, edit: root =>
                Row(root: root, id: Person).Remove(propertyName: "Fight").ShouldBeTrue());
        foreach (string field in new[] { "StaggerUntil", "DownAt", "DownSide", "ActsAt", "LandsAt", "ShoveAt" })
        {
            CampSeamTests.RejectEdit(session: session, baseline: saved, edit: root => Row(root: root, id: id)["Fight"]
                    .ShouldNotBeNull().AsObject().Remove(propertyName: field).ShouldBeTrue());
        }
    }

    private const string Person = SurvivorsMeleeTests.Owner;
    private const string Enemy = "enemy";

    /// <summary>
    /// Gives a run 100 ms after the state began, the body that has it, and a new run that can take a save of it.
    /// </summary>
    private static (FoundationSession session, string id, FoundationSession fresh) Fighting(string state)
    {
        if (state is "blow of a zombie")
        {
            FoundationSession field = SpitAndAcidTests.Field(person: 20_000);
            string zombie = SpitAndAcidTests.Add(session: field, archetype: "shambler", at: 20_500);
            field.Step(elapsedMilliseconds: 16);
            field.Step(elapsedMilliseconds: 84);
            return (field, zombie, SpitAndAcidTests.Field(person: 20_000));
        }

        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -5000);
        string id = state is "stagger" or "fall" ? Enemy : Person;
        if (state is "shove")
        {
            session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 100_000,
                    y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
        }
        else if (state.StartsWith(value: "fall", comparisonType: StringComparison.Ordinal))
        {
            FightDriver.Throw(session: session, id: id);
        }
        else
        {
            FightDriver.Stagger(session: session, id: id, milliseconds: 500);
        }

        session.Step(elapsedMilliseconds: 100);
        return (session, id, SurvivorsMeleeTests.Start());
    }

    private static (decimal? stagger, decimal? down, int side, decimal? acts, decimal? lands, decimal? shove) State(
            FoundationSession session, string id)
    {
        RunSurvivor body = Body(session: session, id: id);
        return (body.StaggerUntil, body.DownAt, body.DownSide, body.ActsAt, body.LandsAt, body.ShoveAt);
    }

    private static RunSurvivor Body(FoundationSession session, string id)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    private static JsonObject Row(JsonObject root, string id)
    {
        return root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray().Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: (string?)row.ShouldNotBeNull()["Id"], y: id)).ShouldNotBeNull()
                .AsObject();
    }
}
