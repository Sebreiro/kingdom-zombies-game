using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the screen of a lost run, the node <c>DefeatScreen</c>. It lies over the whole view and takes all input. Its
/// buttons start to work half a second after it appears, so a click of the fight cannot press one, and not before a
/// save that is still written has ended.
/// </summary>
internal sealed class DefeatScreen : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _rows.Layout.Retire(node: _screen);
        _screen = null;
        _surface = null;
        _art?.Dispose();
        _art = null;
    }

    internal DefeatScreen(SurfaceContext context)
    {
        _context = context;
        _rows = new OutcomeRows(context: context, press: button => context.Workspace.Ask(request:
                OutcomeState.Request(view: _drawn, button: button, open: _guard.open)));
    }

    /// <summary>Shows the screen while the published outcome is a defeat, over everything else.</summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        OutcomeView view = OutcomeState.Of(frame: frame, copy: _context.Copy);
        _guard = OutcomeState.Guard(before: (_guard.seen, _guard.open), screen: view.Screen, now: frame.Now,
                held: _context.Workspace.Held);
        if (!view.Screen)
        {
            _screen?.Hide();
            return;
        }

        Panel screen = _screen ??= Build();
        bool fresh = view != _drawn || frame.View != _size;
        if (fresh)
        {
            (_drawn, _size) = (view, frame.View);
            Fill(screen: screen, view: view);
        }

        screen.Show();
        _context.KeepInFront(surface: screen);
        foreach (Button button in _rows.Buttons)
        {
            button.Disabled = !_guard.open;
        }

        if (_guard.focus || fresh && _guard.open)
        {
            _rows.Buttons[index: 0].GrabFocus();
        }
    }

    /// <summary>
    /// Takes every raw event while the screen shows, so nothing below reads it. The own buttons still get the mouse
    /// over the surface and, once they work, the keys that move the focus and press. They also get each motion and each
    /// release of the mouse: a button that was pressed must learn that the pointer left it.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _context.Gateway.RequireThread();
        return _screen is { Visible: true } && input switch
        {
            InputEventMouseMotion or InputEventMouseButton { Pressed: false } => false,
            InputEventMouse mouse => _surface?.GetRect().HasPoint(point: mouse.Position) != true,
            InputEventKey key => !_guard.open || !ControlButton.MenuKeys.Contains(item: (int)key.Keycode),
            _ => true,
        };
    }

    /// <summary>Hides the screen and forgets the run, so the next defeat waits again.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _screen?.Hide();
        _guard = default;
    }

    private const int Layer = 59;
    private const int TitleSize = 32;
    private const int ButtonSize = 20;

    /// <summary>How much of the steel covers what lies below.</summary>
    private const float Opacity = 0.98f;

    private readonly SurfaceContext _context;
    private readonly OutcomeRows _rows;
    private FoundationInventoryArt? _art;
    private Panel? _screen;
    private Panel? _surface;
    private OutcomeView _drawn = new();

    /// <summary>The size of the view that the rows were placed for.</summary>
    private (int width, int height) _size;
    private (long? seen, bool open, bool focus) _guard;

    private Panel Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        var decor = new StyleDecor(painter: new StylePainter(gateway: _context.Gateway, theme: _art.Theme),
                gateway: _context.Gateway);
        Panel screen = decor.AddScreen(parent: _context.Root, name: "DefeatScreen");
        screen.Theme = _art.Theme;
        screen.ZIndex = Layer;
        decor.AddBackdrop(parent: screen);
        _surface = _rows.Layout.Surface(parent: screen, name: "Surface", frame: new InventoryModelRect(x: 344, y: 204,
                width: 592, height: 312), opacity: Opacity, theme: _art.Theme);
        return screen;
    }

    private void Fill(Panel screen, OutcomeView view)
    {
        _context.Gateway.RequireThread();
        _rows.Fill(parent: screen, view: view, titleSize: TitleSize);
        foreach (Button button in _rows.Buttons)
        {
            button.AddThemeFontSizeOverride(name: "font_size", fontSize: ButtonSize);
        }

        ImmutableArray<int> lines = _rows.Wrap(width: OutcomeLayout.DefeatInner);
        var places = OutcomeLayout.Defeat(lines: lines, causes: view.Causes.Length, buttons: _rows.ButtonWidths);
        InventoryModelRect at = ViewPlaces.Middle(frame: places.Frame, view: _size);
        if (_surface is not null)
        {
            _rows.Layout.Put(control: _surface, frame: at);
            _surface.GetNode<Control>(path: "PanelBacking").Size = _surface.Size;
        }

        _rows.Place(places: places, lines: lines, offset: new Vector2I(x: at.X, y: at.Y));
        Wrap(buttons: _rows.Buttons);
    }

    /// <summary>Leads the focus from each button to the next one in every direction, and from the last to the first.
    /// </summary>
    private void Wrap(IReadOnlyList<Button> buttons)
    {
        _context.Gateway.RequireThread();
        for (int index = 0; index < buttons.Count; index++)
        {
            Button button = buttons[index: index];
            NodePath next = button.GetPathTo(node: buttons[index: (index + 1) % buttons.Count]);
            NodePath previous = button.GetPathTo(node: buttons[index: (index + buttons.Count - 1) % buttons.Count]);
            button.FocusNext = next;
            button.FocusNeighborRight = next;
            button.FocusNeighborBottom = next;
            button.FocusPrevious = previous;
            button.FocusNeighborLeft = previous;
            button.FocusNeighborTop = previous;
        }
    }
}
