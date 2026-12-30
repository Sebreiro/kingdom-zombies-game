using System;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Times how the own inventory opens: the character swings its pack to the front and opens it first, then the window
/// shows. The time runs from the bag that the host published, so the window follows the drawn motion.
/// </summary>
internal sealed class BagOpening
{
    /// <summary>The time from the opened bag to its window, in milliseconds of the run clock.</summary>
    internal const long OpeningMilliseconds = 550;

    /// <summary>
    /// The longest wait after the key press in real milliseconds; a lost or refused request never keeps the inventory
    /// away for longer.
    /// </summary>
    internal const long PatienceMilliseconds = 900;

    internal BagPhase Phase { get; private set; }

    /// <summary>
    /// Starts the opening at a key press. The deeds count what the survivor was told to do so far; a further one
    /// cancels the opening.
    /// </summary>
    internal void Begin(EquipmentProjectionSubject? actor, long deeds, long now)
    {
        Phase = BagPhase.Opening;
        _before = actor?.BagAt;
        _deeds = deeds;
        _pressedAt = now;
        _seen = false;
    }

    /// <summary>
    /// Moves a running opening on: to <see cref="BagPhase.Open"/> when its time has passed, or to
    /// <see cref="BagPhase.Closed"/> when the host closed the bag, the survivor got something else to do or it was
    /// thrown down. The host opens no bag for a survivor that lies on the ground.
    /// </summary>
    internal void Advance(EquipmentProjectionSubject? actor, long elapsed, long deeds, long now)
    {
        if (Phase is not BagPhase.Opening)
        {
            return;
        }

        bool open = actor is { BagOpen: true } && !Nullable.Equals(n1: actor.BagAt, n2: _before);
        if (deeds != _deeds || actor?.Fall is not null || _seen && actor is not null && !open)
        {
            Close();
            return;
        }

        _seen |= open;
        if (open && elapsed - actor?.BagAt >= OpeningMilliseconds || now - _pressedAt >= PatienceMilliseconds)
        {
            Phase = BagPhase.Open;
        }
    }

    internal void Close()
    {
        Phase = BagPhase.Closed;
    }

    private double? _before;
    private long _deeds;
    private long _pressedAt;
    private bool _seen;
}
