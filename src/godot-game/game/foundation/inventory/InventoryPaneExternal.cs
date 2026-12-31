using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The external session of the inventory workspace: the nearby target that is open or being selected, the deposit that
/// waits for its highlight, the request that is pending and the feedback shown in the nearby pane.
/// </summary>
internal sealed class InventoryPaneExternal
{
    internal InventoryPaneExternal(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            FoundationInventoryInteraction model, Func<FoundationCoordinator?> coordinator)
    {
        _owner = owner;
        _gateway = gateway;
        _model = model;
        _coordinator = coordinator;
    }

    /// <summary>Gets or sets the nearby target whose inventory is open, or null while none is.</summary>
    internal (string kind, string id)? Selected { get => _selected; set => _selected = value; }

    /// <summary>Gets or sets the nearby target a select request was sent for, or null while none was.</summary>
    internal (string kind, string id)? Selecting { get => _selecting; set => _selecting = value; }

    /// <summary>Gets or sets the sequence and target of the deposit that waits for its highlight, or null.</summary>
    internal (long sequence, (string kind, string id) target)? Deposit { get => _deposit; set => _deposit = value; }

    /// <summary>Gets or sets the stash cells and the further pages the last deposit highlights, or null.</summary>
    internal (ImmutableArray<(int x, int y)> cells, int more)? Highlight
    {
        get => _highlight;
        set => _highlight = value;
    }

    /// <summary>Gets or sets whether a select or browse request of the nearby pane awaits its receipt.</summary>
    internal bool ExternalPending { get => _externalPending; set => _externalPending = value; }

    /// <summary>Gets or sets the token of the external view the workspace last inspected, or 0 while none.</summary>
    internal long ExternalToken { get => _externalToken; set => _externalToken = value; }

    /// <summary>Gets or sets whether the nearby pane lists the nearby targets to choose from.</summary>
    internal bool ShowNearbyChoices { get => _showNearbyChoices; set => _showNearbyChoices = value; }

    /// <summary>Gets or sets the control of the nearby pane that takes the focus after a draw, or null.</summary>
    internal Button? NearbyFocus { get => _nearbyFocus; set => _nearbyFocus = value; }

    /// <summary>Gets or sets the feedback label of the nearby pane, or null while the pane is not drawn.</summary>
    internal Label? NearbyMessage { get => _nearbyMessage; set => _nearbyMessage = value; }

    internal ImmutableArray<(string kind, string id)> Nearby =>
            InventoryReadback.Nearby(rows: _owner.View(scope: "nearby")?.Rows ?? []);
    internal int NearbyCount => _owner.View(scope: "nearby")?.Header.GetProperty(propertyName: "Count").GetInt32() ?? 0;
    internal int NearbyPage => _owner.View(scope: "nearby")?.Header.GetProperty(propertyName: "Page").GetInt32() ?? 1;

    /// <summary>Gets the pages of the list to choose from. The list of the loot alone has one.</summary>
    internal int NearbyPages => _only.loot || NearbyCount == 0 ? 1
            : 1 + (NearbyCount - 1) / FoundationSession.NearbyPageSize;

    /// <summary>Gets the nearby targets to choose from in this window.</summary>
    internal ImmutableArray<(string kind, string id)> Offered => InventoryInputRules.Offered(loot: _only.loot,
            nearby: Nearby, people: _only.people);

    /// <summary>Gets whether the window was opened with loot in reach and none of it is there any more.</summary>
    internal bool LootGone => _only.loot && _model.External
            && _selected is null && _selecting is null && Offered.IsEmpty;

    /// <summary>Gets how many nearby targets there are to choose from in this window, on all pages.</summary>
    internal int OfferedCount => InventoryInputRules.Count(loot: _only.loot, people: _only.people, nearby: Nearby,
            total: NearbyCount);

    internal FoundationRunView? AuthorizedExternal()
    {
        FoundationRunView? view = _owner.View(scope: "external");
        if (!_model.External || view is null)
        {
            return null;
        }

        (string kind, string id) target = InventoryReadback.ExternalTarget(header: view.Header);
        long selected = _owner.View(scope: "nearby")?.Header.GetProperty(propertyName: "SelectedToken").GetInt64() ?? 0;
        return view.Token == selected && (_selecting is null || _selecting == target) ? view : null;
    }

    /// <summary>
    /// Opens the only nearby inventory, or lets the player choose. The own inventory offers only the loot in reach, and
    /// the row for people and items of the list of targets leaves out the stash, which belongs to the main building.
    /// </summary>
    internal void OpenNearby(bool loot, bool people)
    {
        _only = (loot, people);
        (string kind, string id)? held = _owner.External is { } view
                ? InventoryReadback.ExternalTarget(header: view.Header) : null;
        if (InventoryInputRules.Opening(offered: Offered, count: OfferedCount, held: held) is { } only)
        {
            SelectNearby(target: only);
        }
        else if (OfferedCount > 1)
        {
            _showNearbyChoices = true;
        }
    }

    internal void SelectNearby((string kind, string id) target)
    {
        if (!Nearby.Contains(item: target) || _owner.PaneSend.Pending.HasValue)
        {
            return;
        }

        _showNearbyChoices = false;
        _owner.Dirty = true;
        if (target == _selected)
        {
            return;
        }

        DepartExternal(keepOpen: true);
        _selecting = target;
        _owner.PaneSend.Send(command: InventoryRequests.SelectTarget(target: target));
    }

    internal void ClearExternalPreview()
    {
        if (_model.Drag is { External: true } || _owner.PanePointer.ExternalDestination
                || _owner.PanePointer.Press is { External: true })
        {
            _owner.PanePointer.CancelPreview();
        }
    }

    internal void DepartExternal(bool keepOpen)
    {
        ClearExternalPreview();
        if (_owner.PaneMenu.Item is { } item && !OwnItem(item: item))
        {
            _owner.PaneMenu.RemovePopup();
        }
        if (_owner.PaneBags.Moving is { } moving && _model.Windows.Any(predicate: window =>
                window.Item.Id == moving.id && window.External))
        {
            _owner.PaneBags.Moving = null;
        }

        _model.AccessLost(keepExternal: keepOpen);
        _highlight = null;
        _owner.PaneTarget.RemoveTargetMarker();
        _owner.Dirty = true;
    }

    /// <summary>
    /// Closes the nearby inventory with the window. The host keeps the page of the nearby list, so the next window
    /// begins with the first one again.
    /// </summary>
    internal void CloseExternal()
    {
        if (NearbyPage > 1)
        {
            _ = _coordinator()?.RequestNearbyPage(page: 1);
        }

        if (_owner.External is { } view)
        {
            _ = _coordinator()?.SubmitRunAction(kind: "close", request: JsonSerializer.SerializeToElement(
                    value: new { view.Token }));
        }

        ResetExternal();
    }

    internal void ResetExternal()
    {
        _owner.PaneTarget.RemoveTargetMarker();
        _selected = null;
        _selecting = null;
        _externalToken = 0;
        _externalFeedback = "";
        _nearbyMessage = null;
        _nearbyFocus = null;
        _deposit = null;
        _highlight = null;
        _externalPending = false;
        _only = default;
        _owner.PanePointer.ExternalDestination = false;
        _showNearbyChoices = false;
    }

    internal void NearbyFeedback(string text)
    {
        _gateway.RequireThread();
        _externalFeedback = text;
        if (_nearbyMessage is not null)
        {
            _nearbyMessage.Text = NearbyStatus();
        }
    }

    internal string NearbyStatus()
    {
        return _highlight?.more is > 0 and { } count && _externalFeedback.Length == 0
                ? _owner.PaneLayout.Texts.Format(id: "inventory.nearby.more",
                        arguments: CampCopyArgument.Integer(name: "count", value: count)) : _externalFeedback;
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryInteraction _model;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private (string kind, string id)? _selected;
    private (string kind, string id)? _selecting;
    private long _externalToken;
    private (long sequence, (string kind, string id) target)? _deposit;
    private (ImmutableArray<(int x, int y)> cells, int more)? _highlight;
    private bool _externalPending;
    private bool _showNearbyChoices;

    /// <summary>
    /// Whether the window was opened as the own inventory, so that it offers only loot, or for people and items, so
    /// that it offers no stash.
    /// </summary>
    private (bool loot, bool people) _only;
    private string _externalFeedback = "";
    private Label? _nearbyMessage;
    private Button? _nearbyFocus;

    private bool OwnItem(InventoryModelItem item)
    {
        return item.Location.Kind is "equipment" && StringComparer.Ordinal.Equals(
                x: item.Location.TargetId, y: _owner.OwnerId) || item.Location.Kind is "container"
                        && item.Location.GridId is { } id
                        && _owner.PaneBags.WindowView(id: id, external: false) is not null;
    }
}
