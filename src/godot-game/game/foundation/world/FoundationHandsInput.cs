using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The buttons of both hands of the local survivor. Each hand answers its own button with what it holds, see
/// <see cref="FoundationHandInput"/>. While one hand draws the bow, the button of the other hand, which holds the
/// arrows, lets the string down without a shot. A shove lets it down too, once the host has accepted it.
/// </summary>
internal sealed class FoundationHandsInput
{
    /// <summary>
    /// Makes the buttons. <paramref name="strike"/> gets the last strike of the right hand (true) or the left hand from
    /// the private status of the survivor: when it began and when the hand is ready again, or null before the first
    /// strike of that hand. Without it no strike is ever told, and a held button strikes once. <paramref name="free"/>
    /// gets when the running stagger or fall of the survivor ends, or null while it can fight.
    /// </summary>
    internal FoundationHandsInput(Func<bool, (decimal at, decimal ready)?>? strike = null, Func<decimal?>? free = null)
    {
        _strike = strike ?? (_ => null);
        _free = free ?? (() => null);
    }

    /// <summary>Gets whether a button draws the bow now, before the host shows it too.</summary>
    internal bool Drawing => _right.Drawing || _left.Drawing;

    /// <summary>
    /// Gets whether a button fights now: it draws, it strikes and goes on striking, or the survivor has just kicked.
    /// </summary>
    internal bool Fighting(long now)
    {
        return _right.Fighting(now: now) || _left.Fighting(now: now)
                || now - _shovedAt < FoundationHandInput.AnswerMilliseconds;
    }

    /// <summary>
    /// Gets the request of a fresh press of the button of one hand, or null for the arrows beside a bow that is not
    /// drawn. A <paramref name="heavy"/> press asks for a heavy blow of that hand.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Press(bool right, (decimal x, decimal y) aim,
            EquipmentProjectionSubject? actor, long now, bool heavy = false)
    {
        return (right ? _left : _right).LetDown() ?? (right ? _right : _left).Press(aim: aim, actor: actor, now: now,
                heavy: heavy);
    }

    /// <summary>
    /// Gets the request of a press of the shove button. A drawn bow keeps still until the host has answered: it lets
    /// the string down for a shove that it accepts, and keeps it drawn for one that it refuses.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim) Shove((decimal x, decimal y) aim, long now)
    {
        _shovedAt = now;
        _asked = 0;
        return ("shove", null, aim);
    }

    /// <summary>Notes the number of the request that the last shove got.</summary>
    internal void Sent(long sequence)
    {
        _asked = sequence;
    }

    /// <summary>
    /// Looks for the answer of the host to the last shove. An accepted one has let the string down, and the bow draws
    /// again only after a new press; after a refused one the draw goes on. When no answer comes the string comes down,
    /// and this gets the request for it.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Hear(long now, Func<long, string?> status)
    {
        if (_asked is not { } sequence)
        {
            return null;
        }

        string? answer = status(arg: sequence);
        if (answer is null or "Pending" && now - _shovedAt < FoundationHandInput.AnswerMilliseconds)
        {
            return null;
        }

        _asked = null;
        if (answer is not (null or "Pending" or "Accepted"))
        {
            return null;
        }

        (string kind, string? hand, (decimal x, decimal y)? aim)? down = _right.LetDown() ?? _left.LetDown();
        return answer is "Accepted" ? null : down;
    }

    /// <summary>Gets the request of the held or just released button of one hand, or null.</summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Hold(bool right, bool held,
            (decimal x, decimal y)? aim, EquipmentProjectionSubject? actor, long elapsed, long now)
    {
        FoundationHandInput hand = right ? _right : _left;
        return _asked.HasValue && hand.Drawing ? null : hand.Hold(held: held, aim: aim, actor: actor, elapsed: elapsed,
                now: now, own: _strike(arg: right), free: _free() ?? 0);
    }

    /// <summary>
    /// Lets the string down without a shot and leaves a hand that strikes alone. Gets the request for it, or null when
    /// no bow is drawn, here or in the view of the host.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? LetDown(EquipmentProjectionSubject? actor)
    {
        return _right.LetDown() ?? _left.LetDown() ?? (actor is { DrawAt: not null } ? ("draw", null, null) : null);
    }

    /// <summary>
    /// Ends both holds without a shot, when the world loses the input; gets the request that lets the string down, or
    /// null when nothing is drawn.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Cancel()
    {
        _asked = null;
        _shovedAt = null;
        (string kind, string? hand, (decimal x, decimal y)? aim)? right = _right.Cancel();
        return _left.Cancel() ?? right;
    }

    private readonly FoundationHandInput _right = new(right: true);
    private readonly FoundationHandInput _left = new(right: false);
    private readonly Func<bool, (decimal at, decimal ready)?> _strike;
    private readonly Func<decimal?> _free;

    /// <summary>When the player last asked for a shove.</summary>
    private long? _shovedAt;

    /// <summary>The number of the shove whose answer is still open.</summary>
    private long? _asked;
}
