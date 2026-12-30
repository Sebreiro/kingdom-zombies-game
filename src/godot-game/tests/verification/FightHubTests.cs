using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the fight page of the inspection hub gives the figures of the game a public world that a guest accepts,
/// and that each situation shows what its name says by the rules of the content files. The compiled hub makes the
/// worlds.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightHubTests
{
    /// <summary>Every moment of every situation passes the checks of the wire and the reader of the figures.</summary>
    [Fact]
    public void Wire_EverySituationAtEveryMoment_ReadsAsAWorldOfTheGame()
    {
        string[] ids = Ids();
        ids.Length.ShouldBe(expected: 29);
        ids.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: ids.Length);
        foreach (string id in ids)
        {
            int length = Wire(id: id, age: 0).GetProperty(propertyName: "Length").GetInt32();
            for (int age = -500; age < length; age += 250)
            {
                EquipmentProjectionFrame frame = Frame(wire: Wire(id: id, age: age));
                (frame.Actors.Length + frame.Corpses.Length).ShouldBe(expected: id.StartsWith(value: "hurt.",
                        comparisonType: StringComparison.Ordinal) ? 1 : 2, customMessage: id);
            }
        }
    }

    /// <summary>Each kind of zombie holds its blow back for its own time, and its blow then hits.</summary>
    [Theory(DisplayName = "Fight page: the wind-up of each kind")]
    [InlineData("shambler", 450)]
    [InlineData("runner", 250)]
    [InlineData("brute", 700)]
    [InlineData("armored", 500)]
    [InlineData("spitter", 450)]
    [InlineData("archer", 450)]
    [InlineData("bloater", 600)]
    public void Wire_WindUpOfAKind_LandsAfterItsTime(string kind, int time)
    {
        EquipmentProjectionSubject before = Subject(id: "wind-up." + kind, age: time - 1, member: "Striker");
        before.Archetype.ShouldBe(expected: kind);
        before.WindUp.ShouldNotBeNull();
        Subject(id: "wind-up." + kind, age: time - 1, member: "Target").Hit.ShouldBeNull();
        Subject(id: "wind-up." + kind, age: time, member: "Striker").WindUp.ShouldBeNull();
        Subject(id: "wind-up." + kind, age: time, member: "Target").Hit.ShouldNotBeNull();
    }

    /// <summary>Each blow shows the kind and the effect that its name promises.</summary>
    [Theory(DisplayName = "Fight page: the hit of each situation")]
    [InlineData("heavy.punch", 400, "punch", "none")]
    [InlineData("heavy.thrust", 400, "thrust", "none")]
    [InlineData("heavy.swing", 400, "swing", "down")]
    [InlineData("shove.shambler", 0, "kick", "stagger")]
    [InlineData("hit.punch", 0, "punch", "none")]
    [InlineData("hit.thrust", 0, "thrust", "none")]
    [InlineData("hit.swing", 0, "swing", "none")]
    [InlineData("hit.kick", 0, "kick", "none")]
    [InlineData("hit.behind", 0, "thrust", "none")]
    [InlineData("stagger.a", 0, "swing", "stagger")]
    [InlineData("stagger.b", 0, "swing", "stagger")]
    [InlineData("stagger.behind", 0, "swing", "stagger")]
    public void Wire_BlowOfASituation_HasItsKindAndEffect(string id, int age, string kind, string effect)
    {
        EquipmentProjectionSubject target = Subject(id: id, age: age, member: "Target");
        target.Hit.ShouldNotBeNull().Kind.ShouldBe(expected: kind);
        target.Hit.Effect.ShouldBe(expected: effect);
        (target.Fall is not null).ShouldBe(expected: effect is "down");
    }

    /// <summary>Each fall begins at a moment for which the rig chooses the promised fall and rise.</summary>
    [Theory(DisplayName = "Fight page: the fall and the rise")]
    [InlineData("fall.back.a", true)]
    [InlineData("fall.back.b", true)]
    [InlineData("fall.back.c", true)]
    [InlineData("fall.front.a", false)]
    [InlineData("fall.front.b", false)]
    public void Wire_Fall_StartsWhenTheRigChoosesIt(string id, bool front)
    {
        for (int number = 1; number <= 20; number++)
        {
            JsonElement wire = Wire(id: id, age: 700, number: number);
            string name = FoundationActorNode.Name(actorId: wire.GetProperty(propertyName: "Target").GetString()
                    .ShouldNotBeNull());
            (string down, string up) = RigTumble.Clips(at: wire.GetProperty(propertyName: "Lands").GetInt64(),
                    front: front, offset: RigBodies.Hash(text: name) % 1000 / 1000.0);
            down.ShouldBe(expected: wire.GetProperty(propertyName: "Clip").GetString());
            up.ShouldBe(expected: wire.GetProperty(propertyName: "Rise").GetString());
        }
    }

    /// <summary>
    /// The blow on a helmet meets the helmet in every playing: it is a punch, which always goes to the head. The
    /// picture throws sparks there, and the sound is the one of plate.
    /// </summary>
    [Fact]
    public void Wire_BlowOnAHelmet_MeetsTheHelmetEveryTime()
    {
        for (int number = 1; number <= 20; number++)
        {
            JsonElement wire = Wire(id: "armor.helmet", age: 0, number: number);
            string? name = wire.GetProperty(propertyName: "Target").GetString();
            EquipmentProjectionSubject target = Frame(wire: wire).Actors.Single(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.Id, y: name));
            EquipmentProjectionHit hit = target.Hit.ShouldNotBeNull();
            FightPlaces.Wear(actor: target, place: FightPlaces.Of(kind: hit.Kind, number: hit.Number)).ShouldBe(
                    expected: FightWear.Helmet);
            SoundWear.Armor(actor: target, kind: hit.Kind).ShouldBe(expected: "plate");
        }
    }

    /// <summary>
    /// A mistyped field of a content file is an error of the content that names the field, which the page shows.
    /// </summary>
    [Theory(DisplayName = "Fight page: a wrong field is named")]
    [InlineData("config/combat.json", "\"impact\"", "\"impakt\"", "heavy.swing", "FIGHT_FIELD impact is missing")]
    [InlineData("config/combat.json", "\"knockdownMargin\"", "\"knockdown\"", "heavy.swing",
            "FIGHT_FIELD knockdownMargin is missing")]
    [InlineData("config/combat.json", "\"windUpSeconds\": ", "\"windUpSeconds\": true, \"old\": ", "heavy.swing",
            "FIGHT_FIELD windUpSeconds is True and not Number")]
    [InlineData("config/combat.json", "\"attackId\"", "\"attack\"", "hit.punch",
            "FIGHT_FIELD attackId is missing")]
    [InlineData("config/zombies.json", "\"unarmedForce\"", "\"force\"", "wind-up.brute",
            "FIGHT_FIELD unarmedForce is missing")]
    public void Wire_WrongField_IsNamed(string file, string field, string wrong, string id, string message)
    {
        string text = Encoding.UTF8.GetString(bytes: CampHubSamples.Content(file: file));
        text.ShouldContain(expected: field);
        byte[] edited = Encoding.UTF8.GetBytes(s: text.Replace(oldValue: field, newValue: wrong,
                comparisonType: StringComparison.Ordinal));
        bool combat = file is "config/combat.json";
        Should.Throw<TargetInvocationException>(actual: () => Text(id: id, age: 0, combat: combat ? edited : null,
                zombies: combat ? null : edited)).InnerException.ShouldBeOfType<InvalidDataException>().Message
                .ShouldBe(expected: message);
    }

    /// <summary>The killed zombie is a body from the moment of the blow on.</summary>
    [Fact]
    public void Wire_Kill_LeavesABody()
    {
        Frame(wire: Wire(id: "kill", age: -1)).Corpses.ShouldBeEmpty();
        Frame(wire: Wire(id: "kill", age: 0)).Corpses.ShouldHaveSingleItem();
        Frame(wire: Wire(id: "kill", age: 0)).Actors.ShouldHaveSingleItem();
    }

    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;
    private static readonly Type _wire = Assembly.Load(rawAssembly: File.ReadAllBytes(path: Path.Combine(
            path1: ProofProtocol.Root, path2: "src/godot-game/game/.godot/mono/temp/bin/Debug/KingdomZombies.dll")))
            .GetType(name: "KingdomZombies.Inspection.Fight.FightWire", throwOnError: true).ShouldNotBeNull();

    private static string[] Ids()
    {
        return _wire.GetMethod(name: "Ids", bindingAttr: Hidden).ShouldNotBeNull().Invoke(obj: null, parameters: [])
                .ShouldBeOfType<string[]>();
    }

    private static JsonElement Wire(string id, int age, int number = 1)
    {
        using var document = JsonDocument.Parse(json: Text(id: id, age: age, number: number));
        return document.RootElement.Clone();
    }

    /// <summary>Asks the hub for a world, with the packaged content files where no other bytes are given.</summary>
    private static string Text(string id, int age, int number = 1, byte[]? combat = null, byte[]? zombies = null)
    {
        return _wire.GetMethod(name: "Wire", bindingAttr: Hidden).ShouldNotBeNull().Invoke(obj: null,
                parameters: [combat ?? CampHubSamples.Content(file: "config/combat.json"),
                    zombies ?? CampHubSamples.Content(file: "config/zombies.json"), id, number, age])
                .ShouldBeOfType<string>();
    }

    private static EquipmentProjectionFrame Frame(JsonElement wire)
    {
        JsonElement world = wire.GetProperty(propertyName: "World");
        foreach (string collection in new[] { "Hostiles", "Bodies" })
        {
            foreach (JsonElement row in world.GetProperty(propertyName: collection).EnumerateArray())
            {
                HostileRows.Validate(collection: collection, row: row);
            }
        }

        foreach (JsonElement row in world.GetProperty(propertyName: "Actors").EnumerateArray())
        {
            ProtocolFights.ValidateActor(row: row);
        }

        return FoundationEquipmentProjection.Read(revision: 1, world: world);
    }

    private static EquipmentProjectionSubject Subject(string id, int age, string member)
    {
        JsonElement wire = Wire(id: id, age: age);
        string name = wire.GetProperty(propertyName: member).GetString().ShouldNotBeNull();
        return Frame(wire: wire).Actors.Single(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: name));
    }
}
