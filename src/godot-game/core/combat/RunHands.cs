using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The rules of a hand that a player uses on its own: its name in a request and in the public view, its own attack
/// interval, and what a strike leaves on the survivor. An attack without a hand is the attack of the whole body, as
/// every character without a player makes it.
/// </summary>
internal static class RunHands
{
    /// <summary>
    /// The time a drawn blow needs to land. A hand that strikes before the blow of the other hand has landed joins it,
    /// and everybody sees one blow of both hands that began with the first hand; a later strike is a blow of its own.
    /// </summary>
    internal const long TogetherMilliseconds = 50;

    /// <summary>Gets the hand that a request names, or null for a name that is none.</summary>
    internal static CombatHand? Named(string name)
    {
        return name switch
        {
            "left" => CombatHand.Left,
            "right" => CombatHand.Right,
            _ => null,
        };
    }

    /// <summary>Gets the name of the striking hand in the public view; null for an attack of the whole body.</summary>
    internal static string? Name(CombatHand? hand)
    {
        return hand switch
        {
            CombatHand.Left => "left",
            CombatHand.Right => "right",
            CombatHand.Both => "both",
            _ => null,
        };
    }

    /// <summary>
    /// Gets the number of the running strike among the melee strikes of its hand, which everybody sees; null for an
    /// attack of the whole body. A blow of both hands has the number of the hand that struck first, whose blow
    /// already shows.
    /// </summary>
    internal static int? Turn(RunSurvivor actor)
    {
        return actor.StrikeHand switch
        {
            CombatHand.Left => actor.LeftStrike?.Turn,
            CombatHand.Right => actor.RightStrike?.Turn,
            CombatHand.Both when actor.LeftStrike is { } left && actor.RightStrike is { } right
                    => left.At <= right.At ? left.Turn : right.Turn,
            _ => null,
        };
    }

    /// <summary>
    /// Finds the bow that an attack shoots and the thing in the other hand. The whole body shoots a bow in either
    /// hand; one hand shoots only the bow that it holds itself.
    /// </summary>
    internal static (InventoryItem bow, InventoryItem? other)? Bow(RunInventory inventory, string survivorId,
            CombatHand? hand)
    {
        if (hand is null)
        {
            return RunBowDraw.Held(inventory: inventory, survivorId: survivorId);
        }

        InventoryItem? left = inventory.Equipped(survivorId: survivorId, slot: "left-hand");
        InventoryItem? right = inventory.Equipped(survivorId: survivorId, slot: "right-hand");
        (InventoryItem? own, InventoryItem? other) = hand is CombatHand.Left ? (left, right) : (right, left);
        return own is { DefinitionId: "IT-07" } ? (own, other) : null;
    }

    /// <summary>
    /// Is true while the hand cannot attack yet. A hand waits for its own interval, and for the interval of the last
    /// attack when the whole body made it. It also waits while the weapon that it holds now, <paramref name="held"/>,
    /// still recovers from its last attack in the other hand: a weapon that changes the hand keeps its interval. The
    /// hand of a heavy blow waits at least until it lands. The whole body waits for every hand and for its blow in the
    /// air, also when the interval is shorter than the wind-up.
    /// </summary>
    internal static bool Cooling(RunSurvivor attacker, CombatHand? hand, decimal now, long? held = null)
    {
        bool left = now < attacker.LeftStrike?.ReadyAt;
        bool right = now < attacker.RightStrike?.ReadyAt;
        bool body = now < attacker.AttackAvailableAt;
        return attacker.LandsAt.HasValue && attacker.HeavyHand == hand || hand switch
        {
            CombatHand.Left => left || attacker.StrikeHand is null && body
                    || right && held.HasValue && attacker.RightStrike?.Item == held,
            CombatHand.Right => right || attacker.StrikeHand is null && body
                    || left && held.HasValue && attacker.LeftStrike?.Item == held,
            _ => left || right || body || attacker.LandsAt.HasValue,
        };
    }

    /// <summary>
    /// Says why no hand of an attack can strike: a broken weapon, or something that is no weapon. The whole body has a
    /// broken weapon only when both hands hold something broken, because a free hand would punch.
    /// </summary>
    internal static CombatStatus Refusal(ImmutableDictionary<string, AttackDefinition> weapons, InventoryItem? left,
            InventoryItem? right, CombatHand? hand)
    {
        if (hand is null)
        {
            return left is { Condition: 0 } && right is { Condition: 0 } ? CombatStatus.BrokenWeapon
                    : CombatStatus.HandsBusy;
        }

        return (hand is CombatHand.Left ? left : right) is { Condition: 0 } held
                && weapons.ContainsKey(key: held.DefinitionId) ? CombatStatus.BrokenWeapon : CombatStatus.HandsBusy;
    }

    /// <summary>
    /// Notes whose attack the paid survivor just began. An attack of the whole body forgets the hands. A hand keeps its
    /// own interval and the weapon <paramref name="item"/> that it used; when the other hand began a melee blow at
    /// most <see cref="TogetherMilliseconds"/> earlier, both count as one blow, which began with the first hand and
    /// lasts until the later hand is ready. A <paramref name="heavy"/> blow is always a blow of its own.
    /// </summary>
    internal static RunSurvivor Struck(RunSurvivor before, RunSurvivor paid, CombatHand? hand, long? item,
            bool heavy = false)
    {
        if (hand is not (CombatHand.Left or CombatHand.Right) || paid.StrikeAt is not { } at
                || paid.AttackAvailableAt is not { } ready)
        {
            return paid.StrikeHand is null && paid.LeftStrike is null && paid.RightStrike is null ? paid
                    : paid with { StrikeHand = null, LeftStrike = null, RightStrike = null };
        }

        bool left = hand is CombatHand.Left;
        int turn = (left ? before.LeftStrike : before.RightStrike)?.Turn ?? 0;
        var own = new HandStrike(at: at, readyAt: ready, turn: paid.Strikes == before.Strikes ? turn
                : unchecked(turn + 1), item: item, heavy: heavy);
        HandStrike? other = left ? before.RightStrike : before.LeftStrike;
        HandStrike? joined = !heavy && paid.StrikeAim is null
                && before.StrikeHand == (left ? CombatHand.Right : CombatHand.Left)
                && Joinable(before: before, other: other, at: at) ? other : null;
        return paid with
        {
            StrikeHand = joined is null ? hand : CombatHand.Both,
            LeftStrike = left ? own : before.LeftStrike,
            RightStrike = left ? before.RightStrike : own,
            StrikeAt = joined?.At ?? at,
            AttackAvailableAt = joined is null ? ready : Math.Max(val1: ready, val2: joined.ReadyAt),
        };
    }

    /// <summary>
    /// Is true when the last attack of the survivor was a normal melee blow of the other hand that did not land yet.
    /// </summary>
    private static bool Joinable(RunSurvivor before, HandStrike? other, decimal at)
    {
        return other is { Heavy: false } && before.StrikeAim is null && before.StrikeAt == other.At
                && at - other.At <= TogetherMilliseconds;
    }
}
