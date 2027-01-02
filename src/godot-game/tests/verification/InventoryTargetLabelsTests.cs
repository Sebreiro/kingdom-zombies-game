using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the names of nearby targets: readable, stable, different from each other.</summary>
[Trait("Tier", "1")]
public sealed class InventoryTargetLabelsTests
{
    /// <summary>There is one stash, and its name is the same with and without other targets.</summary>
    [Fact]
    public void Stash_AnyList_IsTheCampStash()
    {
        var labels = new InventoryTargetLabels(texts: new InventoryTexts(copy: CampPeopleFixture.English));
        labels.Label(target: _stash, readback: null).ShouldBe(expected: "Camp stash");
        _ = labels.Label(target: ("Npc", "survivor-02"), readback: Readback());
        labels.Label(target: _stash, readback: Readback()).ShouldBe(expected: "Camp stash");
    }

    /// <summary>A survivor has the number of the People tab, or the one in its id while the world has no row.</summary>
    [Fact]
    public void Survivor_WorldRow_HasThePeopleTabNumber()
    {
        var labels = new InventoryTargetLabels(texts: new InventoryTexts(copy: CampPeopleFixture.English));
        labels.Label(target: ("Npc", "survivor-07"), readback: Readback(people: [("survivor-02", 2),
            ("survivor-07", 70)])).ShouldBe(expected: "Survivor 70");
        labels.Label(target: ("Npc", "survivor-12"), readback: Readback()).ShouldBe(expected: "Survivor 12");
        labels.Label(target: ("Npc", "survivor-12"), readback: Readback(people: [("survivor-12", 12)]))
                .ShouldBe(expected: "Survivor 12");
        labels.Label(target: ("Npc", "survivor-03"), readback: null).ShouldBe(expected: "Survivor 3");
    }

    /// <summary>Corpses and loot piles are counted apart, whatever their ids look like.</summary>
    [Fact]
    public void CorpsesAndPiles_AnyIds_AreNumberedByKind()
    {
        (string kind, string id)[] targets = [("Corpse", "run.corpse.41"), ("Pile", "run.pile.41"),
            ("Pile", "carcass.left.d1.deer.1"), ("Pile", "carcass.right.d1.deer.1"), ("Corpse", "run.corpse.7")];
        var labels = new InventoryTargetLabels(texts: new InventoryTexts(copy: CampPeopleFixture.English));
        targets.Select(selector: target => labels.Label(target: target, readback: Readback())).ShouldBe(expected:
                ["Corpse 1", "Loot pile 1", "Loot pile 2", "Loot pile 3", "Corpse 2"]);
    }

    /// <summary>A target keeps its name when others leave, return or are read in another order.</summary>
    [Fact]
    public void Names_ChangingList_StayAndDiffer()
    {
        var labels = new InventoryTargetLabels(texts: new InventoryTexts(copy: CampPeopleFixture.English));
        (string kind, string id)[] targets = [.. Enumerable.Range(start: 1, count: 12).SelectMany(selector: index =>
                new[] { ("Corpse", "run.corpse." + index), ("Pile", "run.pile." + index),
                    ("Npc", "survivor-0" + index) }), _stash];
        string[] first = [.. targets.Select(selector: target => labels.Label(target: target, readback: Readback()))];
        first.Distinct(comparer: StringComparer.OrdinalIgnoreCase).Count().ShouldBe(expected: targets.Length);
        labels.Label(target: ("Corpse", "run.corpse.99"), readback: Readback()).ShouldBe(expected: "Corpse 13");
        string[] again = [.. targets.Reverse().Select(selector: target => labels.Label(target: target,
                readback: Readback())).Reverse()];
        again.ShouldBe(expected: first);
        labels.Label(target: ("Corpse", "run.corpse.3"), readback: null).ShouldBe(expected: "Corpse 3");
    }

    /// <summary>Survivor ids that hold the same number, or none, still give different names.</summary>
    [Fact]
    public void Survivor_EqualNumbers_GetDifferentNames()
    {
        var labels = new InventoryTargetLabels(texts: new InventoryTexts(copy: CampPeopleFixture.English));
        labels.Label(target: ("Npc", "survivor-01"), readback: null).ShouldBe(expected: "Survivor 1");
        labels.Label(target: ("Npc", "guest-01"), readback: null).ShouldBe(expected: "Survivor 2");
        labels.Label(target: ("Npc", "stranger"), readback: null).ShouldBe(expected: "Survivor 3");
        labels.Label(target: ("Npc", "guest-01"), readback: null).ShouldBe(expected: "Survivor 2");
    }

    /// <summary>A new session starts counting again.</summary>
    [Fact]
    public void Numbers_NewSession_StartAgain()
    {
        var labels = new InventoryTargetLabels(texts: new InventoryTexts(copy: CampPeopleFixture.English));
        labels.Label(target: ("Pile", "run.pile.5"), readback: Readback()).ShouldBe(expected: "Loot pile 1");
        labels.Label(target: ("Pile", "run.pile.6"), readback: Readback()).ShouldBe(expected: "Loot pile 2");
        labels.Label(target: ("Pile", "run.pile.6"), readback: Readback(session: "next"))
                .ShouldBe(expected: "Loot pile 1");
    }

    private static readonly (string kind, string id) _stash = ("Stash", "foundation.stash");

    private static FoundationRunReadback Readback(string session = "s",
            params (string id, long ordinal)[] people)
    {
        JsonElement world = JsonSerializer.SerializeToElement(value: new
        {
            People = people.Select(selector: person => new { Id = person.id, Ordinal = person.ordinal }),
        });
        var host = new FoundationParticipantState(bindingId: "local", label: "Host", slot: 1, ready: true,
                actor: new FoundationActorState(sessionId: session, playerId: "host", actorId: "a1",
                        positionSubunits: 0, facing: 1, elapsedMilliseconds: 0));
        return new FoundationRunReadback(roster: new FoundationSnapshot(sessionId: session, revision: 1,
                participants: [host]), world: world, views: [],
                feedback: null);
    }
}
