using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Turns the held attack button into requests: "attack" with an aim, "draw" with an aim, and "draw" without one to
/// let the string down. With a usable bow a press draws, holding moves the aim and a release shoots. Otherwise a press
/// strikes, and holding strikes again after each strike that was seen to end.
/// </summary>
internal sealed class FoundationAttackInput
{
    /// <summary>The shortest time between two aim updates of one draw.</summary>
    internal const long RefreshMilliseconds = 100;

    /// <summary>The smallest pointer movement in subunits that updates the aim of a draw.</summary>
    internal const decimal RefreshSubunits = 100;

    /// <summary>How long a strike that was asked for may take to show. One that never shows was refused.</summary>
    internal const long AnswerMilliseconds = 500;

    /// <summary>Gets whether the button draws the bow now, before the host shows it too.</summary>
    internal bool Drawing => _drawn.HasValue;

    /// <summary>
    /// Gets whether the button fights now: it draws, or it strikes and goes on striking. A held button whose strike was
    /// refused does not, so an exhausted survivor can still run away from the pointer.
    /// </summary>
    internal bool Fighting(long now)
    {
        return Drawing || (_swinging && (_struck || now - _sentAt < AnswerMilliseconds));
    }

    /// <summary>Gets the request of a fresh press in the world; every press has one for the host to answer.</summary>
    internal (string kind, (decimal x, decimal y)? aim) Press((decimal x, decimal y) aim,
            EquipmentProjectionSubject? actor, long now)
    {
        _struck = false;
        _swinging = actor is not null && !FoundationEquipmentProjection.HasBow(subject: actor);
        _drawn = actor is not null && FoundationEquipmentProjection.CanDraw(subject: actor) ? aim : null;
        _sentAt = now;
        return (_drawn.HasValue ? "draw" : "attack", aim);
    }

    /// <summary>
    /// Gets the request of the held or just released button, or null. A release while the last shot still recovers
    /// waits for the end of that interval, because the host would refuse it and let the string down.
    /// </summary>
    internal (string kind, (decimal x, decimal y)? aim)? Hold(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long elapsed, long now)
    {
        if (_drawn is not { } last)
        {
            return Swing(held: held, aim: aim, actor: actor, now: now);
        }

        if (actor is null || !FoundationEquipmentProjection.CanDraw(subject: actor))
        {
            return Cancel();
        }

        (decimal x, decimal y) point = aim ?? last;
        if (!held && !(actor.StrikeUntil > elapsed))
        {
            _drawn = null;
            return ("attack", point);
        }

        bool moved = Math.Abs(value: point.x - last.x) >= RefreshSubunits
                || Math.Abs(value: point.y - last.y) >= RefreshSubunits;
        if (!moved || now - _sentAt < RefreshMilliseconds)
        {
            return null;
        }

        _drawn = point;
        _sentAt = now;
        return ("draw", point);
    }

    /// <summary>
    /// Ends the hold without a shot, when the world loses the input; gets the request that lets the string down, or
    /// null when nothing is drawn.
    /// </summary>
    internal (string kind, (decimal x, decimal y)? aim)? Cancel()
    {
        bool drawing = Drawing;
        _drawn = null;
        _swinging = false;
        return drawing ? ("draw", null) : null;
    }

    private (decimal x, decimal y)? _drawn;
    private long _sentAt;
    private bool _swinging;
    private bool _struck;

    /// <summary>A refused strike shows no strike, so a tired survivor asks only once per press.</summary>
    private (string kind, (decimal x, decimal y)? aim)? Swing(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long now)
    {
        _swinging &= held && actor is not null && !FoundationEquipmentProjection.HasBow(subject: actor);
        if (!_swinging || actor is { StrikeAt: not null })
        {
            _struck = _swinging;
            return null;
        }

        if (!_struck || aim is null)
        {
            return null;
        }

        _struck = false;
        _sentAt = now;
        return ("attack", aim);
    }
}
