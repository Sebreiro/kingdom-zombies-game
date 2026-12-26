using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Decides who owns a point near the victory card and what a drag does over it. The inventory reads the mouse before
/// any control, so without this rule an item could drop into a cell that the card covers.
/// </summary>
internal static class OutcomePointer
{
    /// <summary>
    /// Gets whether a point belongs to the card. As in the engine the first pixel row and column are inside, and the
    /// first ones after its right and lower edge are not.
    /// </summary>
    internal static bool Covers(InventoryModelRect card, double x, double y)
    {
        return x >= card.X && x < card.X + card.Width && y >= card.Y && y < card.Y + card.Height;
    }

    /// <summary>
    /// Gets the pointer as the inventory may use it: over the card it is a point outside every cell and slot.
    /// </summary>
    internal static (double x, double y) Allowed(bool covered, double x, double y)
    {
        return covered ? (Nowhere, Nowhere) : (x, y);
    }

    /// <summary>Gets whether slots may be marked for a pointer that <see cref="Allowed"/> gave.</summary>
    internal static bool Marks(double x, double y)
    {
        return (x, y) is not (Nowhere, Nowhere);
    }

    /// <summary>
    /// Decides a motion or a release of the mouse. With <c>hold</c> a moved bag window stays at its last place. With
    /// <c>outside</c> the event counts as one outside every cell and slot: nothing is marked, and a released item stays
    /// where it was. With neither the event goes on as usual.
    /// </summary>
    internal static (bool hold, bool outside) Decide(bool covered, bool release, bool bag)
    {
        bool hold = covered && bag && !release;
        return (hold, covered && !hold);
    }

    private const double Nowhere = -4096;
}
