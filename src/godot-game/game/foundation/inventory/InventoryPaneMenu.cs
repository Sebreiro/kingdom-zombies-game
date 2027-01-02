using System.Globalization;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The item menu and the split dialog of the inventory workspace: the options raised for an item, the quantity field
/// of a split and the focus that returns to the opener when either closes.
/// </summary>
internal sealed class InventoryPaneMenu
{
    internal InventoryPaneMenu(FoundationInventoryWorkspace owner, MainThreadGateway gateway, Control root,
            FoundationInventoryInteraction model, InventoryPaneLayout layout, InventoryPanePopup popup,
            InventoryPaneSend send)
    {
        _owner = owner;
        _gateway = gateway;
        _root = root;
        _model = model;
        _layout = layout;
        _popup = popup;
        _send = send;
    }

    /// <summary>Gets the item the open menu or split dialog was raised for, or null while none is open.</summary>
    internal InventoryModelItem? Item => _menuItem;

    /// <summary>Gets or sets the control that takes the focus back when the menu or the split dialog closes.</summary>
    internal Control? Opener { get => _opener; set => _opener = value; }

    /// <summary>Gets whether the split dialog is open.</summary>
    internal bool Splitting => _amountField is not null;

    internal void ItemMenu(Button button, InventoryModelItem item, bool external)
    {
        _gateway.RequireThread();
        _owner.Grid?.HideFocusDetails();
        _owner.PanePointer.CancelPreview();
        RemovePopup();
        _opener = button;
        _menuItem = item;
        Rect2 source = button.GetGlobalRect();
        string name = _layout.Texts.Name(definition: item.Definition);
        VBoxContainer options = _popup.Popup(title: name, source: source);
        if (item.StorageWidth.HasValue)
        {
            _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.menu.open"), action: () =>
                    _owner.PaneBags.OpenBag(source: source, item: item, external: external));
        }

        if (!external && item.Food)
        {
            _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.menu.assign"),
                    action: () => AssignMenu(item: item, source: source));
            _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.menu.consume"),
                    action: () => Consume(item: item))
                    .TooltipText = _layout.Texts.Format(id: "inventory.menu.consume-one",
                            arguments: CampCopyArgument.Label(name: "name", value: name));
        }
        if (!external)
        {
            _layout.TextLine(parent: options, text: _layout.Texts.Format(id: "inventory.menu.quantity",
                    arguments: CampCopyArgument.Integer(name: "number", value: item.Quantity)));
            _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.menu.drop"),
                    action: () => MenuAction(command: InventoryRequests.Drop(item: item)));
        }

        _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.menu.close"), action: RemovePopup);
        _popup.FocusFirst(options: options);
    }

    /// <summary>Consumes one piece of an own food item and closes an open menu.</summary>
    internal void Consume(InventoryModelItem item)
    {
        _gateway.RequireThread();
        MenuAction(command: InventoryRequests.Consume(item: item));
    }

    internal void SplitMenu(InventoryModelItem item)
    {
        _gateway.RequireThread();
        RemovePopup();
        Vector2 pointer = _root.GetViewport().GetMousePosition();
        VBoxContainer options = _popup.Popup(title: _layout.Texts.Text(id: "inventory.split.title"),
                source: new Rect2(position: pointer, size: Vector2.Zero));
        _amountField = AmountField(quantity: item.Quantity);
        options.AddChild(node: _amountField);
        _amountText = AmountText();
        options.AddChild(node: _amountText);
        _amountField.TextChanged += value => UpdateSplit(text: value, total: item.Quantity);
        _amountField.TextSubmitted += value => ConfirmSplit(text: value, total: item.Quantity);
        _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.split.half"),
                action: () => Half(total: item.Quantity));
        _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.split.move"),
                action: () => ConfirmSplitField(total: item.Quantity));
        _popup.Option(parent: options, text: _layout.Texts.Text(id: "inventory.split.cancel"),
                action: _owner.PanePointer.CancelPreview);
        UpdateSplit(text: _amountField.Text, total: item.Quantity);
        _amountField.GrabFocus();
        _amountField.SelectAll();
    }

    /// <summary>
    /// Closes the open menu and gives the focus back to its item. Without an open menu the focus stays where it is: the
    /// opener can be an item that the player left long ago.
    /// </summary>
    internal void RemovePopup()
    {
        _gateway.RequireThread();
        Control? previous = _popup.Menu is null ? null : _opener;
        _layout.Retire(node: _popup.Menu);
        _popup.Menu = null;
        _amountField = null;
        _amountText = null;
        _menuItem = null;
        if (previous is not null && GodotObject.IsInstanceValid(instance: previous)
                && previous.IsVisibleInTree())
        {
            previous.GrabFocus();
        }
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPanePopup _popup;
    private readonly InventoryPaneSend _send;
    private InventoryModelItem? _menuItem;
    private LineEdit? _amountField;
    private Label? _amountText;
    private Control? _opener;

    private void AssignMenu(InventoryModelItem item, Rect2 source)
    {
        _gateway.RequireThread();
        RemovePopup();
        _menuItem = item;
        VBoxContainer options = _popup.Popup(title: _layout.Texts.Text(id: "inventory.menu.assign"), source: source);
        for (int index = 1; index <= 4; index++)
        {
            int slot = index;
            _popup.Option(parent: options, text: _layout.Texts.Format(id: "inventory.quick.slot",
                    arguments: CampCopyArgument.Integer(name: "number", value: slot)),
                    action: () => MenuAction(command: InventoryRequests.Assign(item: item, slot: slot)));
        }

        _popup.FocusFirst(options: options);
    }

    private void MenuAction(InventoryModelCommand command)
    {
        _gateway.RequireThread();
        RemovePopup();
        _send.Send(command: command);
    }

    private void Half(int total)
    {
        _gateway.RequireThread();
        if (_amountField is not null)
        {
            _amountField.Text = (total / 2).ToString(provider: CultureInfo.InvariantCulture);
            UpdateSplit(text: _amountField.Text, total: total);
        }
    }

    private void ConfirmSplitField(int total)
    {
        _gateway.RequireThread();
        ConfirmSplit(text: _amountField?.Text ?? "", total: total);
    }

    private void UpdateSplit(string text, int total)
    {
        _gateway.RequireThread();
        if (_amountText is not null)
        {
            _amountText.Text = InventoryInputRules.Number(text: text, maximum: total - 1) is { } amount
                    ? _layout.Texts.Format(id: "inventory.split.preview", arguments: [CampCopyArgument.Integer(
                            name: "number", value: amount), CampCopyArgument.Integer(name: "rest",
                                    value: total - amount)])
                    : _layout.Texts.Format(id: "inventory.split.invalid",
                            arguments: CampCopyArgument.Integer(name: "total", value: total - 1));
        }
    }

    private void ConfirmSplit(string text, int total)
    {
        _gateway.RequireThread();
        if (_model.Amount(text: text))
        {
            RemovePopup();
            _owner.PanePointer.PaintPreview(point: _owner.PanePointer.Here());
        }
        else
        {
            UpdateSplit(text: text, total: total);
        }
    }

    private LineEdit AmountField(int quantity)
    {
        _gateway.RequireThread();
        return new LineEdit
        {
            Name = "QuantityToMove",
            PlaceholderText = _layout.Texts.Text(id: "inventory.split.field"),
            CustomMinimumSize = new Vector2(x: 0, y: 36),
            Text = (quantity / 2).ToString(provider: CultureInfo.InvariantCulture),
        };
    }

    private Label AmountText()
    {
        _gateway.RequireThread();
        return new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    }
}
