using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Inspection.Fight;

/// <summary>
/// One situation that the fight page plays: who stands there, who strikes in which way, and which of the drawn
/// variants shows. What the blow does follows from the rules, see <see cref="FightRules"/>.
/// </summary>
internal sealed record FightSituation
{
    /// <summary>Gets every situation in the order of the page.</summary>
    internal static ImmutableArray<FightSituation> All { get; } =
    [
        .. new[] { "shambler", "runner", "brute", "armored", "spitter", "archer", "bloater" }.Select(
                selector: kind => Of(id: "wind-up." + kind, label: "Wind-up: " + kind, move: FightMove.Blow,
                        striker: Zombie(kind: kind), target: Person())),
        Of(id: "heavy.punch", label: "Heavy blow: punch", move: FightMove.Heavy, striker: Person(),
                target: Zombie()),
        Of(id: "heavy.thrust", label: "Heavy blow: thrust", move: FightMove.Heavy, striker: Person(weapon: Knife),
                target: Zombie()),
        Of(id: "heavy.swing", label: "Heavy blow: swing", move: FightMove.Heavy, striker: Person(weapon: Bat),
                target: Zombie()),
        Of(id: "shove.shambler", label: "Shove: shambler", move: FightMove.Shove, striker: Person(),
                target: Zombie()),
        Of(id: "hit.punch", label: "Hit reaction: punch", move: FightMove.Strike, striker: Person(),
                target: Zombie()),
        Of(id: "hit.thrust", label: "Hit reaction: thrust", move: FightMove.Strike, striker: Person(weapon: Knife),
                target: Zombie()),
        Of(id: "hit.swing", label: "Hit reaction: swing", move: FightMove.Strike, striker: Person(weapon: Machete),
                target: Zombie()),
        Of(id: "hit.kick", label: "Hit reaction: kick (brute)", move: FightMove.Shove, striker: Person(),
                target: Zombie(kind: "brute")),
        Of(id: "hit.behind", label: "Hit reaction: from behind", move: FightMove.Strike,
                striker: Person(weapon: Knife), target: Turned(fighter: Zombie())),
        Of(id: "stagger.a", label: "Stagger: first stumble", move: FightMove.Strike, striker: Person(weapon: Bat),
                target: Zombie(), clip: "stagger_a"),
        Of(id: "stagger.b", label: "Stagger: second stumble", move: FightMove.Strike, striker: Person(weapon: Bat),
                target: Zombie(), clip: "stagger_b"),
        Of(id: "stagger.behind", label: "Stagger: from behind", move: FightMove.Strike,
                striker: Person(weapon: Bat), target: Turned(fighter: Zombie())),
        Fall(clip: "fall_back_a", rise: "rise_back_a", label: "Fall: back, first"),
        Fall(clip: "fall_back_b", rise: "rise_back_b", label: "Fall: back, second"),
        Fall(clip: "fall_back_c", rise: "rise_back_a", label: "Fall: back, third"),
        Fall(clip: "fall_front_a", rise: "rise_front_a", label: "Fall: front, first"),
        Fall(clip: "fall_front_b", rise: "rise_front_b", label: "Fall: front, second"),
        Of(id: "kill", label: "Kill", move: FightMove.Strike, striker: Person(weapon: Bat),
                target: Zombie() with { Hurt = true }) with { Kills = true },
        Of(id: "armor.plate", label: "Blow on plate armor", move: FightMove.Strike, striker: Person(weapon: Club),
                target: Zombie(kind: "armored") with { Armor = [("armor", "IT-20")] }),
        Of(id: "armor.helmet", label: "Blow on a helmet", move: FightMove.Strike, striker: Person(),
                target: Zombie(kind: "armored") with { Armor = [("headwear", "IT-18")] }),
        Of(id: "hurt.zombie", label: "Hurt zombie", move: FightMove.None, striker: null,
                target: Zombie() with { X = 2200, Hurt = true, Pace = -900 }),
        Of(id: "hurt.survivor", label: "Hurt survivor", move: FightMove.None, striker: null,
                target: Person() with { X = 0, Hurt = true }),
    ];

    internal required string Id { get; init; }

    /// <summary>Gets the name in the list of the page.</summary>
    internal required string Label { get; init; }

    internal required FightMove Move { get; init; }

    /// <summary>Gets who strikes, or null when nobody does.</summary>
    internal required FightFighter? Striker { get; init; }

    internal required FightFighter Target { get; init; }

    /// <summary>Gets the stumble or the fall that must show, or null for any.</summary>
    internal string? Clip { get; init; }

    /// <summary>Gets the rise that must show, or null for any.</summary>
    internal string? Rise { get; init; }

    /// <summary>Gets whether the blow takes the last health.</summary>
    internal bool Kills { get; init; }

    /// <summary>Finds a situation by its ID.</summary>
    internal static FightSituation Find(string id)
    {
        return All.First(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }

    private const string Knife = "IT-03";
    private const string Club = "IT-04";
    private const string Machete = "IT-05";
    private const string Bat = "IT-06";

    /// <summary>Half of the way between the two: a blow of each kind reaches over it.</summary>
    private const int Half = 520;

    private static FightSituation Of(string id, string label, FightMove move, FightFighter? striker,
            FightFighter target, string? clip = null)
    {
        return new FightSituation
        {
            Id = id,
            Label = label,
            Move = move,
            Striker = striker,
            Target = target,
            Clip = clip,
        };
    }

    /// <summary>The fist of a brute throws a survivor down: on its back from the front, on its face from behind.
    /// </summary>
    private static FightSituation Fall(string clip, string rise, string label)
    {
        bool front = clip.StartsWith(value: "fall_front", comparisonType: StringComparison.Ordinal);
        return Of(id: clip.Replace(oldChar: '_', newChar: '.'), label: label, move: FightMove.Blow,
                striker: Zombie(kind: "brute"), target: front ? Turned(fighter: Person()) : Person(),
                clip: clip) with
        { Rise = rise };
    }

    private static FightFighter Person(string? weapon = null)
    {
        return new FightFighter { X = -Half, Facing = 1, Weapon = weapon };
    }

    private static FightFighter Zombie(string kind = "shambler")
    {
        return new FightFighter { Archetype = kind, X = Half, Facing = -1 };
    }

    private static FightFighter Turned(FightFighter fighter)
    {
        return fighter with { Facing = -fighter.Facing };
    }
}
