using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Turns the held button of one hand into requests: "attack" with the hand and an aim, "draw" with an aim, "draw"
/// without one to let the string down, "guard" with the hand and an aim to raise its shield and "guard" without an aim
/// to lower it. What the hand holds decides, see <see cref="HandUse"/>. With a usable bow a press draws, holding moves
/// the aim and a release shoots. With a shield a press raises it and a release lowers it. Otherwise a press strikes
/// with this hand, and holding strikes again each time the own attack interval of the hand is over.
/// </summary>
internal sealed class FoundationHandInput
{
    /// <summary>The shortest time between two aim updates of one draw.</summary>
    internal const long RefreshMilliseconds = 100;

    /// <summary>The smallest pointer movement in subunits that updates the aim of a draw.</summary>
    internal const decimal RefreshSubunits = 100;

    /// <summary>How long a strike that was asked for may take to show. One that never shows was refused.</summary>
    internal const long AnswerMilliseconds = 500;

    /// <summary>Makes the button of one hand. The check says which item is a shield; without one nothing is.</summary>
    internal FoundationHandInput(bool right, Func<string, bool>? shield = null)
    {
        _right = right;
        _shield = shield ?? (_ => false);
    }

    /// <summary>Gets the name of the hand in a request and in the public view.</summary>
    internal string Name => _right ? "right" : "left";

    /// <summary>Gets whether the button draws the bow now, before the host shows it too.</summary>
    internal bool Drawing => _drawn.HasValue;

    /// <summary>Gets whether the button holds the shield of this hand up now, before the host shows it too.</summary>
    internal bool Guarding { get; private set; }

    /// <summary>
    /// Gets whether the button fights now: it draws, it holds a shield up, or it strikes and goes on striking. A held
    /// button whose strike was refused does not, so an exhausted survivor can still run away from the pointer.
    /// </summary>
    internal bool Fighting(long now)
    {
        return Drawing || Guarding || (_swinging && (_struck || now - _sentAt < AnswerMilliseconds));
    }

    /// <summary>Gets what the button does with the thing that the hand holds now.</summary>
    internal HandUse Use(EquipmentProjectionSubject? actor)
    {
        if (actor is null)
        {
            return HandUse.Ask;
        }

        string held = Held(actor: actor).Item;
        return held switch
        {
            Bow => FoundationEquipmentProjection.CanDraw(subject: actor) ? HandUse.Draw : HandUse.Ask,
            Arrows => (_right ? actor.Left : actor.Right).Item is Bow ? HandUse.Rest : HandUse.Ask,
            _ => _shield(arg: held) ? HandUse.Guard : HandUse.Strike,
        };
    }

    /// <summary>
    /// Gets the request of a fresh press in the world for the host to answer. The arrows beside a bow have none.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Press((decimal x, decimal y) aim,
            EquipmentProjectionSubject? actor, long now)
    {
        HandUse use = Use(actor: actor);
        _struck = false;
        _until = null;
        _swinging = use is HandUse.Strike;
        _drawn = use is HandUse.Draw ? aim : null;
        Guarding = use is HandUse.Guard && actor is not null && !Held(actor: actor).Broken;
        _sentAt = now;
        return use switch
        {
            HandUse.Rest => null,
            HandUse.Draw => ("draw", null, aim),
            HandUse.Guard => ("guard", Name, aim),
            _ => ("attack", Name, aim),
        };
    }

    /// <summary>
    /// Gets the request of the held or just released button, or null. A release while the last shot still recovers
    /// waits for the end of that interval, because the host would refuse it and let the string down.
    /// <paramref name="own"/> is the last strike of this hand as the private status of the survivor tells it: when it
    /// began and when the hand is ready again, in the time of the run.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Hold(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long elapsed, long now, (decimal at, decimal ready)? own = null)
    {
        if (!_swinging)
        {
            _last = own?.at;
        }

        if (Guarding || Shown(actor: actor))
        {
            return Guard(held: held, aim: aim, actor: actor, now: now);
        }

        if (_drawn is not { } last)
        {
            return Swing(held: held, aim: aim, actor: actor, own: own, elapsed: elapsed, now: now);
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
    /// Ends the hold without a shot, when the world loses the input; gets the request that lets the string down or
    /// lowers the shield, or null when nothing is drawn and no shield is up.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Cancel()
    {
        _swinging = false;
        bool guarding = Guarding;
        Guarding = false;
        return guarding ? ("guard", Name, null) : LetDown();
    }

    private const string Bow = "IT-07";
    private const string Arrows = "IT-02";

    private readonly bool _right;
    private readonly Func<string, bool> _shield;
    private (decimal x, decimal y)? _drawn;
    private long _sentAt;
    private bool _swinging;
    private bool _struck;

    /// <summary>
    /// When the hand is ready again after its last strike that the host told. Null from a press until the button
    /// knows a strike to wait for.
    /// </summary>
    private decimal? _until;

    /// <summary>The begin of the last strike of this hand that the button knows.</summary>
    private decimal? _last;

    private EquipmentProjectionLayer Held(EquipmentProjectionSubject actor)
    {
        return _right ? actor.Right : actor.Left;
    }

    /// <summary>Gets whether the host shows the shield of this hand up.</summary>
    private bool Shown(EquipmentProjectionSubject? actor)
    {
        return actor is not null && (_right ? actor.RightShieldUp : actor.LeftShieldUp);
    }

    /// <summary>
    /// Keeps the shield up while the button is held and lowers it at the release, and also when the hand no longer
    /// holds a shield that works. When the host and the button disagree for longer than an answer takes, as after a
    /// break of the connection, the host is asked again, at most once in the time of an answer: to raise the shield
    /// that the held button wants up, and to lower the one that no button holds.
    /// </summary>
    private (string kind, string? hand, (decimal x, decimal y)? aim)? Guard(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, long now)
    {
        bool holding = Guarding && held && actor is not null && Use(actor: actor) is HandUse.Guard
                && !Held(actor: actor).Broken;
        if (Guarding && !holding)
        {
            Guarding = false;
            _sentAt = now;
            return ("guard", Name, null);
        }

        if (holding == Shown(actor: actor) || (holding && aim is null) || now - _sentAt < AnswerMilliseconds)
        {
            return null;
        }

        _sentAt = now;
        return ("guard", Name, holding ? aim : null);
    }

    /// <summary>
    /// Strikes again while the button is held. A strike of this hand that began after the press is the answer of the
    /// host, and the hand asks for the next one as soon as its own interval is over. What the other hand does and
    /// which strike everybody sees changes nothing: after one blow of both hands each hand still waits only for its
    /// own interval. A refused strike begins nothing, so a tired survivor asks only once per press. A press while the
    /// hand still recovers from its strike before is refused as well, but that strike still runs: the hand waits for
    /// its end and asks once more.
    /// </summary>
    private (string kind, string? hand, (decimal x, decimal y)? aim)? Swing(bool held, (decimal x, decimal y)? aim,
            EquipmentProjectionSubject? actor, (decimal at, decimal ready)? own, long elapsed, long now)
    {
        _swinging &= held && Use(actor: actor) is HandUse.Strike;
        if (!_swinging)
        {
            _struck = false;
            _last = own?.at;
            return null;
        }

        bool early = !_struck && _until is null && elapsed < own?.ready;
        if (own is { } strike && (strike.at != _last || early))
        {
            _struck = true;
            _last = strike.at;
            _until = strike.ready;
        }

        if (!_struck || aim is null || elapsed < _until)
        {
            return null;
        }

        _struck = false;
        _sentAt = now;
        return ("attack", Name, aim);
    }
}
