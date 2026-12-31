using System;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the victory card, the node <c>OutcomeCard</c>. It takes the mouse on its own surface and nothing else: its
/// buttons have no focus and play goes on around it.
/// </summary>
internal sealed class OutcomeCard : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _rows.Layout.Retire(node: _surface);
        _surface = null;
        _art?.Dispose();
        _art = null;
    }

    internal OutcomeCard(SurfaceContext context)
    {
        _context = context;
        _rows = new OutcomeRows(context: context, press: Press);
        Hint = new HintSpace(context: context);
    }

    /// <summary>Gets the place of the hint, which a long card can need.</summary>
    internal HintSpace Hint { get; }

    /// <summary>Gets the shown outcome, for the card and for the defeat screen.</summary>
    internal OutcomeReport Report { get; private set; } = new();

    /// <summary>
    /// Gets whether the shown card, the Dismiss button of a notice or the shield of the open list of targets covers a
    /// point of the window. The shield is as large as the view. The readers of the raw mouse ask it; they know only the
    /// scene root, so the names of the nodes are the link.
    /// </summary>
    internal static bool Covers(Control root, Vector2 point)
    {
        return Holds(root: root, path: "OutcomeCard", point: point)
                || Holds(root: root, path: "Notices/Dismiss", point: point)
                || Holds(root: root, path: "TargetSelector/Shield", point: point);
    }

    /// <summary>Gets a point of the pointer as the inventory may use it, see <see cref="OutcomePointer.Allowed"/>.
    /// </summary>
    internal static Vector2 Allowed(bool covered, Vector2 point)
    {
        (double x, double y) = OutcomePointer.Allowed(covered: covered, x: point.X, y: point.Y);
        return new Vector2(x: (float)x, y: (float)y);
    }

    /// <summary>Shows the card while the published outcome asks for it, over every panel and below the defeat screen.
    /// </summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        OutcomeView view = OutcomeState.Of(frame: frame, copy: _context.Copy);
        Report = view.Report;
        if (!view.Card)
        {
            _surface?.Hide();
            Hint.Free();
            return;
        }

        _surface ??= Build();
        if (view != _drawn || frame.Spectator != _spectator)
        {
            _drawn = view;
            _spectator = frame.Spectator;
            Fill(panel: _surface, view: view);
        }

        int left = ViewPlaces.CardLeft(width: (int)_surface.Size.X, view: frame.View, spectator: _spectator);
        _surface.Position = new Vector2(x: left, y: Top(right: left + (int)_surface.Size.X,
                lowest: (int)(frame.View.height - _surface.Size.Y)));
        _surface.Show();
        _context.KeepInFront(surface: _surface);
    }

    /// <summary>
    /// Takes a raw event before the panels. The card takes none: it gets the mouse as a normal control, and its keys
    /// belong to play.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _context.Gateway.RequireThread();
        return false;
    }

    /// <summary>Hides the card and forgets the run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _surface?.Hide();
        Hint.Free();
        Report = new OutcomeReport();
    }

    private const int TitleSize = 24;

    /// <summary>How much of the steel covers what lies below.</summary>
    private const float Opacity = 0.96f;

    /// <summary>How far the box of the roster reaches beyond its rows.</summary>
    private const float RosterMargin = 4;

    private readonly SurfaceContext _context;
    private readonly OutcomeRows _rows;
    private FoundationInventoryArt? _art;
    private Panel? _surface;
    private OutcomeView _drawn = new();
    private bool _spectator;

    private static bool Holds(Control root, string path, Vector2 point)
    {
        return root.GetNodeOrNull<Control>(path: path) is { } node && node.IsVisibleInTree() && OutcomePointer.Covers(
                card: new InventoryModelRect(x: (int)node.GlobalPosition.X, y: (int)node.GlobalPosition.Y,
                        width: (int)node.Size.X, height: (int)node.Size.Y), x: point.X, y: point.Y);
    }

    private Panel Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        Panel panel = _rows.Layout.Surface(parent: _context.Root, name: "OutcomeCard",
                frame: new InventoryModelRect(x: 424, y: 160, width: 432, height: 192), opacity: Opacity,
                theme: _art.Theme);
        panel.Theme = _art.Theme;
        panel.ZIndex = OutcomeLayout.CardLayer;
        return panel;
    }

    private void Fill(Panel panel, OutcomeView view)
    {
        _context.Gateway.RequireThread();
        _rows.Fill(parent: panel, view: view, titleSize: TitleSize);
        ImmutableArray<double> buttons = _rows.ButtonWidths;
        int width = OutcomeLayout.CardWidth(texts: _rows.TextWidths, buttons: buttons, spectator: _spectator);
        ImmutableArray<int> lines = _rows.Wrap(width: width - (2 * OutcomeLayout.CardPadding));
        var places = OutcomeLayout.Card(lines: lines, buttons: buttons, width: width, top: 0, spectator: _spectator);
        _rows.Layout.Put(control: panel, frame: places.Frame);
        panel.GetNode<Control>(path: "PanelBacking").Size = panel.Size;
        _rows.Place(places: places, lines: lines, offset: Vector2I.Zero);
        foreach (Button button in _rows.Buttons)
        {
            button.FocusMode = Control.FocusModeEnum.None;
        }
    }

    /// <summary>
    /// Reads the lower edges above the card in each frame, because the hint and the notice move. The card ends in the
    /// view at the latest when its top is at the lowest place.
    /// </summary>
    private int Top(int right, int lowest)
    {
        _context.Gateway.RequireThread();
        Control roster = _context.Root.GetNode<Control>(path: "Roster");
        return OutcomeLayout.CardTop(right: right, hint: Hint.Edge(height: 0, floor: lowest), notice: Bottom(
                name: "ControlTransferred"), roster: Bottom(name: "Roster") is { } bottom
                        ? (roster.Position.X - RosterMargin, bottom + RosterMargin) : null, lowest: lowest);
    }

    /// <summary>Gets the lower edge of a shown child of the scene root; a hidden or transparent one has none.</summary>
    private double? Bottom(string name)
    {
        _context.Gateway.RequireThread();
        return _context.Root.GetNodeOrNull<Control>(path: name) is { Visible: true, Modulate.A: > 0 } shown
                ? shown.GetRect().End.Y : null;
    }

    private void Press(OutcomeButton button)
    {
        _context.Gateway.RequireThread();
        if (button is OutcomeButton.Continue)
        {
            _ = _context.Coordinator()?.DismissVictory();
        }
        else
        {
            _context.Workspace.Ask(request: OutcomeState.Request(view: _drawn, button: button, open: true));
        }
    }
}
