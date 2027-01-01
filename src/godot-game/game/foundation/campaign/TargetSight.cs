using System.Collections.Generic;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Knows what the player saw of the open list of targets in the last moments, and so what a press of the mouse means.
/// The list keeps its lower edge, so a row that comes or goes moves the others under the pointer. A hand that is on
/// its way down cannot answer to that. So a press means something only when the same target stood at its place for
/// half a second, or as long as the list is open. A place where nothing moved answers at once. It knows no engine and
/// no clock: the caller gives the picture and the time of each frame.
/// </summary>
internal sealed class TargetSight
{
    /// <summary>Gets how many presses meant nothing since the list opened, because something had moved there.</summary>
    internal int Refused { get; private set; }

    /// <summary>Gets whether the open list stood still so long that a press means something everywhere.</summary>
    internal bool Still => _shown is not null && _gone.Count == 0;

    /// <summary>Takes the picture of one frame. <paramref name="now"/> is in milliseconds.</summary>
    internal void See(TargetPicture picture, long now)
    {
        if (_shown is { } shown && !shown.Same(other: picture))
        {
            _gone.Add(item: (shown, now));
        }

        _shown = picture;
        _ = _gone.RemoveAll(match: old => now - old.until >= WaitMilliseconds);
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

    /// <summary>Forgets the list when it closes.</summary>
    internal void Forget()
    {
        _shown = null;
        _gone.Clear();
        Refused = 0;
    }

    /// <summary>
    /// How long something must stand at a place. A person needs about a quarter of a second to see a move and as long
    /// to hold a finger back. The choices after a failed exit save wait as long.
    /// </summary>
    private const long WaitMilliseconds = 500;

    private readonly List<(TargetPicture picture, long until)> _gone = [];
    private TargetPicture? _shown;
}
