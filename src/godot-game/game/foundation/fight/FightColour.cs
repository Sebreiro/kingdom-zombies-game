using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Fight;

/// <summary>A colour of the fight effects, each part from 0 to 1.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct FightColour
{
    internal required double Red { get; init; }
    internal required double Green { get; init; }
    internal required double Blue { get; init; }

    /// <summary>Gets a colour between this one and another. At 0 it is this one, at 1 the other.</summary>
    internal FightColour Toward(FightColour other, double share)
    {
        return new FightColour
        {
            Red = Red + ((other.Red - Red) * share),
            Green = Green + ((other.Green - Green) * share),
            Blue = Blue + ((other.Blue - Blue) * share),
        };
    }

    /// <summary>Gets the same colour with more or less light.</summary>
    internal FightColour Lit(double factor)
    {
        return new FightColour { Red = Red * factor, Green = Green * factor, Blue = Blue * factor };
    }
}
