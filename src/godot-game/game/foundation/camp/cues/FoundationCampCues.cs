using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Cue = KingdomZombies.Foundation.Camp.Cues.FoundationCampCueState.Cue;
using CueKind = KingdomZombies.Foundation.Camp.Cues.FoundationCampCueState.CueKind;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Draws the world cues on a screen-space overlay (UIC-11): work bars, waiting markers and interruption cues from the
/// engine-free <see cref="FoundationCampCueState"/>, on a layer above world art and below the HUD (z 10, under the
/// HUD's 15) and every panel (z 50). Cues take no input; every label is TXT-01 copy through the root's single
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

    /// <summary>Gets the visible cues as <c>{Kind}:{Subject}</c> (frames.ndjson evidence).</summary>
    internal IReadOnlyList<string> Visible => _visible.AsReadOnly();

    /// <summary>Gets the started one-shot cues (<c>{EventId}:{Kind}:{Subject}</c>).</summary>
    internal IReadOnlyList<string> Shown => _state.Shown;

    /// <summary>
    /// Builds the cues of the readback with the world node's screen offset and reconciles one Cue_ control per cue.
    /// Without a world, art or a valid public world the overlay hides.
    /// </summary>
    internal void Observe(FoundationRunReadback? readback, Node2D? world, string? local,
            FoundationCampCueState.Art? art, double viewportWidth)
    {
        _gateway.RequireThread();
        if (readback?.World is not { } data || world is null || art is null)
        {
            Hide();
            return;
        }

        ImmutableArray<Cue> cues;
        try
        {
            cues = _state.Build(copy: _copy, world: data, local: local, worldOffsetX: world.Position.X,
                    viewportWidth: viewportWidth, sessionId: readback.Roster.SessionId, art: art);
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
            _ = present.Add(item: cue.Key);
            _visible.Add(item: cue.Key);
            Apply(entry: Controls(layer: layer, cue: cue), cue: cue);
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

    private const int LayerZ = 10;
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
        return "Cue_" + key.Replace(oldChar: ':', newChar: '_').Replace(oldChar: '.', newChar: '_');
    }

    /// <summary>Gets the full-rect CampCues layer (z 10, no input), created on first use.</summary>
    private Control Layer()
    {
        _gateway.RequireThread();
        if (_layer is not null)
        {
            return _layer;
        }

        _layer = new Control { Name = "CampCues", ZIndex = LayerZ, MouseFilter = Control.MouseFilterEnum.Ignore };
        _layer.SetAnchorsPreset(preset: Control.LayoutPreset.FullRect);
        _root.AddChild(node: _layer);
        return _layer;
    }

    /// <summary>
    /// Gets a cue's controls, created when missing: an opaque #18252B backplate, the 16 px label and, for a work bar,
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
            Name = NodeName(key: cue.Key),
            Color = Color.FromHtml(rgba: FoundationCampCueState.Backplate),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        layer.AddChild(node: panel);
        Label label = Text(parent: panel, name: "Label");
        Label? glyph = cue.Kind is CueKind.Work ? null : Text(parent: panel, name: "Glyph");
        ColorRect? track = cue.Kind is CueKind.Work ? Fill(parent: panel, name: "Track",
                color: FoundationCampCueState.Track) : null;
        ColorRect? fill = track is null ? null : Fill(parent: track, name: "Fill", color: FoundationCampCueState.Cream);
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
        entry.Label.Modulate = cue.Emphasis ? Color.FromHtml(rgba: FoundationCampCueState.Emphasis) : Colors.White;
        if (entry.Glyph is { } glyph)
        {
            glyph.Text = cue.Glyph ?? "";
            glyph.Modulate = entry.Label.Modulate;
            Place(control: glyph, x: 8, y: (cue.Frame.Height - LabelHeight) / 2, width: 16);
            Place(control: entry.Label, x: 24, y: (cue.Frame.Height - LabelHeight) / 2, width: cue.Frame.Width - 28);
            return;
        }

        (int width, int height) = FoundationCampCueState.BarTrack;
        Place(control: entry.Label, x: 8, y: 2, width: cue.Frame.Width - 16);
        if (entry.Track is { } track && entry.Fill is { } fill)
        {
            track.Position = new Vector2(x: (cue.Frame.Width - width) / 2, y: cue.Frame.Height - height - 6);
            track.Size = new Vector2(x: width, y: height);
            fill.Color = Color.FromHtml(rgba: cue.Fill ?? FoundationCampCueState.Cream);
            fill.Position = Vector2.Zero;
            fill.Size = new Vector2(x: (float)(width * Math.Clamp(value: cue.Fraction ?? 0, min: 0, max: 1)),
                    y: height);
        }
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
