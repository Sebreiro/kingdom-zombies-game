using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Sound;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// Reads the shipped buttons from the packaged preferences (specification section 13.2). The file must name every
/// action once, with one or two buttons that the action can have and that no other action of the same place has, so a
/// wrong file can never lock a player out.
/// </summary>
internal static class ControlDefaults
{
    internal const string Path = SoundVolumes.DefaultsPath;
    internal const string Code = "CONTROL_DEFAULTS";

    internal static ControlBindings Read(ReadOnlySpan<byte> preferences)
    {
        var fields = new ClientFields(code: Code, path: Path);
        return fields.Read(bytes: preferences, id: "DT-25", read: root => Bindings(rows: fields.Member(parent: root,
                name: "bindings", field: "bindings", kind: JsonValueKind.Array), fields: fields));
    }

    private static readonly ImmutableDictionary<string, ControlAction> _actions =
            ImmutableDictionary.CreateRange(keyComparer: StringComparer.Ordinal, items:
            [
                KeyValuePair.Create(key: "move-left", value: ControlAction.MoveLeft),
                KeyValuePair.Create(key: "move-right", value: ControlAction.MoveRight),
                KeyValuePair.Create(key: "sprint", value: ControlAction.Sprint),
                KeyValuePair.Create(key: "jump", value: ControlAction.Jump),
                KeyValuePair.Create(key: "right-hand", value: ControlAction.RightHand),
                KeyValuePair.Create(key: "left-hand", value: ControlAction.LeftHand),
                KeyValuePair.Create(key: "heavy-blow", value: ControlAction.HeavyBlow),
                KeyValuePair.Create(key: "shove", value: ControlAction.Shove),
                KeyValuePair.Create(key: "cancel-shot", value: ControlAction.CancelShot),
                KeyValuePair.Create(key: "interact", value: ControlAction.Interact),
                KeyValuePair.Create(key: "inventory", value: ControlAction.Inventory),
                KeyValuePair.Create(key: "rotate-item", value: ControlAction.Rotate),
                KeyValuePair.Create(key: "quick-transfer", value: ControlAction.QuickMove),
                KeyValuePair.Create(key: "split-stack", value: ControlAction.Split),
                KeyValuePair.Create(key: "quick-food-1", value: ControlAction.Food1),
                KeyValuePair.Create(key: "quick-food-2", value: ControlAction.Food2),
                KeyValuePair.Create(key: "quick-food-3", value: ControlAction.Food3),
                KeyValuePair.Create(key: "quick-food-4", value: ControlAction.Food4),
                KeyValuePair.Create(key: "map", value: ControlAction.Map),
            ]);

    private static ControlBindings Bindings(JsonElement rows, ClientFields fields)
    {
        var entries = new Dictionary<ControlAction, ControlBinding>();
        foreach ((int index, JsonElement row) in rows.EnumerateArray().Index())
        {
            string place = FormattableString.Invariant(formattable: $"bindings.{index}");
            string name = fields.Text(parent: row, name: "action", field: place + ".action");
            if (!_actions.TryGetValue(key: name, value: out ControlAction action))
            {
                throw fields.Refuse(field: place + ".action", reason: "names no action");
            }

            ControlBinding binding = Buttons(row: row, action: action, place: place + ".defaults", others: entries,
                    fields: fields);
            if (!entries.TryAdd(key: action, value: binding))
            {
                throw fields.Refuse(field: place + ".action", reason: "stands there twice");
            }
        }

        string[] missing = [.. _actions.Where(predicate: pair => !entries.ContainsKey(key: pair.Value))
                .Select(selector: pair => pair.Key).Order(comparer: StringComparer.Ordinal)];
        return missing.Length == 0 ? ControlBindings.Create(entries: entries) : throw fields.Refuse(field: "bindings",
                reason: "must have a row for " + string.Join(separator: ", ", values: missing));
    }

    /// <summary>Reads the one or two buttons of an action.</summary>
    private static ControlBinding Buttons(JsonElement row, ControlAction action, string place,
            Dictionary<ControlAction, ControlBinding> others, ClientFields fields)
    {
        JsonElement names = fields.Member(parent: row, name: "defaults", field: place, kind: JsonValueKind.Array);
        if (names.GetArrayLength() is not (1 or 2))
        {
            throw fields.Refuse(field: place, reason: "must have one or two buttons");
        }

        var binding = new ControlBinding();
        foreach ((int index, JsonElement name) in names.EnumerateArray().Index())
        {
            string field = FormattableString.Invariant(formattable: $"{place}.{index}");
            int code = Button(name: name) ?? throw fields.Refuse(field: field, reason: "names no button");
            if (!ControlBindings.Allowed(action: action, code: code))
            {
                throw fields.Refuse(field: field, reason: "is a button that this action cannot have");
            }

            if (binding.Has(code: code) || others.Any(predicate: other => ControlBindings.Conflict(one: action,
                    other: other.Key) && other.Value.Has(code: code)))
            {
                throw fields.Refuse(field: field, reason: "is a button that is already taken");
            }

            binding = binding.With(field: index == 0 ? ControlField.Primary : ControlField.Secondary, code: code);
        }

        return binding;
    }

    private static int? Button(JsonElement name)
    {
        string text = name.ValueKind is JsonValueKind.String ? name.GetString() ?? "" : "";
        return text switch
        {
            [>= 'A' and <= 'Z' or >= '0' and <= '9'] => text[index: 0],
            "Left" => ControlButton.LeftArrow,
            "Right" => ControlButton.RightArrow,
            "Up" => ControlButton.UpArrow,
            "Down" => ControlButton.DownArrow,
            "Space" => ControlButton.Space,
            "Shift" => ControlButton.Shift,
            "Ctrl" => ControlButton.Ctrl,
            "Alt" => ControlButton.Alt,
            "MouseLeft" => ControlButton.LeftMouse,
            "MouseMiddle" => ControlButton.MiddleMouse,
            "MouseRight" => ControlButton.RightMouse,
            _ => null,
        };
    }
}
