using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Inventory;

/// <summary>Builds the legacy and stash sample scenes on top of the inventory scenes.</summary>
internal sealed class InventoryLegacyScenes
{
    internal InventoryLegacyScenes(Control root, MainThreadGateway gateway, InventoryChecks checks,
            InventoryScenes scenes)
    {
        _root = root;
        _gateway = gateway;
        _checks = checks;
        _scenes = scenes;
    }

    internal void ProjectLegacy(JsonElement state)
    {
        _gateway.RequireThread();
        Node content = _root.GetNode(path: "Inventory/Scroll/Content");
        _scenes.AddLabel(parent: content, name: "CharacterContext", text: "Character · "
                + InventoryJson.Text(value: state.GetProperty(propertyName: "character"), key: "id"));
        _scenes.ProjectInventory(state: state.GetProperty(propertyName: "character"));
        var legacy = new VBoxContainer { Name = "Compatibility" };
        content.AddChild(node: legacy);
        _scenes.AddLabel(parent: legacy, name: "Notice", text: "Saved layout differs from current rules."
                + " Existing contents are shown in their saved positions.");
        _scenes.AddLabel(parent: legacy, name: "Badges", text: string.Join(separator: " · ", values:
                state.GetProperty(propertyName: "badges").EnumerateArray()
                        .Select(selector: value => value.GetString())));
        ProjectHistoric(parent: legacy, grid: InventoryLayouts.SavedLayout(sample: state), name: "Saved",
                current: false);
        ProjectHistoric(parent: legacy, grid: state.GetProperty(propertyName: "currentDestination"),
                name: "CurrentDestination", current: true);
        _scenes.AddLabel(parent: legacy, name: "Guidance", text: InventoryJson.Text(value: state, key: "guidance"));
        _scenes.AddLabel(parent: legacy, name: "Extraction", text: InventoryJson.Text(value: state, key: "extraction"));
        ProjectStash(state: state, content: content);
        ProjectTargets(state: state, content: content);
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly InventoryChecks _checks;
    private readonly InventoryScenes _scenes;

    private void ProjectHistoric(Node parent, JsonElement grid, string name, bool current)
    {
        _gateway.RequireThread();
        var section = new VBoxContainer { Name = name };
        parent.AddChild(node: section);
        section.SetMeta(name: "resource_id", value: InventoryJson.Text(value: grid, key: "id"));
        _scenes.AddLabel(parent: section, name: "Title", text: (current ? "Current destination" : "Saved layout")
                + " · " + InventoryJson.Text(value: grid, key: "title") + " · "
                + InventoryJson.Text(value: grid, key: "id")
                + " · Depth " + grid.GetProperty(propertyName: "depth") + " · Slot "
                + InventoryJson.Text(value: grid, key: "slot"));
        var surface = new Control
        {
            Name = "Cells",
            ClipContents = true,
            CustomMinimumSize = new Vector2(
                    x: grid.GetProperty(propertyName: "columns").GetInt32() * 40,
                    y: grid.GetProperty(propertyName: "rows").GetInt32() * 40)
        };
        section.AddChild(node: surface);
        _scenes.AddCells(parent: surface, columns: grid.GetProperty(propertyName: "columns").GetInt32(),
                rows: grid.GetProperty(propertyName: "rows").GetInt32());
        foreach (JsonElement item in grid.GetProperty(propertyName: "items").EnumerateArray())
        {
            ProjectHistoricItem(parent: surface, item: item, current: current);
        }

        _scenes.AddLabel(parent: section, name: "Count", text: grid.GetProperty(propertyName: "items").GetArrayLength()
                .ToString(provider: CultureInfo.InvariantCulture) + " items · Contents unchanged by preview");
    }

    private void ProjectHistoricItem(Control parent, JsonElement item, bool current)
    {
        _gateway.RequireThread();
        JsonElement saved = item.GetProperty(propertyName: "savedFootprint");
        bool rotated = item.GetProperty(propertyName: "rotated").GetBoolean();
        int[] size = current ? _checks.ItemSize(item: item) : InventoryLayouts.Footprint(width: saved[0].GetInt32(),
                height: saved[1].GetInt32(), rotated: rotated);
        var box = new Control
        {
            Name = InventoryJson.Text(value: item, key: "id"),
            ZIndex = 2,
            Position = new Vector2(x: item.GetProperty(propertyName: "x").GetInt32() * 40,
                    y: item.GetProperty(propertyName: "y").GetInt32() * 40),
            Size = new Vector2(x: size[0] * 40, y: size[1] * 40)
        };
        parent.AddChild(node: box);
        box.SetMeta(name: "resource_id", value: InventoryJson.Text(value: item, key: "id"));
        if (InventoryJson.Same(left: InventoryJson.Text(value: item, key: "definition"), right: "IT-99"))
        {
            _scenes.AddLabel(parent: box, name: "Missing", text: "Missing definition IT-99 · Original save preserved");
        }
        else
        {
            _scenes.AddIcon(parent: box, item: item, rotated: rotated);
            box.TooltipText = _scenes.Details(item: item) + " · Saved footprint " + saved;
        }

        _scenes.AddLabel(parent: box, name: "Count", text: "×" + item.GetProperty(propertyName: "quantity"));
        _scenes.AddLabel(parent: box, name: "Identity", text: InventoryJson.Text(value: item, key: "label") + " · "
                + InventoryJson.Text(value: item, key: "id"));
    }

    private void ProjectStash(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        JsonElement data = state.GetProperty(propertyName: "stash");
        var stash = new VBoxContainer { Name = "Stash" };
        content.AddChild(node: stash);
        _scenes.AddLabel(parent: stash, name: "Context", text: "Shared stash · "
                + InventoryJson.Text(value: data, key: "context"));
        _scenes.AddLabel(parent: stash, name: "Pages", text: "Page " + data.GetProperty(propertyName: "page")
                + " · Unlimited pages · Previous page / Next page · Create another page when needed");
        _scenes.AddLabel(parent: stash, name: "Filters", text: "Visual filter example only · Name: "
                + InventoryJson.Text(value: data, key: "nameFilter") + " · Type: "
                + InventoryJson.Text(value: data, key: "typeFilter")
                + " · Gameplay filtering deferred to Phase 12");
        _scenes.AddLabel(parent: stash, name: "Feedback", text: InventoryJson.Text(value: data, key: "feedback"));
        foreach (JsonElement grid in data.GetProperty(propertyName: "pages").EnumerateArray())
        {
            ProjectHistoric(parent: stash, grid: grid, name: InventoryJson.Text(value: grid, key: "id"), current: true);
        }
    }

    private void ProjectTargets(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        var targets = new VBoxContainer { Name = "Targets" };
        content.AddChild(node: targets);
        _scenes.AddLabel(parent: targets, name: "Selector", text: "Overlapping target selector · Selected "
                + InventoryJson.Text(value: state, key: "selected"));
        var map = new Control
        {
            Name = "Regions",
            CustomMinimumSize = new Vector2(x: 600, y: 160),
            ClipContents = true
        };
        targets.AddChild(node: map);
        foreach (JsonElement target in state.GetProperty(propertyName: "targets").EnumerateArray())
        {
            _scenes.ProjectTargetRegion(parent: map, target: target,
                    selected: InventoryJson.Text(value: state, key: "selected"));
            var row = new VBoxContainer { Name = InventoryJson.Text(value: target, key: "id") };
            targets.AddChild(node: row);
            row.SetMeta(name: "resource_id", value: InventoryJson.Text(value: target, key: "id"));
            _scenes.AddLabel(parent: row, name: "Identity", text: InventoryJson.Text(value: target, key: "name") + " · "
                    + InventoryJson.Text(value: target, key: "id") + " · "
                    + InventoryJson.Text(value: target, key: "kind"));
            _scenes.AddLabel(parent: row, name: "Transfer",
                    text: target.GetProperty(propertyName: "permitted").GetBoolean()
                            ? "Transfer preview permitted · No belongings moved" : "Transfer unavailable · "
                                    + InventoryJson.Text(value: target, key: "feedback"));
            _scenes.AddLabel(parent: row, name: "Feedback", text: InventoryJson.Text(value: target, key: "feedback"));
            _scenes.ProjectSlots(state: target.GetProperty(propertyName: "gear"), content: row);
            ProjectHistoric(parent: row, grid: target.GetProperty(propertyName: "contents"),
                    name: "Contents", current: true);
        }
    }
}
