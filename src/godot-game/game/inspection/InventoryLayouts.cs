using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns reusable inventory inspection projections, separate from gameplay transactions.</summary>
internal sealed class InventoryLayouts
{
    internal InventoryLayouts(Control root, MainThreadGateway gateway, byte[] pack, byte[][] inputs)
    {
        _root = root;
        _gateway = gateway;
        _pack = Read(bytes: pack);
        _legacy = InventoryJson.Same(left: InventoryJson.Text(value: _pack, key: "id"), right: "ui-legacy-stash");
        Bind(inputs: inputs);
        _data = Read(bytes: inputs[0]);
        _definitions = Read(bytes: inputs[1]).GetProperty(propertyName: "definitions").Clone();
        _icons = Read(bytes: inputs[2]).GetProperty(propertyName: "items").Clone();
        _checks = new InventoryChecks(definitions: _definitions, icons: _icons);
        _legacyChecks = new InventoryLegacyChecks(checks: _checks, data: _data, definitions: _definitions);
        _scenes = new InventoryScenes(root: root, gateway: gateway, definitions: _definitions, icons: _icons,
                checks: _checks);
        _legacyScenes = new InventoryLegacyScenes(root: root, gateway: gateway, checks: _checks, scenes: _scenes);
        _checks.ValidateIcons(weapons: Read(bytes: inputs[3]), clothing: Read(bytes: inputs[4]));
        ValidateData();
    }

    /// <summary>Returns the logical equipment identities exposed by this projection.</summary>
    internal static string[] SlotIds()
    {
        return ["headwear", "face", "torso", "legs", "body-armor", "gloves", "boots", "backpack", "belt",
            "left-hand", "right-hand"];
    }

    /// <summary>Returns the displayed cell footprint for an inspection item.</summary>
    internal static int[] Footprint(int width, int height, bool rotated)
    {
        if (width is < 1 or > 16 || height is < 1 or > 16)
        {
            throw new InvalidDataException(message: "INVENTORY_FOOTPRINT");
        }

        return rotated ? [height, width] : [width, height];
    }

    /// <summary>Returns detached saved geometry independently of the current destination preview.</summary>
    internal static JsonElement SavedLayout(JsonElement sample)
    {
        return sample.GetProperty(propertyName: "saved").Clone();
    }

    /// <summary>Returns exact target identities in their displayed selection order.</summary>
    internal static string[] TargetIds(JsonElement sample)
    {
        return [.. sample.GetProperty(propertyName: "targets").EnumerateArray()
                .Select(selector: row => InventoryJson.Text(value: row, key: "id"))];
    }

    /// <summary>Resolves a food shortcut to its actual carried instance.</summary>
    internal static JsonElement? ResolveQuick(JsonElement state, int index)
    {
        if (index is < 0 or > 3)
        {
            throw new InvalidDataException(message: "INVENTORY_QUICK_INDEX");
        }

        JsonElement reference = state.GetProperty(propertyName: "quick")[index];
        if (reference.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        string id = reference.GetString() ?? throw new InvalidDataException(message: "INVENTORY_QUICK");
        foreach (JsonElement item in state.GetProperty(propertyName: "items").EnumerateArray())
        {
            if (InventoryJson.Same(left: InventoryJson.Text(value: item, key: "id"), right: id))
            {
                return item.Clone();
            }
        }

        return null;
    }

    /// <summary>Reads strict detached UTF-8 data before any native access.</summary>
    internal static JsonElement Read(byte[] bytes)
    {
        if (bytes.Length is 0 or > 1048576 || bytes[0] == 239)
        {
            throw new InvalidDataException(message: "INVENTORY_DOCUMENT_SIZE");
        }

        string text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes: bytes);
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 24 });
        int count = 0;
        InventoryJson.CheckValue(value: document.RootElement, count: ref count);
        return document.RootElement.Clone();
    }

    /// <summary>Projects a named sample, never performing the game operation it describes.</summary>
    internal void Open(string id)
    {
        _gateway.RequireThread();
        JsonElement state = InventoryJson.Find(rows: _data.GetProperty(propertyName: "samples"), id: id);
        Project(snapshot: JsonSerializer.SerializeToUtf8Bytes(value: state), generation: checked(_generation + 1));
    }

    /// <summary>Rejects stale generations and invalid candidates before replacing owned controls.</summary>
    internal void Project(byte[] snapshot, long generation)
    {
        _gateway.RequireThread();
        JsonElement state = Read(bytes: snapshot);
        if (_legacy)
        {
            _legacyChecks.ValidateLegacyState(state: state);
        }
        else
        {
            _checks.ValidateState(state: state);
        }

        if (!_accepting || generation <= _generation || !_root.IsInsideTree())
        {
            throw new InvalidOperationException(message: "INVENTORY_NOT_ACTIVE");
        }

        _scenes.Clear();
        _generation = generation;
        _scenes.Attach(state: state);
        if (_legacy)
        {
            _legacyScenes.ProjectLegacy(state: state);
        }
        else
        {
            _scenes.ProjectInventory(state: state);
        }
    }

    /// <summary>Closes acceptance before native rows and owned atlas views are retired.</summary>
    internal void Close()
    {
        _gateway.RequireThread();
        _accepting = false;
        _generation = checked(_generation + 1);
        _scenes.Clear();
    }

    private static readonly string[] _paths = ["content/ui/inventory.json", "content/config/items.json",
        "content/packs/ui-identity.json", "content/packs/items-01-10.json", "content/packs/items-11-24.json",
        "assets/equipment/items-01-10.png", "assets/equipment/items-11-24.png", "assets/ui/InspectionTheme.tres",
        "assets/ui/LiberationSans.ttf", "assets/ui/PerfectDOSVGA437.ttf", "assets/ui/Fallback.ttf",
        "assets/common/donor-kit.png"];
    private readonly bool _legacy;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _pack;
    private readonly JsonElement _data;
    private readonly JsonElement _definitions;
    private readonly JsonElement _icons;
    private readonly InventoryChecks _checks;
    private readonly InventoryLegacyChecks _legacyChecks;
    private readonly InventoryScenes _scenes;
    private readonly InventoryLegacyScenes _legacyScenes;
    private bool _accepting = true;
    private long _generation;

    private void Bind(byte[][] inputs)
    {
        JsonElement bindings = _pack.GetProperty(propertyName: "bindings");
        if (!InventoryJson.Same(left: InventoryJson.Text(value: _pack, key: "id"), right: "ui-inventory")
                && !_legacy
                || !_pack.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                || bindings.GetArrayLength() != _paths.Length || inputs.Length != _paths.Length)
        {
            throw new InvalidDataException(message: "INVENTORY_BINDINGS");
        }

        for (int index = 0; index < _paths.Length; index++)
        {
            string digest = Convert.ToHexStringLower(inArray: SHA256.HashData(source: inputs[index]));
            if (!InventoryJson.Same(left: InventoryJson.Text(value: bindings[index], key: "path"),
                    right: _legacy && index == 0 ? "content/ui/legacy-stash-targets.json" : _paths[index])
                    || !InventoryJson.Same(left: InventoryJson.Text(value: bindings[index], key: "sha256"),
                            right: digest))
            {
                throw new InvalidDataException(message: "INVENTORY_BINDING_HASH " + _paths[index]);
            }
        }
    }

    private void ValidateData()
    {
        if (_legacy)
        {
            _legacyChecks.ValidateLegacyData();
            return;
        }

        if (!InventoryJson.Same(left: InventoryJson.Text(value: _data, key: "id"), right: "inventory-layouts")
                || _data.GetProperty(propertyName: "version").GetInt32() != 1)
        {
            throw new InvalidDataException(message: "INVENTORY_DATA_ID");
        }

        JsonElement samples = _data.GetProperty(propertyName: "samples");
        InventoryJson.Unique(rows: samples);
        if (samples.GetArrayLength() is < 1 or > 64)
        {
            throw new InvalidDataException(message: "INVENTORY_SAMPLE_COUNT");
        }

        foreach (JsonElement state in samples.EnumerateArray())
        {
            _checks.ValidateState(state: state);
        }
    }
}
