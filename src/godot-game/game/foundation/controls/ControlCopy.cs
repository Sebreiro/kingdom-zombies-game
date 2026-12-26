using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// The English text about the controls, in one place for a later translation: the controls page and every hint that
/// names a button. The callers give the names of the buttons, because those depend on the player's keyboard.
/// </summary>
internal static class ControlCopy
{
    internal const string Idle = "Choose a field, then press a key or a mouse button.";
    internal const string SaveFailed = "These controls could not be saved. They stay in use until you close the game.";
    internal const string Empty = "—";

    internal static string Action(ControlAction action)
    {
        return action switch
        {
            ControlAction.MoveLeft => "Move left",
            ControlAction.MoveRight => "Move right",
            ControlAction.Sprint => "Sprint",
            ControlAction.Jump => "Jump",
            ControlAction.Attack => "Attack / shoot",
            ControlAction.Interact => "Interact",
            ControlAction.Inventory => "Inventory",
            ControlAction.Rotate => "Rotate dragged item",
            ControlAction.QuickMove => "Quick move (hold + click)",
            ControlAction.Split => "Split stack (hold + drag)",
            ControlAction.Food1 => "Quick food 1",
            ControlAction.Food2 => "Quick food 2",
            ControlAction.Food3 => "Quick food 3",
            ControlAction.Food4 => "Quick food 4",
            ControlAction.Map => "Expand / close map",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(action)),
        };
    }

    /// <summary>Gets what a screen reader says for a field, whose own text is only the name of its button.</summary>
    internal static string Field(ControlAction action, ControlField field, string? button)
    {
        return Action(action: action) + (field is ControlField.Primary ? ", first button: " : ", second button: ")
                + (button ?? "not set");
    }

    /// <summary>
    /// Gets the line under the title of the controls page: what to press now, otherwise what is wrong, otherwise how
    /// the page works.
    /// </summary>
    internal static string Note(ControlAction? listening, bool saveFailed, ImmutableArray<ControlAction> unset)
    {
        if (listening is { } action)
        {
            bool left = ControlBindings.Allowed(action: action, code: ControlButton.LeftMouse);
            bool right = ControlBindings.Allowed(action: action, code: ControlButton.RightMouse);
            string buttons = left ? "" : right ? " (not left)" : " (not left or right)";
            return "Press a key or a mouse button" + buttons + " for " + Action(action: action) + ". Esc cancels.";
        }

        string missing = unset.IsEmpty ? "" : "Not set: " + string.Join(separator: ", ", values: unset.Select(
                selector: Action)) + ".";
        return !saveFailed ? unset.IsEmpty ? Idle : missing : unset.IsEmpty ? SaveFailed : missing + " " + SaveFailed;
    }

    /// <summary>Gets the name of a mouse button, or null for a key.</summary>
    internal static string? Mouse(int code)
    {
        return code switch
        {
            ControlButton.LeftMouse => "Left mouse",
            ControlButton.RightMouse => "Right mouse",
            ControlButton.MiddleMouse => "Middle mouse",
            ControlButton.FourthMouse => "Mouse 4",
            ControlButton.FifthMouse => "Mouse 5",
            _ => null,
        };
    }

    /// <summary>
    /// Gets the hint of the world. Buttons in the same field of both directions are named as a pair; when a field has a
    /// button for only one direction, each direction has its own list. The map follows with its first button. A line
    /// never breaks between a button and what it does.
    /// </summary>
    internal static string World(ControlBindings bindings, Func<int, string> name)
    {
        string end = (bindings.Of(action: ControlAction.Map).First is { } map ? Pair(button: name(arg: map),
                text: "Map.") + " " : "") + Pair(button: "Esc", text: "Menu.");
        ControlBinding left = bindings.Of(action: ControlAction.MoveLeft);
        ControlBinding right = bindings.Of(action: ControlAction.MoveRight);
        if (left.Primary.HasValue != right.Primary.HasValue || left.Secondary.HasValue != right.Secondary.HasValue)
        {
            return Direction(text: "Move left: ", binding: left, name: name)
                    + Direction(text: "Move right: ", binding: right, name: name) + end;
        }

        List<string> pairs = [];
        foreach (ControlField field in Enum.GetValues<ControlField>())
        {
            if (left.At(field: field) is { } one && right.At(field: field) is { } other)
            {
                pairs.Add(item: name(arg: one) + " / " + name(arg: other) + (one == ControlButton.LeftArrow
                        && other == ControlButton.RightArrow ? " arrows" : ""));
            }
        }

        return (pairs.Count == 0 ? "" : "Move: " + string.Join(separator: " or ", values: pairs) + ". ") + end;
    }

    /// <summary>Gets the keys and what they do in the inventory. An action without a button has no hint.</summary>
    internal static ImmutableArray<(string keys, string text)> Inventory(string? quickMove, string? split,
            string? rotate)
    {
        (string? keys, string text)[] hints =
        [
            ("Click", "Use"), (quickMove is null ? null : quickMove + " + click", "Move"), ("Right click", "Menu"),
            (split is null ? null : split + " + drag", "Split"), (rotate, "Rotate"),
        ];
        return [.. hints.Where(predicate: hint => hint.keys is not null).Select(selector: hint => (hint.keys ?? "",
                hint.text))];
    }

    internal static string OpenInventory(string? button)
    {
        return "Open inventory" + Brackets(button: button);
    }

    /// <summary>
    /// Names the current button in a catalog text that has a shipped one, such as "Main building in reach (E).",
    /// "press E to reopen the camp" or "E: Recall squad". Without a button the text says only what happens.
    /// </summary>
    internal static string Current(string text, string? interact, string? inventory, string? map = null)
    {
        const string Offer = "E: ";
        if (text.StartsWith(value: Offer, comparisonType: StringComparison.Ordinal))
        {
            return (interact is null ? "" : interact + ": ") + text[Offer.Length..];
        }

        foreach ((string shipped, string used) in new[] { (" (E)", Brackets(button: interact)),
            (" (I)", Brackets(button: inventory)), (" (M)", Brackets(button: map)),
            ("press M to ", map is null ? "" : "press " + map + " to "),
            ("press E ", interact is null ? "interact " : "press " + interact + " ") })
        {
            if (text.Contains(value: shipped, comparisonType: StringComparison.Ordinal))
            {
                return text.Replace(oldValue: shipped, newValue: used, comparisonType: StringComparison.Ordinal);
            }
        }

        return text;
    }

    /// <summary>Keeps two words on one line. A label breaks its text at every plain space.</summary>
    private const char NoBreak = '\u00A0';

    /// <summary>Gets a button and what it does as one piece, also when the name of the button has spaces.</summary>
    private static string Pair(string button, string text)
    {
        return (button + ": " + text).Replace(oldChar: ' ', newChar: NoBreak);
    }

    private static string Brackets(string? button)
    {
        return button is null ? "" : " (" + button + ")";
    }

    private static string Direction(string text, ControlBinding binding, Func<int, string> name)
    {
        string[] names = [.. new[] { binding.Primary, binding.Secondary }.OfType<int>().Select(selector: name)];
        return names.Length == 0 ? "" : text + string.Join(separator: " or ", value: names) + ". ";
    }
}
