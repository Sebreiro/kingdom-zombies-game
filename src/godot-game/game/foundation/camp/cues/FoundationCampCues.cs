using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Cue = KingdomZombies.Foundation.Camp.Cues.CampCue;
using CueKind = KingdomZombies.Foundation.Camp.Cues.CampCueKind;
using Inside = KingdomZombies.Foundation.Camp.Cues.CampInsideLabel;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Draws the world cues on a screen-space overlay (UIC-11): work bars, waiting markers and interruption cues from the
/// engine-free <see cref="FoundationCampCueState"/>, and the number of people inside each building from
/// <see cref="CampInsideLabel"/>, on a layer above world art and the rally prompt and below the HUD and every
/// panel (<see cref="CampCueStyle.Layer"/>). Cues take no input; every label is TXT-01 copy through the root's single
/// camp copy instance (D-23).
/// </summary>
internal sealed class FoundationCampCues : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Reset();
        _layer?.GetParent()?.RemoveChild(node: _layer);
        _layer?.QueueFree();
        _layer = null;
    }

    internal FoundationCampCues(Control root, MainThreadGateway gateway, FoundationCampCopy copy)
    {
        _root = root;
        _gateway = gateway;
        _copy = copy;
    }

    /// <summary>
    /// Gets the visible cues as <c>{Kind}:{Subject}</c> (frames.ndjson evidence), also of a person for whom the label
    /// of another one speaks. The labels of the people inside are no cues and are not in it.
    /// </summary>
    internal IReadOnlyList<string> Visible => _visible.AsReadOnly();

    /// <summary>Gets the started one-shot cues (<c>{EventId}:{Kind}:{Subject}</c>).</summary>
    internal IReadOnlyList<string> Shown => _state.Shown;

    /// <summary>
    /// Builds the cues of the readback with the world node's screen offset and reconciles one Cue_ control per cue
    /// that is not shared and one Inside_ control per building with people inside. Without a world, art or a valid
    /// public world the overlay hides.
    /// </summary>
    internal void Observe(FoundationRunReadback? readback, Node2D? world, string? local,
            CampArtCatalog? art, double viewportWidth)
    {
        _gateway.RequireThread();
        if (readback?.World is not { } data || world is null || art is null)
        {
            Hide();
            return;
        }

        ImmutableArray<Cue> cues;
        ImmutableArray<Inside> labels;
        try
        {
            ImmutableArray<Rect> names = Names(world: world);
            cues = _state.Build(copy: _copy, world: data, local: local, worldOffsetX: world.Position.X,
                    viewportWidth: viewportWidth, sessionId: readback.Roster.SessionId, art: art, names: names);
            labels = Inside.Build(copy: _copy, world: data, worldOffsetX: world.Position.X,
                    viewportWidth: viewportWidth, art: art, taken: cues.Select(selector: cue => cue.Frame)
                            .Concat(second: names));
        }
        catch (InvalidDataException)
        {
            Hide();
            return;
        }

        Control layer = Layer();
        layer.Visible = true;
        _visible.Clear();
        var present = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (Cue cue in cues)
        {
            _visible.Add(item: cue.Key);
            if (cue.Shared)
            {
                continue;
            }

            _ = present.Add(item: cue.Key);
            Apply(entry: Controls(layer: layer, cue: cue), cue: cue);
        }

        foreach (Inside label in labels)
        {
            _ = present.Add(item: label.Key);
            Apply(layer: layer, label: label);
        }

        foreach (string key in _entries.Keys.Where(predicate: key => !present.Contains(item: key)).ToArray())
        {
            Remove(key: key);
        }
    }

    /// <summary>Hides the overlay and frees its cue controls; the once-per-event state is kept.</summary>
    internal void Hide()
    {
        _gateway.RequireThread();
        foreach (string key in _entries.Keys.ToArray())
        {
            Remove(key: key);
        }

        _visible.Clear();
        if (_layer is not null)
        {
            _layer.Visible = false;
        }
    }

    /// <summary>Hides the overlay and forgets every handled event and started cue.</summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        Hide();
        _state.Reset();
    }

    private const int LabelHeight = 22;

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly FoundationCampCueState _state = new();
    private readonly Dictionary<string, Entry> _entries = new(comparer: StringComparer.Ordinal);
    private readonly List<string> _visible = [];
    private Control? _layer;

    private static string NodeName(string key)
    {
        return key.Replace(oldChar: ':', newChar: '_').Replace(oldChar: '.', newChar: '_');
    }

    /// <summary>Gets the full-rect CampCues layer (no input), created on first use.</summary>
    private Control Layer()
    {
        _gateway.RequireThread();
        if (_layer is not null)
        {
            return _layer;
        }

        _layer = new Control
        {
            Name = "CampCues",
            ZIndex = CampCueStyle.Layer,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _layer.SetAnchorsPreset(preset: Control.LayoutPreset.FullRect);
        _root.AddChild(node: _layer);
        return _layer;
    }

    /// <summary>
    /// Gets a cue's controls, created when missing: an opaque dark backplate, the 16 px label and, for a work bar,
    /// the 80 × 8 track and fill; for a marker, the 16 px glyph.
    /// </summary>
    private Entry Controls(Control layer, Cue cue)
    {
        _gateway.RequireThread();
        if (_entries.TryGetValue(key: cue.Key, value: out Entry? entry) && entry.Work == (cue.Kind is CueKind.Work))
        {
            return entry;
        }

        Remove(key: cue.Key);
        var panel = new ColorRect
        {
            Name = "Cue_" + NodeName(key: cue.Key),
            Color = Color.FromHtml(rgba: CampCueStyle.Backplate),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        layer.AddChild(node: panel);
        Label label = Text(parent: panel, name: "Label");
        Label? glyph = cue.Kind is CueKind.Work ? null : Text(parent: panel, name: "Glyph");
        ColorRect? track = cue.Kind is CueKind.Work ? Fill(parent: panel, name: "Track",
                color: CampCueStyle.Track) : null;
        ColorRect? fill = track is null ? null : Fill(parent: track, name: "Fill", color: CampCueStyle.Cream);
        entry = new Entry(panel: panel, label: label, glyph: glyph, track: track, fill: fill,
                work: cue.Kind is CueKind.Work);
        _entries[cue.Key] = entry;
        return entry;
    }

    /// <summary>Places one cue's frame, texts, emphasis colour and bar fill (UA-7, UA-13).</summary>
    private void Apply(Entry entry, Cue cue)
    {
        _gateway.RequireThread();
        entry.Panel.Position = new Vector2(x: cue.Frame.X, y: cue.Frame.Y);
        entry.Panel.Size = new Vector2(x: cue.Frame.Width, y: cue.Frame.Height);
        entry.Label.Text = cue.Label;
        entry.Label.Modulate = Color.FromHtml(rgba: cue.Emphasis ? CampCueStyle.Emphasis : CampCueStyle.Cream);
        if (entry.Glyph is { } glyph)
        {
            glyph.Text = cue.Glyph ?? "";
            glyph.Modulate = entry.Label.Modulate;
            Place(control: glyph, x: 8, y: (cue.Frame.Height - LabelHeight) / 2, width: 16);
            Place(control: entry.Label, x: 24, y: (cue.Frame.Height - LabelHeight) / 2, width: cue.Frame.Width - 28);
            return;
        }

        (int width, int height) = CampCueStyle.BarTrack;
        Place(control: entry.Label, x: 8, y: 2, width: cue.Frame.Width - 16);
        if (entry.Track is { } track && entry.Fill is { } fill)
        {
            track.Position = new Vector2(x: (cue.Frame.Width - width) / 2, y: cue.Frame.Height - height - 6);
            track.Size = new Vector2(x: width, y: height);
            fill.Color = Color.FromHtml(rgba: cue.Fill ?? CampCueStyle.Cream);
            fill.Position = Vector2.Zero;
            fill.Size = new Vector2(x: (float)(width * Math.Clamp(value: cue.Fraction ?? 0, min: 0, max: 1)),
                    y: height);
        }
    }

    /// <summary>
    /// Shows the people inside one building: the backplate and the 16 px text of a cue, without a glyph or a bar.
    /// </summary>
    private void Apply(Control layer, Inside label)
    {
        _gateway.RequireThread();
        if (!_entries.TryGetValue(key: label.Key, value: out Entry? entry))
        {
            ColorRect panel = Fill(parent: layer, name: NodeName(key: label.Key), color: CampCueStyle.Backplate);
            entry = new Entry(panel: panel, label: Text(parent: panel, name: "Label"), glyph: null, track: null,
                    fill: null, work: false);
            entry.Label.Modulate = Color.FromHtml(rgba: CampCueStyle.Cream);
            _entries.Add(key: label.Key, value: entry);
        }

        entry.Panel.Position = new Vector2(x: label.Frame.X, y: label.Frame.Y);
        entry.Panel.Size = new Vector2(x: label.Frame.Width, y: label.Frame.Height);
        entry.Label.Text = label.Text;
        Place(control: entry.Label, x: 8, y: (label.Frame.Height - LabelHeight) / 2, width: label.Frame.Width - 16);
    }

    /// <summary>
    /// Gets the screen frames of the names over the players, which the world draws below this layer: neither a cue nor
    /// a label of the people inside may hide one.
    /// </summary>
    private ImmutableArray<Rect> Names(Node2D world)
    {
        _gateway.RequireThread();
        ImmutableArray<Rect>.Builder names = ImmutableArray.CreateBuilder<Rect>();
        foreach (Node child in world.GetChildren())
        {
            if (child is Node2D { Visible: true } && child.GetNodeOrNull<Label>(path: "Marker") is { } marker
                    && marker.Visible)
            {
                Rect2 frame = marker.GetGlobalRect();
                (Vector2 from, Vector2 size) = (frame.Position.Floor(), frame.Size.Ceil());
                names.Add(item: new Rect(x: (int)from.X, y: (int)from.Y, width: (int)size.X, height: (int)size.Y));
            }
        }

        return names.ToImmutable();
    }

    private Label Text(Control parent, string name)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipText = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        parent.AddChild(node: label);
        return label;
    }

    private ColorRect Fill(Control parent, string name, string color)
    {
        _gateway.RequireThread();
        var rect = new ColorRect
        {
            Name = name,
            Color = Color.FromHtml(rgba: color),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        parent.AddChild(node: rect);
        return rect;
    }

    private void Place(Control control, int x, int y, int width)
    {
        _gateway.RequireThread();
        control.Position = new Vector2(x: x, y: y);
        control.Size = new Vector2(x: width, y: LabelHeight);
    }

    private void Remove(string key)
    {
        _gateway.RequireThread();
        if (_entries.Remove(key: key, value: out Entry? entry))
        {
            entry.Panel.GetParent()?.RemoveChild(node: entry.Panel);
            entry.Panel.QueueFree();
        }
    }

    /// <summary>One cue's controls.</summary>
    private sealed record Entry
    {
        internal Entry(ColorRect panel, Label label, Label? glyph, ColorRect? track, ColorRect? fill, bool work)
        {
            Panel = panel;
            Label = label;
            Glyph = glyph;
            Track = track;
            Fill = fill;
            Work = work;
        }

        internal ColorRect Panel { get; }
        internal Label Label { get; }
        internal Label? Glyph { get; }
        internal ColorRect? Track { get; }
        internal ColorRect? Fill { get; }
        internal bool Work { get; }
    }
}
