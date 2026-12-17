using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The nearby selector of the inventory workspace: the heading and the target button of the nearby pane, the list of
/// nearby targets to choose from with its pages, and the request of another page of targets.
/// </summary>
internal sealed class InventoryPaneNearby
{
    internal const int NearbyLeft = 784;
    internal const int NearbyWidth = 414;

    internal InventoryPaneNearby(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            FoundationInventoryInteraction model, Func<FoundationCoordinator?> coordinator, InventoryPaneLayout layout,
            InventoryPanePopup popup, InventoryPaneExternal external)
    {
        _owner = owner;
        _gateway = gateway;
        _model = model;
        _coordinator = coordinator;
        _layout = layout;
        _popup = popup;
        _external = external;
    }

    internal void DrawExternal()
    {
        _gateway.RequireThread();
        _external.NearbyFocus = null;
        _external.NearbyMessage = null;
        if (_owner.Content is null || !_model.External)
        {
            return;
        }

        DrawNearbySelector(parent: _owner.Content);
        if (!ShowingTargetList() && _owner.External is { } view)
        {
            _owner.PaneStash.DrawNearbyContents(view: view, parent: _owner.Content);
        }

        _external.NearbyMessage = _layout.LabelAt(parent: _owner.Content, text: _external.NearbyStatus(),
                at: new InventoryModelRect(x: NearbyLeft + 16, y: 460, width: 414, height: 49));
        _external.NearbyMessage.Name = "NearbyFeedback";
    }

    internal void DrawListPages(Control parent, int page, int pages, bool items, Action<int> change)
    {
        _gateway.RequireThread();
        const int Left = NearbyLeft + 16;
        string suffix = items ? "NearbyItemsPage" : "NearbyPage";
        Button back = _layout.ButtonAt(parent: parent, name: "Previous" + suffix, text: "Previous",
                at: new InventoryModelRect(x: Left, y: 414, width: 95, height: 36),
                action: () => change(obj: page - 1));
        back.Disabled = page <= 1;
        Label count = _layout.Caption(parent: parent,
                text: InventoryPaneTarget.Count(value: page) + " of " + InventoryPaneTarget.Count(value: pages),
                height: 36);
        Button next = _layout.ButtonAt(parent: parent, name: "Next" + suffix, text: "Next",
                at: new InventoryModelRect(x: Left, y: 414, width: 95, height: 36),
                action: () => change(obj: page + 1));
        next.Disabled = page >= pages;
        _layout.Flow(left: Left, top: 414, height: 36, controls: [back, count]);
        _layout.Flow(
                left: Left + NearbyWidth - Math.Max(val1: next.Size.X, val2: next.GetCombinedMinimumSize().X),
                top: 414, height: 36, controls: [next]);
    }

    internal bool LeaveTargetList()
    {
        if (!_external.ShowNearbyChoices || _owner.External is null)
        {
            return false;
        }

        ToggleTargetList();
        return true;
    }

    /// <summary>The nearby target button sits under Close inventory (y 4 to 44) and above the stash pager.</summary>
    private const int TargetTop = 46;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryInteraction _model;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPanePopup _popup;
    private readonly InventoryPaneExternal _external;

    private void DrawNearbySelector(Control parent)
    {
        _gateway.RequireThread();
        if (!_owner.CampMode)
        {
            _layout.LabelAt(parent: parent, text: "Nearby inventories",
                    at: new InventoryModelRect(x: NearbyLeft + 16, y: 4, width: 235, height: 36), heading: true);
        }

        if (ShowingTargetList())
        {
            DrawNearbyChoices(parent: parent, targets: _external.Nearby);
            return;
        }

        if (_external.Selected is { } target && _owner.External is not null)
        {
            Button current = _layout.ButtonAt(parent: parent, name: "NearbyTarget",
                    text: InventoryPaneTarget.TargetLabel(target: target, distinguish: _external.NearbyCount > 1),
                    at: new InventoryModelRect(x: NearbyLeft + 16, y: TargetTop, width: NearbyWidth, height: 40),
                    action: ToggleTargetList);
            current.Modulate = new Color(r: 0.941f, g: 0.769f, b: 0.416f);
            current.Disabled = _external.NearbyCount <= 1 || _external.ExternalPending;
            current.TooltipText = current.Disabled ? current.Text : current.Text + ". Choose another inventory.";
            _external.NearbyFocus = current;
            return;
        }

        string empty = _owner.Own is null ? "Opening inventories…" : _external.NearbyCount == 0
                ? "No nearby inventories.\nMove closer to a reachable stash, survivor or loot."
                : "Opening inventory…";
        _layout.LabelAt(parent: parent, text: empty, at: new InventoryModelRect(x: NearbyLeft + 16, y: 95,
                width: 414, height: 62));
    }

    private void DrawNearbyChoices(Control parent, ImmutableArray<(string kind, string id)> targets)
    {
        _gateway.RequireThread();
        _layout.LabelAt(parent: parent, text: "Choose a nearby inventory", at: new InventoryModelRect(
                x: NearbyLeft + 16, y: _owner.CampMode ? TargetTop : 42, width: 414, height: 38));
        int pages = _external.NearbyPages;
        int page = _external.NearbyPage;
        VBoxContainer rows = _layout.ScrollFlow(parent: parent, name: "NearbyChoices",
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
            Button choice = _popup.Option(parent: rows,
                    text: InventoryPaneTarget.TargetLabel(target: target, distinguish: duplicate),
                    action: () => _external.SelectNearby(target: target));
            choice.Name = InventoryPaneTarget.TargetControl(target: target);
            choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            if (index == 0 || target == _external.Selected)
            {
                _external.NearbyFocus = choice;
            }
            if (target == _external.Selected)
            {
                choice.Modulate = new Color(r: 0.941f, g: 0.769f, b: 0.416f);
            }
        }
    }

    private void RequestNearbyPage(int page)
    {
        _ = _coordinator()?.RequestNearbyPage(page: page);
    }

    private bool ShowingTargetList()
    {
        return !_external.ExternalPending && !_external.Selecting.HasValue && !_external.Nearby.IsEmpty
                && (_external.ShowNearbyChoices || _owner.External is null);
    }

    private void ToggleTargetList()
    {
        _external.ShowNearbyChoices = !_external.ShowNearbyChoices;
        _owner.Dirty = true;
    }
}
