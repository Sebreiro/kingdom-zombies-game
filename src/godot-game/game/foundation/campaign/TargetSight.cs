using System.Collections.Generic;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Knows what the player saw of the open list of targets in the last moments, and so what a press of the mouse or of a
/// key means. The list keeps its lower edge, so a row that comes or goes moves the others under the pointer. A hand
/// that is on its way down cannot answer to that. So a press means something only when the same target stood at its
/// place for half a second, or as long as the list is open. A place where nothing moved answers at once. A key has the
/// same half a second after the targets changed: a focus that comes to a target in this time, by itself or with an
/// arrow, was meant for the old list, and the keys wait for the rest of the time. Later changes do not make this wait
/// longer while the focus stands. It knows no engine and no clock: the caller gives the picture and the time of each
/// frame.
/// </summary>
internal sealed class TargetSight
{
    /// <summary>Gets how many presses meant nothing since the list opened, because something had moved there.</summary>
    internal int Refused { get; private set; }

    /// <summary>Gets whether the open list stood still so long that a press means something everywhere.</summary>
    internal bool Still => _shown is not null && _gone.Count == 0;

    /// <summary>Gets how many keys chose nothing since the list opened, because the targets had changed just before the
    /// focus came to its target.</summary>
    internal int RefusedKeys { get; private set; }

    /// <summary>Gets whether a key chooses the focused target of the open list.</summary>
    internal bool Steady => _shown is not null && _now >= _waits;

    /// <summary>Takes the picture of one frame. <paramref name="now"/> is in milliseconds.</summary>
    internal void See(TargetPicture picture, long now)
    {
        if (_shown is { } shown && !shown.Same(other: picture))
        {
            _gone.Add(item: (shown, now));
        }

        _shown = picture;
        _ = _gone.RemoveAll(match: old => now - old.until >= WaitMilliseconds);
        _now = now;
    }

    /// <summary>
    /// Gets what a press at a point of the screen means, see <see cref="TargetPicture.At"/>, or null when it means
    /// nothing. It counts from the newest picture, because the player has seen nothing later.
    /// </summary>
    internal (bool inside, TargetKind kind, string? id)? Press(double x, double y)
    {
        if (_shown?.At(x: x, y: y) is { } found && _gone.TrueForAll(match: old => old.picture.At(x: x, y: y) == found))
        {
            return found;
        }

        Refused++;
        return null;
    }

    /// <summary>Notes that a target came, went or changed its place in the order.</summary>
    internal void Change(long now)
    {
        _changed = now;
    }

    /// <summary>
    /// Notes that the focus moved, or that an arrow could not move it. The keys wait until the half second after the
    /// last change is over. Without a change so near they do not wait.
    /// </summary>
    internal void Focus()
    {
        _waits = _changed + WaitMilliseconds ?? 0;
    }

    /// <summary>Ends the wait of the keys: the mouse chose a target that stood at its place long enough.</summary>
    internal void Hold()
    {
        _waits = 0;
    }

    /// <summary>Gets whether a key that chooses the focused target means it, and counts one that does not.</summary>
    internal bool Key()
    {
        bool meant = _now >= _waits;
        RefusedKeys += meant ? 0 : 1;
        return meant;
    }

    /// <summary>Forgets the list when it closes.</summary>
    internal void Forget()
    {
        _shown = null;
        _gone.Clear();
        Refused = 0;
        RefusedKeys = 0;
        _changed = null;
        _waits = 0;
    }

    /// <summary>
    /// How long something must stand at a place, and how long after a change a move of the focus is not meant. A person
    /// needs about a quarter of a second to see a move and as long to hold a finger back. The choices after a failed
    /// exit save wait as long.
    /// </summary>
    private const long WaitMilliseconds = 500;

    private readonly List<(TargetPicture picture, long until)> _gone = [];
    private TargetPicture? _shown;
    private long? _changed;
    private long _waits;
    private long _now;
}
