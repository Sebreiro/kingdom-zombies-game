using System;
using System.Linq;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The frame of the full-screen inventory: the backdrop, the hazard line and the steel panels behind all controls, the
/// screen title with its close button, the tape headings of the panels and the key hints of the bottom row.
/// </summary>
internal sealed class InventoryPaneScreen
{
    internal InventoryPaneScreen(FoundationInventoryWorkspace owner, MainThreadGateway gateway, Control root,
            Func<FoundationCoordinator?> coordinator, InventoryPaneLayout layout, ControlNames names)
    {
        _owner = owner;
        _gateway = gateway;
        _root = root;
        _coordinator = coordinator;
        _layout = layout;
        _names = names;
    }

    /// <summary>Gets the places of everything on the screen, measured by the last <see cref="Begin"/>.</summary>
    internal InventoryScreenFrames Frames { get; private set; } = new(width: 1280, height: 720, external: false);

    /// <summary>Gets whether the window has another size than the one the screen was last drawn for.</summary>
    internal bool Resized => Measure(external: Frames.External) != Frames;

    /// <summary>
    /// Starts a draw of the workspace: measures the window and adds the empty panel that holds every control. The
    /// painted parts behind it are not rebuilt with the controls, only for a new layer or when their frames change. The
    /// new panel goes directly above them, so an open item menu and the drag preview stay above it. The engine gives
    /// the mouse to the last node of the tree, whatever the ZIndex says.
    /// </summary>
    internal Panel Begin(Control layer, bool external)
    {
        _gateway.RequireThread();
        InventoryScreenFrames frames = Measure(external: external);
        if (_decor is null || frames != Frames || !ReferenceEquals(objA: _layer, objB: layer))
        {
            foreach (Control part in _backing)
            {
                _layout.Retire(node: part);
            }

            Frames = frames;
            _layer = layer;
            _decor = new StyleDecor(painter: new StylePainter(gateway: _gateway, theme: layer.Theme),
                    gateway: _gateway);
            _backing = Backing(decor: _decor, layer: layer);
            for (int index = 0; index < _backing.Length; index++)
            {
                layer.MoveChild(childNode: _backing[index], toIndex: index);
            }
        }

        Panel panels = _decor.AddScreen(parent: layer, name: "InventoryPanels");
        layer.MoveChild(childNode: panels, toIndex: _backing.Length);
        return panels;
    }

    /// <summary>Draws the top row outside the camp window: the screen title and the close button.</summary>
    internal Button DrawTop(Control parent, Action action)
    {
        _gateway.RequireThread();
        InventoryModelRect title = Frames.ScreenTitle;
        Tape(parent: parent, name: "ScreenTitle", text: _layout.Texts.Text(id: "inventory.title"),
                left: title.X, top: title.Y, limit: title.X + title.Width);
        InventoryModelRect row = Frames.TopRow;
        Button close = _layout.ButtonAt(parent: parent, name: "CloseInventory",
                text: _layout.Texts.Text(id: "inventory.close"), at: row with { Width = 0 }, action: action);
        RowLimit.Share(controls: [close], room: Frames.CloseRoom, gateway: _gateway);
        _layout.Flow(left: row.X + row.Width
                - Math.Max(val1: close.Size.X, val2: close.GetCombinedMinimumSize().X),
                top: row.Y, height: row.Height, controls: [close]);
        return close;
    }

    /// <summary>
    /// Draws the heading of a panel: its title on tape at the left and a quiet note at the right. The labels are named
    /// after <paramref name="name"/>. A title that would reach the note is cut.
    /// </summary>
    internal void Heading(Control parent, InventoryModelRect panel, string name, string title, string note)
    {
        _gateway.RequireThread();
        InventoryModelRect row = InventoryScreenFrames.Heading(panel: panel);
        float end = Note(parent: parent, row: row, name: name + "Note", text: note);
        Tape(parent: parent, name: name + "Title", text: title, left: row.X, top: row.Y, limit: end);
    }

    /// <summary>
    /// Draws a quiet note at the right end of a heading row and returns where a title has to end. A note that would
    /// leave no room for a short title is cut.
    /// </summary>
    internal float Note(Control parent, InventoryModelRect row, string name, string text)
    {
        _gateway.RequireThread();
        Label note = Quiet(parent: parent, text: text, height: row.Height);
        note.Name = name;
        float natural = note.GetCombinedMinimumSize().X;
        note.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        float width = Math.Min(val1: natural, val2: row.Width - NoteGap - TitleRoom);
        note.Position = new Vector2(x: row.X + row.Width - width, y: row.Y);
        note.Size = new Vector2(x: width, y: row.Height);
        return note.Position.X - NoteGap;
    }

    /// <summary>Draws a heading on tape.</summary>
    internal void Tape(Control parent, string name, string text, float left, float top, float limit)
    {
        _gateway.RequireThread();
        if (_decor is not null)
        {
            _decor.AddTape(parent: parent, text: text, left: left, top: top, limit: limit).Name = name;
        }
    }

    /// <summary>Gives a button the look of a heading on tape, with a list mark if it opens a list.</summary>
    internal void TapeButton(Button button, bool opensList = false)
    {
        _gateway.RequireThread();
        _decor?.TapeButton(button: button, opensList: opensList);
    }

    /// <summary>
    /// Gets the name the local player goes by, as the roster shows it. A name can come from another computer, so line
    /// breaks in it become spaces.
    /// </summary>
    internal string PlayerName()
    {
        FoundationCoordinator? session = _coordinator();
        FoundationParticipantState? local = session?.Snapshot?.Participants.FirstOrDefault(
                predicate: participant => StringComparer.Ordinal.Equals(x: participant.BindingId,
                        y: session.BindingId));
        return string.IsNullOrWhiteSpace(value: local?.Label) ? _layout.Texts.Text(id: "inventory.survivor")
                : local.Label.ReplaceLineEndings(replacementText: " ");
    }

    /// <summary>
    /// Draws the key hints from the left end of their row. A hint that would leave the row, where the clock begins, is
    /// left out with all hints after it.
    /// </summary>
    internal void DrawKeyHints(Control parent)
    {
        _gateway.RequireThread();
        InventoryModelRect row = Frames.KeyHints;
        var hints = new Control { Name = "KeyHints", MouseFilter = Control.MouseFilterEnum.Ignore };
        _layout.Put(control: hints, frame: row);
        parent.AddChild(node: hints);
        float left = 0;
        foreach ((string keys, string text) in _names.InventoryHints)
        {
            Label box = _layout.Caption(parent: hints, text: keys, height: row.Height);
            box.AddThemeStyleboxOverride(name: "normal", stylebox: KeyBox());
            Label caption = Quiet(parent: hints, text: text, height: row.Height);
            float middle = left + box.GetCombinedMinimumSize().X + KeyGap;
            float end = middle + caption.GetCombinedMinimumSize().X;
            if (end > row.Width)
            {
                _layout.Retire(node: box);
                _layout.Retire(node: caption);
                return;
            }

            _layout.Flow(left: left, top: 0, height: row.Height, controls: [box]);
            _layout.Flow(left: middle, top: 0, height: row.Height, controls: [caption]);
            left = end + HintGap;
        }
    }

    private const float NoteGap = 12;

    /// <summary>The room that a note leaves for the title beside it.</summary>
    private const float TitleRoom = 120;
    private const float KeyGap = 5;
    private const float HintGap = 11;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly InventoryPaneLayout _layout;
    private readonly ControlNames _names;
    private StyleDecor? _decor;
    private Control? _layer;
    private Control[] _backing = [];

    private InventoryScreenFrames Measure(bool external)
    {
        _gateway.RequireThread();
        Vector2 size = _root.GetViewportRect().Size;
        return new InventoryScreenFrames(width: (int)size.X, height: (int)size.Y, external: external);
    }

    /// <summary>Adds the painted parts behind the controls. Only the storage panels have blood on them.</summary>
    private Control[] Backing(StyleDecor decor, Control layer)
    {
        _gateway.RequireThread();
        Control backdrop = decor.AddBackdrop(parent: layer);
        Control hazard = decor.AddHazard(parent: layer, rect: Area(frame: Frames.HazardLine));
        Control equipment = decor.AddSteel(parent: layer, name: "EquipmentSteel", rect: Area(frame: Frames.Equipment),
                blood: false);
        Control carried = decor.AddSteel(parent: layer, name: "CarriedSteel", rect: Area(frame: Frames.Carried),
                blood: true);
        return Frames.External ? [backdrop, hazard, equipment, carried, decor.AddSteel(parent: layer,
                name: "NearbySteel", rect: Area(frame: Frames.Nearby), blood: true)]
                : [backdrop, hazard, equipment, carried];
    }

    private Rect2 Area(InventoryModelRect frame)
    {
        _gateway.RequireThread();
        return new Rect2(x: frame.X, y: frame.Y, width: frame.Width, height: frame.Height);
    }

    private Label Quiet(Control parent, string text, int height)
    {
        _gateway.RequireThread();
        Label label = _layout.Caption(parent: parent, text: text, height: height);
        label.ThemeTypeVariation = "QuietLabel";
        return label;
    }

    /// <summary>The frame around the name of a key.</summary>
    private StyleBoxFlat KeyBox()
    {
        _gateway.RequireThread();
        var box = new StyleBoxFlat
        {
            BgColor = StylePalette.Button,
            BorderColor = StylePalette.PanelFrame,
            AntiAliasing = false,
            ContentMarginLeft = 5,
            ContentMarginRight = 5,
            ContentMarginTop = 1,
            ContentMarginBottom = 1,
        };
        box.SetBorderWidthAll(width: 1);
        return box;
    }
}
