using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// The text about the controls from the catalog: the controls page and every hint that names a button. The callers give
/// the names of the buttons, because those depend on the player's keyboard.
/// </summary>
internal sealed class ControlCopy
{
    internal const string Empty = "—";

    internal ControlCopy(FoundationCampCopy copy)
    {
        _copy = copy;
    }

    internal string Action(ControlAction action)
    {
        return _copy.Text(id: "controls.action." + string.Concat(values: action.ToString().Select(
                selector: (letter, at) => (char.IsUpper(c: letter) && at > 0 ? "-" : "")
                        + char.ToLowerInvariant(c: letter))));
    }

    /// <summary>Gets what a screen reader says for a field, whose own text is only the name of its button.</summary>
    internal string Field(ControlAction action, ControlField field, string? button)
    {
        return _copy.Format(id: field is ControlField.Primary ? "controls.field" : "controls.field-second", arguments:
        [
            CampCopyArgument.Label(name: "action", value: Action(action: action)),
            CampCopyArgument.Label(name: "button", value: button ?? _copy.Text(id: "controls.not-set")),
        ]);
    }

    /// <summary>
    /// Gets the line under the title of the controls page: what to press now, otherwise what is wrong, otherwise how
    /// the page works.
    /// </summary>
    internal string Note(ControlAction? listening, bool saveFailed, ImmutableArray<ControlAction> unset)
    {
        if (listening is { } action)
        {
            bool left = ControlBindings.Allowed(action: action, code: ControlButton.LeftMouse);
            bool right = ControlBindings.Allowed(action: action, code: ControlButton.RightMouse);
            return _copy.Format(id: left ? "controls.listen" : right ? "controls.listen.not-left"
                    : "controls.listen.not-left-right", arguments:
                            CampCopyArgument.Label(name: "action", value: Action(action: action)));
        }

        string missing = unset.IsEmpty ? "" : _copy.Format(id: "controls.unset", arguments: CampCopyArgument.Label(
                name: "actions", value: string.Join(separator: ", ", values: unset.Select(selector: Action))));
        string failed = saveFailed ? _copy.Text(id: "controls.save-failed") : "";
        return missing.Length == 0 && failed.Length == 0 ? _copy.Text(id: "controls.idle")
                : string.Join(separator: " ", values: new[] { missing, failed }.Where(
                        predicate: line => line.Length > 0));
    }

    /// <summary>Gets the name of a mouse button, or null for a key.</summary>
    internal string? Mouse(int code)
    {
        return code switch
        {
            ControlButton.LeftMouse => _copy.Text(id: "controls.mouse.left"),
            ControlButton.RightMouse => _copy.Text(id: "controls.mouse.right"),
            ControlButton.MiddleMouse => _copy.Text(id: "controls.mouse.middle"),
            ControlButton.FourthMouse => _copy.Text(id: "controls.mouse.four"),
            ControlButton.FifthMouse => _copy.Text(id: "controls.mouse.five"),
            _ => null,
        };
    }

    /// <summary>
    /// Gets the hint of the world. Buttons in the same field of both directions are named as a pair; when a field has a
    /// button for only one direction, each direction has its own list. The map with its first button and the menu have
    /// the second line. A fixed break keeps a button beside what it does: an exported game has no data that tells where
    /// a text may break, and then even a no-break space does not hold.
    /// </summary>
    internal string World(ControlBindings bindings, Func<int, string> name)
    {
        string end = (bindings.Of(action: ControlAction.Map).First is { } map
                ? With(id: "controls.world.map", button: name(arg: map)) + " " : "")
                + _copy.Text(id: "controls.world.menu");
        ControlBinding left = bindings.Of(action: ControlAction.MoveLeft);
        ControlBinding right = bindings.Of(action: ControlAction.MoveRight);
        if (left.Primary.HasValue != right.Primary.HasValue || left.Secondary.HasValue != right.Secondary.HasValue)
        {
            string?[] lists = [Direction(id: "controls.world.left", binding: left, name: name),
                Direction(id: "controls.world.right", binding: right, name: name)];
            return string.Join(separator: " ", values: lists.OfType<string>()) + "\n" + end;
        }

        List<string> pairs = [];
        foreach (ControlField field in Enum.GetValues<ControlField>())
        {
            if (left.At(field: field) is { } one && right.At(field: field) is { } other)
            {
                string pair = name(arg: one) + " / " + name(arg: other);
                pairs.Add(item: one == ControlButton.LeftArrow && other == ControlButton.RightArrow
                        ? Buttons(id: "controls.world.arrows", names: [pair]) : pair);
            }
        }

        return (pairs.Count == 0 ? "" : Buttons(id: "controls.world.move", names: [.. pairs]) + "\n") + end;
    }

    /// <summary>Gets the keys and what they do in the inventory. An action without a button has no hint.</summary>
    internal ImmutableArray<(string keys, string text)> Inventory(string? quickMove, string? split, string? rotate)
    {
        (string? keys, string text)[] hints =
        [
            (_copy.Text(id: "controls.hint.double-click"), _copy.Text(id: "controls.hint.use")),
            (quickMove is null ? null : With(id: "controls.hint.click", button: quickMove),
                    _copy.Text(id: "controls.hint.move")),
            (_copy.Text(id: "controls.hint.right-click"), _copy.Text(id: "controls.hint.menu")),
            (split is null ? null : With(id: "controls.hint.drag", button: split),
                    _copy.Text(id: "controls.hint.split")),
            (rotate, _copy.Text(id: "controls.hint.rotate")),
        ];
        return [.. hints.Where(predicate: hint => hint.keys is not null).Select(selector: hint => (hint.keys ?? "",
                hint.text))];
    }

    internal string OpenInventory(string? button)
    {
        return _copy.Text(id: "controls.open-inventory") + Brackets(button: button);
    }

    /// <summary>
    /// Names the current button in a catalog text that has a shipped one, such as "Main building in reach (E).",
    /// "press E to reopen the camp" or "E: Recall squad". Without a button the text says only what happens. The shipped
    /// ones are a fixed notation of the catalog, in every language, and the first one that a text has counts.
    /// </summary>
    internal string Current(string text, string? interact, string? inventory, string? map = null)
    {
        const StringComparison Exact = StringComparison.Ordinal;
        if (text.StartsWith(value: "E: ", comparisonType: Exact))
        {
            return interact is null ? text[3..] : interact + text[1..];
        }

        if (text.Contains(value: " (E)", comparisonType: Exact))
        {
            return text.Replace(oldValue: " (E)", newValue: Brackets(button: interact), comparisonType: Exact);
        }

        if (text.Contains(value: " (I)", comparisonType: Exact))
        {
            return text.Replace(oldValue: " (I)", newValue: Brackets(button: inventory), comparisonType: Exact);
        }

        if (text.Contains(value: " (M)", comparisonType: Exact))
        {
            return text.Replace(oldValue: " (M)", newValue: Brackets(button: map), comparisonType: Exact);
        }

        return text.Contains(value: "press M to ", comparisonType: Exact)
                ? text.Replace(oldValue: "press M to ", newValue: map is null ? ""
                        : With(id: "controls.press", button: map) + " ", comparisonType: Exact)
                : text.Replace(oldValue: "press E to ", newValue: (interact is null
                        ? _copy.Text(id: "controls.interact")
                        : With(id: "controls.press", button: interact)) + " ", comparisonType: Exact);
    }

    private readonly FoundationCampCopy _copy;

    private static string Brackets(string? button)
    {
        return button is null ? "" : " (" + button + ")";
    }

    private string With(string id, string button)
    {
        return _copy.Format(id: id, arguments: CampCopyArgument.Label(name: "button", value: button));
    }

    private string Buttons(string id, ImmutableArray<string> names)
    {
        return _copy.Format(id: id, arguments: CampCopyArgument.Label(name: "buttons",
                value: string.Join(separator: _copy.Text(id: "controls.or"), values: names)));
    }

    /// <summary>Gets the list of a direction, or null without a button.</summary>
    private string? Direction(string id, ControlBinding binding, Func<int, string> name)
    {
        ImmutableArray<string> names = [.. new[] { binding.Primary, binding.Secondary }.OfType<int>()
                .Select(selector: name)];
        return names.IsEmpty ? null : Buttons(id: id, names: names);
    }
}
