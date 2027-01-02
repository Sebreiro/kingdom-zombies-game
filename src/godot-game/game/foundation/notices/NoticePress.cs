using System.Collections.Generic;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Knows whether a press of the mouse belongs to the Dismiss button. The panels read the raw mouse before any control,
/// so without this rule a press on the button could also move an item below it.
/// </summary>
internal sealed class NoticePress
{
    /// <summary>
    /// Follows a press or a release and gets whether the button owns it. While a press on the button goes on, every
    /// other press belongs to it too. A release belongs to where its press began.
    /// </summary>
    internal bool Takes(int button, bool pressed, bool over)
    {
        bool known = _held.Remove(item: button);
        if (!pressed)
        {
            return known;
        }

        return (over || _held.Count > 0) && _held.Add(item: button);
    }

    /// <summary>Gets whether a move of the mouse belongs to the button.</summary>
    internal bool Moves()
    {
        return _held.Count > 0;
    }

    /// <summary>Forgets every press, because the window that lost the focus hears of no release.</summary>
    internal void Clear()
    {
        _held.Clear();
    }

    private readonly HashSet<int> _held = [];
}
