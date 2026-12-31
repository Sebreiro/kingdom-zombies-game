using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves where a blow lands on a body, what it meets there and what the picture of it gets.</summary>
[Trait("Tier", "1")]
public sealed class FightPlacesTests
{
    /// <summary>Each kind of blow has its place, and swings take turns between the chest and the shoulder.</summary>
    [Fact]
    public void Of_EachKind_HasItsPlace()
    {
        FightPlaces.Of(kind: "punch", number: 4).ShouldBe(expected: FightPlace.Head);
        FightPlaces.Of(kind: "thrust", number: 4).ShouldBe(expected: FightPlace.Belly);
        FightPlaces.Of(kind: "kick", number: 4).ShouldBe(expected: FightPlace.Hips);
        FightPlaces.Of(kind: "swing", number: 3).ShouldBe(expected: FightPlace.Chest);
        FightPlaces.Of(kind: "swing", number: 4).ShouldBe(expected: FightPlace.Shoulder);
        FightPlaces.Of(kind: "arrow", number: 4).ShouldBe(expected: FightPlace.Chest);
    }

    /// <summary>The helmet covers the head and the plate the trunk. Broken armour is only cloth.</summary>
    [Theory]
    [InlineData("punch", FightWear.Nothing)]
    [InlineData("punch", FightWear.Helmet, "IT-18", "IT-20")]
    [InlineData("punch", FightWear.Cloth, "IT-18!")]
    [InlineData("punch", FightWear.Cloth, "IT-14")]
    [InlineData("punch", FightWear.Nothing, "IT-20")]
    [InlineData("swing", FightWear.Plate, "IT-11", "IT-20")]
    [InlineData("thrust", FightWear.Improvised, "IT-19", "IT-18")]
    [InlineData("swing", FightWear.Cloth, "IT-20!")]
    [InlineData("swing", FightWear.Cloth, "IT-11")]
    [InlineData("swing", FightWear.Nothing, "IT-18")]
    [InlineData("kick", FightWear.Cloth, "IT-12", "IT-20")]
    public void Wear_FollowsTheWornLayersAndThePlace(string kind, object expected, params string[] worn)
    {
        FightPlaces.Wear(actor: SoundStage.Person(id: "me", worn: worn), place: FightPlaces.Of(kind: kind, number: 1))
                .ShouldBe(expected: (FightWear)expected);
    }

    /// <summary>
    /// The point is on the part of the body, nearest to the weapon, and never behind the body as the attacker sees it.
    /// </summary>
    [Fact]
    public void Contact_IsOnTheBodyOnTheSideOfTheAttacker()
    {
        FightPlaces.Contact(radius: 10, blow: null, side: -1).ShouldBe(expected: (-8, 0));
        FightPlaces.Contact(radius: 10, blow: ((40, 3), (5, 3)), side: 1).ShouldBe(expected: (5, 3));
        FightPlaces.Contact(radius: 10, blow: ((40, 3), (-20, 3)), side: 1).ShouldBe(expected: (0, 3));
        (double x, double y) = FightPlaces.Contact(radius: 10, blow: ((40, -30), (30, -30)), side: 1);
        Math.Sqrt(d: (x * x) + (y * y)).ShouldBe(expected: 8, tolerance: 0.001);
        (x > 0, y < 0).ShouldBe(expected: (true, true));
        FightPlaces.Contact(radius: 10, blow: ((-40, 6), (-20, 6)), side: 1).x.ShouldBe(expected: 0);
        FightPlaces.Contact(radius: 10, blow: ((4, 4), (4, 4)), side: 1).ShouldBe(expected: (4, 4));
        (x, y) = FightPlaces.Contact(radius: 10, blow: ((40, 3), (5, 3)), side: 1, helmet: true);
        (x > 5, y < -5).ShouldBe(expected: (true, true));
    }

    /// <summary>
    /// The health follows from the packaged tables as the rules count it: the weapon, the kind of the zombie, a heavy
    /// blow and the armour that still holds.
    /// </summary>
    [Fact]
    public void Harm_FollowsThePackagedTables()
    {
        FightHarm harm = Harm();
        EquipmentProjectionSubject bare = SoundStage.Person(id: "me");
        harm.Of(hit: Swing(item: "IT-06"), victim: bare).ShouldBe(expected: 32, tolerance: 0.001);
        harm.Of(hit: Swing(item: "IT-06") with { Heavy = true }, victim: bare).ShouldBe(expected: 48, tolerance: 0.001);
        harm.Of(hit: Swing(item: null), victim: bare).ShouldBe(expected: 8, tolerance: 0.001);
        harm.Of(hit: Swing(item: null, archetype: "brute"), victim: bare).ShouldBe(expected: 22, tolerance: 0.001);
        harm.Of(hit: Swing(item: "IT-04", archetype: "brute"), victim: bare).ShouldBe(expected: 18 * 1.35,
                tolerance: 0.001);
        harm.Of(hit: Swing(item: "IT-06"), victim: SoundStage.Person(id: "me", worn: ["IT-18", "IT-20"])).ShouldBe(
                expected: 32 * 0.9 * 0.6, tolerance: 0.001);
        harm.Of(hit: Swing(item: "IT-06"), victim: SoundStage.Person(id: "me", worn: ["IT-20!"])).ShouldBe(
                expected: 32, tolerance: 0.001);
        harm.Of(hit: Swing(item: "IT-06") with { Kind = "kick" }, victim: bare).ShouldBe(expected: 0);
        harm.Of(hit: Swing(item: "IT-06") with { Kind = "arrow", Blow = null }, victim: bare).ShouldBe(expected: 22,
                tolerance: 0.001);
        _ = Should.Throw<InvalidDataException>(actual: () => FightHarm.Parse(combat: "{}"u8.ToArray(),
                zombies: "{}"u8.ToArray()));
    }

    /// <summary>
    /// A host adds an attack that nobody can do, with the item of another one or without anything else. The rules
    /// ignore such a row, and so does the picture of a hit. Every attack of the packaged table counts.
    /// </summary>
    [Fact]
    public void Harm_ExtraAttack_IsIgnored()
    {
        JsonNode combat = JsonNode.Parse(utf8Json: Packaged(path: FightHarm.CombatPath)).ShouldNotBeNull();
        JsonArray attacks = combat["attacks"].ShouldNotBeNull().AsArray();
        attacks.Insert(index: 0, item: JsonNode.Parse(
                json: """{"attackId":"weapon.new","itemRef":"IT-06","damage":1}"""));
        attacks.Add(value: JsonNode.Parse(json: """{"attackId":"weapon.other"}"""));
        var harm = FightHarm.Parse(combat: JsonSerializer.SerializeToUtf8Bytes(value: combat),
                zombies: Packaged(path: FightHarm.ZombiesPath));
        EquipmentProjectionSubject bare = SoundStage.Person(id: "me");
        harm.Of(hit: Swing(item: "IT-06"), victim: bare).ShouldBe(expected: 32, tolerance: 0.001);
        foreach (string item in attacks.Skip(count: 1).SkipLast(count: 1).Select(selector: row =>
                (string?)row.ShouldNotBeNull()["itemRef"]).OfType<string>())
        {
            harm.Of(hit: Swing(item: item), victim: bare).ShouldBe(expected: Harm().Of(hit: Swing(item: item),
                    victim: bare), tolerance: 0.001);
            harm.Of(hit: Swing(item: item), victim: bare).ShouldNotBe(expected: harm.Of(hit: Swing(item: "IT-99"),
                    victim: bare), customMessage: item);
        }
    }

    /// <summary>
    /// The picture gets the way of the blow, the blood of the body and its armour. A shove takes no health and throws
    /// no sparks, and an arrow goes on as it flew.
    /// </summary>
    [Fact]
    public void Make_TellsThePictureWhatHappened()
    {
        EquipmentProjectionSubject zombie = SoundStage.Person(id: "z", body: "CH-08", hostile: true, worn: "IT-20");
        FightImpact swing = Make(hit: Swing(item: "IT-06") with { Force = FightForce.Stagger }, victim: zombie);
        (swing.Victim, swing.Attacker, swing.Weapon).ShouldBe(expected: ("z", "a", "IT-06"));
        (swing.Blood, swing.Wear, swing.Force).ShouldBe(expected: (FightBlood.Bloater, FightWear.Plate,
                FightForce.Stagger));
        (swing.At, swing.X, swing.Y, swing.Ground, swing.Damage).ShouldBe(expected: (1050, 100, 500, 540, 20));
        swing.Way.x.ShouldBe(expected: 1);
        FightImpact kick = Make(hit: Swing(item: "IT-06") with { Kind = "kick", Place = FightPlace.Chest },
                victim: zombie);
        (kick.Damage, kick.Wear).ShouldBe(expected: (0, FightWear.Cloth));
        FightImpact fist = Make(hit: Swing(item: null), victim: SoundStage.Person(id: "me"));
        (fist.Weapon, fist.Blood, fist.Wear).ShouldBe(expected: (StainMemory.Fist(right: true), FightBlood.Person,
                FightWear.Nothing));
        FightImpact arrow = Make(hit: Swing(item: null) with { Blow = null, Shot = ((0, 0), (-9, 2)) },
                victim: zombie);
        (arrow.Way, arrow.Attacker, arrow.Weapon).ShouldBe(expected: ((-9, -2), null, null));
    }

    internal static FightHarm Harm()
    {
        return FightHarm.Parse(combat: Packaged(path: FightHarm.CombatPath), zombies: Packaged(
                path: FightHarm.ZombiesPath));
    }

    internal static FightHit Swing(string? item, string? archetype = null)
    {
        EquipmentProjectionSubject actor = SoundStage.Person(id: "a", right: item ?? "Empty");
        return new FightHit
        {
            Victim = "z",
            Contact = 1050,
            Kind = "swing",
            Side = -1,
            Force = FightForce.Plain,
            Place = FightPlace.Chest,
            Blow = new FightBlow
            {
                Actor = new EquipmentProjectionSubject(id: "a", body: actor.Body, at: actor.At, facing: 1,
                        layers: actor.Layers, crowned: false, hostile: archetype is not null, movement: "idle")
                {
                    Archetype = archetype,
                },
                Right = true,
                Item = item,
                Start = 1000,
                Contact = 1050,
            },
        };
    }

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }

    private static FightImpact Make(FightHit hit, EquipmentProjectionSubject victim)
    {
        return FightImpacts.Make(hit: hit, victim: victim, at: (100, 500), ground: 540, distance: 2, damage: 20,
                elapsed: 1040);
    }
}
