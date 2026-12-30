using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the shield on the side of a player: what the button of the hand asks the host for, how the raised shield
/// reaches every picture through the rows of the world, which forged rows the client refuses, and what the tile of the
/// hand shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class ShieldViewTests
{
    /// <summary>
    /// The button of a hand with a shield raises it at the press, holds it up while it is held and lowers it at the
    /// release. It never strikes. While it is up the survivor fights, so it keeps facing the pointer.
    /// </summary>
    [Fact]
    public void Button_OfAShieldHand_RaisesWhileHeldAndLowersAtTheRelease()
    {
        var left = new FoundationHandInput(right: false, shield: IsShield);
        new FoundationHandInput(right: false).Use(actor: Subject(left: Shield)).ShouldBe(expected: HandUse.Strike);
        left.Use(actor: Subject(left: Shield)).ShouldBe(expected: HandUse.Guard);
        left.Use(actor: Subject(right: Shield)).ShouldBe(expected: HandUse.Strike);
        (left.Guarding, left.Fighting(now: 0)).ShouldBe(expected: (false, false));
        left.Press(aim: (1, 2), actor: Subject(left: Shield), now: 0).ShouldBe(expected: ("guard", "left", (1, 2)));
        (left.Guarding, left.Fighting(now: 0), left.Drawing).ShouldBe(expected: (true, true, false));
        EquipmentProjectionSubject up = Subject(left: Shield, leftUp: true);
        foreach (long now in new long[] { 16, 400, 5000, 60_000 })
        {
            left.Hold(held: true, aim: (now, 2), actor: up, elapsed: now, now: now).ShouldBeNull();
            left.Fighting(now: now).ShouldBeTrue();
        }

        left.Hold(held: false, aim: (3, 4), actor: up, elapsed: 60_016, now: 60_016)
                .ShouldBe(expected: ("guard", "left", null));
        (left.Guarding, left.Fighting(now: 60_016)).ShouldBe(expected: (false, false));
        left.Hold(held: false, aim: (3, 4), actor: Subject(left: Shield), elapsed: 60_032, now: 60_032)
                .ShouldBeNull();
        var right = new FoundationHandInput(right: true, shield: IsShield);
        right.Press(aim: (5, 6), actor: Subject(right: Shield), now: 0)
                .ShouldBe(expected: ("guard", "right", (5, 6)));
        right.Hold(held: true, aim: (5, 6), actor: Subject(right: Shield, rightUp: true), elapsed: 16, now: 16)
                .ShouldBeNull();
        right.Hold(held: false, aim: null, actor: Subject(right: Shield, rightUp: true), elapsed: 32, now: 32)
                .ShouldBe(expected: ("guard", "right", null));
    }

    /// <summary>
    /// The other hand strikes beside a raised shield, and the shield stays up. The button that lets a drawn string
    /// down does nothing to a shield.
    /// </summary>
    [Fact]
    public void Button_OfTheOtherHand_StrikesBesideTheRaisedShield()
    {
        (decimal at, decimal ready)? club = null;
        var hands = new FoundationHandsInput(shield: IsShield, strike: right => right ? club : null);
        EquipmentProjectionSubject rest = Subject(left: Shield, right: "IT-04");
        EquipmentProjectionSubject up = Subject(left: Shield, right: "IT-04", leftUp: true);
        hands.Press(right: false, aim: (1, 2), actor: rest, now: 0).ShouldBe(expected: ("guard", "left", (1, 2)));
        hands.Press(right: true, aim: (3, 4), actor: up, now: 100).ShouldBe(expected: ("attack", "right", (3, 4)));
        hands.Hold(right: false, held: true, aim: (3, 4), actor: up, elapsed: 100, now: 116).ShouldBeNull();
        club = (100, 1000);
        EquipmentProjectionSubject striking = Subject(left: Shield, right: "IT-04", leftUp: true, strike: (100, 1000),
                hand: "right");
        hands.Hold(right: true, held: true, aim: (3, 4), actor: striking, elapsed: 200, now: 200).ShouldBeNull();
        hands.Hold(right: false, held: true, aim: (3, 4), actor: striking, elapsed: 200, now: 200).ShouldBeNull();
        hands.Hold(right: true, held: true, aim: (5, 6), actor: up, elapsed: 1000, now: 1000)
                .ShouldBe(expected: ("attack", "right", (5, 6)));
        hands.LetDown(actor: up).ShouldBeNull();
        hands.Hold(right: false, held: true, aim: (5, 6), actor: up, elapsed: 1016, now: 1016).ShouldBeNull();
        hands.Fighting(now: 1016).ShouldBeTrue();
        hands.Hold(right: true, held: false, aim: (5, 6), actor: up, elapsed: 1032, now: 1032).ShouldBeNull();
        hands.Fighting(now: 1032).ShouldBeTrue(customMessage: "the shield is still held");
        hands.Hold(right: false, held: false, aim: (5, 6), actor: up, elapsed: 1048, now: 1048)
                .ShouldBe(expected: ("guard", "left", null));
        hands.Fighting(now: 1048).ShouldBeFalse();
    }

    /// <summary>
    /// When the world loses the input, as an opening window takes it, every raised shield comes down: one with the
    /// name of its hand, two with one request that names no hand.
    /// </summary>
    [Fact]
    public void Buttons_ThatLoseTheInput_LowerEveryShield()
    {
        var one = new FoundationHandsInput(shield: IsShield);
        _ = one.Press(right: true, aim: (1, 2), actor: Subject(right: Shield), now: 0);
        one.Cancel().ShouldBe(expected: ("guard", "right", null));
        one.Cancel().ShouldBeNull();
        one.Fighting(now: 16).ShouldBeFalse();
        var two = new FoundationHandsInput(shield: IsShield);
        EquipmentProjectionSubject both = Subject(left: Shield, right: Shield);
        two.Press(right: true, aim: (1, 2), actor: both, now: 0).ShouldBe(expected: ("guard", "right", (1, 2)));
        two.Press(right: false, aim: (1, 2), actor: both, now: 0).ShouldBe(expected: ("guard", "left", (1, 2)));
        two.Cancel().ShouldBe(expected: ("guard", null, null));
        two.Cancel().ShouldBeNull();
        two.Hold(right: true, held: true, aim: (1, 2), actor: both, elapsed: 16, now: 16).ShouldBeNull();
        two.Fighting(now: 16).ShouldBeFalse();
    }

    /// <summary>
    /// A broken shield is asked for once, so the host can say that it is broken, and the button holds nothing up. A
    /// shield that breaks or leaves the hand while the button is held comes down at once.
    /// </summary>
    [Fact]
    public void Button_OfABrokenOrMissingShield_HoldsNothingUp()
    {
        var broken = new FoundationHandInput(right: true, shield: IsShield);
        EquipmentProjectionSubject worn = Subject(right: Shield, rightBroken: true);
        broken.Press(aim: (1, 2), actor: worn, now: 0).ShouldBe(expected: ("guard", "right", (1, 2)));
        (broken.Guarding, broken.Fighting(now: 0)).ShouldBe(expected: (false, false));
        foreach (long now in new long[] { 16, 600, 5000 })
        {
            broken.Hold(held: true, aim: (1, 2), actor: worn, elapsed: now, now: now).ShouldBeNull();
        }

        foreach (EquipmentProjectionSubject? later in new[] { worn, Subject(right: "IT-04"), Subject(), null })
        {
            var held = new FoundationHandInput(right: true, shield: IsShield);
            _ = held.Press(aim: (1, 2), actor: Subject(right: Shield), now: 0);
            held.Hold(held: true, aim: (1, 2), actor: later, elapsed: 16, now: 16)
                    .ShouldBe(expected: ("guard", "right", null));
            (held.Guarding, held.Fighting(now: 16)).ShouldBe(expected: (false, false));
            held.Hold(held: true, aim: (1, 2), actor: later, elapsed: 600, now: 600).ShouldBeNull();
        }
    }

    /// <summary>
    /// When the host and the button disagree for longer than an answer takes, the host is asked again, at most once in
    /// that time: to raise the shield that the held button wants up, and to lower the one that no button holds.
    /// </summary>
    [Fact]
    public void ButtonAndHost_ThatDisagree_AskAgain()
    {
        var left = new FoundationHandInput(right: false, shield: IsShield);
        EquipmentProjectionSubject down = Subject(left: Shield);
        EquipmentProjectionSubject up = Subject(left: Shield, leftUp: true);
        _ = left.Press(aim: (1, 2), actor: down, now: 1000);
        left.Hold(held: true, aim: (3, 4), actor: down, elapsed: 0, now: 1499).ShouldBeNull();
        left.Hold(held: true, aim: null, actor: down, elapsed: 0, now: 1500).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: down, elapsed: 0, now: 1500)
                .ShouldBe(expected: ("guard", "left", (3, 4)));
        left.Hold(held: true, aim: (3, 4), actor: down, elapsed: 0, now: 1999).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: up, elapsed: 0, now: 2600).ShouldBeNull();
        left.Hold(held: false, aim: (3, 4), actor: up, elapsed: 0, now: 3000)
                .ShouldBe(expected: ("guard", "left", null));
        left.Hold(held: false, aim: (3, 4), actor: up, elapsed: 0, now: 3499).ShouldBeNull();
        left.Hold(held: false, aim: null, actor: up, elapsed: 0, now: 3500)
                .ShouldBe(expected: ("guard", "left", null));
        left.Hold(held: false, aim: null, actor: up, elapsed: 0, now: 3600).ShouldBeNull();
        left.Hold(held: false, aim: null, actor: down, elapsed: 0, now: 9000).ShouldBeNull();
        var idle = new FoundationHandInput(right: false, shield: IsShield);
        idle.Hold(held: false, aim: null, actor: up, elapsed: 0, now: 700)
                .ShouldBe(expected: ("guard", "left", null));
        idle.Fighting(now: 700).ShouldBeFalse();
    }

    /// <summary>The client takes the shields from the shield table of the combat document, or none.</summary>
    [Fact]
    public void ShieldKinds_ComeFromTheShieldTable()
    {
        using var combat = JsonDocument.Parse(json: "{\"shields\":[{\"itemRef\":\"IT-31\",\"staminaCost\":5}]}");
        Func<string, bool> shield = ShieldKinds.Read(combat: combat.RootElement);
        (shield(arg: Shield), shield(arg: "IT-04"), shield(arg: "Empty")).ShouldBe(expected: (true, false, false));
        using var without = JsonDocument.Parse(json: "{\"weapons\":[]}");
        ShieldKinds.Read(combat: without.RootElement)(arg: Shield).ShouldBeFalse();
        ShieldKinds.Read(combat: default)(arg: Shield).ShouldBeFalse();
        using var shipped = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game", path3: "content/config/combat.json")));
        Func<string, bool> real = ShieldKinds.Read(combat: shipped.RootElement);
        (real(arg: Shield), real(arg: "IT-04"), real(arg: "IT-07")).ShouldBe(expected: (true, false, false));
    }

    /// <summary>
    /// The row of a character tells for each hand whether its shield is up, and the rig holds the arm of that hand in
    /// the guard. A lowered shield and a strike of the other hand leave the row true.
    /// </summary>
    [Fact]
    public void Actor_RaisedShield_ShowsOnItsRowAndItsRig()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        EquipmentProjectionSubject down = Seen(session: session);
        (down.LeftShieldUp, down.RightShieldUp).ShouldBe(expected: (false, false));
        Rig(subject: down).ShouldBe(expected: (0, 0));
        Guard(session: session, hand: CombatHand.Left, raised: true);
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        JsonElement row = Row(world: world);
        (row.GetProperty(propertyName: "LeftShieldUp").ValueKind, row.GetProperty(propertyName: "RightShieldUp")
                .ValueKind).ShouldBe(expected: (JsonValueKind.True, JsonValueKind.False));
        EquipmentProjectionSubject up = Seen(session: session);
        (up.LeftShieldUp, up.RightShieldUp).ShouldBe(expected: (true, false));
        EquipmentProjectionSubject moved = up.Moved(at: (1, 2));
        (moved.LeftShieldUp, moved.RightShieldUp).ShouldBe(expected: (true, false));
        Rig(subject: up).ShouldBe(expected: (1, 0));
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 2, hand: CombatHand.Right).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        EquipmentProjectionSubject striking = Seen(session: session);
        (striking.LeftShieldUp, striking.StrikeHand).ShouldBe(expected: (true, "right"));
        Rig(subject: striking).ShouldBe(expected: (1, 0));
        Guard(session: session, hand: CombatHand.Left, raised: false);
        Seen(session: session).LeftShieldUp.ShouldBeFalse();
    }

    /// <summary>
    /// A row of a character without a flag of the shields does not have its shape. A flag that is neither yes nor no,
    /// and a raised shield in a hand that is free or holds a broken thing, are refused.
    /// </summary>
    [Fact]
    public void Actor_ForgedShieldFlag_IsRefused()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Guard(session: session, hand: CombatHand.Left, raised: true);
        string text = session.ReadRunPublic().ShouldNotBeNull().world.GetRawText();
        const string Shown = "\"LeftShieldUp\":true,\"RightShieldUp\":false";
        text.Split(separator: Shown).Length.ShouldBe(expected: 2);
        Read(world: text).Actors.Single(predicate: actor => actor.Id is SurvivorsMeleeTests.Owner).LeftShieldUp
                .ShouldBeTrue();
        foreach (string changed in new[] { "\"LeftShieldUp\":1,\"RightShieldUp\":false",
            "\"LeftShieldUp\":\"true\",\"RightShieldUp\":false", "\"LeftShieldUp\":null,\"RightShieldUp\":false",
            "\"LeftShieldUp\":true,\"RightShieldUp\":0", "\"LeftShieldUp\":true,\"RightShieldUp\":true",
            "\"LeftShieldUp\":false,\"RightShieldUp\":true" })
        {
            Should.Throw<InvalidDataException>(actual: () => Read(world: text.Replace(oldValue: Shown,
                    newValue: changed, comparisonType: StringComparison.Ordinal)), customMessage: changed)
                    .Message.ShouldBe(expected: "RUN_APPEARANCE_ACTOR");
        }

        foreach (string missing in new[] { "\"LeftShieldUp\":true", "\"RightShieldUp\":false",
            "\"LeftShieldUp\":true,\"RightShieldUp\":false,\"ShieldUp\":true" })
        {
            using var forged = JsonDocument.Parse(json: text.Replace(oldValue: Shown, newValue: missing,
                    comparisonType: StringComparison.Ordinal));
            JsonElement root = forged.RootElement;
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidateWorld(body: root),
                    customMessage: missing).Message.ShouldBe(expected: "WIRE_SHAPE");
        }

        const string Whole = "\"DefinitionId\":\"IT-31\",\"Broken\":false";
        text.Split(separator: Whole).Length.ShouldBe(expected: 2);
        Should.Throw<InvalidDataException>(actual: () => Read(world: text.Replace(oldValue: Whole,
                newValue: "\"DefinitionId\":\"IT-31\",\"Broken\":true", comparisonType: StringComparison.Ordinal)))
                .Message.ShouldBe(expected: "RUN_APPEARANCE_ACTOR");
    }

    /// <summary>
    /// A zombie holds its shield up while a living survivor is at most 16 u away. The number of its row says so for
    /// each hand, and the picture of the zombie has it. A broken shield and a zombie farther away show none.
    /// </summary>
    [Fact]
    public void Zombie_RaisedShield_TravelsInTheNumberOfItsRow()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        HostileRowsTests.Explore(session: session);
        HostileRowsTests.Enter(session: session, arrivals:
        [
            (HostileRowsTests.Zombie(definitions: session.Definitions, id: "zombie-000001", role: "shambler",
                    x: 8000), [(Shield, "left-hand", false), ("IT-04", "right-hand", false)]),
            (HostileRowsTests.Zombie(definitions: session.Definitions, id: "zombie-000002", role: "armored",
                    x: 8010), [(Shield, "left-hand", false), (Shield, "right-hand", false)]),
            (HostileRowsTests.Zombie(definitions: session.Definitions, id: "zombie-000003", role: "brute",
                    x: 7000), [(Shield, "left-hand", true), (Shield, "right-hand", false)]),
        ]);
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        HostileEntry[] entries = [.. world.GetProperty(propertyName: "Hostiles").EnumerateArray().SelectMany(
                selector: chunk => HostileRows.Read(collection: "Hostiles", row: chunk, ground: 0))
                .OrderBy(keySelector: entry => entry.Id, comparer: StringComparer.Ordinal)];
        entries.Select(selector: entry => (entry.Id, entry.LeftShieldUp, entry.RightShieldUp)).ShouldBe(expected:
                [("zombie-000001", true, false), ("zombie-000002", false, false), ("zombie-000003", false, true)]);
        int[] bits = [.. world.GetProperty(propertyName: "Hostiles").EnumerateArray().SelectMany(selector: chunk =>
                chunk.GetProperty(propertyName: "Bits").EnumerateArray()).Select(selector: value => value.GetInt32()
                        & 384)];
        bits.Order().ShouldBe(expected: [0, 128, 256]);
        EquipmentProjectionFrame frame = FoundationEquipmentProjection.Read(revision: 1, world: world);
        EquipmentProjectionSubject first = frame.Actors.Single(predicate: actor => actor.Id is "zombie-000001");
        (first.LeftShieldUp, first.RightShieldUp, first.Left.Item, first.Hostile).ShouldBe(
                expected: (true, false, Shield, true));
        Rig(subject: first).ShouldBe(expected: (1, 0));
        EquipmentProjectionSubject third = frame.Actors.Single(predicate: actor => actor.Id is "zombie-000003");
        (third.LeftShieldUp, third.RightShieldUp, third.Left.Broken).ShouldBe(expected: (false, true, true));
        Rig(subject: third).ShouldBe(expected: (0, 1));
        Rig(subject: frame.Actors.Single(predicate: actor => actor.Id is "zombie-000002")).ShouldBe(
                expected: (0, 0));
    }

    /// <summary>
    /// A chunk of living zombies takes a raised shield only in a hand that holds a thing which is not broken, and no
    /// number beyond both flags and the one of a hurt zombie. A chunk of corpses takes no raised shield at all.
    /// </summary>
    [Theory]
    [InlineData("Hostiles", 128, "m", true)]
    [InlineData("Hostiles", 256, "n", true)]
    [InlineData("Hostiles", 384, "mn", true)]
    [InlineData("Hostiles", 439, "Dmn", true)]
    [InlineData("Hostiles", 128, "m!", false)]
    [InlineData("Hostiles", 128, "n", false)]
    [InlineData("Hostiles", 128, "", false)]
    [InlineData("Hostiles", 256, "n!", false)]
    [InlineData("Hostiles", 256, "m", false)]
    [InlineData("Hostiles", 384, "mn!", false)]
    [InlineData("Hostiles", 384, "m!n", false)]
    [InlineData("Hostiles", 512, "mn", true)]
    [InlineData("Hostiles", 640, "mn", true)]
    [InlineData("Hostiles", 1024, "mn", false)]
    [InlineData("Hostiles", 1152, "mn", false)]
    [InlineData("Bodies", 0, "mn", true)]
    [InlineData("Bodies", 128, "mn", false)]
    [InlineData("Bodies", 256, "mn", false)]
    public void Zombie_ForgedShieldFlag_IsRefused(string collection, int bits, string look, bool taken)
    {
        using var chunk = JsonDocument.Parse(json: collection is "Bodies"
                ? $"{{\"Id\":\"b.0\",\"Ids\":[\"z1\"],\"Targets\":[\"c1\"],\"X\":[1],\"Bits\":[{bits}],"
                        + $"\"Looks\":[\"{look}\"],\"Heights\":[],\"Died\":[5]}}"
                : $"{{\"Id\":\"h.0\",\"Ids\":[\"z1\"],\"X\":[1],\"Bits\":[{bits}],\"Looks\":[\"{look}\"],"
                        + "\"Strikes\":[],\"Flinches\":[],\"Heights\":[]}");
        JsonElement row = chunk.RootElement;
        if (!taken)
        {
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidatePublicRow(
                    collection: collection, row: row)).Message.ShouldBe(expected: collection is "Bodies"
                            ? "WIRE_BODIES" : "WIRE_HOSTILES");
            return;
        }

        FoundationProtocol.ValidatePublicRow(collection: collection, row: row);
        HostileEntry entry = HostileRows.Read(collection: collection, row: row, ground: 0).ShouldHaveSingleItem();
        (entry.LeftShieldUp, entry.RightShieldUp).ShouldBe(expected: ((bits & 128) != 0, (bits & 256) != 0));
    }

    /// <summary>
    /// The tile of a hand says "Raised" while its shield is up, the number of the things otherwise, and that a broken
    /// shield is broken. A refused shield marks the tile of its hand, and a broken one says why.
    /// </summary>
    [Fact]
    public void Hud_RaisedShield_ShowsOnTheTileOfItsHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand");
        FoundationHudState down = Live(session: session);
        (down.LeftShieldUp, down.RightShieldUp).ShouldBe(expected: (false, false));
        Tile(state: down, left: false).ShouldBe(expected: "1");
        Tile(state: down, left: true).ShouldBe(expected: "empty");
        Guard(session: session, hand: CombatHand.Right, raised: true);
        FoundationHudState up = Live(session: session);
        (up.LeftShieldUp, up.RightShieldUp).ShouldBe(expected: (false, true));
        Tile(state: up, left: false).ShouldBe(expected: "Raised");
        Tile(state: up, left: true).ShouldBe(expected: "empty");
        (up.LeftAttack, up.RightAttack).ShouldBe(expected: (true, false));
        up.RefusedHands(kind: "guard", hand: "right").ShouldBe(expected: (false, true));
        up.RefusedHands(kind: "guard", hand: "left").ShouldBe(expected: (true, false));
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Replace(
                oldValue: shield, newValue: shield with { Condition = 0 }))).ShouldBeTrue();
        FoundationHudState broken = Live(session: session);
        (broken.RightShieldUp, Tile(state: broken, left: false)).ShouldBe(expected: (false, "× Broken"));
        FoundationHudState.HandText(item: broken.Right, quietEmpty: false, raised: true).ShouldBe(
                expected: "× Broken");
        FoundationHudState.HandText(item: null, quietEmpty: true, raised: true).ShouldBe(expected: "");
        FoundationHudState.BlockedNotice(kind: "guard", status: "BrokenWeapon").ShouldBe(
                expected: "Shield broken. It cannot be raised.");
        FoundationHudState.BlockedNotice(kind: "guard", status: "HandsBusy").ShouldBeNull();
        FoundationHudState.BlockedNotice(kind: "guard", status: "Accepted").ShouldBeNull();
    }

    /// <summary>
    /// The host and a guest both get the notice of a broken shield with the hand that asked, and the answer of a
    /// raised shield leaves no notice.
    /// </summary>
    [Fact]
    public void Notice_BrokenShield_NamesItsHand()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string mine = room.Host.LocalRunControl.ShouldNotBeNull().survivorId;
        string theirs = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand", owner: mine);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "right-hand", owner: mine, condition: 0);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand", owner: theirs, condition: 0);
        Ask(coordinator: room.Host, hand: "left", raised: true).ShouldBe(expected: "Accepted");
        room.Host.ActionHudFeedback.ShouldBeNull();
        Ask(coordinator: room.Host, hand: "right", raised: true).ShouldBe(expected: "BrokenWeapon");
        (_, _, string kind, string text, string? hand) = room.Host.ActionHudFeedback.ShouldNotBeNull();
        (kind, text, hand).ShouldBe(expected: ("guard", "Shield broken. It cannot be raised.", "right"));
        Ask(coordinator: guest, hand: "left", raised: true).ShouldBe(expected: "Pending");
        guest.ActionHudFeedback.ShouldBeNull();
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        (_, _, kind, text, hand) = guest.ActionHudFeedback.ShouldNotBeNull();
        (kind, text, hand).ShouldBe(expected: ("guard", "Shield broken. It cannot be raised.", "left"));
    }

    /// <summary>
    /// The status of a player tells for each hand whether its shield is up. The client takes yes only for a hand that
    /// holds a thing which is not broken, and nothing but yes and no.
    /// </summary>
    [Theory]
    [InlineData("LeftShieldUp", "true", true)]
    [InlineData("LeftShieldUp", "false", true)]
    [InlineData("LeftShieldUp", "1", false)]
    [InlineData("LeftShieldUp", "null", false)]
    [InlineData("LeftShieldUp", "\"true\"", false)]
    [InlineData("RightShieldUp", "false", true)]
    [InlineData("RightShieldUp", "true", false)]
    [InlineData("RightShieldUp", "0", false)]
    [InlineData("RightShieldUp", "{}", false)]
    public void Status_ForgedShieldFlag_IsAcceptedOnlyWhenItCanBeTrue(string field, string value, bool valid)
    {
        ProtocolScope.ValidScopeBody(frame: Status(edit: hud => hud[field] = JsonNode.Parse(json: value)))
                .ShouldBe(expected: valid);
    }

    /// <summary>
    /// A status without a flag of the shields, as an older host sends it, does not have its shape, and a raised shield
    /// in a hand with a broken thing is refused.
    /// </summary>
    [Fact]
    public void Status_WithoutAShieldFlagOrWithABrokenShieldUp_IsRefused()
    {
        foreach (string field in new[] { "LeftShieldUp", "RightShieldUp" })
        {
            FoundationRunFrame frame = Status(edit: hud => hud.Remove(propertyName: field).ShouldBeTrue());
            Should.Throw<InvalidDataException>(actual: () => ProtocolScope.ValidScopeBody(frame: frame))
                    .Message.ShouldBe(expected: "WIRE_SHAPE");
        }

        ProtocolScope.ValidScopeBody(frame: Status(edit: hud =>
                hud["Left"].ShouldNotBeNull()["Condition"] = 1)).ShouldBeTrue();
        ProtocolScope.ValidScopeBody(frame: Status(edit: hud =>
                hud["Left"].ShouldNotBeNull()["Condition"] = 0)).ShouldBeFalse();
        ProtocolScope.ValidScopeBody(frame: Status(edit: hud => hud["Left"] = null)).ShouldBeFalse();
    }

    private const string Shield = "IT-31";

    private static bool IsShield(string item)
    {
        return item is Shield;
    }

    private static void Guard(FoundationSession session, CombatHand hand, bool raised)
    {
        session.Postures.Guard(controller: SurvivorsMeleeTests.Control(), sequence: 1, hand: hand, raised: raised)
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>Asks the host to raise or lower the shield of a hand; gets the first answer.</summary>
    private static string Ask(FoundationCoordinator coordinator, string hand, bool raised)
    {
        return coordinator.SubmitRunAction(kind: "guard", request: JsonSerializer.SerializeToElement(
                value: new { Hand = hand, Raised = raised })).ShouldNotBeNull().status;
    }

    /// <summary>Gets how far the rig holds the shield of each hand up when it first sees a character.</summary>
    private static (double left, double right) Rig(EquipmentProjectionSubject subject)
    {
        Foundation.Rig.RigFrame frame = RigSamples.Motion().Advance(subject: subject, elapsed: 1000, cursor: null,
                work: null);
        return (frame.GuardLeft, frame.GuardRight);
    }

    private static string Tile(FoundationHudState state, bool left)
    {
        return FoundationHudState.HandText(item: left ? state.Left : state.Right,
                quietEmpty: state.QuietEmptyHand(left: left), raised: left ? state.LeftShieldUp : state.RightShieldUp);
    }

    private static JsonElement Row(JsonElement world)
    {
        return world.GetProperty(propertyName: "Actors").EnumerateArray().Single(predicate: actor =>
                actor.GetProperty(propertyName: "Id").GetString() is SurvivorsMeleeTests.Owner);
    }

    private static EquipmentProjectionSubject Seen(FoundationSession session)
    {
        return FoundationEquipmentProjection.Read(revision: 1, world: session.ReadRunPublic().ShouldNotBeNull().world)
                .Actors.Single(predicate: actor => actor.Id is SurvivorsMeleeTests.Owner);
    }

    private static EquipmentProjectionFrame Read(string world)
    {
        using var document = JsonDocument.Parse(json: world);
        return FoundationEquipmentProjection.Read(revision: 1, world: document.RootElement);
    }

    private static FoundationHudState Live(FoundationSession session)
    {
        (long revision, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) =
                View(session: session);
        return FoundationHudState.Read(view: new FoundationRunView(revision: revision, epoch: generation,
                token: token, header: header, rows: rows), survivor: SurvivorsMeleeTests.Owner, generation: 1)
                .ShouldNotBeNull();
    }

    private static (long revision, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows)
            View(FoundationSession session)
    {
        (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)> views) = session.ReadRunViews(identity:
                        (session.Snapshot.SessionId, "local", "host"))
                        ?? throw new InvalidOperationException(message: "CURRENT_RUN_VIEW");
        (_, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) = views.Single(
                predicate: row => row.scope is "status");
        return (revision, generation, token, header, rows);
    }

    /// <summary>
    /// Gets the status frame that the host sends to a player whose left hand holds a raised shield and whose right
    /// hand is free, with a change in its HUD. The true status passes the check of the wire.
    /// </summary>
    private static FoundationRunFrame Status(Action<JsonObject> edit)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        Guard(session: session, hand: CombatHand.Left, raised: true);
        (_, long generation, _, JsonElement header, _) = View(session: session);
        JsonElement shown = header.GetProperty(propertyName: "Hud");
        (shown.GetProperty(propertyName: "LeftShieldUp").GetBoolean(), shown.GetProperty(
                propertyName: "RightShieldUp").GetBoolean(), shown.GetProperty(propertyName: "Right").ValueKind)
                .ShouldBe(expected: (true, false, JsonValueKind.Null));
        var frame = new FoundationRunFrame
        {
            Scope = "status",
            Epoch = generation,
            View = 1,
            Parts = 1,
            Body = header,
            Rows = [],
        };
        ProtocolScope.ValidScopeBody(frame: frame).ShouldBeTrue();
        JsonObject body = JsonNode.Parse(json: header.GetRawText()).ShouldNotBeNull().AsObject();
        edit(obj: body["Hud"].ShouldNotBeNull().AsObject());
        return frame with { Body = JsonSerializer.SerializeToElement(value: body) };
    }

    private static EquipmentProjectionSubject Subject(string left = "Empty", string right = "Empty",
            bool leftUp = false, bool rightUp = false, bool rightBroken = false,
            (double start, double end)? strike = null, string? hand = null)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: left, broken: false),
                    new EquipmentProjectionLayer(slot: "right", item: right, broken: rightBroken)], crowned: false,
                hostile: false, movement: "idle", strikeAt: strike?.start, strikeUntil: strike?.end)
        {
            StrikeHand = hand,
            LeftShieldUp = leftUp,
            RightShieldUp = rightUp,
        };
    }
}
