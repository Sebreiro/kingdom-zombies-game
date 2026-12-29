using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Draws the open notices, the node <c>Notices</c>, above the run menu and below the defeat screen. It decides nothing:
/// the ledger says what shows. The mouse goes through every notice.
/// </summary>
internal sealed class NoticePanel : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _layer?.QueueFree();
        _layer = null;
        _boxes.Clear();
        _art?.Dispose();
        _art = null;
    }

    internal NoticePanel(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets all open notices.</summary>
    internal NoticeLedger Ledger { get; } = new();

    /// <summary>
    /// Shows what the ledger has now. Call it in every frame after all other views, also while no world draws, because
    /// a notice goes away in its own time.
    /// </summary>
    internal void Observe(long now)
    {
        _context.Gateway.RequireThread();
        ImmutableArray<NoticeRow> rows = Ledger.Show(place: NoticePlace.Stack, width: StackWidth, now: now);
        if (rows.IsEmpty)
        {
            _layer?.Hide();
            _drawn = rows;
            return;
        }

        Control layer = _layer ??= Build();
        if (!rows.SequenceEqual(second: _drawn))
        {
            _drawn = rows;
            Fill(layer: layer, rows: rows);
        }

        layer.Show();
        _context.KeepInFront(surface: layer);
    }

    /// <summary>Forgets every notice at the end of a run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        Ledger.Clear();
        _drawn = [];
        _layer?.Hide();
    }

    private const int Layer = 58;
    private const int StackLeft = 984;
    private const int StackTop = 12;
    private const int StackWidth = 272;

    /// <summary>Between two notices of a stack, and between the text of one and its upper and lower edge.</summary>
    private const int StackGap = 8;
    private const int TextMargin = 4;

    private readonly SurfaceContext _context;
    private readonly List<(Panel box, Label text)> _boxes = [];
    private FoundationInventoryArt? _art;
    private Control? _layer;
    private ImmutableArray<NoticeRow> _drawn = [];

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
        return layer;
    }

    /// <summary>
    /// Puts one box for each row below the last one. A text that needs more lines makes its box higher.
    /// </summary>
    private void Fill(Control layer, ImmutableArray<NoticeRow> rows)
    {
        _context.Gateway.RequireThread();
        while (_boxes.Count < rows.Length)
        {
            _boxes.Add(item: AddBox(layer: layer, index: _boxes.Count));
        }

        float top = StackTop;
        for (int index = 0; index < _boxes.Count; index++)
        {
            (Panel box, Label text) = _boxes[index: index];
            box.Visible = index < rows.Length;
            if (index >= rows.Length)
            {
                continue;
            }

            NoticeRow row = rows[index];
            text.Text = row.Text;
            text.Position = new Vector2(x: StyleDecor.NoticeBar + StyleDecor.NoticeMargin, y: TextMargin);
            text.UpdateMinimumSize();
            text.Size = new Vector2(x: row.Width - text.Position.X - StyleDecor.NoticeMargin, y: 0);
            text.Size = new Vector2(x: text.Size.X, y: Math.Max(val1: StyleDecor.NoticeHeight - (2 * TextMargin),
                    val2: text.GetLineCount() * text.GetLineHeight()));
            box.Position = new Vector2(x: StackLeft, y: top);
            box.Size = new Vector2(x: row.Width, y: text.Size.Y + (2 * TextMargin));
            top += box.Size.Y + StackGap;
        }
    }

    private (Panel box, Label text) AddBox(Control layer, int index)
    {
        _context.Gateway.RequireThread();
        var box = new Panel { Name = "Box" + index, MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeStyleboxOverride(name: "panel", stylebox: StyleDecor.NoticeBox(gateway: _context.Gateway));
        layer.AddChild(node: box);
        var text = new Label
        {
            Name = "Text",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            VerticalAlignment = VerticalAlignment.Center,
        };
        text.AddThemeFontSizeOverride(name: "font_size", fontSize: StyleDecor.NoticeText);
        text.AddThemeColorOverride(name: "font_color", color: StylePalette.Text);
        box.AddChild(node: text);
        box.Draw += () => box.DrawRect(rect: new Rect2(x: 0, y: 0, width: StyleDecor.NoticeBar, height: box.Size.Y),
                color: StylePalette.Accent);
        return (box, text);
    }
}
