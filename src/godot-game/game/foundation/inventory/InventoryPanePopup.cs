using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The item menu and the notice of the inventory workspace: the option list that opens beside an item, kept inside the
/// panel area, and the one label the workspace raises for two seconds.
/// </summary>
internal sealed class InventoryPanePopup
{
    internal InventoryPanePopup(FoundationInventoryWorkspace owner, MainThreadGateway gateway, Control root,
            InventoryPaneLayout layout)
    {
        _owner = owner;
        _gateway = gateway;
        _root = root;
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
            CustomMinimumSize = new Vector2(x: 0, y: 36),
            Alignment = HorizontalAlignment.Left,
        };
        parent.AddChild(node: button);
        button.Pressed += action;
        return button;
    }

    /// <summary>
    /// Opens the menu beside <paramref name="source"/>, on its left side when there is no room on the right, with its
    /// title on tape. The title is the first row above the options that the caller adds.
    /// </summary>
    internal VBoxContainer Popup(string title, Rect2 source)
    {
        _gateway.RequireThread();
        Control parent = _owner.Layer ?? throw new InvalidOperationException(message: "INVENTORY_LAYER");
        InventoryModelRect bounds = _owner.PaneScreen.Frames.WindowLimit;
        int right = (int)source.End.X + MenuGap;
        int left = Math.Clamp(value: right + MenuWidth <= bounds.X + bounds.Width ? right
                : (int)source.Position.X - MenuGap - MenuWidth, min: bounds.X,
                max: Math.Max(val1: bounds.X, val2: bounds.X + bounds.Width - MenuWidth));
        int top = Math.Clamp(value: (int)source.Position.Y, min: bounds.Y,
                max: Math.Max(val1: bounds.Y, val2: bounds.Y + bounds.Height - MenuHeight));
        Menu = _layout.Surface(parent: parent, name: "ItemMenu", frame: new InventoryModelRect(x: left, y: top,
                width: MenuWidth, height: MenuHeight), opacity: 1);
        Menu.ZIndex = InventoryLayers.ItemMenu;
        var rows = new VBoxContainer
        {
            Name = "Options",
            Position = new Vector2(x: 12, y: 10),
            Size = new Vector2(x: OptionWidth, y: 260)
        };
        Menu.AddChild(node: rows);
        var decor = new StyleDecor(painter: new StylePainter(gateway: _gateway, theme: _owner.Art?.Theme),
                gateway: _gateway);
        Label heading = decor.AddTape(parent: rows, text: title, left: 0, top: 0, limit: OptionWidth);
        heading.CustomMinimumSize = heading.Size;
        heading.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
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
        StyleDecor.Notice(gateway: _gateway, label: _notice, theme: _owner.Art?.Theme);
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

    private const int MenuWidth = 272;
    private const int MenuHeight = 280;
    /// <summary>The width of the title and the options, 12 px inside the menu on both sides.</summary>
    private const int OptionWidth = 248;
    /// <summary>The distance between the menu and the item it belongs to.</summary>
    private const int MenuGap = 6;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly InventoryPaneLayout _layout;
    private Label? _notice;
    private ulong _noticeUntil;
}
