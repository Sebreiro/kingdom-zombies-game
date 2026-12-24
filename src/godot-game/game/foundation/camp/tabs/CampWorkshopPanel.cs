using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the bench of the workshop in the column of the site panel: the state line, the queue count and the wood,
/// the strip of the queue, the product tiles, the detail line and the shelf. Every row has a fixed height, so the tiles
/// never move while a player clicks. The engine-free <see cref="CampBenchLines"/> decides every text and enabled flag.
/// Controls are made once and updated in place; a press looks its tile up by name in the last view.
/// </summary>
internal sealed class CampWorkshopPanel
{
    internal CampWorkshopPanel(CampSiteRows rows, FoundationCampLayout layout, MainThreadGateway gateway,
            Action<CampWindowTerms> press, Func<string, Texture2D?> picture)
    {
        _rows = rows;
        _layout = layout;
        _gateway = gateway;
        _press = press;
        _picture = picture;
    }

    /// <summary>
    /// Writes the bench and adds its six rows to the order of the column. It gives true when the focus was on a slot
    /// that is empty now.
    /// </summary>
    internal bool Write(CampBenchView view, List<Control> order)
    {
        _gateway.RequireThread();
        _view = view;
        order.Add(item: _rows.Line(name: "BenchState", text: view.State, size: 16, height: StateHeight));
        Control counts = _rows.Keep(name: "BenchCounts", make: MakeCounts);
        counts.GetNode<Label>(path: QueueLabel).Text = view.Queue;
        counts.GetNode<Label>(path: WoodLabel).Text = view.Wood;
        Label stash = counts.GetNode<Label>(path: StashLabel);
        stash.Text = view.StashWood ?? "";
        stash.Visible = view.StashWood is not null;
        order.Add(item: counts);
        order.Add(item: Frame(name: "BenchStrip", tiles: view.Slots, make: CampBenchTile.Slot));
        order.Add(item: Frame(name: "BenchProducts", tiles: view.Products, make: CampBenchTile.Product));
        order.Add(item: _rows.Keep(name: DetailName, make: MakeDetail));
        Control shelf = Frame(name: ShelfName, tiles: view.Shelf, make: CampBenchTile.Cell);
        shelf.GetNode<Label>(path: ReadyLabel).Text = view.ReadyLabel;
        order.Add(item: shelf);
        bool lost = false;
        foreach (CampBenchButton tile in Tiles(view: view))
        {
            lost |= _tiles[tile.Name].Write(view: tile, picture: _picture);
        }

        Refresh();
        return lost;
    }

    /// <summary>Gets the first product tile, also while it is off: its detail line then says why.</summary>
    internal Control? FirstProduct()
    {
        return Root(tile: _view?.Products.FirstOrDefault());
    }

    internal Control? LastQueued()
    {
        return Root(tile: _view?.Slots.LastOrDefault(predicate: slot => slot.Product is not null));
    }

    private const string DetailName = "BenchDetail";
    private const string ShelfName = "BenchShelf";
    private const string QueueLabel = "BenchQueue";
    private const string WoodLabel = "BenchWood";
    private const string StashLabel = "BenchStash";
    private const string ReadyLabel = "BenchReady";

    /// <summary>The height of two text lines, so one line or two move nothing.</summary>
    private const int StateHeight = 43;
    private const int LineHeight = 19;
    private const int Gap = 4;

    /// <summary>The space between the three counts, which stand in one line of text.</summary>
    private const int CountGap = 12;
    private static readonly Vector2 _readySize = new(x: 56, y: 32);
    private readonly CampSiteRows _rows;
    private readonly FoundationCampLayout _layout;
    private readonly MainThreadGateway _gateway;
    private readonly Action<CampWindowTerms> _press;
    private readonly Func<string, Texture2D?> _picture;
    private readonly Dictionary<string, CampBenchTile> _tiles = new(comparer: StringComparer.Ordinal);
    private CampBenchView? _view;
    private string? _pointed;
    private string? _focused;
    private (string Name, CampWindowTerms? Terms)? _aimed;

    private static IEnumerable<CampBenchButton> Tiles(CampBenchView view)
    {
        return view.Slots.Concat(second: view.Products).Concat(second: view.Shelf);
    }

    private Control? Root(CampBenchButton? tile)
    {
        return tile is null ? null : _tiles.GetValueOrDefault(key: tile.Name)?.Root;
    }

    private CampBenchButton? Shown(string? name)
    {
        return name is null || _view is not { } view ? null : Tiles(view: view).FirstOrDefault(predicate: tile =>
                StringComparer.Ordinal.Equals(x: tile.Name, y: name));
    }

    private HBoxContainer MakeCounts()
    {
        _gateway.RequireThread();
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride(name: "separation", constant: CountGap);
        Label queue = Small(name: QueueLabel);
        queue.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        queue.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(node: queue);
        row.AddChild(node: Small(name: WoodLabel));
        row.AddChild(node: Small(name: StashLabel));
        return row;
    }

    /// <summary>Makes the detail line: one line that never wraps, so a longer text moves nothing.</summary>
    private Label MakeDetail()
    {
        _gateway.RequireThread();
        Label detail = Small(name: DetailName);
        detail.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        detail.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return detail;
    }

    private Label Small(string name)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            CustomMinimumSize = new Vector2(x: 0, y: LineHeight),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        return label;
    }

    /// <summary>
    /// Gets or makes a row of tiles. The number of tiles comes from the building facts and never changes; a row that is
    /// too narrow for all of them wraps by itself.
    /// </summary>
    private Control Frame(string name, ImmutableArray<CampBenchButton> tiles,
            Func<MainThreadGateway, string, CampBenchTile> make)
    {
        return _rows.Keep(name: name, make: () =>
        {
            _gateway.RequireThread();
            var frame = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            frame.AddThemeConstantOverride(name: "h_separation", constant: Gap);
            frame.AddThemeConstantOverride(name: "v_separation", constant: Gap);
            if (name is ShelfName)
            {
                Label ready = Small(name: ReadyLabel);
                ready.CustomMinimumSize = _readySize;
                ready.VerticalAlignment = VerticalAlignment.Center;
                frame.AddChild(node: ready);
            }

            foreach (CampBenchButton shown in tiles)
            {
                CampBenchTile tile = make(arg1: _gateway, arg2: shown.Name);
                _tiles[shown.Name] = tile;
                frame.AddChild(node: tile.Root);
                Attach(root: tile.Root, name: shown.Name);
            }

            return frame;
        });
    }

    /// <summary>
    /// Attaches the signals of a tile once. What the tile shows when the button goes down is what the press sends: when
    /// the queue moves before the release, the host refuses the old place and no other product is taken back.
    /// </summary>
    private void Attach(Control root, string name)
    {
        _gateway.RequireThread();
        root.MouseEntered += () => Point(name: name);
        root.MouseExited += () => Leave(name: name);
        if (root is not Button button)
        {
            return;
        }

        button.FocusEntered += () => Focus(name: name);
        button.FocusExited += () => Blur(name: name);
        button.ButtonDown += () => _aimed = (name, Shown(name: name)?.Terms);
        button.Pressed += () => Press(name: name);
        _layout.Hovered(button: button);
    }

    private void Press(string name)
    {
        CampWindowTerms? terms = _aimed is { } aimed && StringComparer.Ordinal.Equals(x: aimed.Name, y: name)
                ? aimed.Terms : Shown(name: name)?.Terms;
        _aimed = null;
        if (terms is not null)
        {
            _press(obj: terms);
        }
    }

    private void Point(string name)
    {
        _pointed = name;
        Refresh();
    }

    private void Leave(string name)
    {
        _pointed = StringComparer.Ordinal.Equals(x: _pointed, y: name) ? null : _pointed;
        Refresh();
    }

    private void Focus(string name)
    {
        _focused = name;
        Refresh();
    }

    private void Blur(string name)
    {
        _focused = StringComparer.Ordinal.Equals(x: _focused, y: name) ? null : _focused;
        Refresh();
    }

    /// <summary>
    /// Writes the detail line: the tile under the mouse, else the tile with the focus, else the line of the view.
    /// </summary>
    private void Refresh()
    {
        _gateway.RequireThread();
        if (_rows.Find(name: DetailName) is not Label detail || _view is not { } view)
        {
            return;
        }

        string? text = Shown(name: _pointed)?.Detail is { Length: > 0 } pointed ? pointed
                : Shown(name: _focused)?.Detail;
        detail.Text = text ?? view.Detail;
        detail.ThemeTypeVariation = text is null ? "QuietLabel" : "";
    }
}
