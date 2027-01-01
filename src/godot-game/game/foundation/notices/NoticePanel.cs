using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Draws the open notices, the node <c>Notices</c>, above the run menu and below the defeat screen. It decides nothing:
/// the ledger says what shows and the frame says where. The mouse goes through every notice except on Dismiss.
/// </summary>
internal sealed class NoticePanel : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _layer?.QueueFree();
        _layer = null;
        _dismiss = null;
        _boxes.Clear();
        _art?.Dispose();
        _art = null;
    }

    internal NoticePanel(SurfaceContext context)
    {
        _context = context;
        Ledger = new NoticeLedger(measure: Measure);
    }

    /// <summary>Gets all open notices.</summary>
    internal NoticeLedger Ledger { get; }

    /// <summary>
    /// Shows what the ledger has now. Call it in every frame after all other views, also while no world draws, because
    /// a notice goes away in its own time and gives way to a panel in the frame in which the panel opens. The sentence
    /// about a new control, <paramref name="entry"/>, has the left end of the lower band.
    /// </summary>
    internal void Observe(long now, EntryNoticePanel? entry)
    {
        _context.Gateway.RequireThread();
        NoticeFrame frame = Frame();
        InventoryModelRect area = frame.Place is NoticePlace.LowerBand && entry is not null
                ? entry.Settle(band: frame.Area, shared: !Ledger.Empty) : frame.Area;
        ImmutableArray<NoticeRow> rows = Ledger.Show(place: frame.Place, width: area.Width, now: now);
        if (rows.IsEmpty)
        {
            _layer?.Hide();
            _drawn = default;
            return;
        }

        Control layer = _layer ??= Build();
        if (_drawn.area != area || _drawn.rows.IsDefault || !rows.SequenceEqual(second: _drawn.rows))
        {
            _drawn = (area, rows);
            Fill(layer: layer, place: frame.Place, area: area, rows: rows);
        }

        layer.Show();
        _context.KeepInFront(surface: layer);
    }

    /// <summary>Forgets every notice at the end of a run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        Ledger.Clear();
        _drawn = default;
        _layer?.Hide();
        _widths.Clear();
    }

    /// <summary>
    /// Follows a raw event before the menu and the panels, and gets whether it belongs to Dismiss. The button itself
    /// gets it from the engine.
    /// </summary>
    internal bool Takes(InputEvent input)
    {
        _context.Gateway.RequireThread();
        return input switch
        {
            InputEventMouseButton mouse => _press.Takes(button: (int)mouse.ButtonIndex, pressed: mouse.Pressed,
                    over: _dismiss is { } dismiss && dismiss.IsVisibleInTree()
                            && dismiss.GetGlobalRect().HasPoint(point: mouse.Position)),
            InputEventMouseMotion => _press.Moves(),
            _ => false,
        };
    }

    /// <summary>Forgets a press that goes on.</summary>
    internal void LoseFocus()
    {
        _press.Clear();
    }

    private const int Layer = 58;

    /// <summary>Between two notices of a stack, and between the text of one and its upper and lower edge.</summary>
    private const int StackGap = 8;
    private const int TextMargin = 4;

    /// <summary>A clock with one line. A higher one shows a hint about the night.</summary>
    private const float ClockLine = 24;

    /// <summary>The Dismiss button in a stack. A longer word makes it wider.</summary>
    private const float DismissHeight = 36;
    private const float DismissLeast = 96;
    private const float DismissMargin = 8;

    private readonly SurfaceContext _context;
    private readonly List<(Panel box, ColorRect bar, Label text)> _boxes = [];
    private readonly Dictionary<string, int> _widths = [];
    private readonly NoticePress _press = new();
    private FoundationInventoryArt? _art;
    private Control? _layer;
    private Button? _dismiss;
    private (InventoryModelRect area, ImmutableArray<NoticeRow> rows) _drawn;

    /// <summary>Reads what the screen shows from the nodes themselves, so no other view has to know the notices.
    /// </summary>
    private NoticeFrame Frame()
    {
        _context.Gateway.RequireThread();
        Vector2 view = _context.Root.GetViewportRect().Size;
        Control? roster = Shown(path: "Roster");
        Control? alarm = Shown(path: "AlarmSign");
        return new NoticeFrame
        {
            View = ((int)view.X, (int)view.Y),
            Defeat = _context.Workspace.Defeated,
            Covered = (Shown(path: "InventoryWorkspace") ?? Shown(path: "CampWindow")) is not null,
            Map = _context.Workspace.MapOpen,
            Site = Shown(path: "SitePanel") is not null,
            Roster = roster is null ? null : (int)MathF.Ceiling(x: roster.Position.Y + ViewPlaces.RosterDown
                    + roster.GetCombinedMinimumSize().Y),
            Card = Shown(path: "OutcomeCard") is { } card ? (int)card.GetRect().End.Y : null,
            Alarm = alarm is null ? null : (int)MathF.Ceiling(x: alarm.GetRect().End.X),
            TallClock = Shown(path: "RunHud/ClockBackplate") is { Size.Y: > ClockLine },
        };
    }

    /// <summary>Gets a node below the scene root that the player can see now, or null.</summary>
    private Control? Shown(string path)
    {
        _context.Gateway.RequireThread();
        return _context.Root.GetNodeOrNull<Control>(path: path) is { Modulate.A: > 0 } node
                && node.IsVisibleInTree() ? node : null;
    }

    /// <summary>Measures a text in the font of the notices. It keeps the widths, because it runs in each frame.
    /// </summary>
    private int Measure(string text)
    {
        _context.Gateway.RequireThread();
        if (!_widths.TryGetValue(key: text, value: out int width))
        {
            Control layer = _layer ??= Build();
            width = (int)MathF.Ceiling(x: layer.GetThemeFont(name: "font", themeType: "Label").GetStringSize(text: text,
                    fontSize: StyleDecor.NoticeText).X);
            _widths.Add(key: text, value: width);
        }

        return width;
    }

    private Control Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        var layer = new Control
        {
            Name = "Notices",
            Theme = _art.Theme,
            ZIndex = Layer,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
        _context.Root.AddChild(node: layer);
        layer.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _dismiss = AddDismiss(layer: layer);
        return layer;
    }

    /// <summary>
    /// Adds the one control of the notices. It never takes the focus, because a button with the focus stops the
    /// survivor. Its margins are small, so its word fits into the lowest row.
    /// </summary>
    private Button AddDismiss(Control layer)
    {
        _context.Gateway.RequireThread();
        var button = new Button
        {
            Name = "Dismiss",
            Text = _context.Copy.Text(id: "save.dismiss"),
            FocusMode = Control.FocusModeEnum.None,
            MouseFilter = Control.MouseFilterEnum.Stop,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            Visible = false,
        };
        button.AddThemeFontSizeOverride(name: "font_size", fontSize: StyleDecor.NoticeText);
        layer.AddChild(node: button);
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            if (button.GetThemeStylebox(name: state).Duplicate() is StyleBox box)
            {
                box.ContentMarginLeft = box.ContentMarginRight = DismissMargin;
                box.ContentMarginTop = box.ContentMarginBottom = 0;
                button.AddThemeStyleboxOverride(name: state, stylebox: box);
            }
        }

        button.Pressed += Ledger.Dismiss;
        return button;
    }

    /// <summary>
    /// Puts one box for each row, below each other in a stack and side by side in a row. Dismiss hides only when no
    /// row has it, because a button that hides forgets the click that is on it.
    /// </summary>
    private void Fill(Control layer, NoticePlace place, InventoryModelRect area, ImmutableArray<NoticeRow> rows)
    {
        _context.Gateway.RequireThread();
        while (_boxes.Count < rows.Length)
        {
            _boxes.Add(item: AddBox(layer: layer, index: _boxes.Count));
        }

        if (!rows.Any(predicate: row => row.Dismiss))
        {
            _dismiss?.Hide();
        }

        float top = area.Y;
        for (int index = 0; index < _boxes.Count; index++)
        {
            (Panel box, ColorRect bar, Label text) = _boxes[index: index];
            box.Visible = index < rows.Length;
            if (index >= rows.Length)
            {
                continue;
            }

            NoticeRow row = rows[index];
            text.Text = row.Text;
            box.Position = new Vector2(x: area.X + row.Left, y: top);
            if (place is NoticePlace.LowerBand or NoticePlace.Map)
            {
                Line(box: box, text: text, size: new Vector2(x: row.Width, y: area.Height));
                PlaceDismiss(row: row, at: new Rect2(x: box.Position.X + row.Width - NoticeBand.DismissWidth, y: top,
                        width: NoticeBand.DismissWidth, height: area.Height));
            }
            else
            {
                Lines(box: box, text: text, width: row.Width);
                if (row.Dismiss)
                {
                    float width = Measure(text: _context.Copy.Text(id: "save.dismiss")) + (2 * DismissMargin);
                    PlaceDismiss(row: row, at: new Rect2(x: box.Position.X + text.Position.X, y: top + box.Size.Y,
                            width: Math.Clamp(value: width, min: DismissLeast, max: text.Size.X),
                            height: DismissHeight));
                    box.Size += new Vector2(x: 0, y: DismissHeight + (2 * TextMargin));
                }

                top += box.Size.Y + StackGap;
            }

            bar.Color = row.Warning ? StylePalette.WarningTint : StylePalette.Accent;
            bar.Size = new Vector2(x: StyleDecor.NoticeBar, y: box.Size.Y);
        }
    }

    /// <summary>Puts Dismiss into the box of the failed save.</summary>
    private void PlaceDismiss(NoticeRow row, Rect2 at)
    {
        _context.Gateway.RequireThread();
        if (row.Dismiss && _dismiss is { } button)
        {
            button.Position = at.Position;
            button.Size = at.Size;
            button.Show();
        }
    }

    /// <summary>
    /// Puts the text of a box into one line, for a row. Words that are longer than the box end with an ellipsis; ours
    /// always fit.
    /// </summary>
    private void Line(Panel box, Label text, Vector2 size)
    {
        _context.Gateway.RequireThread();
        float margin = (NoticeBand.BoxMargin - StyleDecor.NoticeBar) / 2;
        text.AutowrapMode = TextServer.AutowrapMode.Off;
        text.Position = new Vector2(x: StyleDecor.NoticeBar + margin, y: 0);
        text.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        text.UpdateMinimumSize();
        float whole = text.GetMinimumSize().X;
        float room = size.X - text.Position.X - margin;
        if (whole > room)
        {
            text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            text.UpdateMinimumSize();
        }

        text.Size = new Vector2(x: Math.Min(val1: whole, val2: room), y: size.Y);
        box.Size = size;
    }

    /// <summary>Wraps the text of a box of a stack. A text that needs more lines makes its box higher.</summary>
    private void Lines(Panel box, Label text, float width)
    {
        _context.Gateway.RequireThread();
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        text.Position = new Vector2(x: StyleDecor.NoticeBar + StyleDecor.NoticeMargin, y: TextMargin);
        text.UpdateMinimumSize();
        text.Size = new Vector2(x: width - text.Position.X - StyleDecor.NoticeMargin, y: 0);
        text.Size = new Vector2(x: text.Size.X, y: MathF.Max(x: StyleDecor.NoticeHeight - (2 * TextMargin),
                y: text.GetLineCount() * text.GetLineHeight()));
        box.Size = new Vector2(x: width, y: text.Size.Y + (2 * TextMargin));
    }

    private (Panel box, ColorRect bar, Label text) AddBox(Control layer, int index)
    {
        _context.Gateway.RequireThread();
        var box = new Panel { Name = "Box" + index, MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeStyleboxOverride(name: "panel", stylebox: StyleDecor.NoticeBox(gateway: _context.Gateway));
        layer.AddChild(node: box);
        layer.MoveChild(childNode: box, toIndex: index);
        var bar = new ColorRect { Name = "Bar", MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddChild(node: bar);
        var text = new Label
        {
            Name = "Text",
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center,
        };
        text.AddThemeFontSizeOverride(name: "font_size", fontSize: StyleDecor.NoticeText);
        text.AddThemeColorOverride(name: "font_color", color: StylePalette.Text);
        box.AddChild(node: text);
        return (box, bar, text);
    }
}
