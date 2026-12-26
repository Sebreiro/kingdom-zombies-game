using System;
using System.Collections.Generic;
using System.IO;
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
/// screen below the key hints. It takes no mouse and never blinks.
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
        Vector2 place = _owner.PaneCover.AlarmPlace is { } covered ? new Vector2(x: covered.X, y: covered.Y) : _home;
        _box.ZIndex = _owner.PaneCover.Covered ? HudPaneCover.CoverLayer : HudPaneCover.HudLayer;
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

    /// <summary>
    /// The place in the ordinary HUD: below the notices, which end at 112, and above the camp cues, which begin at 136.
    /// </summary>
    private static readonly Vector2 _home = new(x: 24, y: 113);
    private readonly HudRunScene _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly string _text;
    private ColorRect? _box;

    /// <summary>Builds the box, as wide as its text.</summary>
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
        box.Size = new Vector2(x: TextLeft + words.GetCombinedMinimumSize().X + Margin, y: Height);
        return box;
    }
}
