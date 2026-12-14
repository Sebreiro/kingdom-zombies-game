using System;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The item menu and the notice of the inventory workspace: the option list that opens beside an item, kept inside the
/// workspace bounds, and the one label the workspace raises for two seconds.
/// </summary>
internal sealed class InventoryPanePopup
{
    internal InventoryPanePopup(FoundationInventoryWorkspace owner, MainThreadGateway gateway, Control root,
            FoundationInventoryInteraction model, InventoryPaneLayout layout)
    {
        _owner = owner;
        _gateway = gateway;
        _root = root;
        _model = model;
        _layout = layout;
    }

    /// <summary>Gets or sets the open item menu, or null while none is open.</summary>
    internal Control? Menu { get; set; }

    internal Button Option(VBoxContainer parent, string text, Action action)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Text = text,
            TooltipText = text,
            CustomMinimumSize = new Vector2(x: 0, y: 36)
        };
        parent.AddChild(node: button);
        button.Pressed += action;
        return button;
    }

    internal VBoxContainer Popup(string title, Rect2 source)
    {
        _gateway.RequireThread();
        Control parent = _owner.Layer ?? throw new InvalidOperationException(message: "INVENTORY_LAYER");
        InventoryModelRect bounds = _model.Limit ?? _layout.Bounds();
        int left = Math.Clamp(value: (int)source.End.X + 6, min: bounds.X,
                max: Math.Max(val1: bounds.X, val2: bounds.X + bounds.Width - 278));
        int top = Math.Clamp(value: (int)source.Position.Y, min: bounds.Y,
                max: Math.Max(val1: bounds.Y, val2: bounds.Y + bounds.Height - 290));
        Menu = _layout.Surface(parent: parent, name: "ItemMenu", frame: new InventoryModelRect(x: left, y: top,
                width: 272, height: 280), opacity: 1);
        Menu.ZIndex = 20;
        var rows = new VBoxContainer
        {
            Name = "Options",
            Position = new Vector2(x: 12, y: 10),
            Size = new Vector2(x: 248, y: 260)
        };
        Menu.AddChild(node: rows);
        _layout.TextLine(parent: rows, text: title);
        return rows;
    }

    internal void FocusFirst(VBoxContainer options)
    {
        _gateway.RequireThread();
        options.GetChildren().OfType<Button>().FirstOrDefault()?.GrabFocus();
    }

    internal void ShowNotice(string text)
    {
        _gateway.RequireThread();
        RemoveNotice();
        _notice = _layout.LabelAt(parent: _root, text: text,
                at: new InventoryModelRect(x: 24, y: 76, width: 580, height: 36));
        _notice.ZIndex = 52;
        _noticeUntil = Time.GetTicksMsec() + 2000;
    }

    internal void UpdateNotice()
    {
        _gateway.RequireThread();
        if (_notice is not null && Time.GetTicksMsec() >= _noticeUntil)
        {
            RemoveNotice();
        }
    }

    internal void RemoveNotice()
    {
        _layout.Retire(node: _notice);
        _notice = null;
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneLayout _layout;
    private Label? _notice;
    private ulong _noticeUntil;
}
