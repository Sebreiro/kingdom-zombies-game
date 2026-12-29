using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation;

/// <summary>
/// Tracks the held keys and mouse buttons without owning any simulation state. The bindings decide what they mean.
/// </summary>
internal sealed class FoundationInput
{
    internal FoundationInput(ControlSettings? controls = null)
    {
        Controls = controls ?? new ControlSettings();
    }

    /// <summary>Gets the buttons of this computer, which every reader of a gameplay button asks.</summary>
    internal ControlSettings Controls { get; }

    /// <summary>Gets the normalized direction, treating both buttons of a direction as one.</summary>
    internal int Direction => (Held(action: ControlAction.MoveRight) ? 1 : 0)
            - (Held(action: ControlAction.MoveLeft) ? 1 : 0);

    /// <summary>Gets whether the last physical transition was a fresh unblocked press.</summary>
    internal bool FreshPress { get; private set; }
    internal bool Gameplay => _gameplay;

    /// <summary>Gets whether an attack button is held since a fresh press in the world.</summary>
    internal bool AttackHeld => Held(action: ControlAction.Attack);

    /// <summary>
    /// Gets who gets a key. A key that works inside menus belongs to the open screen, also when the player gave it to
    /// an action; only the key of the map still closes the open map. For a player who watches the others it belongs to
    /// his card, unless a control outside the card has the focus. A key that was down while a screen opened or closed
    /// starts nothing until its release.
    /// </summary>
    /// <param name="key">The label of the key, which the controls of a screen read, and its place on the keyboard,
    /// which an action has.</param>
    /// <param name="screen">Whether a screen or a panel covers the world.</param>
    /// <param name="map">Whether the large map is that screen.</param>
    /// <param name="card">Whether the spectator card shows and no control outside it has the focus.</param>
    internal KeyOwner Owner((int label, int code) key, bool screen, bool map, bool card)
    {
        bool closes = map && Controls.Current.InWorld(code: key.code) is ControlAction.Map;
        if (!ControlButton.MenuKeys.Contains(item: key.label) || !(screen ? !closes : card))
        {
            return KeyOwner.World;
        }

        return _blocked.Contains(item: key.code) ? KeyOwner.Nobody : KeyOwner.Screen;
    }

    internal static bool WorldAllowed(bool alive, bool focused, bool popup, bool panel, bool guiFocused)
    {
        return alive && focused && !popup && !panel && !guiFocused;
    }

    internal bool Held(int key)
    {
        return _gameplay && _held.Contains(item: key);
    }

    /// <summary>Gets whether any button of the action is held.</summary>
    internal bool Held(ControlAction action)
    {
        ControlBinding binding = Controls.Current.Of(action: action);
        return (binding.Primary is { } primary && Held(key: primary))
                || (binding.Secondary is { } secondary && Held(key: secondary));
    }

    internal void QueueJump()
    {
        _jump |= _gameplay && FreshPress;
    }

    internal bool TakeJump()
    {
        bool jump = _jump;
        _jump = false;
        return jump;
    }

    /// <summary>
    /// Records a mouse button, whose fresh press waits for the control under the pointer to take it. The wheel is no
    /// button.
    /// </summary>
    internal void Mouse(bool pressed, int button = ControlButton.LeftMouse)
    {
        if (!ControlButton.Mouse.Contains(item: button))
        {
            return;
        }

        Set(key: button, pressed: pressed);
        _click = pressed && _gameplay && FreshPress ? button : null;
    }

    /// <summary>Takes the waiting press of a mouse button once. Only a press that lands on the world counts.</summary>
    internal bool TakeClick(bool world, int button = ControlButton.LeftMouse)
    {
        bool click = world && _gameplay && _click == button;
        _click = null;
        return click;
    }

    /// <summary>
    /// Takes the waiting press of a mouse button once and gets the action it starts in the world. A player without the
    /// world input, who watches the others, can only open the map.
    /// </summary>
    internal ControlAction? TakeAction(bool world, int button)
    {
        bool fresh = FreshPress && !_gameplay && world;
        bool click = TakeClick(world: world, button: button);
        ControlAction? action = Controls.Current.InWorld(code: button);
        return click || (fresh && action is ControlAction.Map) ? action : null;
    }

    internal static (decimal x, decimal y)? Aim(double localX, double localY, long origin, long ground)
    {
        double x = origin + localX * 1000 / 16;
        double y = ground + (WorldCamera.GroundWorldPixels - localY) * 1000 / 16;
        return double.IsFinite(d: x) && double.IsFinite(d: y) && x is >= -1000000000 and <= 1000000000
                && y is >= -1000000000 and <= 1000000000 ? ((decimal)x, (decimal)y) : null;
    }

    /// <summary>Closes held commands whenever a different screen takes input ownership.</summary>
    internal void SetContext(bool gameplay)
    {
        if (_gameplay != gameplay)
        {
            Clear();
            _gameplay = gameplay;
        }
    }

    /// <summary>
    /// Follows whether a screen covers the world. A key that is down when a screen opens or closes starts nothing more
    /// until its release, also for a player who only watches.
    /// </summary>
    internal void SetScreen(bool open)
    {
        if (_screen != open)
        {
            _screen = open;
            Clear();
        }
    }

    /// <summary>Records a fresh physical key transition.</summary>
    internal void Set(int key, bool pressed)
    {
        FreshPress = false;
        if (pressed)
        {
            FreshPress = !_blocked.Contains(item: key) && _held.Add(item: key);
        }
        else
        {
            _held.Remove(item: key);
            _blocked.Remove(item: key);
        }
    }

    /// <summary>
    /// Lets go of every recorded key that is not down any more: while another window has the focus, this one gets no
    /// release. It asks for whatever was recorded, so no key can be missing from a list. Mouse buttons are no keys.
    /// </summary>
    internal void Release(Func<int, bool> down)
    {
        foreach (int key in _held.Concat(second: _blocked).Where(predicate: key => key > 0
                && !down(arg: key)).ToArray())
        {
            Set(key: key, pressed: false);
        }
    }

    /// <summary>Closes all held commands at a focus or scene lifetime boundary.</summary>
    internal void Clear()
    {
        _blocked.UnionWith(other: _held);
        _held.Clear();
        FreshPress = false;
        _jump = false;
        _click = null;
    }

    private readonly HashSet<int> _held = [];
    private readonly HashSet<int> _blocked = [];
    private bool _gameplay = true;
    private bool _screen;
    private bool _jump;
    private int? _click;
}
