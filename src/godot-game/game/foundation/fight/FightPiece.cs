using System;
using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// One flying or lying piece. Its way follows from its start alone, so it needs no steps: a slow frame and a fast one
/// show it at the same place. Places are pixels of the world layer and speeds pixels in a millisecond.
/// </summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct FightPiece
{
    internal required FightPieceKind Kind { get; init; }
    internal required double X { get; init; }
    internal required double Y { get; init; }
    internal double SpeedX { get; init; }
    internal double SpeedY { get; init; }

    /// <summary>Gets the gravity that pulls it, in pixels in a millisecond squared.</summary>
    internal double Gravity { get; init; }

    /// <summary>
    /// Gets how fast the air stops it on its way to the side, as a share in a millisecond. A small drop leaves the
    /// wound fast and then hardly gets on, which keeps a spray together. The fall does not know
    /// the air, so the moment of the landing stays a simple number.
    /// </summary>
    internal double Drag { get; init; }

    /// <summary>Gets the radius, or the half thickness of a spark or a fibre.</summary>
    internal required double Size { get; init; }
    internal required double At { get; init; }
    internal required double Length { get; init; }
    internal required double Opacity { get; init; }
    internal required FightColour Colour { get; init; }

    internal double Ends => At + Length;

    /// <summary>Gets the place at an age in milliseconds.</summary>
    internal (double x, double y) Place(double age)
    {
        double way = Drag > 0 ? (1 - Math.Exp(d: -Drag * age)) / Drag : age;
        return (X + (SpeedX * way), Y + (SpeedY * age) + (Gravity * age * age / 2));
    }

    /// <summary>Gets the speed at an age, in pixels in a millisecond.</summary>
    internal (double x, double y) Moves(double age)
    {
        return (SpeedX * Math.Exp(d: -Drag * age), SpeedY + (Gravity * age));
    }
}
