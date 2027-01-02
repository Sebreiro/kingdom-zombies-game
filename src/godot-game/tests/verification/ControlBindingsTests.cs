using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Controls;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the buttons of the actions: the shipped ones, one meaning for each press, what the held buttons ask for
/// after a change, and the texts that name them.
/// </summary>
[Trait("Tier", "1")]
public sealed class ControlBindingsTests
{
    /// <summary>Every action ships with the documented buttons, and no two of them conflict.</summary>
    [Fact]
    public void ControlDefaults_EveryAction_HasItsShippedButtons()
    {
        var expected = new Dictionary<ControlAction, ControlBinding>
        {
            [ControlAction.MoveLeft] = new(primary: 65, secondary: 4_194_319),
            [ControlAction.MoveRight] = new(primary: 68, secondary: 4_194_321),
            [ControlAction.Sprint] = new(primary: 4_194_325),
            [ControlAction.Jump] = new(primary: 32),
            [ControlAction.RightHand] = new(primary: -1),
            [ControlAction.LeftHand] = new(primary: -2),
            [ControlAction.HeavyBlow] = new(primary: 4_194_326),
            [ControlAction.Shove] = new(primary: 70),
            [ControlAction.CancelShot] = new(primary: 81),
            [ControlAction.Interact] = new(primary: 69),
            [ControlAction.Inventory] = new(primary: 73),
            [ControlAction.Rotate] = new(primary: 82),
            [ControlAction.QuickMove] = new(primary: 4_194_326),
            [ControlAction.Split] = new(primary: 4_194_325),
            [ControlAction.Food1] = new(primary: 49),
            [ControlAction.Food2] = new(primary: 50),
            [ControlAction.Food3] = new(primary: 51),
            [ControlAction.Food4] = new(primary: 52),
            [ControlAction.Map] = new(primary: 77),
        };
        ControlBindings.Actions.ShouldBe(expected: expected.Keys);
        ControlBindings.Actions.ShouldAllBe(elementPredicate: action => ControlBindings.Defaults.Of(action: action)
                == expected[action]);
        ControlBindings.Defaults.Unset.ShouldBeEmpty();
        Valid(bindings: ControlBindings.Defaults).ShouldBeTrue();
        ControlBindings.Repair(stored: expected).ShouldBe(expected: ControlBindings.Defaults);
    }

    /// <summary>A new button leaves the other field and every action it conflicts with, which are reported.</summary>
    [Fact]
    public void ControlAssignment_TakenButton_LeavesItsOldPlaces()
    {
        (ControlBindings swapped, _) = ControlBindings.Defaults.Assign(action: ControlAction.MoveLeft,
                field: ControlField.Secondary, code: 65);
        swapped.Of(action: ControlAction.MoveLeft).ShouldBe(expected: new ControlBinding(secondary: 65));
        (ControlBindings world, IReadOnlyList<ControlAction> lost) = ControlBindings.Defaults.Assign(
                action: ControlAction.Jump, field: ControlField.Secondary, code: 68);
        lost.ShouldBe(expected: [ControlAction.MoveRight]);
        world.Of(action: ControlAction.Jump).ShouldBe(expected: new ControlBinding(primary: 32, secondary: 68));
        world.Of(action: ControlAction.MoveRight).ShouldBe(expected: new ControlBinding(secondary: 4_194_321));
        (ControlBindings both, IReadOnlyList<ControlAction> losers) = ControlBindings.Defaults.Assign(
                action: ControlAction.Interact, field: ControlField.Primary, code: ControlButton.Shift);
        losers.ShouldBe(expected: [ControlAction.Sprint, ControlAction.Split]);
        both.Unset.ShouldBe(expected: [ControlAction.Sprint, ControlAction.Split]);
        ControlBindings.Defaults.Unset.ShouldBeEmpty();
    }

    /// <summary>
    /// The world and the panels can use one button; a button used in both places conflicts with each.
    /// </summary>
    [Fact]
    public void ControlAssignment_WorldAndPanel_ShareAButton()
    {
        (ControlBindings shared, IReadOnlyList<ControlAction> lost) = ControlBindings.Defaults.Assign(
                action: ControlAction.Rotate, field: ControlField.Secondary, code: 32);
        lost.ShouldBeEmpty();
        shared.InWorld(code: 32).ShouldBe(expected: ControlAction.Jump);
        shared.InWorld(code: 82).ShouldBeNull();
        shared.InWorld(code: 73).ShouldBe(expected: ControlAction.Inventory);
        shared.InWorld(code: -1).ShouldBe(expected: ControlAction.RightHand);
        shared.InWorld(code: -2).ShouldBe(expected: ControlAction.LeftHand);
        shared.InWorld(code: 81).ShouldBe(expected: ControlAction.CancelShot);
        shared.Assign(action: ControlAction.Inventory, field: ControlField.Primary, code: 32).lost.ShouldBe(
                expected: [ControlAction.Jump, ControlAction.Rotate]);
    }

    /// <summary>
    /// Escape, an unknown key and the wheel are refused, and so is a mouse button that would take the plain click from
    /// the inventory. A field can always be cleared.
    /// </summary>
    [Fact]
    public void ControlAssignment_FixedButtons_AreRefused()
    {
        foreach (int code in new[] { 0, ControlButton.Escape, ControlButton.Unknown, -4, -5, -6, -7, -10, int.MinValue,
            int.MaxValue })
        {
            ControlButton.Assignable(code: code).ShouldBeFalse(customMessage: $"{code}");
            (ControlBindings same, IReadOnlyList<ControlAction> lost) = ControlBindings.Defaults.Assign(
                    action: ControlAction.Jump, field: ControlField.Primary, code: code);
            same.ShouldBe(expected: ControlBindings.Defaults);
            lost.ShouldBeEmpty();
        }

        foreach ((ControlAction action, int code) in new[] { (ControlAction.QuickMove, ControlButton.LeftMouse),
            (ControlAction.QuickMove, ControlButton.RightMouse), (ControlAction.Split, ControlButton.LeftMouse),
            (ControlAction.Split, ControlButton.RightMouse), (ControlAction.Rotate, ControlButton.LeftMouse) })
        {
            ControlBindings.Defaults.Assign(action: action, field: ControlField.Secondary, code: code).bindings
                    .ShouldBe(expected: ControlBindings.Defaults, customMessage: $"{action} {code}");
        }

        (ControlBindings rotate, _) = ControlBindings.Defaults.Assign(action: ControlAction.Rotate,
                field: ControlField.Secondary, code: ControlButton.RightMouse);
        rotate.Of(action: ControlAction.Rotate).Secondary.ShouldBe(expected: ControlButton.RightMouse);
        ControlBindings cleared = ControlBindings.Defaults.Clear(action: ControlAction.Jump,
                field: ControlField.Primary);
        cleared.Unset.ShouldBe(expected: [ControlAction.Jump]);
        cleared.InWorld(code: 32).ShouldBeNull();
    }

    /// <summary>
    /// Each hand has its own action, the left mouse button for the right hand and the right one for the left hand. The
    /// heavy blow is on Ctrl, the shove on F and the cancelled shot on Q. All five work in the world,
    /// can be changed, and have their names on the page.
    /// </summary>
    [Fact]
    public void ControlHands_EachHand_HasItsOwnButton()
    {
        ControlAction[] hands = [ControlAction.RightHand, ControlAction.LeftHand, ControlAction.HeavyBlow,
            ControlAction.Shove, ControlAction.CancelShot];
        hands.Select(selector: Words.Action).ShouldBe(expected: ["Right hand", "Left hand",
            "Heavy blow (hold + hand)", "Shove", "Cancel shot"]);
        hands.ShouldAllBe(elementPredicate: action => ControlBindings.ContextOf(action: action)
                == ControlContext.World);
        ControlBindings.Actions.IndexOf(item: ControlAction.RightHand).ShouldBe(expected: 4);
        ControlBindings.Actions.Skip(count: 4).Take(count: 5).ShouldBe(expected: hands);
        ControlBindings.Defaults.Of(action: ControlAction.RightHand).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.LeftMouse));
        ControlBindings.Defaults.Of(action: ControlAction.LeftHand).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.RightMouse));
        ControlBindings.Defaults.Of(action: ControlAction.CancelShot).ShouldBe(expected: new ControlBinding(
                primary: 'Q'));
        (ControlBindings changed, IReadOnlyList<ControlAction> lost) = ControlBindings.Defaults.Assign(
                action: ControlAction.LeftHand, field: ControlField.Primary, code: ControlButton.LeftMouse);
        lost.ShouldBe(expected: [ControlAction.RightHand]);
        changed.InWorld(code: ControlButton.LeftMouse).ShouldBe(expected: ControlAction.LeftHand);
        changed.InWorld(code: ControlButton.RightMouse).ShouldBeNull();
        changed.Unset.ShouldBe(expected: [ControlAction.RightHand]);
        Words.Note(listening: ControlAction.LeftHand, saveFailed: false, unset: []).ShouldBe(
                expected: "Press a key or a mouse button for Left hand. Esc cancels.");
        var input = new FoundationInput();
        input.Mouse(pressed: true, button: ControlButton.RightMouse);
        input.TakeAction(world: true, button: ControlButton.RightMouse).ShouldBe(expected: ControlAction.LeftHand);
        input.Held(action: ControlAction.LeftHand).ShouldBeTrue();
        input.Held(action: ControlAction.RightHand).ShouldBeFalse();
        input.Mouse(pressed: true);
        input.TakeAction(world: true, button: ControlButton.LeftMouse).ShouldBe(expected: ControlAction.RightHand);
        input.Held(action: ControlAction.RightHand).ShouldBeTrue();
        input.Mouse(pressed: false, button: ControlButton.RightMouse);
        input.Held(action: ControlAction.LeftHand).ShouldBeFalse();
        input.Held(action: ControlAction.RightHand).ShouldBeTrue();
    }

    /// <summary>
    /// A file that gives another action the button of a new action leaves the new action without one, and the page
    /// names it; a default never takes a button from a stored choice.
    /// </summary>
    [Fact]
    public void ControlHands_StoredButtonOfANewAction_StaysWithItsOwner()
    {
        var repaired = ControlBindings.Repair(stored: new Dictionary<ControlAction, ControlBinding>
        {
            [ControlAction.Jump] = new(primary: ControlButton.RightMouse),
            [ControlAction.Sprint] = new(primary: 'Q'),
        });
        repaired.Of(action: ControlAction.Jump).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.RightMouse));
        repaired.Unset.ShouldBe(expected: [ControlAction.LeftHand, ControlAction.CancelShot]);
        repaired.Of(action: ControlAction.RightHand).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.LeftMouse));
        Words.Note(listening: null, saveFailed: false, unset: repaired.Unset).ShouldBe(
                expected: "Not set: Left hand, Cancel shot.");
        Valid(bindings: repaired).ShouldBeTrue();
    }

    /// <summary>Walking, sprinting and drawing the bow follow the new buttons, and the old ones do nothing.</summary>
    [Fact]
    public void ControlInput_ChangedBindings_DriveTheHeldActions()
    {
        var settings = new ControlSettings();
        _ = settings.Assign(action: ControlAction.MoveLeft, field: ControlField.Primary, code: 74);
        _ = settings.Assign(action: ControlAction.MoveRight, field: ControlField.Secondary,
                code: ControlButton.FourthMouse);
        _ = settings.Assign(action: ControlAction.Sprint, field: ControlField.Primary, code: 75);
        _ = settings.Assign(action: ControlAction.RightHand, field: ControlField.Primary, code: 70);
        _ = settings.Assign(action: ControlAction.LeftHand, field: ControlField.Primary, code: 71);
        var input = new FoundationInput(controls: settings);
        foreach (int old in new[] { 65, 4_194_321, ControlButton.Shift })
        {
            input.Set(key: old, pressed: true);
        }

        input.Mouse(pressed: true);
        input.Mouse(pressed: true, button: ControlButton.RightMouse);
        input.Direction.ShouldBe(expected: 0);
        input.Held(action: ControlAction.Sprint).ShouldBeFalse();
        input.Held(action: ControlAction.RightHand).ShouldBeFalse();
        input.Held(action: ControlAction.LeftHand).ShouldBeFalse();
        input.Set(key: 74, pressed: true);
        input.Direction.ShouldBe(expected: -1);
        input.Mouse(pressed: true, button: ControlButton.FourthMouse);
        input.Direction.ShouldBe(expected: 0);
        input.Set(key: 75, pressed: true);
        input.Held(action: ControlAction.Sprint).ShouldBeTrue();
        input.Set(key: 70, pressed: true);
        input.Held(action: ControlAction.RightHand).ShouldBeTrue();
        input.Held(action: ControlAction.LeftHand).ShouldBeFalse();
        input.Set(key: 71, pressed: true);
        input.Held(action: ControlAction.LeftHand).ShouldBeTrue();
        input.Release(down: _ => false);
        input.Direction.ShouldBe(expected: 1);
        input.Held(action: ControlAction.RightHand).ShouldBeFalse();
        input.Held(action: ControlAction.LeftHand).ShouldBeFalse();
    }

    /// <summary>A press of any mouse button is taken once, by its own button; the wheel is no button.</summary>
    [Fact]
    public void ControlInput_MousePress_IsTakenOnceByItsButton()
    {
        var input = new FoundationInput();
        input.Mouse(pressed: true, button: ControlButton.MiddleMouse);
        input.TakeClick(world: true, button: ControlButton.MiddleMouse).ShouldBeTrue();
        input.TakeClick(world: true, button: ControlButton.MiddleMouse).ShouldBeFalse();
        input.Mouse(pressed: true, button: ControlButton.RightMouse);
        input.TakeClick(world: true).ShouldBeFalse();
        input.Mouse(pressed: true, button: -4);
        input.Held(key: -4).ShouldBeFalse();
        input.TakeClick(world: true, button: -4).ShouldBeFalse();
    }

    /// <summary>A click's flag counts only for the modifier key the action has.</summary>
    [Fact]
    public void ControlModifier_ClickFlags_CountForTheirOwnKey()
    {
        ControlBinding shipped = ControlBindings.Defaults.Of(action: ControlAction.QuickMove);
        shipped.Flagged(ctrl: true, shift: false, alt: false, meta: false).ShouldBeTrue();
        shipped.Flagged(ctrl: false, shift: true, alt: true, meta: true).ShouldBeFalse();
        var changed = new ControlBinding(primary: 86, secondary: ControlButton.Alt);
        changed.Flagged(ctrl: true, shift: true, alt: false, meta: true).ShouldBeFalse();
        changed.Flagged(ctrl: false, shift: false, alt: true, meta: false).ShouldBeTrue();
        new ControlBinding(primary: 86).Flagged(ctrl: true, shift: true, alt: true, meta: true).ShouldBeFalse();
        new ControlBinding(primary: ControlButton.Meta).Flagged(ctrl: false, shift: false, alt: false, meta: true)
                .ShouldBeTrue();
    }

    /// <summary>The hints name the buttons in use and leave out an action without one.</summary>
    [Fact]
    public void ControlCopy_Hints_NameTheButtonsInUse()
    {
        World(bindings: ControlBindings.Defaults).ShouldBe(expected:
                "Move: A / D or Left / Right arrows.\nM: Map. Esc: Menu.");
        ControlBindings left = ControlBindings.Defaults.Clear(action: ControlAction.MoveRight,
                field: ControlField.Secondary);
        World(bindings: left).ShouldBe(expected: "Move left: A or Left. Move right: D.\nM: Map. Esc: Menu.");
        ControlBindings pair = left.Clear(action: ControlAction.MoveLeft, field: ControlField.Secondary);
        World(bindings: pair).ShouldBe(expected: "Move: A / D.\nM: Map. Esc: Menu.");
        ControlBindings one = pair.Clear(action: ControlAction.MoveLeft, field: ControlField.Primary);
        World(bindings: one).ShouldBe(expected: "Move right: D.\nM: Map. Esc: Menu.");
        World(bindings: one.Clear(action: ControlAction.MoveRight, field: ControlField.Primary)).ShouldBe(
                expected: "M: Map. Esc: Menu.");
        Words.Inventory(quickMove: "Ctrl", split: "Shift", rotate: "R").ShouldBe(expected: [
            ("Double click", "Use"), ("Ctrl+click", "Move"), ("Right click", "Menu"), ("Shift+drag", "Split"),
            ("R", "Rotate")]);
        Words.Inventory(quickMove: null, split: null, rotate: null).ShouldBe(expected: [
            ("Double click", "Use"), ("Right click", "Menu")]);
        Words.OpenInventory(button: "I").ShouldBe(expected: "Open inventory (I)");
        Words.OpenInventory(button: null).ShouldBe(expected: "Open inventory");
    }

    /// <summary>
    /// Every text of the catalog that names a shipped key names the button in use instead, and no key when the action
    /// has none.
    /// </summary>
    [Fact]
    public void ControlCopy_CatalogTexts_NameTheButtonsInUse()
    {
        string[][] catalogs = [Marked(file: "en.json"), Marked(file: "expanded.json")];
        catalogs[0].Length.ShouldBeGreaterThanOrEqualTo(expected: 5);
        catalogs[1].Length.ShouldBe(expected: catalogs[0].Length);
        foreach (string text in catalogs.SelectMany(selector: texts => texts))
        {
            _shippedKey.IsMatch(input: Words.Current(text: text, interact: "Mouse 4", inventory: "Tab",
                    map: "Mouse 5")).ShouldBeFalse(customMessage: text);
            _shippedKey.IsMatch(input: Words.Current(text: text, interact: null, inventory: null))
                    .ShouldBeFalse(customMessage: text);
            Words.Current(text: text, interact: "E", inventory: "I", map: "M").ShouldBe(expected: text);
        }

        const string Lost = "Move closer and press E to reopen the camp.";
        Words.Current(text: Lost, interact: "F", inventory: null).ShouldBe(
                expected: "Move closer and press F to reopen the camp.");
        Words.Current(text: Lost, interact: null, inventory: null).ShouldBe(
                expected: "Move closer and interact to reopen the camp.");
        Words.Current(text: "Main building in reach (E).", interact: null, inventory: "I").ShouldBe(
                expected: "Main building in reach.");
        Words.Current(text: "Close the site first (I).", interact: "E", inventory: "Tab").ShouldBe(
                expected: "Close the site first (Tab).");
        Words.Current(text: "Main building in reach (E).", interact: "I", inventory: "E").ShouldBe(
                expected: "Main building in reach (I).");
    }

    /// <summary>The page says what to press first, then what is wrong, and otherwise how it works.</summary>
    [Fact]
    public void ControlCopy_Note_SaysTheMostUrgentThing()
    {
        Words.Note(listening: null, saveFailed: false, unset: []).ShouldBe(
                expected: "Choose a field, then press a key or a mouse button.");
        Words.Note(listening: ControlAction.Jump, saveFailed: true, unset: [ControlAction.Jump]).ShouldBe(
                expected: "Press a key or a mouse button for Jump. Esc cancels.");
        Words.Note(listening: ControlAction.Split, saveFailed: false, unset: []).ShouldBe(expected:
                "Press a key or a mouse button (not left or right) for Split stack (hold + drag). Esc cancels.");
        Words.Note(listening: ControlAction.Rotate, saveFailed: false, unset: []).ShouldBe(
                expected: "Press a key or a mouse button (not left) for Rotate dragged item. Esc cancels.");
        Words.Note(listening: null, saveFailed: false, unset: [ControlAction.Jump, ControlAction.Sprint])
                .ShouldBe(expected: "Not set: Jump, Sprint.");
        Words.Note(listening: null, saveFailed: true, unset: []).ShouldBe(expected: NotSaved);
        Words.Note(listening: null, saveFailed: true, unset: [ControlAction.Jump]).ShouldBe(
                expected: "Not set: Jump. " + NotSaved);
        ControlBindings.Actions.Select(selector: Words.Action).Distinct(comparer: StringComparer.Ordinal)
                .Count().ShouldBe(expected: ControlBindings.Actions.Length);
        ControlButton.Mouse.Select(selector: Words.Mouse).ShouldBe(expected: ["Left mouse", "Right mouse",
            "Middle mouse", "Mouse 4", "Mouse 5"]);
        Words.Mouse(code: 65).ShouldBeNull();
    }

    internal static ControlCopy Words { get; } = new(copy: CampClockTests.Copy());

    private const string NotSaved = "These controls could not be saved. They stay in use until you close the game.";
    private static readonly Regex _shippedKey = new(pattern: @"\([A-Z]\)|\b[Pp]ress [A-Z]\b",
            options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    /// <summary>Gets every text value below a node of the catalog.</summary>
    private static IEnumerable<string> Texts(JsonElement node)
    {
        return node.ValueKind switch
        {
            JsonValueKind.String => [node.GetString() ?? ""],
            JsonValueKind.Array => node.EnumerateArray().SelectMany(selector: Texts),
            JsonValueKind.Object => node.EnumerateObject().SelectMany(selector: member => Texts(node: member.Value)),
            _ => [],
        };
    }

    /// <summary>The texts of a catalog that name a shipped button.</summary>
    private static string[] Marked(string file)
    {
        using var catalog = JsonDocument.Parse(json: File.ReadAllText(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game/content/text", path3: file)));
        return [.. Texts(node: catalog.RootElement).Where(predicate: text => _shippedKey.IsMatch(input: text))];
    }

    private static string World(ControlBindings bindings)
    {
        return Words.World(bindings: bindings, name: code => code switch
        {
            ControlButton.LeftArrow => "Left",
            ControlButton.RightArrow => "Right",
            _ => ((char)code).ToString(),
        });
    }

    private static bool Valid(ControlBindings bindings)
    {
        return ControlBindings.Actions.All(predicate: one => ControlBindings.Actions.All(predicate: other =>
                !ControlBindings.Conflict(one: one, other: other) || Codes(binding: bindings.Of(action: one)).All(
                        predicate: code => !bindings.Of(action: other).Has(code: code))));
    }

    private static IEnumerable<int> Codes(ControlBinding binding)
    {
        return new[] { binding.Primary, binding.Secondary }.OfType<int>();
    }
}
