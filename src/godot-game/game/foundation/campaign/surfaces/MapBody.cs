using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// The part of the large map below its header: the names of the portals, the ground, one row for each player, the
/// legend and the note. One picture draws everything that is not text. New labels are made only when a text changes, so
/// a teammate who walks moves one label.
/// </summary>
internal sealed class MapBody : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _scroll.QueueFree();
    }

    /// <summary>
    /// Adds the empty scroll area to the frame at a left edge. It takes the mouse wheel and never the focus.
    /// </summary>
    internal MapBody(SurfaceContext context, FoundationCampLayout layout, MapPainter painter, MapPlace place,
            Control frame, int left)
    {
        context.Gateway.RequireThread();
        _context = context;
        _layout = layout;
        _painter = painter;
        _place = place;
        _scroll = new ScrollContainer
        {
            Name = "Body",
            FocusMode = Control.FocusModeEnum.None,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        layout.Put(control: _scroll, frame: MapLayout.Body with { X = left });
        frame.AddChild(node: _scroll);
        _scroll.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        _picture = new Control
        {
            Name = "Picture",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _picture.Draw += Draw;
        _scroll.AddChild(node: _picture);
    }

    /// <summary>Gets how far the rows are scrolled.</summary>
    internal int Scrolled => _scroll.ScrollVertical;

    /// <summary>Goes back to the first row; an opened map starts there.</summary>
    internal void Rewind()
    {
        _context.Gateway.RequireThread();
        _scroll.ScrollVertical = 0;
    }

    /// <summary>
    /// Shows the content for a player number. Nothing happens for a content that is already shown, unless its note
    /// names a button that the player changed since then. The scroll position stays, because the scroll area stays. A
    /// new scroll area takes the place of the last one with its second look at the map, because it knows its length
    /// only then.
    /// </summary>
    internal void Show(MapContent content, int slot)
    {
        _context.Gateway.RequireThread();
        if (_shown is not null && _place.Take() is { } place)
        {
            _scroll.ScrollVertical = place;
        }

        int own = Math.Clamp(value: slot, min: 1, max: 4);
        string note = _context.Names.InText(text: _context.Copy.Text(id: MapModel.Note(content: content)));
        if (content == _shown && own == _slot && StringComparer.Ordinal.Equals(x: note, y: _note))
        {
            return;
        }

        MapContent rows = MapModel.Rows(content: content);
        if (_shown is null || rows != MapModel.Rows(content: _shown)
                || !StringComparer.Ordinal.Equals(x: note, y: _note))
        {
            _note = note;
            Fill(content: content);
        }

        _shown = content;
        _slot = own;
        foreach ((MapMarker lane, Label name) in MapModel.Lanes(content: content).Zip(second: _names))
        {
            name.Position = new Vector2(x: (float)MapModel.NameLeft(tokenX: MapPainter.At(x: lane.X),
                    width: name.Size.X), y: name.Position.Y);
        }

        _picture.QueueRedraw();
    }

    private const int LegendPicture = 40;

    /// <summary>The space above and below the text of a legend entry; one line makes a row of 32 px.</summary>
    private const int LegendSpace = 8;

    private readonly SurfaceContext _context;
    private readonly FoundationCampLayout _layout;
    private readonly MapPainter _painter;
    private readonly MapPlace _place;
    private readonly ScrollContainer _scroll;
    private readonly Control _picture;

    /// <summary>The names of the players in the order of their rows.</summary>
    private readonly List<Label> _names = [];
    private MapContent? _shown;

    /// <summary>The shown note, which can name the button of the map.</summary>
    private string _note = "";
    private int _slot = 1;
    private MapLayout? _places;
    private ImmutableArray<InventoryModelRect> _legend = [];

    /// <summary>Makes all labels again, measures them and places every row.</summary>
    private void Fill(MapContent content)
    {
        _context.Gateway.RequireThread();
        foreach (Node old in _picture.GetChildren())
        {
            _picture.RemoveChild(node: old);
            old.QueueFree();
        }

        (MapMarker portal, Label label)[] portals = [.. content.Markers.Where(predicate: marker => marker.Kind is
                MapModel.Portal or MapModel.Ruin).Select(selector: portal => (portal, Text(name: "Portal_"
                        + portal.Id.Replace(oldChar: '.', newChar: '_'), text: MapModel.PortalName(
                                copy: _context.Copy, portal: portal.Id), width: MapLayout.NameWidth)))];
        Label[] legend = [.. MapModel.Legend.Select(selector: entry => Text(name: "Legend_" + entry.kind,
                text: _context.Copy.Text(id: entry.text), width: MapLayout.LegendWidth - LegendPicture))];
        int[] legendRows = [.. legend.Chunk(size: MapLayout.LegendColumns).Select(selector: row =>
                row.Max(selector: Height) + LegendSpace)];
        Label note = Text(name: "Note", text: _note, width: MapLayout.Body.Width - (2 * MapLayout.TextLine));
        ImmutableArray<MapMarker> lanes = MapModel.Lanes(content: content);
        var places = MapLayout.Of(names: portals.Select(selector: portal => Height(label: portal.label))
                .DefaultIfEmpty().Max(), lanes: lanes.Length, legend: legendRows.Sum(), note: Height(label: note));

        foreach ((MapMarker portal, Label label) in portals)
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Bottom;
            Place(label: label, at: places.Names with
            {
                X = (int)Math.Round(a: MapLayout.NameColumn(portalX: MapPainter.At(x: portal.X))),
                Width = MapLayout.NameWidth,
            });
        }

        AddNames(lanes: lanes, places: places);
        _legend = [.. legend.Select(selector: (_, index) => new InventoryModelRect(
                x: places.Legend.X + (index % MapLayout.LegendColumns * (MapLayout.LegendWidth + MapLayout.LegendGap)),
                y: places.Legend.Y + legendRows.Take(count: index / MapLayout.LegendColumns).Sum(),
                width: MapLayout.LegendWidth, height: legendRows[index / MapLayout.LegendColumns]))];
        foreach ((Label label, InventoryModelRect cell) in legend.Zip(second: _legend))
        {
            Place(label: label, at: cell with { X = cell.X + LegendPicture, Width = cell.Width - LegendPicture });
        }

        Place(label: note, at: places.Note);
        _places = places;
        _picture.CustomMinimumSize = new Vector2(x: 0, y: places.BodyHeight);
        _scroll.VerticalScrollMode = places.Scrolls ? ScrollContainer.ScrollMode.Auto
                : ScrollContainer.ScrollMode.Disabled;
    }

    /// <summary>
    /// Adds one line for each player. A long name ends in an ellipsis; the number in front of it always stays. The own
    /// line has its own node name, so a check can ask for its whole text.
    /// </summary>
    private void AddNames(ImmutableArray<MapMarker> lanes, MapLayout places)
    {
        _context.Gateway.RequireThread();
        _names.Clear();
        foreach (MapMarker lane in lanes)
        {
            Label label = _layout.Caption(parent: _picture, text: MapModel.LaneName(copy: _context.Copy, player: lane),
                    height: MapLayout.LaneHeight);
            label.Name = (lane.Own ? "Own_" : "Player_") + lane.Slot.ToString(provider: CultureInfo.InvariantCulture);
            (float width, bool cut) = FoundationCampInteraction.Fit(measured: label.GetCombinedMinimumSize().X,
                    available: MapLayout.LaneTextWidth(own: lane.Own));
            if (cut)
            {
                label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            }

            Place(label: label, at: places.Lanes with
            {
                Y = places.Lanes.Y + (_names.Count * MapLayout.LaneHeight),
                Width = (int)Math.Ceiling(a: width),
                Height = MapLayout.LaneHeight,
            });
            _names.Add(item: label);
        }
    }

    /// <summary>
    /// Adds a label that wraps at a width. It enters the tree unwrapped, because the engine keeps the height of one
    /// word per line for a label that enters wrapped and without a width. The engine also keeps the width of the
    /// unwrapped text as the smallest one until it is asked to measure again; then every text would count as one line.
    /// </summary>
    private Label Text(string name, string text, int width)
    {
        _context.Gateway.RequireThread();
        Label label = _layout.Caption(parent: _picture, text: text, height: MapLayout.TextLine);
        label.Name = name;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.UpdateMinimumSize();
        label.Size = new Vector2(x: width, y: MapLayout.TextLine);
        return label;
    }

    private int Height(Label label)
    {
        _context.Gateway.RequireThread();
        return label.GetLineCount() * MapLayout.TextLine;
    }

    /// <summary>Puts a label to a place of the frame; the body begins below the header.</summary>
    private void Place(Label label, InventoryModelRect at)
    {
        _context.Gateway.RequireThread();
        _layout.Put(control: label, frame: at with { Y = at.Y - MapLayout.HeaderBottom });
    }

    private void Draw()
    {
        _context.Gateway.RequireThread();
        if (_places is not { } places || _shown is not { } content)
        {
            return;
        }

        _picture.DrawSetTransform(position: new Vector2(x: 0, y: -MapLayout.HeaderBottom));
        var band = new Rect2(x: places.Band.X, y: places.Band.Y, width: places.Band.Width,
                height: places.Band.Height);
        _painter.Land(target: _picture, area: band, content: content, sizes: MapSizes.Band);
        ImmutableArray<MapMarker> lanes = MapModel.Lanes(content: content);
        for (int row = 0; row < lanes.Length; row++)
        {
            _picture.DrawRect(rect: new Rect2(x: places.Lanes.X, y: places.Lanes.Y + (row * MapLayout.LaneHeight) + 1,
                    width: places.Lanes.Width, height: MapLayout.LaneHeight - 2), color: StylePalette.Button);
        }

        for (int row = 0; row < lanes.Length; row++)
        {
            MapMarker lane = lanes[index: row];
            var middle = new Vector2(x: MapPainter.At(x: lane.X),
                    y: places.Lanes.Y + ((row + 0.5f) * MapLayout.LaneHeight));
            _picture.DrawRect(rect: new Rect2(x: middle.X - (MapPainter.Line / 2), y: band.End.Y,
                    width: MapPainter.Line, height: middle.Y - band.End.Y), color: _painter.Colour(slot: lane.Slot));
            _painter.Token(target: _picture, center: middle, slot: lane.Slot, own: lane.Own);
        }

        foreach ((InventoryModelRect cell, (string kind, _)) in _legend.Zip(second: MapModel.Legend))
        {
            _painter.Sample(target: _picture, kind: kind, center: new Vector2(x: cell.X + (LegendPicture / 2f) - 4,
                    y: cell.Y + (cell.Height / 2f)), slot: _slot);
        }
    }
}
