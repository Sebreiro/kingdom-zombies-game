using System;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Tells where the card of the menu may stand. The clock is drawn above the menu, so the card keeps clear of it.
/// </summary>
internal static class RunMenuRoom
{
    /// <summary>
    /// The least room above and below the card. A clock that reaches below this line pushes the card down.
    /// </summary>
    internal const int CardEdge = 40;

    /// <summary>
    /// Gets where the room of the card begins, how much stays free below it, and how high the card may be. The card
    /// stands in the middle of the room. A clock with one line changes nothing. A higher one stays free, because it is
    /// drawn above the menu.
    /// </summary>
    /// <param name="clock">The lower edge of the clock, or 0 without one.</param>
    /// <param name="view">The height of the view.</param>
    internal static (double top, double below, double tallest) Of(double clock, double view)
    {
        double top = clock <= CardEdge ? 0 : clock + ClockGap;
        return (top, top > 0 ? CardEdge : 0, view - Math.Max(val1: CardEdge, val2: top) - CardEdge);
    }

    /// <summary>
    /// Gets how far the rows are scrolled so that an entry with the frame around it is in view. Nothing moves while it
    /// is.
    /// </summary>
    /// <param name="now">How far they are scrolled now.</param>
    /// <param name="top">The upper edge of the frame in the rows.</param>
    /// <param name="bottom">The lower edge of the frame in the rows.</param>
    /// <param name="visible">The height of the scroll area.</param>
    internal static float Scroll(float now, float top, float bottom, float visible)
    {
        return Math.Min(val1: top, val2: Math.Max(val1: now, val2: bottom - visible));
    }

    private const int ClockGap = 8;
}
