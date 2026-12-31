using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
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
        JsonElement itemCount = view.Header.GetProperty(propertyName: "ItemCount");
        int itemsCount = itemCount.ValueKind == JsonValueKind.Number ? itemCount.GetInt32() : 0;
        const int Size = FoundationSession.ExternalItemsPageSize;
        int pages = itemsCount == 0 ? 1 : 1 + (itemsCount - 1) / Size;
        VBoxContainer rows = _owner.PaneScroll.Add(parent: parent, name: "NearbyStorage",
                at: _owner.PaneScreen.Frames.NearbyArea(stash: kind is "Stash"), view: ShownPage(view: view));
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
            _layout.TextLine(parent: rows, text: _layout.Texts.Text(id: kind is "Corpse" ? "inventory.corpse.none"
                    : kind is "Pile" ? "inventory.pile.none" : "inventory.equipment.none"));
        }
    }

    /// <summary>The slots of a nearby survivor or corpse: three in a row, also beside a scroll bar.</summary>
    private const int SlotWidth = 138;
    private const int SlotHeight = 64;
    private const int SlotGap = 6;
    private const int RowWidth = 424;
    private const int RowHeight = 52;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPaneSend _send;
    private readonly InventoryPanePointer _pointer;
    private readonly InventoryPaneExternal _external;

    /// <summary>
    /// Names the shown page of an external inventory. The token changes with every opening and every target.
    /// </summary>
    private static string ShownPage(FoundationRunView view)
    {
        return string.Join(separator: '/', view.Token.ToString(provider: CultureInfo.InvariantCulture),
                view.Header.GetProperty(propertyName: "Page").GetRawText(),
                view.Header.GetProperty(propertyName: "ItemPage").GetRawText());
    }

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
        InventoryModelRect row = _owner.PaneScreen.Frames.Pager(stash: true);
        InventoryModelRect start = row with { Width = 0, Height = 0 };
        Button previous = _layout.ButtonAt(parent: parent, name: "PreviousStashPage",
                text: _layout.Texts.Text(id: "inventory.page.previous"), at: start,
                action: () => Browse(text: InventoryPaneTarget.Count(value: page - 1), view: view));
        previous.Disabled = page <= 1 || _external.ExternalPending;
        var input = new LineEdit
        {
            Name = "StashPage",
            Text = InventoryPaneTarget.Count(value: page),
            PlaceholderText = _layout.Texts.Text(id: "inventory.page.number"),
            TooltipText = _layout.Texts.Text(id: "inventory.page.number"),
            Editable = !_external.ExternalPending,
            SelectAllOnFocus = true
        };
        input.AddThemeConstantOverride(name: "minimum_character_width", constant: 2);
        parent.AddChild(node: input);
        input.TextSubmitted += text => Browse(text: text, view: view);
        Label of = _layout.Caption(parent: parent, text: _layout.Texts.Format(id: "inventory.page.total",
                arguments: CampCopyArgument.Integer(name: "total", value: total)), height: row.Height);
        of.Name = "StashPageCount";
        Button go = _layout.ButtonAt(parent: parent, name: "GoToStashPage",
                text: _layout.Texts.Text(id: "inventory.page.go"), at: start,
                action: () => BrowseEntry(input: input, view: view));
        go.Disabled = _external.ExternalPending;
        Button next = _layout.ButtonAt(parent: parent, name: "NextStashPage",
                text: _layout.Texts.Text(id: "inventory.page.next"), at: start,
                action: () => Browse(text: InventoryPaneTarget.Count(value: page + 1), view: view));
        next.Disabled = page >= total || _external.ExternalPending;
        foreach (Button button in new[] { previous, go, next })
        {
            _layout.Compact(button: button);
        }

        RowLimit.Share(controls: [previous, input, of, go, next], room: row.Width, gateway: _gateway);
        _layout.Flow(left: row.X, top: row.Y, height: row.Height, controls: [previous, input, of, go]);
        _layout.Flow(left: row.X + row.Width
                - Math.Max(val1: next.Size.X, val2: next.GetCombinedMinimumSize().X),
                top: row.Y, height: row.Height, controls: [next]);
    }

    private void BrowseEntry(LineEdit input, FoundationRunView view)
    {
        _gateway.RequireThread();
        Browse(text: input.Text, view: view);
    }

    private void DrawStash(VBoxContainer rows, FoundationRunView view)
    {
        _gateway.RequireThread();
        Control? board = _owner.PaneStorage.AddBoard(parent: rows, grid: InventoryPaneStorage.Board(view: view,
                container: null, token: view.Token, ancestors: []), external: true,
                clip: rows.GetParent() as ScrollContainer, highlights: _external.Highlight?.cells ?? []);
        if (board is not null && view.Rows.IsEmpty)
        {
            AddEmptyPage(board: board);
        }
    }

    /// <summary>
    /// Says in the middle of an empty stash grid that the page is empty. The text takes no mouse input, so an item can
    /// still be dropped on the cells below it.
    /// </summary>
    private void AddEmptyPage(Control board)
    {
        _gateway.RequireThread();
        Label empty = _layout.Caption(parent: board, text: _layout.Texts.Text(id: "inventory.page.empty"), height: 0);
        empty.Name = "EmptyStashPage";
        empty.ThemeTypeVariation = "QuietLabel";
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        empty.FocusMode = Control.FocusModeEnum.None;
        empty.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
    }

    private void DrawNearbyGear(VBoxContainer parent, FoundationRunView view, ImmutableArray<InventoryModelItem> items)
    {
        _gateway.RequireThread();
        (string kind, string id) target = InventoryReadback.ExternalTarget(header: view.Header);
        const int Columns = 3;
        const int Across = SlotWidth + SlotGap;
        const int Down = SlotHeight + SlotGap;
        int lines = (FoundationInventoryInteraction.Slots.Length + Columns - 1) / Columns;
        var gear = new Control
        {
            Name = "NearbyEquipment",
            CustomMinimumSize = new Vector2(x: (Columns * Across) - SlotGap, y: (lines * Down) - SlotGap),
        };
        parent.AddChild(node: gear);
        string kind = target.kind is "Corpse" ? "corpse" : "equipment";
        for (int index = 0; index < FoundationInventoryInteraction.Slots.Length; index++)
        {
            string slot = FoundationInventoryInteraction.Slots[index];
            InventoryModelItem? item = items.FirstOrDefault(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.Location.Slot, y: slot));
            _owner.PaneStorage.DrawSlot(parent: gear, slot: slot, item: item, owner: target.id, kind: kind,
                    token: view.Token,
                    frame: new InventoryModelRect(x: index % Columns * Across, y: index / Columns * Down,
                            width: SlotWidth, height: SlotHeight),
                    clip: parent.GetParent() as ScrollContainer);
        }

        _owner.PaneStorage.AddStorages(parent: parent, storages: [.. items.Where(predicate: row =>
                row.StorageWidth.HasValue && row.Location.Kind is "equipment" or "corpse")], external: true,
                token: view.Token);
    }

    private void DrawGroundItem(VBoxContainer parent, InventoryModelItem item, long token)
    {
        _gateway.RequireThread();
        var row = new InventoryPaneItemButton
        {
            Name = "NearbyItem_" + item.Id.ToString(provider: CultureInfo.InvariantCulture),
            Text = _layout.Texts.Name(definition: item.Definition),
            Size = new Vector2(x: RowWidth, y: RowHeight),
            CustomMinimumSize = new Vector2(x: RowWidth, y: RowHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            Alignment = HorizontalAlignment.Left,
        };
        parent.AddChild(node: row);
        _owner.Grid?.FillRow(button: row, item: item);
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
                    : _layout.Texts.Format(id: "inventory.page.invalid",
                            arguments: CampCopyArgument.Integer(name: "total", value: total)));
        }
    }
}
