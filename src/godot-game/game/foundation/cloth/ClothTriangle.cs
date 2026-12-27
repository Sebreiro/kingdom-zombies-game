using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>Says whether a place is inside a triangle, whichever way round its corners run.</summary>
internal static class ClothTriangle
{
    internal static bool Holds(Vector2 at, Vector2 first, Vector2 second, Vector2 third)
    {
        float one = Turn(from: first, to: second, at: at);
        float two = Turn(from: second, to: third, at: at);
        float three = Turn(from: third, to: first, at: at);
        return (one >= 0 && two >= 0 && three >= 0) || (one <= 0 && two <= 0 && three <= 0);
    }

    private static float Turn(Vector2 from, Vector2 to, Vector2 at)
    {
        return ((to.X - from.X) * (at.Y - from.Y)) - ((to.Y - from.Y) * (at.X - from.X));
    }
}
