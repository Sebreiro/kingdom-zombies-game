using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Turns the held button of one hand into requests: "attack" with the hand and an aim, "draw" with an aim, and "draw"
/// without one to let the string down. What the hand holds decides, see <see cref="HandUse"/>. With a usable bow a
/// press draws, holding moves the aim and a release shoots. Otherwise a press strikes with this hand, and holding
/// strikes again after each strike of the hand that was seen to end.
/// </summary>
internal sealed class FoundationHandInput
{
    /// <summary>The shortest time between two aim updates of one draw.</summary>
    internal const long RefreshMilliseconds = 100;

    /// <summary>The smallest pointer movement in subunits that updates the aim of a draw.</summary>
    internal const decimal RefreshSubunits = 100;

    /// <summary>How long a strike that was asked for may take to show. One that never shows was refused.</summary>
    internal const long AnswerMilliseconds = 500;

    internal FoundationHandInput(bool right)
    {
        _right = right;
    }

    /// <summary>Gets the name of the hand in a request and in the public view.</summary>
    internal string Name => _right ? "right" : "left";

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

    /// <summary>Gets what the button does with the thing that the hand holds now.</summary>
    internal HandUse Use(EquipmentProjectionSubject? actor)
    {
        if (actor is null)
        {
            return HandUse.Ask;
        }

        return (_right ? actor.Right : actor.Left).Item switch
        {
            Bow => FoundationEquipmentProjection.CanDraw(subject: actor) ? HandUse.Draw : HandUse.Ask,
            Arrows => HandUse.Ask,
            _ => HandUse.Strike,
        };
    }

    /// <summary>Gets the request of a fresh press in the world; every press has one for the host to answer.</summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim) Press((decimal x, decimal y) aim,
            EquipmentProjectionSubject? actor, long now)
    {
        HandUse use = Use(actor: actor);
        _struck = false;
        _until = null;
        _swinging = use is HandUse.Strike;
        _drawn = use is HandUse.Draw ? aim : null;
        _sentAt = now;
        return _drawn.HasValue ? ("draw", null, aim) : ("attack", Name, aim);
    }

    /// <summary>
    /// Gets the request of the held or just released button, or null. A release while the last shot still recovers
    /// waits for the end of that interval, because the host would refuse it and let the string down.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Hold(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long elapsed, long now)
    {
        if (_drawn is not { } last)
        {
            return Swing(held: held, aim: aim, actor: actor, elapsed: elapsed, now: now);
        }

        if (Use(actor: actor) is not HandUse.Draw)
        {
            return Cancel();
        }

        (decimal x, decimal y) point = aim ?? last;
        if (!held && !(actor?.StrikeUntil > elapsed))
        {
            _drawn = null;
            return ("attack", Name, point);
        }

        bool moved = Math.Abs(value: point.x - last.x) >= RefreshSubunits
                || Math.Abs(value: point.y - last.y) >= RefreshSubunits;
        if (!moved || now - _sentAt < RefreshMilliseconds)
        {
            return null;
        }

        _drawn = point;
        _sentAt = now;
        return ("draw", null, point);
    }

    /// <summary>
    /// Lets the string down without a shot; gets the request for it, or null when this hand draws nothing. The button
    /// draws again only after a new press.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? LetDown()
    {
        bool drawing = Drawing;
        _drawn = null;
        return drawing ? ("draw", null, null) : null;
    }

    /// <summary>
    /// Ends the hold without a shot, when the world loses the input; gets the request that lets the string down, or
    /// null when nothing is drawn.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Cancel()
    {
        _swinging = false;
        return LetDown();
    }

    private const string Bow = "IT-07";
    private const string Arrows = "IT-02";

    private readonly bool _right;
    private (decimal x, decimal y)? _drawn;
    private long _sentAt;
    private bool _swinging;
    private bool _struck;

    /// <summary>The end of the last strike of this hand that was seen, in the time of the run.</summary>
    private double? _until;

    /// <summary>
    /// A refused strike shows no strike, so a tired survivor asks only once per press. The view shows the last strike
    /// alone: when it is a strike of the other hand, this hand waits for the end of its own one that it saw before.
    /// </summary>
    private (string kind, string? hand, (decimal x, decimal y)? aim)? Swing(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long elapsed, long now)
    {
        _swinging &= held && Use(actor: actor) is HandUse.Strike;
        if (!_swinging)
        {
            _struck = false;
            return null;
        }

        if (actor is { StrikeAt: not null } striking)
        {
            if (striking.StrikeHand is null or "both" || StringComparer.Ordinal.Equals(x: striking.StrikeHand,
                    y: Name))
            {
                _struck = true;
                _until = striking.StrikeUntil;
                return null;
            }

            if (elapsed < _until)
            {
                return null;
            }
        }

        if (!_struck || aim is null)
        {
            return null;
        }

        _struck = false;
        _sentAt = now;
        return ("attack", Name, aim);
    }
}
