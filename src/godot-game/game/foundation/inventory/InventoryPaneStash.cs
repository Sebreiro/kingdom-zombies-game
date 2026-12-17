using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The contents of the nearby pane of the inventory workspace: the stash pages with their pager, the equipment and
/// storage of a survivor or corpse, the loot on the ground, and the browse and page requests of the external view.
/// </summary>
internal sealed class InventoryPaneStash
{
    internal InventoryPaneStash(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator, InventoryPaneLayout layout, InventoryPaneSend send,
            InventoryPanePointer pointer, InventoryPaneExternal external)
    {
        _owner = owner;
        _gateway = gateway;
        _coordinator = coordinator;
        _layout = layout;
        _send = send;
        _pointer = pointer;
        _external = external;
    }

    internal void DrawNearbyContents(FoundationRunView view, Control parent)
    {
        string kind = InventoryReadback.ExternalTarget(header: view.Header).kind;
        int top = kind is "Stash" ? 132 : 87;
        JsonElement itemCount = view.Header.GetProperty(propertyName: "ItemCount");
        int itemsCount = itemCount.ValueKind == JsonValueKind.Number ? itemCount.GetInt32() : 0;
        const int Size = FoundationSession.ExternalItemsPageSize;
        int pages = itemsCount == 0 ? 1 : 1 + (itemsCount - 1) / Size;
        VBoxContainer rows = _layout.ScrollFlow(parent: parent, name: "NearbyStorage", at: new InventoryModelRect(
                x: InventoryPaneNearby.NearbyLeft + 16, y: top, width: 414, height: (pages > 1 ? 407 : 458) - top));
        if (kind is "Stash")
        {
            DrawPager(parent: parent, view: view);
            DrawStash(rows: rows, view: view);
            return;
        }

        if (pages > 1)
        {
            int page = view.Header.GetProperty(propertyName: "ItemPage").GetInt32();
            _owner.PaneNearby.DrawListPages(parent: parent, page: page, pages: pages, items: true,
                    change: number => RequestExternalItemsPage(token: view.Token, page: number));
        }

        ImmutableArray<InventoryModelItem> items = InventoryPaneStorage.Items(view: view);
        if (kind is "Npc" or "Corpse")
        {
            DrawNearbyGear(parent: rows, view: view, items: items);
        }

        foreach (InventoryModelItem item in items.Where(predicate: item => item.Location.Kind is "ground"))
        {
            DrawGroundItem(parent: rows, item: item, token: view.Token);
        }
        if (items.IsEmpty)
        {
            _layout.TextLine(parent: rows, text: kind is "Corpse" ? "Empty corpse"
                    : kind is "Pile" ? "Empty loot pile" : "No items equipped.");
        }
    }

    private const int PagerTop = 90;
    private const int PagerHeight = 40;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPaneSend _send;
    private readonly InventoryPanePointer _pointer;
    private readonly InventoryPaneExternal _external;

    private void RequestExternalItemsPage(long token, int page)
    {
        if (!_send.Pending.HasValue && token == _owner.External?.Token
                && _coordinator()?.RequestExternalItemsPage(token: token, page: page) == true)
        {
            _external.ClearExternalPreview();
        }
    }

    private void DrawPager(Control parent, FoundationRunView view)
    {
        _gateway.RequireThread();
        int page = view.Header.GetProperty(propertyName: "Page").GetInt32();
        int total = view.Header.GetProperty(propertyName: "PageCount").GetInt32();
        const int Left = InventoryPaneNearby.NearbyLeft + 16;
        Button previous = _layout.ButtonAt(parent: parent, name: "PreviousStashPage", text: "Previous",
                at: new InventoryModelRect(x: Left, y: PagerTop, width: 0, height: 0),
                action: () => Browse(text: InventoryPaneTarget.Count(value: page - 1), view: view));
        previous.Disabled = page <= 1 || _external.ExternalPending;
        var input = new LineEdit
        {
            Name = "StashPage",
            Text = InventoryPaneTarget.Count(value: page),
            PlaceholderText = "Page number",
            TooltipText = "Page number",
            Editable = !_external.ExternalPending,
            SelectAllOnFocus = true
        };
        input.AddThemeConstantOverride(name: "minimum_character_width", constant: 2);
        parent.AddChild(node: input);
        input.TextSubmitted += text => Browse(text: text, view: view);
        Label of = _layout.Caption(parent: parent, text: "of " + InventoryPaneTarget.Count(value: total),
                height: PagerHeight);
        Button go = _layout.ButtonAt(parent: parent, name: "GoToStashPage", text: "Go to page",
                at: new InventoryModelRect(x: Left, y: PagerTop, width: 0, height: 0),
                action: () => BrowseEntry(input: input, view: view));
        go.Disabled = _external.ExternalPending;
        Button next = _layout.ButtonAt(parent: parent, name: "NextStashPage", text: "Next",
                at: new InventoryModelRect(x: Left, y: PagerTop, width: 0, height: 0),
                action: () => Browse(text: InventoryPaneTarget.Count(value: page + 1), view: view));
        next.Disabled = page >= total || _external.ExternalPending;
        foreach (Button button in new[] { previous, go, next })
        {
            _layout.Compact(button: button);
        }

        _layout.Flow(left: Left, top: PagerTop, height: PagerHeight, controls: [previous, input, of, go]);
        _layout.Flow(left: Left + InventoryPaneNearby.NearbyWidth
                - Math.Max(val1: next.Size.X, val2: next.GetCombinedMinimumSize().X),
                top: PagerTop, height: PagerHeight, controls: [next]);
    }

    private void BrowseEntry(LineEdit input, FoundationRunView view)
    {
        _gateway.RequireThread();
        Browse(text: input.Text, view: view);
    }

    private void DrawStash(VBoxContainer rows, FoundationRunView view)
    {
        _owner.PaneStorage.AddBoard(parent: rows, grid: InventoryPaneStorage.Board(view: view, container: null,
                token: view.Token, ancestors: []), external: true, highlights: _external.Highlight?.cells ?? []);
        if (view.Rows.IsEmpty)
        {
            _layout.TextLine(parent: rows, text: "Empty stash page");
        }
    }

    private void DrawNearbyGear(VBoxContainer parent, FoundationRunView view, ImmutableArray<InventoryModelItem> items)
    {
        _gateway.RequireThread();
        (string kind, string id) target = InventoryReadback.ExternalTarget(header: view.Header);
        var gear = new Control { Name = "NearbyEquipment", CustomMinimumSize = new Vector2(x: 392, y: 252) };
        parent.AddChild(node: gear);
        string kind = target.kind is "Corpse" ? "corpse" : "equipment";
        for (int index = 0; index < FoundationInventoryInteraction.Slots.Length; index++)
        {
            string slot = FoundationInventoryInteraction.Slots[index];
            InventoryModelItem? item = items.FirstOrDefault(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.Location.Slot, y: slot));
            _owner.PaneStorage.DrawSlot(parent: gear, slot: slot, item: item, owner: target.id, kind: kind,
                    token: view.Token,
                    frame: new InventoryModelRect(x: index % 3 * 132, y: index / 3 * 64, width: 124, height: 60),
                    clip: parent.GetParent() as ScrollContainer);
        }

        foreach (InventoryModelItem item in items.Where(predicate: row => row.StorageWidth.HasValue
                && row.Location.Kind is "equipment" or "corpse"))
        {
            _owner.PaneStorage.AddStorage(parent: parent, item: item, external: true, token: view.Token);
        }
    }

    private void DrawGroundItem(VBoxContainer parent, InventoryModelItem item, long token)
    {
        _gateway.RequireThread();
        var row = new Button
        {
            Name = "NearbyItem_" + item.Id.ToString(provider: CultureInfo.InvariantCulture),
            Text = _owner.Art?.Name(item: item) ?? item.Definition,
            Size = new Vector2(x: 390, y: 53),
            CustomMinimumSize = new Vector2(x: 160, y: 53),
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            Alignment = HorizontalAlignment.Left,
        };
        parent.AddChild(node: row);
        _owner.Grid?.Decorate(button: row, item: item, equipment: true);
        row.GuiInput += input => _pointer.ItemInput(button: row, item: item, external: true, token: token,
                input: input);
    }

    private void Browse(string text, FoundationRunView view)
    {
        if (_send.Pending.HasValue || view.Token != _owner.External?.Token)
        {
            return;
        }

        int page = view.Header.GetProperty(propertyName: "Page").GetInt32();
        int total = view.Header.GetProperty(propertyName: "PageCount").GetInt32();
        if (InventoryRequests.PageRequest(text: text, current: page, total: total, token: view.Token) is { } command)
        {
            _external.ClearExternalPreview();
            _send.Send(command: command);
        }
        else
        {
            _external.NearbyFeedback(text: InventoryInputRules.Number(text: text, maximum: total) == page ? ""
                    : "Enter a whole page number from 1 to " + InventoryPaneTarget.Count(value: total) + ".");
        }
    }
}
