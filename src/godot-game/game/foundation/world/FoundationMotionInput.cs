using System;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Turns the held movement keys and the pointer into movement requests. The survivor looks to the side of the
/// pointer; a run turns it into its direction, but a strike or a drawn bow keeps it at the pointer.
/// </summary>
internal sealed class FoundationMotionInput
{
    /// <summary>
    /// The distance between pointer and survivor in subunits below which the look keeps its side, so it does not
    /// flicker while the pointer rests on the survivor.
    /// </summary>
    internal const double DeadZoneSubunits = 150;

    /// <summary>
    /// The distance in subunits within which the host may see an aim on the survivor's other side: the way of a sprint
    /// during a fifth of a second of network delay.
    /// </summary>
    internal const double NearSubunits = 1000;

    /// <summary>
    /// Gets or sets whether the game has received a pointer event. Before the first one the pointer has no real place,
    /// so a survivor steered by keys alone faces its direction of travel.
    /// </summary>
    internal bool PointerSeen { get; set; }

    /// <summary>
    /// Gets the request to send now, or null when nothing changed since the last one. The offset is the pointer's
    /// distance to the right of the survivor, null while there is no pointer in the world.
    /// </summary>
    internal (int direction, bool sprint, int look)? Next((int direction, bool sprint, bool jump) held,
            double? offset, bool fighting)
    {
        if (PointerSeen && offset is { } distance && Math.Abs(value: distance) >= DeadZoneSubunits)
        {
            _side = Math.Sign(value: distance);
        }

        bool runs = held.sprint && held.direction != 0 && !fighting;
        int look = runs ? held.direction : _side;
        (int direction, bool sprint, int look) motion = (held.direction, held.sprint, look);
        if (!held.jump && _last == motion && (runs || !_doubted))
        {
            return null;
        }

        _doubted &= runs;
        _last = motion;
        return motion;
    }

    /// <summary>
    /// Follows an aimed strike or draw close to the survivor. The host turns the survivor to the side of the aim, also
    /// inside the dead zone and from its own newer position, so the look takes that side and is sent again even if it
    /// did not change. A run waits with that until the strike shows, or its own look would turn the survivor back.
    /// </summary>
    internal void Follow(double offset)
    {
        if (PointerSeen && Math.Abs(value: offset) < NearSubunits)
        {
            _side = offset == 0 ? _side : Math.Sign(value: offset);
            _doubted = true;
        }
    }

    /// <summary>Forgets the last request and the side at a change of the survivor or the world.</summary>
    internal void Reset()
    {
        _last = null;
        _side = 0;
        _doubted = false;
    }

    private (int direction, bool sprint, int look)? _last;
    private int _side;
    private bool _doubted;
}
