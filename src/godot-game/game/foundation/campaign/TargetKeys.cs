using KingdomZombies.Foundation.Controls;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Decides what a button does while the list of targets is open. Every release and the two directions of walking go on
/// to the world. Everything else is taken, so no button starts an attack or opens a window.
/// </summary>
internal static class TargetKeys
{
    /// <summary>Gets what a key does. The arrows, Enter and Space belong to the list, also when an action has them.
    /// </summary>
    /// <param name="key">The label of the key and its place on the keyboard.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <param name="echo">Whether it is only the repeat of a held key.</param>
    /// <param name="bindings">The buttons in use.</param>
    internal static TargetKey Of((int label, int code) key, bool pressed, bool echo, ControlBindings bindings)
    {
        TargetKey owner = !pressed ? TargetKey.World : key.label switch
        {
            ControlButton.Escape => TargetKey.Close,
            ControlButton.UpArrow => TargetKey.Up,
            ControlButton.DownArrow => TargetKey.Down,
            ControlButton.Enter or ControlButton.KeypadEnter or ControlButton.Space => TargetKey.Choose,
            _ => Bound(action: bindings.InWorld(code: key.code)),
        };
        return echo && owner is not TargetKey.World ? TargetKey.Taken : owner;
    }

    /// <summary>
    /// Gets what a mouse button does. The left one always points at a row or beside the list, whatever action has it.
    /// The engine sends a notch of the wheel as a press and a release at once. Only the press scrolls, and the world
    /// gets neither.
    /// </summary>
    internal static TargetKey OfMouse(int button, bool pressed, ControlBindings bindings)
    {
        return button switch
        {
            ControlButton.WheelUp or ControlButton.WheelDown when !pressed => TargetKey.Taken,
            ControlButton.WheelUp => TargetKey.ScrollUp,
            ControlButton.WheelDown => TargetKey.ScrollDown,
            _ when !pressed => TargetKey.World,
            ControlButton.LeftMouse => TargetKey.Point,
            _ => Bound(action: bindings.InWorld(code: button)),
        };
    }

    private static TargetKey Bound(ControlAction? action)
    {
        return action switch
        {
            ControlAction.Interact => TargetKey.Choose,
            ControlAction.MoveLeft or ControlAction.MoveRight => TargetKey.World,
            _ => TargetKey.Taken,
        };
    }
}
