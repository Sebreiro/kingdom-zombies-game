using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Gives the stages of the hub that run a real part of the camp window what the game gives that part: the frame of the
/// tab, the game theme, the game texts and the drawings of the items. Each of them is made once, at its first use.
/// </summary>
internal sealed class CampStageFrame
{
    internal CampStageFrame(Control root, MainThreadGateway gateway, CampWidgets widgets)
    {
        _root = root;
        _gateway = gateway;
        _widgets = widgets;
    }

    /// <summary>Gets the place of the hub labels below a tab of the camp window.</summary>
    internal static Rect2 BelowTab { get; } = new(x: 0, y: 488, width: Width, height: 96);

    internal Theme GameTheme => _theme ??= BuildTheme();
    internal FoundationCampCopy Copy => _copy ??= CampCopyLoader.Load(gateway: _gateway);

    /// <summary>Gets the item drawings of the game, with the damage lines of the items.</summary>
    internal FoundationInventoryArt Art => _art ??= new FoundationInventoryArt(gateway: _gateway);

    /// <summary>
    /// Makes the panel of a sample with its three hub labels. The labels of 32 px stand without a gap, so the title and
    /// the rule of the state show whole in the 96 px that a tab leaves.
    /// </summary>
    internal (Control panel, VBoxContainer about) Open(JsonElement state, Rect2 about)
    {
        _gateway.RequireThread();
        var panel = new Control
        {
            Name = "Camp",
            Position = new Vector2(x: 24, y: 112),
            Size = new Vector2(x: Width, y: 584),
            Theme = CampWidgets.HubTheme(gateway: _gateway),
        };
        _root.AddChild(node: panel);
        _widgets.Own(node: panel);
        panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"));
        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            Position = about.Position,
            Size = about.Size,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        var labels = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        labels.AddThemeConstantOverride(name: "separation", constant: 0);
        panel.AddChild(node: scroll);
        scroll.AddChild(node: labels);
        _widgets.AddLabel(parent: labels, name: "Title", text: Text(value: state, key: "name"));
        _widgets.AddLabel(parent: labels, name: "Scope",
                text: "Layout example · world continues · no gameplay purchase");
        _widgets.AddLabel(parent: labels, name: "About", text: Text(value: state, key: "description"));
        return (panel, labels);
    }

    /// <summary>Makes the steel and the empty content that the camp window gives a tab.</summary>
    internal Control Content(Control panel)
    {
        _gateway.RequireThread();
        var decor = new StyleDecor(painter: new StylePainter(gateway: _gateway, theme: GameTheme), gateway: _gateway);
        _ = decor.AddSteel(parent: panel, name: "CampSteel", rect: new Rect2(x: 0, y: 0, width: Width, height: Height),
                blood: false);
        var content = new Control
        {
            Name = "CampContent",
            Size = new Vector2(x: Width, y: Height),
            Theme = GameTheme,
        };
        panel.AddChild(node: content);
        return content;
    }

    /// <summary>Lets the item drawings go. Call it when the controls that show them are freed.</summary>
    internal void Close()
    {
        _gateway.RequireThread();
        _art?.Dispose();
        _art = null;
    }

    private const int Width = 1232;
    private const int Height = 480;

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly CampWidgets _widgets;
    private Theme? _theme;
    private FoundationCampCopy? _copy;
    private FoundationInventoryArt? _art;

    /// <summary>
    /// Builds the theme of the run screens once, from the font of the hub theme and the sheet of the game. Without the
    /// sheet the theme works too and the painted parts stay plain.
    /// </summary>
    private Theme BuildTheme()
    {
        _gateway.RequireThread();
        Font font = HubResources.Keep(resource: CampWidgets.HubTheme(gateway: _gateway)?.DefaultFont)
                ?? throw new InvalidDataException(message: "CAMP_PEOPLE_FONT");
        Texture2D? sheet = !ResourceLoader.Exists(path: FoundationInventoryArt.InterfaceSheet) ? null
                : HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                        path: FoundationInventoryArt.InterfaceSheet));
        return HubResources.Keep(resource: StyleTheme.Build(gateway: _gateway, font: font, sheet: sheet))
                ?? throw new InvalidDataException(message: "CAMP_PEOPLE_THEME");
    }
}
