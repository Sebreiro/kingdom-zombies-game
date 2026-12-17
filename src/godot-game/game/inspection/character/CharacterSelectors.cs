using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>Adds the option selectors of a character preview and reads the choice each one holds.</summary>
internal sealed class CharacterSelectors
{
    internal CharacterSelectors(MainThreadGateway gateway, CharacterView view,
            OptionButton.ItemSelectedEventHandler changed)
    {
        _gateway = gateway;
        _view = view;
        _changed = changed;
    }

    internal int BodyChoice(Node slots)
    {
        _gateway.RequireThread();
        string[] bodies = [.. _view.Fits.GetProperty(propertyName: "bodies").EnumerateArray()
                .Select(selector: value => CharacterJson.Text(value: value, name: "id"))];
        int selected = Array.FindIndex(array: bodies, match: value => StringComparer.Ordinal.Equals(
                x: value, y: _view.Body));
        if (selected < 0 || bodies.Distinct(comparer: StringComparer.Ordinal).Count() != bodies.Length)
        {
            throw new InvalidDataException(message: "CHARACTER_BODY_SELECTION " + _view.Body);
        }

        AddSelector(parent: slots, id: "Body", label: "Body", values: bodies);
        return selected;
    }

    internal void AddSelector(Node parent, string id, string label, IEnumerable<string> values)
    {
        _gateway.RequireThread();
        var row = new VBoxContainer { Name = id };
        parent.AddChild(node: row);
        row.AddChild(node: new Label { Name = "Label", Text = label });
        var control = new OptionButton { Name = "Select", CustomMinimumSize = new Vector2(x: 220, y: 48) };
        row.AddChild(node: control);
        foreach (string value in values)
        {
            control.AddItem(label: value);
        }

        control.ItemSelected += _changed;
        _view.Controls.Add(key: id, value: control);
    }

    internal string Selected(string id)
    {
        _gateway.RequireThread();
        OptionButton control = _view.Controls[id];
        return control.GetItemText(idx: control.Selected);
    }

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
    private readonly OptionButton.ItemSelectedEventHandler _changed;
}
