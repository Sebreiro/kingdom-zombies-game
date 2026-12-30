using System;
using System.Collections.Immutable;
using System.IO;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the button of the map: the shipped one, the file of a game that had no such action, one meaning for each
/// press, opening and closing with another button, and every campaign text that names a button.
/// </summary>
[Trait("Tier", "1")]
public sealed class MapControlTests
{
    /// <summary>The map ships with M alone and conflicts with the actions of the world and of the panels.</summary>
    [Fact]
    public void MapButton_Shipped_IsMInBothPlaces()
    {
        ControlBindings.Defaults.Of(action: ControlAction.Map).ShouldBe(expected: new ControlBinding(primary: 77));
        ControlBindings.Defaults.InWorld(code: 77).ShouldBe(expected: ControlAction.Map);
        ControlBindings.ContextOf(action: ControlAction.Map).ShouldBe(expected: ControlContext.Both);
        ControlBindings.Actions[^1].ShouldBe(expected: ControlAction.Map);
        ControlBindingsTests.Words.Action(action: ControlAction.Map).ShouldBe(expected: "Expand / close map");
    }

    /// <summary>
    /// A file without the map gives it M. When another action has M, that action keeps it and the page names the map as
    /// not set.
    /// </summary>
    [Fact]
    public void MapButton_FileWithoutTheMap_GetsAFreeM()
    {
        ControlBindings free = Restored(json: """{"schema":1,"bindings":{"Jump":[70,null]}}""");
        free.Of(action: ControlAction.Map).ShouldBe(expected: new ControlBinding(primary: 77));
        free.Of(action: ControlAction.Jump).ShouldBe(expected: new ControlBinding(primary: 70));
        free.Unset.ShouldBeEmpty();
        foreach (string owner in new[] { "Jump", "Rotate", "Inventory" })
        {
            ControlBindings taken = Restored(json: $$$"""{"schema":1,"bindings":{"{{{owner}}}":[77,null]}}""");
            taken.Of(action: Enum.Parse<ControlAction>(value: owner)).Primary.ShouldBe(expected: 77);
            taken.Unset.ShouldBe(expected: [ControlAction.Map], customMessage: owner);
            ControlBindingsTests.Words.Note(listening: null, saveFailed: false, unset: taken.Unset).ShouldBe(
                    expected: "Not set: Expand / close map.");
        }
    }

    /// <summary>A button of any other action moves to the map, and the map loses its button in the same way.</summary>
    [Fact]
    public void MapButton_TakenButton_HasOneMeaning()
    {
        foreach ((int code, ControlAction loser) in new[] { (32, ControlAction.Jump), (82, ControlAction.Rotate),
            (69, ControlAction.Interact), (ControlButton.LeftMouse, ControlAction.RightHand),
            (ControlButton.RightMouse, ControlAction.LeftHand), (81, ControlAction.CancelShot) })
        {
            (ControlBindings bindings, ImmutableArray<ControlAction> lost) = ControlBindings.Defaults.Assign(
                    action: ControlAction.Map, field: ControlField.Primary, code: code);
            lost.ShouldBe(expected: [loser]);
            bindings.InWorld(code: code).ShouldBe(expected: ControlAction.Map);
            bindings.InWorld(code: 77).ShouldBeNull();
        }

        ControlBindings.Defaults.Assign(action: ControlAction.Rotate, field: ControlField.Secondary, code: 77).lost
                .ShouldBe(expected: [ControlAction.Map]);
    }

    /// <summary>
    /// A press on the world gives its action once. A player without a survivor gets only the map from it, and nobody
    /// gets anything while a panel or the map covers the world.
    /// </summary>
    [Fact]
    public void MapButton_OnTheMouse_OpensFromTheWorldOnly()
    {
        var settings = new ControlSettings();
        _ = settings.Assign(action: ControlAction.Map, field: ControlField.Secondary, code: ControlButton.MiddleMouse);
        var input = new FoundationInput(controls: settings);
        foreach (bool alive in new[] { true, false })
        {
            input.SetContext(gameplay: alive);
            Click(input: input, world: true, button: ControlButton.MiddleMouse).ShouldBe(expected: ControlAction.Map);
            input.TakeAction(world: alive, button: ControlButton.MiddleMouse).ShouldBeNull();
            Click(input: input, world: false, button: ControlButton.MiddleMouse).ShouldBeNull();
            Click(input: input, world: true, button: ControlButton.LeftMouse).ShouldBe(expected: alive
                    ? ControlAction.RightHand : null);
            Click(input: input, world: true, button: ControlButton.RightMouse).ShouldBe(expected: alive
                    ? ControlAction.LeftHand : null);
            Click(input: input, world: true, button: ControlButton.FifthMouse).ShouldBeNull();
        }
    }

    /// <summary>
    /// The world hint names the first button of the map, and leaves the map out when it has none.
    /// </summary>
    [Fact]
    public void MapButton_WorldHint_NamesItsFirstButton()
    {
        const string Move = "Move: A / D.\n";
        ControlBindings shorter = ControlBindings.Defaults.Clear(action: ControlAction.MoveLeft,
                field: ControlField.Secondary).Clear(action: ControlAction.MoveRight, field: ControlField.Secondary);
        Hint(bindings: shorter).ShouldBe(expected: Move + "M: Map. Esc: Menu.");
        Hint(bindings: shorter.Assign(action: ControlAction.Map, field: ControlField.Primary, code: 75).bindings)
                .ShouldBe(expected: Move + "K: Map. Esc: Menu.");
        ControlBindings none = shorter.Clear(action: ControlAction.Map, field: ControlField.Primary);
        Hint(bindings: none).ShouldBe(expected: Move + "Esc: Menu.");
        Hint(bindings: none.Assign(action: ControlAction.Map, field: ControlField.Secondary, code: 75).bindings)
                .ShouldBe(expected: Move + "K: Map. Esc: Menu.");
    }

    /// <summary>
    /// The movement has the first line and the other buttons the second. The line break is fixed, because an exported
    /// game has no data that tells where a text may break. With buttons of the player either line can get longer than
    /// the panel. Then the engine may break it once more at any space, also between a button and what it does.
    /// </summary>
    [Fact]
    public void Hint_AnyButtons_HasMovementAndOthersOnTwoLines()
    {
        string hint = ControlBindingsTests.Words.World(bindings: ControlBindings.Defaults,
                name: code => code == 'M' ? "Middle mouse"
                        : "Page Down");
        hint.ShouldBe(expected: "Move: Page Down / Page Down or Page Down / Page Down arrows.\nMiddle mouse: Map. "
                + "Esc: Menu.");
        ControlBindings still = ControlBindings.Defaults;
        foreach (ControlAction action in new[] { ControlAction.MoveLeft, ControlAction.MoveRight })
        {
            still = still.Clear(action: action, field: ControlField.Primary).Clear(action: action,
                    field: ControlField.Secondary);
        }

        Hint(bindings: still).ShouldBe(expected: "M: Map. Esc: Menu.", customMessage: "no empty first line");
    }

    /// <summary>
    /// Every campaign text that names a button names the one in use, and without one it still says what happens. A text
    /// that names no button stays as it is.
    /// </summary>
    [Fact]
    public void MapButton_CampaignTexts_NameTheButtonsInUse()
    {
        (string id, string shipped, string changed, string without)[] rows =
        [
            ("campaign.hud.close-map-first", "Close the map first (M).", "Close the map first (K).",
                "Close the map first."),
            ("campaign.map.unavailable", "Map unavailable. Close it and press M to try again.",
                "Map unavailable. Close it and press K to try again.", "Map unavailable. Close it and try again."),
            ("campaign.rally.send", "E: Send squad · 25 money", "Mouse 4: Send squad · 25 money",
                "Send squad · 25 money"),
            ("campaign.rally.recall", "E: Recall squad · free", "Mouse 4: Recall squad · free",
                "Recall squad · free"),
            ("campaign.rally.send-blocked", "Send squad · 25 money", "Send squad · 25 money",
                "Send squad · 25 money"),
            ("campaign.map.note", "Only explored places are shown. Zombies never appear on the map.",
                "Only explored places are shown. Zombies never appear on the map.",
                "Only explored places are shown. Zombies never appear on the map."),
        ];
        var copy = FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01");
        foreach ((string id, string shipped, string changed, string without) in rows)
        {
            string text = id.StartsWith(value: "campaign.rally.send", comparisonType: StringComparison.Ordinal)
                    ? copy.Format(id: id, arguments: [CampCopyArgument.Integer(name: "price", value: 25)])
                    : copy.Text(id: id);
            Named(text: text, interact: "E", map: "M").ShouldBe(expected: shipped);
            Named(text: text, interact: "Mouse 4", map: "K").ShouldBe(expected: changed);
            Named(text: text, interact: null, map: null).ShouldBe(expected: without);
        }
    }

    /// <summary>
    /// A text that says how to close an open window names the first key that does it, and no button without one. A
    /// mouse button works in the open world alone. A key that works inside menus closes the map but no other window.
    /// </summary>
    [Fact]
    public void MapButton_ClosingTexts_NameAKeyThatCloses()
    {
        const int Middle = ControlButton.MiddleMouse;
        (int? primary, int? secondary, int? map, int? inventory)[] rows =
        [
            (Middle, 'M', 'M', 'M'), (Middle, null, null, null), ('M', Middle, 'M', 'M'), (null, 'M', 'M', 'M'),
            (Middle, ControlButton.FourthMouse, null, null), ('M', 'K', 'M', 'M'), (null, null, null, null),
            (ControlButton.Tab, 'M', ControlButton.Tab, 'M'), (ControlButton.Tab, null, ControlButton.Tab, null),
        ];
        foreach ((int? primary, int? secondary, int? map, int? inventory) in rows)
        {
            Bound(action: ControlAction.Map, primary: primary, secondary: secondary).Closing(
                    action: ControlAction.Map).ShouldBe(expected: map);
            Bound(action: ControlAction.Inventory, primary: primary, secondary: secondary).Closing(
                    action: ControlAction.Inventory).ShouldBe(expected: inventory);
        }

        Named(text: "Close the map first (M).", interact: "E", map: null).ShouldBe(expected: "Close the map first.");
    }

    private static ControlBindings Bound(ControlAction action, int? primary, int? secondary)
    {
        ControlBindings empty = ControlBindings.Defaults.Clear(action: action, field: ControlField.Primary);
        ControlBindings first = primary is { } one ? empty.Assign(action: action, field: ControlField.Primary,
                code: one).bindings : empty;
        return secondary is { } two ? first.Assign(action: action, field: ControlField.Secondary, code: two).bindings
                : first;
    }

    private static string Named(string text, string? interact, string? map)
    {
        return ControlBindingsTests.Words.Current(text: text, interact: interact, inventory: "I", map: map);
    }

    private static ControlAction? Click(FoundationInput input, bool world, int button)
    {
        input.Mouse(pressed: false, button: button);
        input.Mouse(pressed: true, button: button);
        return input.TakeAction(world: world, button: button);
    }

    private static string Hint(ControlBindings bindings)
    {
        return ControlBindingsTests.Words.World(bindings: bindings, name: code => ((char)code).ToString());
    }

    private static ControlBindings Restored(string json)
    {
        string directory = Path.Combine(path1: WorkspacePaths.Temp(purpose: "control-settings"),
                path2: Guid.NewGuid().ToString(format: "N"));
        _ = Directory.CreateDirectory(path: directory);
        File.WriteAllText(path: Path.Combine(path1: directory, path2: "controls.json"), contents: json);
        var settings = new ControlSettings();
        settings.Restore(file: new ControlBindingFile(directory: directory));
        return settings.Current;
    }
}
