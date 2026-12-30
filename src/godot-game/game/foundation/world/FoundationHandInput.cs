using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Turns the held button of one hand into requests: "attack" and "heavy" with the hand and an aim, "draw" with an aim,
/// and "draw" without one to let the string down. What the hand holds decides, see <see cref="HandUse"/>. With a usable
/// bow a press draws, holding moves the aim and a release shoots. Otherwise a press strikes with this hand, and holding
/// strikes again each time the own attack interval of the hand is over. A heavy blow is asked for once in each press.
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
    /// Gets whether the button fights now: it draws, it strikes and goes on striking, or it has just asked for a heavy
    /// blow. A held button whose strike was refused does not, so an exhausted survivor can still run away from the
    /// pointer.
    /// </summary>
    internal bool Fighting(long now)
    {
        return Drawing || (_swinging && _struck) || ((_swinging || _heavy) && now - _sentAt < AnswerMilliseconds);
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
            Arrows => (_right ? actor.Left : actor.Right).Item is Bow ? HandUse.Rest : HandUse.Ask,
            _ => HandUse.Strike,
        };
    }

    /// <summary>
    /// Gets the request of a fresh press in the world for the host to answer. The arrows beside a bow have none. A
    /// <paramref name="heavy"/> press asks a hand that strikes for a heavy blow, and the held button then asks for
    /// nothing more; every other hand answers it like a normal press.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Press((decimal x, decimal y) aim,
            EquipmentProjectionSubject? actor, long now, bool heavy = false)
    {
        HandUse use = Use(actor: actor);
        _struck = false;
        _until = null;
        _heavy = heavy && use is HandUse.Strike;
        _swinging = use is HandUse.Strike && !heavy;
        _drawn = use is HandUse.Draw ? aim : null;
        _fall = actor?.Fall?.At;
        _sentAt = now;
        return use switch
        {
            HandUse.Rest => null,
            HandUse.Draw => ("draw", null, aim),
            HandUse.Strike when heavy => ("heavy", Name, aim),
            _ => ("attack", Name, aim),
        };
    }

    /// <summary>
    /// Gets the request of the held or just released button, or null. A release while the last shot still recovers
    /// waits for the end of that interval, because the host would refuse it and let the string down.
    /// <paramref name="own"/> is the last strike of this hand as the private status of the survivor tells it: when it
    /// began and when the hand is ready again, in the time of the run. <paramref name="free"/> is when a survivor that
    /// staggers or is down can fight again: until then a held button waits, and so does the shot of a released one. A
    /// survivor that is thrown down lets the string down by itself, and the bow draws again only after a new press.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Hold(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long elapsed, long now, (decimal at, decimal ready)? own = null,
            decimal free = 0)
    {
        if (!_swinging)
        {
            _last = own?.at;
        }

        if (_drawn is not { } last)
        {
            return Swing(held: held, aim: aim, actor: actor, own: own, elapsed: elapsed, now: now, free: free);
        }

        if (actor?.Fall is { } fall && fall.At != _fall)
        {
            _drawn = null;
            return null;
        }

        if (Use(actor: actor) is not HandUse.Draw)
        {
            return Cancel();
        }

        (decimal x, decimal y) point = aim ?? last;
        if (!held && !(actor?.StrikeUntil > elapsed) && free <= elapsed)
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
        _heavy = false;
        return LetDown();
    }

    private const string Bow = "IT-07";
    private const string Arrows = "IT-02";

    private readonly bool _right;
    private (decimal x, decimal y)? _drawn;
    private long _sentAt;
    private bool _swinging;
    private bool _struck;

    /// <summary>Whether the last press asked for a heavy blow.</summary>
    private bool _heavy;

    /// <summary>When the survivor was thrown down, if it lay at the last press. A later fall is a new one.</summary>
    private double? _fall;

    /// <summary>
    /// When the hand is ready again after its last strike that the host told. Null from a press until the button
    /// knows a strike to wait for.
    /// </summary>
    private decimal? _until;

    /// <summary>The begin of the last strike of this hand that the button knows.</summary>
    private decimal? _last;

    /// <summary>
    /// Strikes again while the button is held. A strike of this hand that began after the press is the answer of the
    /// host, and the hand asks for the next one as soon as its own interval is over. What the other hand does and
    /// which strike everybody sees changes nothing: after one blow of both hands each hand still waits only for its
    /// own interval. A refused strike begins nothing, so a tired survivor asks only once per press. A press while the
    /// hand still recovers from its strike before is refused as well, but that strike still runs: the hand waits for
    /// its end and asks once more. A survivor that staggers or is down gets no strike either, so the hand waits for
    /// the end of that too, also when the host has already refused the strike for it.
    /// </summary>
    private (string kind, string? hand, (decimal x, decimal y)? aim)? Swing(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, (decimal at, decimal ready)? own, long elapsed, long now,
            decimal free)
    {
        _swinging &= held && Use(actor: actor) is HandUse.Strike;
        if (!_swinging)
        {
            _struck = false;
            _last = own?.at;
            return null;
        }

        bool early = !_struck && (elapsed < free || (_until is null && elapsed < own?.ready));
        if (early || (own is { } strike && strike.at != _last))
        {
            _struck = true;
            _last = own?.at;
            _until = own?.ready;
        }

        if (!_struck || aim is null || elapsed < _until || elapsed < free)
        {
            return null;
        }

        _struck = false;
        _sentAt = now;
        return ("attack", Name, aim);
    }
}
