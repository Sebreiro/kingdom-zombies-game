using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Session;
using Model = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;

namespace KingdomZombies.Foundation.Inventory;

internal sealed partial class FoundationInventoryWorkspace
{
    internal string ExternalKind => External is { } view
            ? InventoryReadback.ExternalTarget(header: view.Header).kind : "";

    internal int ExternalPage => External is { } view && ExternalKind is "Stash"
            ? view.Header.GetProperty(propertyName: "Page").GetInt32() : 0;

    internal void UpdateTargetMarker(Node2D world)
    {
        PaneTarget.UpdateTargetMarker(world: world);
    }

    private const int NearbyLeft = 784;
    private const int NearbyWidth = 414;
    /// <summary>The nearby target button sits under Close inventory (y 4 to 44) and above the stash pager.</summary>
    private const int TargetTop = 46;
    private const int PagerTop = 90;
    private const int PagerHeight = 40;

    private void DrawExternal()
    {
        _gateway.RequireThread();
        PaneExternal.NearbyFocus = null;
        PaneExternal.NearbyMessage = null;
        if (_content is null || !_model.External)
        {
            return;
        }

        DrawNearbySelector(parent: _content);
        if (!ShowingTargetList() && External is { } view)
        {
            DrawNearbyContents(view: view, parent: _content);
        }

        PaneExternal.NearbyMessage = PaneLayout.LabelAt(parent: _content, text: PaneExternal.NearbyStatus(),
                at: new InventoryModelRect(x: NearbyLeft + 16, y: 460, width: 414, height: 49));
        PaneExternal.NearbyMessage.Name = "NearbyFeedback";
    }

    private void DrawNearbySelector(Control parent)
    {
        _gateway.RequireThread();
        if (!CampMode)
        {
            PaneLayout.LabelAt(parent: parent, text: "Nearby inventories",
                    at: new InventoryModelRect(x: NearbyLeft + 16, y: 4, width: 235, height: 36), heading: true);
        }

        if (ShowingTargetList())
        {
            DrawNearbyChoices(parent: parent, targets: PaneExternal.Nearby);
            return;
        }

        if (PaneExternal.Selected is { } target && External is not null)
        {
            Button current = PaneLayout.ButtonAt(parent: parent, name: "NearbyTarget",
                    text: InventoryPaneTarget.TargetLabel(target: target, distinguish: PaneExternal.NearbyCount > 1),
                    at: new InventoryModelRect(x: NearbyLeft + 16, y: TargetTop, width: NearbyWidth, height: 40),
                    action: ToggleTargetList);
            current.Modulate = new Color(r: 0.941f, g: 0.769f, b: 0.416f);
            current.Disabled = PaneExternal.NearbyCount <= 1 || PaneExternal.ExternalPending;
            current.TooltipText = current.Disabled ? current.Text : current.Text + ". Choose another inventory.";
            PaneExternal.NearbyFocus = current;
            return;
        }

        string empty = Own is null ? "Opening inventories…" : PaneExternal.NearbyCount == 0
                ? "No nearby inventories.\nMove closer to a reachable stash, survivor or loot."
                : "Opening inventory…";
        PaneLayout.LabelAt(parent: parent, text: empty, at: new InventoryModelRect(x: NearbyLeft + 16, y: 95,
                width: 414, height: 62));
    }

    private void DrawNearbyChoices(Control parent, ImmutableArray<(string kind, string id)> targets)
    {
        _gateway.RequireThread();
        PaneLayout.LabelAt(parent: parent, text: "Choose a nearby inventory", at: new InventoryModelRect(
                x: NearbyLeft + 16, y: CampMode ? TargetTop : 42, width: 414, height: 38));
        int pages = PaneExternal.NearbyPages;
        int page = PaneExternal.NearbyPage;
        VBoxContainer rows = PaneLayout.ScrollFlow(parent: parent, name: "NearbyChoices",
                at: new InventoryModelRect(x: NearbyLeft + 16, y: 85, width: 414, height: pages > 1 ? 322 : 370));
        if (pages > 1)
        {
            DrawListPages(parent: parent, page: page, pages: pages, items: false, change: RequestNearbyPage);
        }

        for (int index = 0; index < targets.Length; index++)
        {
            (string kind, string id) target = targets[index];
            bool duplicate = targets.Count(predicate: other =>
                    StringComparer.Ordinal.Equals(x: other.kind, y: target.kind)) > 1;
            Button choice = PanePopup.Option(parent: rows,
                    text: InventoryPaneTarget.TargetLabel(target: target, distinguish: duplicate),
                    action: () => PaneExternal.SelectNearby(target: target));
            choice.Name = InventoryPaneTarget.TargetControl(target: target);
            choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            if (index == 0 || target == PaneExternal.Selected)
            {
                PaneExternal.NearbyFocus = choice;
            }
            if (target == PaneExternal.Selected)
            {
                choice.Modulate = new Color(r: 0.941f, g: 0.769f, b: 0.416f);
            }
        }
    }

    private void DrawListPages(Control parent, int page, int pages, bool items, Action<int> change)
    {
        _gateway.RequireThread();
        const int Left = NearbyLeft + 16;
        string suffix = items ? "NearbyItemsPage" : "NearbyPage";
        Button back = PaneLayout.ButtonAt(parent: parent, name: "Previous" + suffix, text: "Previous",
                at: new InventoryModelRect(x: Left, y: 414, width: 95, height: 36),
                action: () => change(obj: page - 1));
        back.Disabled = page <= 1;
        Label count = PaneLayout.Caption(parent: parent,
                text: InventoryPaneTarget.Count(value: page) + " of " + InventoryPaneTarget.Count(value: pages),
                height: 36);
        Button next = PaneLayout.ButtonAt(parent: parent, name: "Next" + suffix, text: "Next",
                at: new InventoryModelRect(x: Left, y: 414, width: 95, height: 36),
                action: () => change(obj: page + 1));
        next.Disabled = page >= pages;
        PaneLayout.Flow(left: Left, top: 414, height: 36, controls: [back, count]);
        PaneLayout.Flow(
                left: Left + NearbyWidth - Math.Max(val1: next.Size.X, val2: next.GetCombinedMinimumSize().X),
                top: 414, height: 36, controls: [next]);
    }

    private void RequestNearbyPage(int page)
    {
        _ = _coordinator()?.RequestNearbyPage(page: page);
    }

    private bool ShowingTargetList()
    {
        return !PaneExternal.ExternalPending && !PaneExternal.Selecting.HasValue && !PaneExternal.Nearby.IsEmpty
                && (PaneExternal.ShowNearbyChoices || External is null);
    }

    private void ToggleTargetList()
    {
        PaneExternal.ShowNearbyChoices = !PaneExternal.ShowNearbyChoices;
        _dirty = true;
    }

    private bool LeaveTargetList()
    {
        if (!PaneExternal.ShowNearbyChoices || External is null)
        {
            return false;
        }

        ToggleTargetList();
        return true;
    }

    private void DrawNearbyContents(FoundationRunView view, Control parent)
    {
        string kind = InventoryReadback.ExternalTarget(header: view.Header).kind;
        int top = kind is "Stash" ? 132 : 87;
        JsonElement itemCount = view.Header.GetProperty(propertyName: "ItemCount");
        int itemsCount = itemCount.ValueKind == JsonValueKind.Number ? itemCount.GetInt32() : 0;
        const int Size = FoundationSession.ExternalItemsPageSize;
        int pages = itemsCount == 0 ? 1 : 1 + (itemsCount - 1) / Size;
        VBoxContainer rows = PaneLayout.ScrollFlow(parent: parent, name: "NearbyStorage", at: new InventoryModelRect(
                x: NearbyLeft + 16, y: top, width: 414, height: (pages > 1 ? 407 : 458) - top));
        if (kind is "Stash")
        {
            DrawPager(parent: parent, view: view);
            DrawStash(rows: rows, view: view);
            return;
        }

        if (pages > 1)
        {
            int page = view.Header.GetProperty(propertyName: "ItemPage").GetInt32();
            DrawListPages(parent: parent, page: page, pages: pages, items: true,
                    change: number => RequestExternalItemsPage(token: view.Token, page: number));
        }

        ImmutableArray<InventoryModelItem> items = Items(view: view);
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
            PaneLayout.TextLine(parent: rows, text: kind is "Corpse" ? "Empty corpse"
                    : kind is "Pile" ? "Empty loot pile" : "No items equipped.");
        }
    }

    private void RequestExternalItemsPage(long token, int page)
    {
        if (!PaneSend.Pending.HasValue && token == External?.Token
                && _coordinator()?.RequestExternalItemsPage(token: token, page: page) == true)
        {
            PaneExternal.ClearExternalPreview();
        }
    }

    private void DrawPager(Control parent, FoundationRunView view)
    {
        _gateway.RequireThread();
        int page = view.Header.GetProperty(propertyName: "Page").GetInt32();
        int total = view.Header.GetProperty(propertyName: "PageCount").GetInt32();
        const int Left = NearbyLeft + 16;
        Button previous = PaneLayout.ButtonAt(parent: parent, name: "PreviousStashPage", text: "Previous",
                at: new InventoryModelRect(x: Left, y: PagerTop, width: 0, height: 0),
                action: () => Browse(text: InventoryPaneTarget.Count(value: page - 1), view: view));
        previous.Disabled = page <= 1 || PaneExternal.ExternalPending;
        var input = new LineEdit
        {
            Name = "StashPage",
            Text = InventoryPaneTarget.Count(value: page),
            PlaceholderText = "Page number",
            TooltipText = "Page number",
            Editable = !PaneExternal.ExternalPending,
            SelectAllOnFocus = true
        };
        input.AddThemeConstantOverride(name: "minimum_character_width", constant: 2);
        parent.AddChild(node: input);
        input.TextSubmitted += text => Browse(text: text, view: view);
        Label of = PaneLayout.Caption(parent: parent, text: "of " + InventoryPaneTarget.Count(value: total),
                height: PagerHeight);
        Button go = PaneLayout.ButtonAt(parent: parent, name: "GoToStashPage", text: "Go to page",
                at: new InventoryModelRect(x: Left, y: PagerTop, width: 0, height: 0),
                action: () => BrowseEntry(input: input, view: view));
        go.Disabled = PaneExternal.ExternalPending;
        Button next = PaneLayout.ButtonAt(parent: parent, name: "NextStashPage", text: "Next",
                at: new InventoryModelRect(x: Left, y: PagerTop, width: 0, height: 0),
                action: () => Browse(text: InventoryPaneTarget.Count(value: page + 1), view: view));
        next.Disabled = page >= total || PaneExternal.ExternalPending;
        foreach (Button button in new[] { previous, go, next })
        {
            PaneLayout.Compact(button: button);
        }

        PaneLayout.Flow(left: Left, top: PagerTop, height: PagerHeight, controls: [previous, input, of, go]);
        PaneLayout.Flow(left: Left + NearbyWidth - Math.Max(val1: next.Size.X, val2: next.GetCombinedMinimumSize().X),
                top: PagerTop, height: PagerHeight, controls: [next]);
    }

    private void BrowseEntry(LineEdit input, FoundationRunView view)
    {
        _gateway.RequireThread();
        Browse(text: input.Text, view: view);
    }

    private void DrawStash(VBoxContainer rows, FoundationRunView view)
    {
        AddBoard(parent: rows, grid: Board(view: view, container: null, token: view.Token, ancestors: []),
                external: true, highlights: PaneExternal.Highlight?.cells ?? []);
        if (view.Rows.IsEmpty)
        {
            PaneLayout.TextLine(parent: rows, text: "Empty stash page");
        }
    }

    private void DrawNearbyGear(VBoxContainer parent, FoundationRunView view, ImmutableArray<InventoryModelItem> items)
    {
        _gateway.RequireThread();
        (string kind, string id) target = InventoryReadback.ExternalTarget(header: view.Header);
        var gear = new Control { Name = "NearbyEquipment", CustomMinimumSize = new Vector2(x: 392, y: 252) };
        parent.AddChild(node: gear);
        string kind = target.kind is "Corpse" ? "corpse" : "equipment";
        for (int index = 0; index < Model.Slots.Length; index++)
        {
            string slot = Model.Slots[index];
            InventoryModelItem? item = items.FirstOrDefault(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.Location.Slot, y: slot));
            DrawSlot(parent: gear, slot: slot, item: item, owner: target.id, kind: kind, token: view.Token,
                    frame: new InventoryModelRect(x: index % 3 * 132, y: index / 3 * 64, width: 124, height: 60),
                    clip: parent.GetParent() as ScrollContainer);
        }

        foreach (InventoryModelItem item in items.Where(predicate: row => row.StorageWidth.HasValue
                && row.Location.Kind is "equipment" or "corpse"))
        {
            AddStorage(parent: parent, item: item, external: true, token: view.Token);
        }
    }

    private void DrawGroundItem(VBoxContainer parent, InventoryModelItem item, long token)
    {
        _gateway.RequireThread();
        var row = new Button
        {
            Name = "NearbyItem_" + item.Id.ToString(provider: CultureInfo.InvariantCulture),
            Text = _art?.Name(item: item) ?? item.Definition,
            Size = new Vector2(x: 390, y: 53),
            CustomMinimumSize = new Vector2(x: 160, y: 53),
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            Alignment = HorizontalAlignment.Left,
        };
        parent.AddChild(node: row);
        _grid?.Decorate(button: row, item: item, equipment: true);
        row.GuiInput += input => PanePointer.ItemInput(button: row, item: item, external: true, token: token,
                input: input);
    }

    private void Browse(string text, FoundationRunView view)
    {
        if (PaneSend.Pending.HasValue || view.Token != External?.Token)
        {
            return;
        }

        int page = view.Header.GetProperty(propertyName: "Page").GetInt32();
        int total = view.Header.GetProperty(propertyName: "PageCount").GetInt32();
        if (InventoryRequests.PageRequest(text: text, current: page, total: total, token: view.Token) is { } command)
        {
            PaneExternal.ClearExternalPreview();
            PaneSend.Send(command: command);
        }
        else
        {
            PaneExternal.NearbyFeedback(text: InventoryInputRules.Number(text: text, maximum: total) == page ? ""
                    : "Enter a whole page number from 1 to " + InventoryPaneTarget.Count(value: total) + ".");
        }
    }
}
