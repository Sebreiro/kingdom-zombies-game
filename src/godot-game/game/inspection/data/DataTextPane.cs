using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Data;

/// <summary>Builds the selectors and detail text of a data/text preview and projects the chosen state.</summary>
internal sealed class DataTextPane
{
    internal DataTextPane(MainThreadGateway gateway, Node2D root, string id, DataTextView view, DataTextSource source,
            List<(string File, JsonElement Field)> fields, Func<long> fieldIndex, Action<long> chooseField,
            Action restore)
    {
        _gateway = gateway;
        _root = root;
        _id = id;
        _view = view;
        _source = source;
        _fields = fields;
        _fieldIndex = fieldIndex;
        _chooseField = chooseField;
        _restore = restore;
    }

    internal void Build()
    {
        _gateway.RequireThread();
        _view.Body = new VBoxContainer
        {
            Name = "Body",
            Position = new Vector2(x: 8, y: 8),
            Size = new Vector2(x: 820, y: 430)
        };
        _root.AddChild(node: _view.Body);
        _view.Identity = new Label { Name = "Identity", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _view.Body.AddChild(node: _view.Identity);
        var choices = new HFlowContainer { Name = "Choices" };
        _view.Body.AddChild(node: choices);
        Selector(parent: choices, name: "State", items: _states, selected: 3, changed: State);
        Selector(parent: choices, name: "TextLength", items: ["English", "Expanded replacement"],
                selected: _source.Expanded ? 1 : 0, changed: TextLength);
        string[] fields = _source.Libraries.Count > 0 ? [.. _source.Libraries.Select(selector: row => row.File)]
                : [.. _fields.Select(selector: field => field.File.Split(separator: '/')[^1]
                        + " " + DataTextJson.Text(value: field.Field, key: "path"))];
        Selector(parent: choices, name: "Field", items: fields.Length > 0 ? fields : ["Unavailable fields"],
                selected: (int)_fieldIndex(), changed: Field);
        if (_id is "DT-24" && _view.Failure.Length == 0)
        {
            Selector(parent: choices, name: "Sample", items: [.. _source.Documents[DataTextSource.CompatibilityPath]
                    .GetProperty(propertyName: "samples").EnumerateArray().Select(selector: row =>
                            DataTextJson.Text(value: row, key: "id"))], selected: 0, changed: Sample);
        }

        _view.Detail = new TextEdit
        {
            Name = "Detail",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(x: 780, y: 280),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        _view.Body.AddChild(node: _view.Detail);
    }

    internal void Project()
    {
        _gateway.RequireThread();
        if (_view.Closed || _view.Detail is null || _view.Identity is null)
        {
            return;
        }

        _view.Identity.Text = _id + " · " + _view.State + " · " + _view.Status;
        ProjectLibrary();
        if (_view.Failure.Length > 0)
        {
            _view.Detail.Text = _view.Failure + "\nRestore the exact definition, then choose Recheck resources.";
            return;
        }

        _view.Detail.WrapMode = _view.State is "overflow" ? TextEdit.LineWrappingMode.None
                : TextEdit.LineWrappingMode.Boundary;
        _view.Detail.Text = _view.State switch
        {
            "empty" => "No fields available. Choose another definition.\n0 results",
            "loading" => "Loading " + _id + "…\nPrevious candidate is not current.",
            "error" => "Missing definition TXT-unknown: content/text/en.json, field /rows/TXT-unknown. "
                    + "No substitute is used. Restore the exact definition, then choose Recheck resources.",
            "partial" => "Partial data: available definitions remain usable.\nMissing definition TXT-unknown: "
                    + "content/text/en.json, field /rows/TXT-unknown.\n"
                    + _source.Current(fieldIndex: _fieldIndex(), sampleIndex: _view.SampleIndex),
            "zero-one-many" => _source.Counts(),
            "long-text" => _source.LongText(),
            "overflow" => _source.Documentation + "\n" + new string(c: 'x', count: 2048),
            _ => _source.Current(fieldIndex: _fieldIndex(), sampleIndex: _view.SampleIndex),
        };
        if (_id is "DT-24" && _view.State is "populated")
        {
            _restore();
        }
    }

    private static readonly string[] _states = ["empty", "loading", "error", "populated", "partial",
        "overflow", "zero-one-many", "long-text"];
    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly string _id;
    private readonly DataTextView _view;
    private readonly DataTextSource _source;
    private readonly List<(string File, JsonElement Field)> _fields;
    private readonly Func<long> _fieldIndex;
    private readonly Action<long> _chooseField;
    private readonly Action _restore;

    private void Selector(Node parent, string name, string[] items, int selected,
            OptionButton.ItemSelectedEventHandler changed)
    {
        _gateway.RequireThread();
        var control = new OptionButton
        {
            Name = name,
            CustomMinimumSize = new Vector2(x: 180, y: 48),
            ClipText = true
        };
        foreach (string item in items)
        {
            control.AddItem(label: item);
        }

        control.Select(idx: selected);
        parent.AddChild(node: control);
        control.ItemSelected += changed;
        _view.Selectors.Add(key: name, value: changed);
    }

    private void State(long index)
    {
        _gateway.RequireThread();
        if (!_view.Closed && index >= 0 && index < _states.Length)
        {
            _view.State = _states[index];
            Project();
        }
    }

    private void TextLength(long index)
    {
        _gateway.RequireThread();
        if (!_view.Closed && _view.Failure.Length == 0)
        {
            _source.LoadMessages(expanded: index == 1);
            Project();
        }
    }

    private void Field(long index)
    {
        _gateway.RequireThread();
        if (!_view.Closed && index >= 0
                && index < (_source.Libraries.Count > 0 ? _source.Libraries.Count : _fields.Count))
        {
            _chooseField(index);
            Project();
        }
    }

    private void Sample(long index)
    {
        _gateway.RequireThread();
        if (!_view.Closed && _id is "DT-24" && index >= 0 && index < _source.Documents[DataTextSource.CompatibilityPath]
                .GetProperty(propertyName: "samples").GetArrayLength())
        {
            _view.SampleIndex = index;
            Project();
        }
    }

    private void ProjectLibrary()
    {
        _gateway.RequireThread();
        if (_source.Libraries.Count > 0)
        {
            (string file, JsonElement data) = _source.Libraries[(int)_fieldIndex()];
            _root.SetMeta(name: "data_library", value: JsonSerializer.Serialize(value: new
            {
                id = _id,
                source = file,
                sources = _source.Libraries.Select(selector: row => row.File).ToArray(),
                sourceId = DataTextJson.Text(value: data, key: "id"),
                readOnly = true,
            }));
        }
    }
}
