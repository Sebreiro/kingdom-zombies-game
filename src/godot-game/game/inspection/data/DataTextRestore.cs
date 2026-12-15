using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Data;

/// <summary>Restores the saved appearance, world, loops, work and layout of the DT-24 sample.</summary>
internal sealed class DataTextRestore
{
    internal DataTextRestore(MainThreadGateway gateway, Node2D root, Func<string, byte[]?> read, DataTextSource source,
            DataTextView view)
    {
        _gateway = gateway;
        _root = root;
        _read = read;
        _source = source;
        _view = view;
    }

    internal void Restore(ref AppearanceState? appearance, ref WorldPreview? world, ref AudioPreview? audio,
            ref BuildingPreview? building)
    {
        _gateway.RequireThread();
        TextEdit detail = _view.Detail ?? throw new InvalidOperationException(message: "data/text not attached");
        JsonElement sample = _source.Documents[DataTextSource.CompatibilityPath]
                .GetProperty(propertyName: "samples")[(int)_view.SampleIndex];
        try
        {
            appearance ??= new AppearanceState(definition: _read("content/packs/corpses-wildlife.json")
                    ?? throw new InvalidDataException(message: "content/packs/corpses-wildlife.json field bytes"));
            appearance.Restore(body: DataTextJson.Text(value: sample, key: "body"),
                    kind: DataTextJson.Text(value: sample, key: "kind"),
                    equipment: sample.GetProperty(propertyName: "equipment"), selected: true);
            RestoreOwners(sample: sample, world: ref world, audio: ref audio, building: ref building);
            Geometry(sample: sample);
            detail.Text += "\nQuiet AppearanceState: " + appearance.Snapshot.GetRawText()
                    + "\nWorld current sample: " + world?.Sample + "; historical events: "
                    + world?.EventCount.ToString(provider: CultureInfo.InvariantCulture)
                    + "; work/payment/queues/exploration retained exactly; current loops restored muted.";
        }
        catch (InvalidDataException error)
        {
            string item = sample.GetProperty(propertyName: "equipment").EnumerateObject().First().Value
                    .GetString() ?? "";
            detail.Text += "\nMissing definition " + item + ": " + DataTextSource.CompatibilityPath
                    + ", field /samples/"
                    + _view.SampleIndex.ToString(provider: CultureInfo.InvariantCulture)
                    + "/equipment — " + error.Message + "; no substitute; restore exact definition.";
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly Func<string, byte[]?> _read;
    private readonly DataTextSource _source;
    private readonly DataTextView _view;

    private void RestoreOwners(JsonElement sample, ref WorldPreview? world, ref AudioPreview? audio,
            ref BuildingPreview? building)
    {
        _gateway.RequireThread();
        if (world is null)
        {
            var root = new Node2D { Name = "CurrentWorld", Visible = false };
            _root.AddChild(node: root);
            world = WorldPreview.Open(root: root, gateway: _gateway, read: _read);
            world.Attach();
        }

        world.Restore(sample: "portal.ruins");
        if (audio is null)
        {
            var root = new Node2D { Name = "CurrentLoops", Visible = false };
            _root.AddChild(node: root);
            audio = new AudioPreview(root: root, gateway: _gateway, read: _read, category: "AU-28");
            root.GetNode<CheckButton>(path: "Audio/Content/Mute").ButtonPressed = true;
        }

        audio.Restore(routes: [.. sample.GetProperty(propertyName: "loops").EnumerateArray()
                .Select(selector: value => value.GetString() ?? "")]);
        RestoreBuilding(sample: sample, building: ref building);
    }

    private void RestoreBuilding(JsonElement sample, ref BuildingPreview? building)
    {
        _gateway.RequireThread();
        if (building is null)
        {
            var root = new Node2D { Name = "CurrentWork", Visible = false };
            _root.AddChild(node: root);
            building = new BuildingPreview(root: root, gateway: _gateway,
                    art: _source.Read(file: "content/packs/main-buildings.json"),
                    assemblies: _source.Read(file: "content/world/main-assemblies.json"),
                    access: _source.Read(file: "content/packs/camp-access.json"), identity: "DT-24");
            building.Attach();
        }

        JsonElement work = sample.GetProperty(propertyName: "work");
        building.Restore(completedTier: work.GetProperty(propertyName: "completedTier").GetInt32(),
                requestedTier: work.GetProperty(propertyName: "requestedTier").GetInt32(),
                progress: work.GetProperty(propertyName: "progressSeconds").GetDouble()
                        / work.GetProperty(propertyName: "requiredSeconds").GetDouble(), defeated: false);
    }

    private void Geometry(JsonElement sample)
    {
        _gateway.RequireThread();
        VBoxContainer body = _view.Body ?? throw new InvalidOperationException(message: "data/text not attached");
        if (body.GetNodeOrNull<Control>(path: "Geometry") is Control previous)
        {
            body.RemoveChild(node: previous);
            previous.Free();
        }

        var row = new HBoxContainer { Name = "Geometry" };
        body.AddChild(node: row);
        Grid(parent: row, data: sample.GetProperty(propertyName: "saved"), name: "Saved");
        Grid(parent: row, data: sample.GetProperty(propertyName: "currentDestination"), name: "Destination");
    }

    private void Grid(Node parent, JsonElement data, string name)
    {
        _gateway.RequireThread();
        int columns = data.GetProperty(propertyName: "columns").GetInt32();
        int rows = data.GetProperty(propertyName: "rows").GetInt32();
        DataTextJson.Require(valid: columns is > 0 and <= 32 && rows is > 0 and <= 32, reason: "saved grid bounds");
        var grid = new Control { Name = name, CustomMinimumSize = new Vector2(x: columns * 24, y: rows * 24) };
        parent.AddChild(node: grid);
        foreach (JsonElement item in data.GetProperty(propertyName: "items").EnumerateArray())
        {
            int x = item.GetProperty(propertyName: "x").GetInt32();
            int y = item.GetProperty(propertyName: "y").GetInt32();
            JsonElement footprint = item.GetProperty(propertyName: "savedFootprint");
            bool rotated = item.GetProperty(propertyName: "rotated").GetBoolean();
            int width = footprint[rotated ? 1 : 0].GetInt32();
            int height = footprint[rotated ? 0 : 1].GetInt32();
            var control = new Panel
            {
                Name = DataTextJson.Text(value: item, key: "id"),
                Position = new Vector2(x: x * 24, y: y * 24),
                Size = new Vector2(x: width * 24, y: height * 24),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var label = new Label
            {
                Text = DataTextJson.Text(value: item, key: "definition") + " ×"
                        + item.GetProperty(propertyName: "quantity").GetInt32().ToString(
                                provider: CultureInfo.InvariantCulture),
                Size = control.Size,
                ClipText = true,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            control.AddChild(node: label);
            grid.AddChild(node: control);
        }
    }
}
