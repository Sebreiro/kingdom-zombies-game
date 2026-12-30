using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Fight;

/// <summary>How stained a body or a weapon is now, from 0 to 1, and with what.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct FightStain
{
    internal required double Level { get; init; }
    internal required FightColour Colour { get; init; }
}
