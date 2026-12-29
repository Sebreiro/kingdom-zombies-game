using System;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// One tile of the workshop bench: a slot of the queue or a product (a button), or a cell of the shelf (a panel). It
/// has a fixed size and keeps its controls; <see cref="Write"/> puts the picture and the texts of a view into them.
/// </summary>
internal sealed class CampBenchTile
{
    internal Control Root { get; }

    /// <summary>Makes a slot of the queue. Without a caption the picture takes the whole height.</summary>
    internal static CampBenchTile Slot(MainThreadGateway gateway, string name)
    {
        return new CampBenchTile(gateway: gateway, root: Press(name: name, size: _slotSize),
                picture: new Rect2(x: 2, y: 2, width: 42, height: 44), above: new Rect2(x: 2, y: 2, width: 42,
                        height: 28), caption: new Rect2(x: 0, y: 31, width: 46, height: 15), title: null)
        {
            Slots = true,
        };
    }

    /// <summary>Makes a product tile: the picture at the left, the name and the wood beside it.</summary>
    internal static CampBenchTile Product(MainThreadGateway gateway, string name)
    {
        var picture = new Rect2(x: 2, y: 2, width: 36, height: 44);
        return new CampBenchTile(gateway: gateway, root: Press(name: name, size: _productSize), picture: picture,
                above: picture, caption: new Rect2(x: 42, y: 32, width: 86, height: 15),
                title: new Rect2(x: 42, y: 1, width: 86, height: 31));
    }

    /// <summary>
    /// Makes a cell of the shelf. It is no button and no focus stop; it takes the mouse for its tooltip.
    /// </summary>
    internal static CampBenchTile Cell(MainThreadGateway gateway, string name)
    {
        var picture = new Rect2(x: 2, y: 2, width: 20, height: 28);
        var root = new Panel
        {
            Name = name,
            CustomMinimumSize = _cellSize,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        return new CampBenchTile(gateway: gateway, root: root, picture: picture, above: picture,
                caption: new Rect2(x: 23, y: 8, width: 29, height: 16), title: null);
    }

    /// <summary>
    /// Writes the view into the tile, in place. It gives true when the tile is a slot that held the focus and is empty
    /// now: an empty slot is no focus stop, so the caller hands the focus on.
    /// </summary>
    internal bool Write(CampBenchButton view, Func<string, Texture2D?> picture)
    {
        _gateway.RequireThread();
        if (!StringComparer.Ordinal.Equals(x: _product, y: view.Product))
        {
            _product = view.Product;
            _icon.Texture = view.Product is { } product ? picture(arg: product) : null;
        }

        Put(control: _icon, at: view.Caption.Length > 0 ? _above : _picture);
        _short.Text = _icon.Texture is null ? view.Short : "";
        _caption.Text = view.Caption;
        if (_title is { } title)
        {
            title.Text = view.Title ?? "";
            title.ThemeTypeVariation = view.Blocked ? "QuietLabel" : "";
        }

        _caption.ThemeTypeVariation = view.Blocked ? "QuietLabel" : "";
        _icon.Modulate = new Color(r: 1, g: 1, b: 1, a: view.Blocked ? BlockedAlpha : 1);
        Root.TooltipText = view.Tooltip;
        if (Root is not Button button)
        {
            return false;
        }

        button.Disabled = !view.Enabled;
        bool lost = Slots && view.Product is null && button.HasFocus();
        button.FocusMode = Slots && view.Product is null ? Control.FocusModeEnum.None : Control.FocusModeEnum.All;
        return lost;
    }

    private const int SmallText = 12;
    private const float BlockedAlpha = 0.45f;
    private static readonly Vector2 _slotSize = new(x: 46, y: 48);

    /// <summary>Three products stand in one row of the column, which is 400 wide beside its scroll bar.</summary>
    private static readonly Vector2 _productSize = new(x: 130, y: 48);

    /// <summary>The cells of six products stand in one row beside the label of the shelf.</summary>
    private static readonly Vector2 _cellSize = new(x: 53, y: 32);
    private readonly MainThreadGateway _gateway;
    private readonly Rect2 _picture;
    private readonly Rect2 _above;
    private readonly TextureRect _icon;
    private readonly Label _short;
    private readonly Label _caption;
    private readonly Label? _title;
    private string? _product;

    private CampBenchTile(MainThreadGateway gateway, Control root, Rect2 picture, Rect2 above, Rect2 caption,
            Rect2? title)
    {
        gateway.RequireThread();
        _gateway = gateway;
        Root = root;
        _picture = picture;
        _above = above;
        _icon = Picture(root: root, at: picture);
        _short = Text(name: "Short", at: picture, align: HorizontalAlignment.Center);
        _caption = Text(name: "Caption", at: caption, align: title is null && root is Button
                ? HorizontalAlignment.Center : HorizontalAlignment.Left);
        _title = title is { } place ? Text(name: "Title", at: place, align: HorizontalAlignment.Left) : null;
    }

    private bool Slots { get; init; }

    private static Button Press(string name, Vector2 size)
    {
        return new Button { Name = name, CustomMinimumSize = size, ClipContents = true };
    }

    /// <summary>
    /// Makes the picture. The icon sheet is drawn larger than it is shown, so it filters with mipmaps.
    /// </summary>
    private static TextureRect Picture(Control root, Rect2 at)
    {
        var icon = new TextureRect
        {
            Name = "Icon",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        };
        root.AddChild(node: icon);
        Put(control: icon, at: at);
        return icon;
    }

    private static void Put(Control control, Rect2 at)
    {
        control.Position = at.Position;
        control.Size = at.Size;
    }

    /// <summary>
    /// Makes a small label at its place. It clips, so its text can never push it out of its place, and its lines
    /// stand close: the line space of the theme is made for the large text.
    /// </summary>
    private Label Text(string name, Rect2 at, HorizontalAlignment align)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            ClipText = true,
            HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: SmallText);
        label.AddThemeConstantOverride(name: "line_spacing", constant: 0);
        Root.AddChild(node: label);
        Put(control: label, at: at);
        return label;
    }
}
