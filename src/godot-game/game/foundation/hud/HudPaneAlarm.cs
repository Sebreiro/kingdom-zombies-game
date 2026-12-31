using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;
using HudState = KingdomZombies.Foundation.Hud.FoundationHudState;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The steady sign of the camp alarm (specification 17.9, Bell): a small dark box with the warning glyph and "Alarm is
/// on". The flag of the public world alone shows it and hides it, so a player that joins during an alarm sees it, and
/// so does a player without a survivor. It lies below the meters, above the place of the camp cues, and in a full
/// screen below the key hints. It lies above the run menu, takes no mouse and never blinks.
/// </summary>
internal sealed class HudPaneAlarm
{
    internal HudPaneAlarm(HudRunScene owner, MainThreadGateway gateway, Control root, string text)
    {
        _owner = owner;
        _gateway = gateway;
        _root = root;
        _text = text;
    }

    /// <summary>
    /// Gets whether the world says that the alarm is on. A missing or a malformed world gives no sign.
    /// </summary>
    internal static bool On(JsonElement? world)
    {
        try
        {
            return CampBellLines.Alarm(world: world) is true;
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    /// Shows or hides the sign as the world says, at its place for the open layer. Call it after the HUD, which knows
    /// whether a full-screen layer is open.
    /// </summary>
    internal void Observe(JsonElement? world)
    {
        _gateway.RequireThread();
        if (!On(world: world))
        {
            Hide();
            return;
        }

        _box ??= Build();
        bool line = _owner.PaneCover.AlarmPlace is not null;
        if (_line != line)
        {
            _line = line;
            Fit(box: _box, line: line);
        }

        Vector2 place = _owner.PaneCover.AlarmPlace is { } covered ? new Vector2(x: covered.X, y: covered.Y)
                : new Vector2(x: _home.X, y: Below());
        _box.ZIndex = _owner.PaneCover.PlateLayer;
        _owner.Place(control: _box, at: new Rect2(position: place, size: _box.Size));
        _box.Visible = true;
    }

    internal void Hide()
    {
        _gateway.RequireThread();
        if (_box is not null)
        {
            _box.Visible = false;
        }
    }

    internal void Remove()
    {
        _gateway.RequireThread();
        _box?.QueueFree();
        _box = null;
    }

    private const float Height = 22;
    private const float TextLeft = 20;
    private const float Margin = 8;

    /// <summary>The widest text. So the sign ends left of the run menu, which stands in the middle.</summary>
    private const float TextWidth = 200;

    /// <summary>
    /// The place in the ordinary HUD: below the notices, which end at 112, and above the camp cues, which begin at 136.
    /// </summary>
    private static readonly Vector2 _home = new(x: 24, y: 113);
    private static readonly string[] _messages = ["CampNotice", "RallyNotice"];
    private readonly HudRunScene _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly string _text;
    private ColorRect? _box;

    /// <summary>The width of the text on one line.</summary>
    private float _whole;

    /// <summary>
    /// Whether the box was measured for the row of a full screen, or null before it was. The text never changes.
    /// </summary>
    private bool? _line;

    /// <summary>
    /// Gets where the sign begins in play. A short message with more lines than ours pushes it down. The names of the
    /// nodes are the link to the messages.
    /// </summary>
    private float Below()
    {
        _gateway.RequireThread();
        return Math.Max(val1: _home.Y, val2: _messages.Select(selector: name => _root.GetNodeOrNull<Control>(path: name)
                is { Visible: true, Modulate.A: > 0 } message ? message.GetRect().End.Y + 1 : 0).Max());
    }

    /// <summary>
    /// Makes the box as wide as its text. A text that is much longer than ours wraps, and in the row of a full screen
    /// it ends with an ellipsis, because the notices stand right of it.
    /// </summary>
    private void Fit(ColorRect box, bool line)
    {
        _gateway.RequireThread();
        Label words = box.GetNode<Label>(path: "Text");
        words.AutowrapMode = line ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart;
        words.TextOverrunBehavior = line ? TextServer.OverrunBehavior.TrimEllipsis
                : TextServer.OverrunBehavior.NoTrimming;
        float width = Math.Min(val1: TextWidth, val2: _whole);
        words.UpdateMinimumSize();
        words.Size = new Vector2(x: width, y: 0);
        words.UpdateMinimumSize();
        float height = Math.Max(val1: Height, val2: words.GetCombinedMinimumSize().Y);
        words.Size = new Vector2(x: width, y: height);
        box.Size = new Vector2(x: TextLeft + width + Margin, y: height);
    }

    /// <summary>Builds the box and measures its text.</summary>
    private ColorRect Build()
    {
        _gateway.RequireThread();
        _owner.Build();
        ColorRect box = _owner.Box(parent: _root, name: "AlarmSign", at: new Rect2(position: _home,
                size: Vector2.Zero));
        box.Theme = _owner.RunArt?.Theme;
        Label glyph = _owner.Text(parent: box, name: "Warning", at: new Rect2(x: 6, y: 0, width: 12, height: Height));
        glyph.Text = HudState.WarningGlyph;
        _owner.Emphasize(label: glyph, active: true);
        Label words = _owner.Text(parent: box, name: "Text", at: new Rect2(x: TextLeft, y: 0, width: 0,
                height: Height));
        words.Text = _text;
        _owner.Emphasize(label: words, active: true);
        _whole = words.GetCombinedMinimumSize().X;
        _line = null;
        return box;
    }
}
