using System.Linq;
using Godot;

namespace KingdomZombies.Foundation.Controls;

/// <summary>Reads the codes of <see cref="ControlButton"/> from the engine's events and devices.</summary>
internal static class ControlInput
{
    internal static int Code(InputEventMouseButton mouse)
    {
        return -(int)mouse.ButtonIndex;
    }

    /// <summary>Gets the button that an event presses, or null for a release, a repeat and every other event.</summary>
    internal static int? Pressed(InputEvent input)
    {
        return input switch
        {
            InputEventKey { Pressed: true, Echo: false } key => (int)key.PhysicalKeycode,
            InputEventMouseButton { Pressed: true } mouse => Code(mouse: mouse),
            _ => null,
        };
    }

    /// <summary>Gets whether a button of the binding is down now.</summary>
    internal static bool Held(ControlBinding binding)
    {
        return new[] { binding.Primary, binding.Secondary }.OfType<int>().Any(predicate: Down);
    }

    /// <summary>Gets whether the modifier flags of a click count as the action of the binding.</summary>
    internal static bool Flagged(ControlBinding binding, InputEventMouseButton mouse)
    {
        return binding.Flagged(ctrl: mouse.CtrlPressed, shift: mouse.ShiftPressed, alt: mouse.AltPressed,
                meta: mouse.MetaPressed);
    }

    internal static bool Down(int code)
    {
        return code < 0 ? Input.IsMouseButtonPressed(button: (MouseButton)(-code))
                : Input.IsPhysicalKeyPressed(keycode: (Key)code);
    }
}
