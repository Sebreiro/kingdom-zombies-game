namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Keeps how far the open map is scrolled while its window is built again for another size of the view. The new rows
/// know their length only one picture later, so the place waits until they can take it.
/// </summary>
internal sealed class MapPlace
{
    /// <summary>
    /// Keeps the place of the rows that go away now. Rows that did not take the last place yet still stand at the top,
    /// so while a place waits it stays the right one: a player who drags the edge of the window changes the size in
    /// every picture.
    /// </summary>
    internal void Leave(int scrolled)
    {
        _waiting ??= scrolled;
    }

    /// <summary>Gives the place that waits, once, or null.</summary>
    internal int? Take()
    {
        int? place = _waiting;
        _waiting = null;
        return place;
    }

    /// <summary>Forgets the place, because a map that is opened starts at the top.</summary>
    internal void Forget()
    {
        _waiting = null;
    }

    private int? _waiting;
}
