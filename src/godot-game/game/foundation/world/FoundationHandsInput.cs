using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The buttons of both hands of the local survivor. Each hand answers its own button with what it holds, see
/// <see cref="FoundationHandInput"/>. While one hand draws the bow, the button of the other hand, which holds the
/// arrows, lets the string down without a shot.
/// </summary>
internal sealed class FoundationHandsInput
{
    /// <summary>
    /// Makes the buttons. <paramref name="strike"/> gets the last strike of the right hand (true) or the left hand from
    /// the private status of the survivor: when it began and when the hand is ready again, or null before the first
    /// strike of that hand. Without it no strike is ever told, and a held button strikes once.
    /// </summary>
    internal FoundationHandsInput(Func<bool, (decimal at, decimal ready)?>? strike = null)
    {
        _strike = strike ?? (_ => null);
    }

    /// <summary>Gets whether a button draws the bow now, before the host shows it too.</summary>
    internal bool Drawing => _right.Drawing || _left.Drawing;

    /// <summary>Gets whether a button fights now: it draws, or it strikes and goes on striking.</summary>
    internal bool Fighting(long now)
    {
        return _right.Fighting(now: now) || _left.Fighting(now: now);
    }

    /// <summary>
    /// Gets the request of a fresh press of the button of one hand, or null for the arrows beside a bow that is not
    /// drawn.
    /// </summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Press(bool right, (decimal x, decimal y) aim,
            EquipmentProjectionSubject? actor, long now)
    {
        return (right ? _left : _right).LetDown() ?? (right ? _right : _left).Press(aim: aim, actor: actor, now: now);
    }

    /// <summary>Gets the request of the held or just released button of one hand, or null.</summary>
    internal (string kind, string? hand, (decimal x, decimal y)? aim)? Hold(bool right, bool held,
            (decimal x, decimal y)? aim, EquipmentProjectionSubject? actor, long elapsed, long now)
    {
        return (right ? _right : _left).Hold(held: held, aim: aim, actor: actor, elapsed: elapsed, now: now,
                own: _strike(arg: right));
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
        (string kind, string? hand, (decimal x, decimal y)? aim)? right = _right.Cancel();
        return _left.Cancel() ?? right;
    }

    private readonly FoundationHandInput _right = new(right: true);
    private readonly FoundationHandInput _left = new(right: false);
    private readonly Func<bool, (decimal at, decimal ready)?> _strike;
}
