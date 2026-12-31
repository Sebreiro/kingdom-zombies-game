using System;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The nearby selector of the inventory workspace: the heading and the target button of the nearby pane, the list of
/// nearby targets to choose from with its pages, and the request of another page of targets.
/// </summary>
internal sealed class InventoryPaneNearby
{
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

        bool stash = !ShowingTargetList() && _owner.ExternalKind is "Stash";
        _external.NearbyMessage = _layout.Message(parent: _owner.Content, text: _external.NearbyStatus(),
                at: _owner.PaneScreen.Frames.NearbyFeedback(stash: stash));
        _external.NearbyMessage.Name = "NearbyFeedback";
    }

    internal void DrawListPages(Control parent, int page, int pages, bool items, Action<int> change)
    {
        _gateway.RequireThread();
        InventoryModelRect row = _owner.PaneScreen.Frames.Pager(stash: false);
        InventoryModelRect start = row with { Width = 0, Height = 0 };
        string suffix = items ? "NearbyItemsPage" : "NearbyPage";
        Button back = _layout.ButtonAt(parent: parent, name: "Previous" + suffix,
                text: _layout.Texts.Text(id: "inventory.page.previous"), at: start,
                action: () => change(obj: page - 1));
        back.Disabled = page <= 1;
        Label count = _layout.Caption(parent: parent,
                text: _layout.Texts.Format(id: "inventory.page.of", arguments: [CampCopyArgument.Integer(name: "number",
                        value: page), CampCopyArgument.Integer(name: "total", value: pages)]), height: row.Height);
        count.Name = suffix + "Count";
        Button next = _layout.ButtonAt(parent: parent, name: "Next" + suffix,
                text: _layout.Texts.Text(id: "inventory.page.next"), at: start,
                action: () => change(obj: page + 1));
        next.Disabled = page >= pages;
        RowLimit.Share(controls: [back, count, next], room: row.Width, gateway: _gateway);
        _layout.Flow(left: row.X, top: row.Y, height: row.Height, controls: [back, count]);
        _layout.Flow(left: row.X + row.Width - Math.Max(val1: next.Size.X, val2: next.GetCombinedMinimumSize().X),
                top: row.Y, height: row.Height, controls: [next]);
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

    /// <summary>The widest tape of the target button. A longer target name is cut.</summary>
    private const float TargetLimit = 300;
    /// <summary>The height of a row in the target list.</summary>
    private const int ChoiceHeight = 44;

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
        if (ShowingTargetList())
        {
            DrawNearbyChoices(parent: parent, targets: _external.Offered);
            return;
        }

        InventoryModelRect heading = InventoryScreenFrames.Heading(panel: _owner.PaneScreen.Frames.Nearby);
        string note = !_owner.CampMode ? _layout.Texts.Text(id: "inventory.nearby.title")
                : _owner.ExternalKind is "Stash" ? _layout.Texts.Text(id: "inventory.nearby.shared") : "";
        float limit = note.Length == 0 ? heading.X + heading.Width
                : _owner.PaneScreen.Note(parent: parent, row: heading, name: "NearbyNote", text: note);
        if (_external.Selected is { } target && _owner.External is not null)
        {
            string label = _owner.PaneTarget.TargetLabel(target: target);
            Button current = DrawTarget(parent: parent, label: label, heading: heading,
                    limit: Math.Min(val1: limit - heading.X, val2: TargetLimit));
            current.Disabled = _external.OfferedCount <= 1 || _external.ExternalPending;
            current.TooltipText = current.Disabled ? label : _layout.Texts.Format(id: "inventory.nearby.change",
                    arguments: CampCopyArgument.Label(name: "name", value: label));
            _external.NearbyFocus = current;
            return;
        }

        string empty = _owner.Own is null ? "inventory.nearby.opening" : _external.OfferedCount == 0
                ? "inventory.nearby.none" : "inventory.opening";
        _layout.Message(parent: parent, text: _layout.Texts.Text(id: empty),
                at: _owner.PaneScreen.Frames.NearbyArea(stash: false) with { Height = 62 }).Name = "NearbyEmpty";
    }

    /// <summary>
    /// Draws the selected target as the tape heading of the pane. A button cannot draw its text in capitals by itself,
    /// so the text is capital here and the normal wording is the accessible name.
    /// </summary>
    private Button DrawTarget(Control parent, string label, InventoryModelRect heading, float limit)
    {
        _gateway.RequireThread();
        Button target = _layout.ButtonAt(parent: parent, name: "NearbyTarget", text: label.ToUpperInvariant(),
                at: heading with { Width = 0 }, action: ToggleTargetList);
        target.AccessibilityName = label;
        _owner.PaneScreen.TapeButton(button: target, opensList: true);
        float width = target.GetCombinedMinimumSize().X;
        if (width > limit)
        {
            width = limit;
            target.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }

        target.Size = new Vector2(x: width, y: heading.Height);
        return target;
    }

    private void DrawNearbyChoices(Control parent, ImmutableArray<(string kind, string id)> targets)
    {
        _gateway.RequireThread();
        InventoryScreenFrames frames = _owner.PaneScreen.Frames;
        InventoryModelRect heading = InventoryScreenFrames.Heading(panel: frames.Nearby);
        _owner.PaneScreen.Tape(parent: parent, name: "NearbyTitle",
                text: _layout.Texts.Text(id: "inventory.nearby.choose"), left: heading.X, top: heading.Y,
                limit: heading.X + heading.Width);
        int pages = _external.NearbyPages;
        int page = _external.NearbyPage;
        VBoxContainer rows = _owner.PaneScroll.Add(parent: parent, name: "NearbyChoices",
                at: frames.NearbyArea(stash: false), view: InventoryPaneTarget.Count(value: page));
        if (pages > 1)
        {
            DrawListPages(parent: parent, page: page, pages: pages, items: false, change: RequestNearbyPage);
        }

        for (int index = 0; index < targets.Length; index++)
        {
            (string kind, string id) target = targets[index];
            string label = _owner.PaneTarget.TargetLabel(target: target);
            Button choice = _popup.Option(parent: rows, text: label,
                    action: () => _external.SelectNearby(target: target));
            choice.TooltipText = label;
            choice.Name = InventoryPaneTarget.TargetControl(target: target);
            choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            choice.CustomMinimumSize = new Vector2(x: 0, y: ChoiceHeight);
            if (index == 0 || target == _external.Selected)
            {
                _external.NearbyFocus = choice;
            }
            if (target == _external.Selected)
            {
                choice.ThemeTypeVariation = "SelectedButton";
                choice.ToggleMode = true;
                choice.SetPressedNoSignal(pressed: true);
            }
        }
    }

    private void RequestNearbyPage(int page)
    {
        _ = _coordinator()?.RequestNearbyPage(page: page);
    }

    private bool ShowingTargetList()
    {
        return !_external.ExternalPending && !_external.Selecting.HasValue && !_external.Offered.IsEmpty
                && (_external.ShowNearbyChoices || _owner.External is null);
    }

    private void ToggleTargetList()
    {
        _external.ShowNearbyChoices = !_external.ShowNearbyChoices;
        _owner.Dirty = true;
    }
}
