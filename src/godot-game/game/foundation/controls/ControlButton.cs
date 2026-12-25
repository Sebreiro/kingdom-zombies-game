using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// The code of one physical button: the engine's physical keycode of a key, or the negative index of a mouse button.
/// </summary>
internal static class ControlButton
{
    internal const int LeftMouse = -1;
    internal const int RightMouse = -2;
    internal const int MiddleMouse = -3;
    internal const int FourthMouse = -8;
    internal const int FifthMouse = -9;

    /// <summary>The engine marks every key that types no character with this bit.</summary>
    internal const int Special = 4_194_304;
    internal const int Escape = 4_194_305;
    internal const int LeftArrow = 4_194_319;
    internal const int RightArrow = 4_194_321;
    internal const int Shift = 4_194_325;
    internal const int Ctrl = 4_194_326;
    internal const int Meta = 4_194_327;
    internal const int Alt = 4_194_328;

    /// <summary>The engine's code of a key it does not know.</summary>
    internal const int Unknown = 8_388_607;

    /// <summary>Gets the mouse buttons an action can have. The wheel is not one of them: it cannot be held.</summary>
    internal static ImmutableArray<int> Mouse { get; } = [LeftMouse, RightMouse, MiddleMouse, FourthMouse, FifthMouse];

    /// <summary>Gets whether an action can have the button. Escape always cancels or opens the menu.</summary>
    internal static bool Assignable(int code)
    {
        return code is > 0 and < Unknown and not Escape || Mouse.Contains(item: code);
    }
}
