using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the list of targets, the node <c>TargetSelector</c>, and the interaction in the world. The list does not cover
/// the world for the input: the survivor can go on walking. So it takes no engine focus, draws its own focus and reads
/// the raw buttons. <see cref="TargetChoice"/> decides everything; this class only draws and asks.
/// </summary>
internal sealed class TargetPanel : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _context.Workspace.Interact = null;
        _layout.Retire(node: _surface);
        _surface = null;
        _art?.Dispose();
        _art = null;
    }

    /// <summary>Takes the interaction before the panels.</summary>
    /// <param name="context">The tools of the campaign views.</param>
    /// <param name="rally">The prompt whose offer a row shows and sends.</param>
    internal TargetPanel(SurfaceContext context, RallyPanel rally)
    {
        _context = context;
        _rally = rally;
        _layout = new FoundationCampLayout(gateway: context.Gateway);
        context.Workspace.Interact = Press;
    }

    internal TargetReport Report { get; private set; } = new();

    /// <summary>Follows the targets of one frame, after the prompt of the rally did.</summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        _frame = frame;
        Choice.Observe(frame: frame, rows: Choice.Open ? Rows() : []);
        Draw();
        Report = new TargetReport
        {
            Open = Choice.Open,
            Focus = Choice.Focus,
            Rows = Choice.Rows,
            Count = frame.Targets.Length,
            Still = _sight.Still,
            Refused = _sight.Refused,
        };
    }

    /// <summary>Takes a raw event before the panels while the list is open.</summary>
    internal bool Route(InputEvent input)
    {
        _context.Gateway.RequireThread();
        if (!Choice.Open)
        {
            return false;
        }

        ControlBindings bindings = _context.Names.Settings.Current;
        return input switch
        {
            InputEventKey key => Do(key: TargetKeys.Of(key: ((int)key.Keycode, (int)key.PhysicalKeycode),
                    pressed: key.Pressed, echo: key.Echo, bindings: bindings)),
            InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel => Wheel(
                    down: wheel.ButtonIndex is MouseButton.WheelDown),
            InputEventMouseButton mouse => Do(key: TargetKeys.OfMouse(button: ControlInput.Code(mouse: mouse),
                    pressed: mouse.Pressed, bindings: bindings), mouse: mouse),
            _ => false,
        };
    }

    /// <summary>Takes the list away and forgets the run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        Choice.Reset();
        _frame = new CampaignViewFrame();
        Report = new TargetReport();
        Draw();
    }

    /// <summary>How much of the steel covers the world.</summary>
    private const float Opacity = 0.96f;

    private readonly SurfaceContext _context;
    private readonly RallyPanel _rally;
    private readonly FoundationCampLayout _layout;
    private readonly TargetSight _sight = new();
    private CampaignViewFrame _frame = new();
    private FoundationInventoryArt? _art;
    private Panel? _surface;
    private Control? _shield;
    private Control? _rows;
    private ImmutableArray<TargetRow> _drawn = [];
    private ImmutableArray<int> _heights = [];
    private int _left = TargetLayout.Left;
    private int _focus;
    private int _scroll;

    private TargetChoice Choice => _context.Workspace.Choice;

    private ImmutableArray<TargetRow> Rows()
    {
        return TargetText.Rows(copy: _context.Copy, world: _frame.Readback?.World, found: _frame.Targets,
                offer: _rally.Offer);
    }

    private bool Press()
    {
        _context.Gateway.RequireThread();
        if (!Choice.Open)
        {
            return Choice.Press(found: _frame.Targets, rows: Rows, send: _rally.Press);
        }

        Choose();
        return true;
    }

    /// <summary>Uses the row with the focus. The newest state says whether its target is still in reach.</summary>
    private void Choose()
    {
        _context.Gateway.RequireThread();
        string? lost = Choice.Take(find: () => TargetChoice.Find(readback: _context.Coordinator()?.ReadRunRender(),
                epoch: _frame.Generation, survivor: _frame.Survivor), copy: _context.Copy, send: _rally.Press,
                use: _context.Workspace.Use);
        if (lost is not null)
        {
            _rally.Prompt.Tell(text: _context.Names.InText(text: lost), now: _frame.Now);
        }

        if (!Choice.Open)
        {
            _context.Sounds.Add(key: lost is null ? "ui-confirm" : "rejected");
        }
    }

    private void Cancel()
    {
        Choice.Close();
        _context.Sounds.Add(key: "ui-cancel");
    }

    /// <summary>
    /// Does what a button asks for and tells whether it is used up. The shield keeps every press of the mouse from the
    /// world. It opens for a direction of walking that has a button of the mouse, until the next frame.
    /// </summary>
    private bool Do(TargetKey key, InputEventMouseButton? mouse = null)
    {
        _context.Gateway.RequireThread();
        _shield?.Visible = key is not TargetKey.World || mouse?.Pressed != true;
        switch (key)
        {
            case TargetKey.World:
                return false;
            case TargetKey.Up or TargetKey.Down:
                Choice.Move(step: key is TargetKey.Up ? -1 : 1);
                break;
            case TargetKey.Choose:
                Choose();
                break;
            case TargetKey.Close:
                Cancel();
                break;
            case TargetKey.Point:
                Point(at: mouse?.Position ?? Vector2.Zero);
                break;
        }

        return true;
    }

    /// <summary>
    /// Chooses the row under the pointer. A press beside the list closes it, and one on its frame does nothing. Nor
    /// does one on a place where something has just moved.
    /// </summary>
    private void Point(Vector2 at)
    {
        _context.Gateway.RequireThread();
        if (_sight.Press(x: at.X, y: at.Y) is not { } found)
        {
            return;
        }

        if (!found.inside)
        {
            Cancel();
        }
        else if (found.id is { } id && Choice.Point(kind: found.kind, id: id))
        {
            Choose();
        }
    }

    private bool Wheel(bool down)
    {
        _context.Gateway.RequireThread();
        if (_rows is not null && !_heights.IsEmpty)
        {
            _scroll = TargetLayout.Clamp(scroll: _scroll + (down ? _heights[0] : -_heights[0]), rows: _heights);
            Place();
        }

        return true;
    }

    /// <summary>
    /// Draws the list. It stays visible until the frame after its end, so the press that ended it reaches nothing
    /// below.
    /// </summary>
    private void Draw()
    {
        _context.Gateway.RequireThread();
        if (!Choice.Open)
        {
            _surface?.Hide();
            _sight.Forget();
            _drawn = [];
            _left = TargetLayout.Left;
            _scroll = 0;
            return;
        }

        Panel surface = _surface ??= Build();
        if (!Choice.Rows.SequenceEqual(second: _drawn))
        {
            _drawn = Choice.Rows;
            Fill(rows: surface.GetNode<Control>(path: "Rows"));
            _focus = -1;
        }

        if (_focus != Choice.Focus)
        {
            _focus = Choice.Focus;
            _scroll = TargetLayout.Scroll(present: _scroll, rows: _heights, focus: _focus);
            Place();
        }

        _left = TargetChoice.Place(screenX: Figure() - ((_frame.View.width - ViewPlaces.Width) / 2), present: _left);
        _layout.Put(control: surface, frame: TargetLayout.Frame(left: _left, shown: TargetLayout.Shown(
                rows: _heights), viewWidth: _frame.View.width));
        surface.GetNode<Control>(path: "PanelBacking").Size = surface.Size;
        _shield?.Position = -surface.Position;
        _shield?.Size = new Vector2(x: _frame.View.width, y: _frame.View.height);
        _shield?.Show();
        surface.Show();
        InventoryModelRect list = Frame(rect: surface.GetRect());
        _sight.See(picture: new TargetPicture { List = list, Rows = _drawn, Heights = _heights, Scroll = _scroll },
                now: _frame.Now);
        Clear(list: list);
        _context.KeepInFront(surface: surface);
    }

    /// <summary>
    /// Hides a panel for this frame when it gives way to the open list. It shows again when the list closes.
    /// </summary>
    private void Clear(InventoryModelRect list)
    {
        _context.Gateway.RequireThread();
        foreach (string name in TargetLayout.Yielding)
        {
            if (_context.Root.GetNodeOrNull<Control>(path: name) is { Visible: true } below
                    && TargetLayout.Hides(panel: name, at: Frame(rect: below.GetRect()), list: list))
            {
                below.Hide();
            }
        }
    }

    private static InventoryModelRect Frame(Rect2 rect)
    {
        return new InventoryModelRect(x: (int)rect.Position.X, y: (int)rect.Position.Y, width: (int)rect.Size.X,
                height: (int)rect.Size.Y);
    }

    /// <summary>Gets the place of the own survivor on the screen, or the middle before it is drawn.</summary>
    private double Figure()
    {
        double at = _frame.Equipment?.Actors.Where(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id,
                y: _frame.Survivor)).Select(selector: actor => (double?)actor.At.x).FirstOrDefault() ?? _frame.Camera;
        return TargetChoice.Screen(at: at, camera: _frame.Camera, width: _frame.View.width);
    }

    private Panel Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        Panel panel = _layout.Surface(parent: _context.Root, name: "TargetSelector", frame: TargetLayout.Frame(
                left: TargetLayout.Left, shown: TargetLayout.Row(lines: 1), viewWidth: ViewPlaces.Width),
                opacity: Opacity, theme: _art.Theme);
        panel.Theme = _art.Theme;
        panel.ZIndex = OutcomeLayout.CardLayer;
        _shield = new Control { Name = "Shield", MouseFilter = Control.MouseFilterEnum.Stop };
        panel.AddChild(node: _shield);
        Label title = _layout.Caption(parent: panel, text: _context.Copy.Text(id: TargetText.Title),
                height: TargetLayout.TitleHeight);
        title.Name = "Title";
        title.AddThemeFontSizeOverride(name: "font_size", fontSize: TargetLayout.TitleSize);
        title.AddThemeColorOverride(name: "font_color", color: StylePalette.Text);
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        title.Position = new Vector2(x: TargetLayout.Padding, y: TargetLayout.Padding);
        title.Size = new Vector2(x: TargetLayout.RowWidth, y: TargetLayout.TitleHeight);
        _rows = new Control { Name = "Rows", ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(node: _rows);
        return panel;
    }

    /// <summary>Makes the rows anew and measures them. The engine measures a wrapped text only when it is asked to.
    /// </summary>
    private void Fill(Control rows)
    {
        _context.Gateway.RequireThread();
        foreach (Control old in rows.GetChildren().OfType<Control>())
        {
            _layout.Retire(node: old);
        }

        ImmutableArray<int>.Builder heights = ImmutableArray.CreateBuilder<int>(initialCapacity: _drawn.Length);
        for (int index = 0; index < _drawn.Length; index++)
        {
            TargetRow row = _drawn[index];
            var box = new Panel { Name = index.ToString(provider: null), MouseFilter = Control.MouseFilterEnum.Ignore };
            rows.AddChild(node: box);
            Label label = _layout.Caption(parent: box, text: row.Text, height: TargetLayout.TextLine);
            label.Name = "Text";
            label.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
            label.AddThemeConstantOverride(name: "line_spacing", constant: 0);
            label.AddThemeColorOverride(name: "font_color", color: row.Enabled ? StylePalette.Text
                    : StylePalette.TextQuiet);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.UpdateMinimumSize();
            int width = TargetLayout.RowWidth - (2 * TargetLayout.TextMargin);
            label.Size = new Vector2(x: width, y: TargetLayout.TextLine);
            int height = TargetLayout.Row(lines: label.GetLineCount());
            label.Position = new Vector2(x: TargetLayout.TextMargin, y: 0);
            label.Size = new Vector2(x: width, y: height);
            heights.Add(item: height);
        }

        _heights = heights.MoveToImmutable();
    }

    /// <summary>Puts the rows to their places and marks the one with the focus.</summary>
    private void Place()
    {
        _context.Gateway.RequireThread();
        if (_rows is null)
        {
            return;
        }

        _layout.Put(control: _rows, frame: new InventoryModelRect(x: TargetLayout.Padding, y: TargetLayout.RowsTop,
                width: TargetLayout.RowWidth, height: TargetLayout.Shown(rows: _heights)));
        int top = -_scroll;
        for (int index = 0; index < _heights.Length; index++)
        {
            Panel box = _rows.GetNode<Panel>(path: index.ToString(provider: null));
            _layout.Put(control: box, frame: new InventoryModelRect(x: 0, y: top, width: TargetLayout.RowWidth,
                    height: _heights[index]));
            box.AddThemeStyleboxOverride(name: "panel", stylebox: Box(usable: _drawn[index].Enabled,
                    focused: index == _focus));
            top += _heights[index];
        }
    }

    private StyleBoxFlat Box(bool usable, bool focused)
    {
        _context.Gateway.RequireThread();
        var box = new StyleBoxFlat
        {
            BgColor = usable ? focused ? StylePalette.ButtonHover : StylePalette.Button : StylePalette.EmptySlot,
            BorderColor = focused ? StylePalette.Accent : StylePalette.PanelLine,
            AntiAliasing = false,
        };
        box.SetBorderWidthAll(width: focused ? 2 : 1);
        return box;
    }
}
