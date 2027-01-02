using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The requests of the inventory workspace and their feedback: the one pending request, its receipt, the messages the
/// workspace shows for it and the check that an item is still current.
/// </summary>
internal sealed class InventoryPaneSend
{
    internal InventoryPaneSend(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator)
    {
        _owner = owner;
        _gateway = gateway;
        _coordinator = coordinator;
    }

    /// <summary>Gets or sets the sequence of the request that awaits its receipt, or null while none does.</summary>
    internal long? Pending { get => _pending; set => _pending = value; }

    /// <summary>Gets or sets the text the workspace feedback label shows.</summary>
    internal string FeedbackText { get => _feedback; set => _feedback = value; }

    /// <summary>Gets or sets the workspace feedback label, or null while the workspace draws no panels.</summary>
    internal Label? MessageLabel { get => _message; set => _message = value; }

    internal bool Current(InventoryModelItem item, bool stamp = true)
    {
        bool owned = item.Location.Kind is "equipment" && StringComparer.Ordinal.Equals(
                x: item.Location.TargetId, y: _owner.OwnerId);
        FoundationRunView? view = item.Location.GridId is { } grid && item.Location.Kind is "container"
                ? _owner.PaneBags.WindowView(id: grid, external: false)
                        ?? _owner.PaneBags.WindowView(id: grid, external: true)
                : owned ? _owner.Own : _owner.External;
        return view?.Rows.Any(predicate: row => row.GetProperty(propertyName: "Id").GetInt64() == item.Id
                && (!stamp || StringComparer.Ordinal.Equals(
                        x: row.GetProperty(propertyName: "Stamp").GetString(), y: item.Stamp))) == true;
    }

    internal void Send(InventoryModelCommand command, bool nearby = false)
    {
        _gateway.RequireThread();
        if (_pending.HasValue || _coordinator()?.SubmitRunAction(kind: command.Kind, request: command.Request)
                is not { } receipt)
        {
            return;
        }

        nearby |= command.Kind is "select" or "browse";
        _owner.PaneExternal.Highlight = null;
        _owner.PaneExternal.Deposit = command.Kind is "quick"
                && command.Request.GetProperty(propertyName: "Deposit").GetBoolean()
                && _owner.PaneExternal.Selected is { } stash ? (receipt.sequence, stash) : null;
        _owner.PaneHold.End();
        _owner.Dirty = true;
        if (receipt.status is "Pending")
        {
            _pending = receipt.sequence;
            _owner.PaneExternal.ExternalPending = nearby;
            ReportAction(text: command.Kind switch
            {
                "select" => Texts.Text(id: "inventory.opening"),
                "browse" => Texts.Text(id: "inventory.send.browse"),
                "food" => Texts.Text(id: "inventory.send.food"),
                _ => Texts.Text(id: "inventory.send.move"),
            }, nearby: nearby);
        }
        else
        {
            CompleteAction(status: receipt.status, nearby: nearby);
        }
    }

    internal void UpdateFeedback()
    {
        _gateway.RequireThread();
        if (_pending is { } pending && _owner.Readback?.Feedback is { } feedback && feedback.sequence == pending)
        {
            _pending = null;
            CompleteAction(status: feedback.status, nearby: _owner.PaneExternal.ExternalPending);
            _owner.PaneExternal.ExternalPending = false;
            _owner.Dirty = true;
        }
    }

    internal void ReportAction(string text, bool nearby)
    {
        if (nearby)
        {
            _owner.PaneExternal.NearbyFeedback(text: text);
        }
        else
        {
            Feedback(text: text);
        }
    }

    /// <summary>Says why an action was refused. After an action that was done the message goes away.</summary>
    internal void ReportResult(string reason, bool nearby)
    {
        ReportAction(text: Texts.Blocked(reason: reason) ?? "", nearby: nearby);
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private long? _pending;
    private string _feedback = "";
    private Label? _message;

    private InventoryTexts Texts => _owner.PaneLayout.Texts;

    private void CompleteAction(string status, bool nearby)
    {
        if (nearby && status is not ("Ready" or "Accepted" or "Applied"))
        {
            _owner.PaneExternal.Selecting = null;
            _owner.PaneExternal.Deposit = null;
        }

        ReportResult(reason: status, nearby: nearby);
    }

    private void Feedback(string text)
    {
        _gateway.RequireThread();
        _feedback = text;
        if (_message is not null)
        {
            _message.Text = text;
        }
    }
}
