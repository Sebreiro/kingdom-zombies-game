using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Blows: the swing, the hit, the voices of both sides and the deaths. The rules count the damage at the start of a
/// strike and the drawn blow lands a moment later, so everything here waits for the drawn contact. A spit only leaves
/// the mouth here: it flies, and <see cref="SoundBows"/> hears where it ends.
/// </summary>
internal static class SoundStrikes
{
    internal const string Bloater = "CH-08";

    /// <summary>
    /// Gets whether a strike is a spit: a zombie that aims without a bow. The rig draws the same strikes as spits.
    /// </summary>
    internal static bool Spits(EquipmentProjectionSubject actor)
    {
        return actor is { Hostile: true, Aim: not null } && !SoundWear.Bow(actor: actor);
    }

    /// <summary>
    /// Hears a strike that begins; a shot belongs to the bow. A second hand that joins the blow of the first one
    /// leaves the start of the strike as it is, and then only its own blow sounds.
    /// </summary>
    internal static void Strike(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        string? heard = actor is { StrikeHand: "both", StrikeAt: not null } && actor.StrikeAt == before.StrikeAt
                && before.StrikeHand is "left" or "right" ? before.StrikeHand : null;
        if ((heard is null ? sheet.Changed(at: actor.StrikeAt, before: before.StrikeAt)
                : sheet.Scene.Frame.Elapsed - actor.StrikeAt) is not { } age)
        {
            return;
        }

        if (Spits(actor: actor))
        {
            sheet.Say(actor: actor, cue: "spit.release", delay: Late(contact: SoundHands.LeadMilliseconds, age: age));
            return;
        }

        if (actor.Aim.HasValue)
        {
            return;
        }

        bool claws = false;
        foreach (SoundBlow blow in SoundHands.Blows(actor: actor).Where(predicate: blow => heard is null
                || blow.Right != (heard is "right")))
        {
            claws = actor.Hostile && blow.Weapon is "fist";
            double lead = blow.Contact - Math.Max(val1: 0, val2: age) - Peak(weapon: blow.Weapon);
            sheet.Say(actor: actor, cue: "swing." + blow.Weapon + (blow.Right ? ".right" : ".left"),
                    delay: Math.Max(val1: 0, val2: lead), gain: claws ? ClawSwing : 1,
                    skip: Math.Max(val1: 0, val2: -lead) / 1_000);
        }

        if (actor.Hostile)
        {
            sheet.Say(actor: actor, cue: Bloated(actor: actor) ? "spit.gather" : "zombie.attack",
                    gain: claws ? 1 : 0.8);
        }
        else if (heard is null && sheet.Random.Chance(share: EffortShare))
        {
            sheet.Say(actor: actor, cue: "effort.strike");
        }
    }

    /// <summary>
    /// Hears the blows that met a living character, and its cry. The characters of the frame before tell which hand
    /// of the attacker struck already.
    /// </summary>
    internal static void Hurt(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before,
            IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        if (sheet.Changed(at: actor.FlinchAt, before: before.FlinchAt) is not { } age)
        {
            return;
        }

        double contact = Hit(sheet: sheet, victim: actor, at: actor.FlinchAt, age: age, earlier: before.FlinchAt,
                seen: seen);
        if (!actor.Hostile || sheet.Random.Chance(share: ZombieCryShare))
        {
            sheet.Say(actor: actor, cue: actor.Hostile ? "zombie.hurt" : "hurt", delay: contact + 40);
        }
    }

    /// <summary>
    /// Hears a death: the last blow, the voice, the fall and the burst of a bloater. The characters of the frame
    /// before tell which blow was heard already.
    /// </summary>
    internal static void Death(SoundSheet sheet, EquipmentProjectionSubject corpse, double age,
            IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        double contact = Hit(sheet: sheet, victim: corpse, at: corpse.DiedAt, age: age,
                earlier: seen.GetValueOrDefault(key: corpse.Survivor ?? corpse.Id)?.FlinchAt, seen: seen);
        sheet.Put(source: corpse.Id, at: corpse.At, cue: corpse.Hostile ? "zombie.death" : "death.breath",
                delay: contact + 30);
        sheet.Put(source: corpse.Id, at: corpse.At, cue: "death.fall", delay: Late(contact: FallMilliseconds,
                age: age));
        if (Bloated(actor: corpse))
        {
            sheet.Put(source: corpse.Id, at: corpse.At, cue: "zombie.burst", delay: contact + 60);
        }
    }

    private const double ClawSwing = 0.55;
    private const double EffortShare = 0.4;
    private const double ZombieCryShare = 0.75;
    private const double ClothShare = 0.25;

    /// <summary>The drawn body meets the ground 540 ms after the death; the sound needs 200 ms to its thump.</summary>
    private const double FallMilliseconds = 340;

    /// <summary>Gets whether this is the acid bloater: it gurgles, its blows are wet and its body bursts.</summary>
    private static bool Bloated(EquipmentProjectionSubject actor)
    {
        return actor.Hostile && StringComparer.Ordinal.Equals(x: actor.Body, y: Bloater);
    }

    /// <summary>Gets the milliseconds from the start of a swing sound to its loudest moment.</summary>
    private static double Peak(string weapon)
    {
        return weapon switch
        {
            "fist" => 95,
            "knife" => 80,
            "machete" => 125,
            "club" => 145,
            _ => 150,
        };
    }

    private static double Late(double contact, double age)
    {
        return Math.Max(val1: 0, val2: contact - Math.Max(val1: 0, val2: age));
    }

    /// <summary>
    /// Plays the blows of the nearest attacker and gets the delay of the first contact. A wound after the start of the
    /// strike comes from a second hand that joined the blow: the contacts still count from that start, and only the
    /// blow of the hand that joined sounds. When the frame with the first hand alone was never seen, the first blow is
    /// left out only if the wound before, at the start of the strike, already played it.
    /// </summary>
    private static double Hit(SoundSheet sheet, EquipmentProjectionSubject victim, double? at, double age,
            double? earlier, IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        EquipmentProjectionSubject? attacker = Attacker(actors: sheet.Scene.Frame.Actors, victim: victim, at: at);
        if (attacker is null)
        {
            return 0;
        }

        ImmutableArray<SoundBlow> blows = SoundHands.Blows(actor: attacker);
        if (at is { } wound && attacker.StrikeAt is { } strike && wound > strike)
        {
            age += wound - strike;
            string? first = seen.GetValueOrDefault(key: attacker.Id) is { } once && once.StrikeAt == strike
                    ? once.StrikeHand : null;
            if (first is "left" or "right")
            {
                blows = [.. blows.Where(predicate: blow => blow.Right != (first is "right"))];
            }
            else if (earlier == strike)
            {
                blows = [blows[^1]];
            }
        }

        foreach (SoundBlow blow in blows)
        {
            double delay = Late(contact: blow.Contact, age: age);
            sheet.Put(source: victim.Id, at: victim.At, cue: Impact(sheet: sheet, attacker: attacker, victim: victim,
                    weapon: blow.Weapon), delay: delay);
            if (Bloated(actor: attacker))
            {
                sheet.Put(source: victim.Id, at: victim.At, cue: "spit.hit", delay: delay, gain: 0.5);
            }
            else if (sheet.Random.Chance(share: ClothShare))
            {
                sheet.Put(source: victim.Id, at: victim.At, cue: "hit.cloth", delay: delay, gain: 0.7);
            }
        }

        return Late(contact: blows[0].Contact, age: age);
    }

    private static string Impact(SoundSheet sheet, EquipmentProjectionSubject attacker,
            EquipmentProjectionSubject victim, string weapon)
    {
        if (SoundWear.Armor(actor: victim, place: sheet.Random.Next()) is { } armor)
        {
            return "hit.armor." + armor;
        }

        return weapon switch
        {
            "fist" => attacker.Hostile ? "zombie.claw" : "hit.flesh.fist",
            "knife" or "machete" => "hit.flesh.blade",
            _ => "hit.flesh.blunt",
        };
    }

    private static EquipmentProjectionSubject? Attacker(IEnumerable<EquipmentProjectionSubject> actors,
            EquipmentProjectionSubject victim, double? at)
    {
        return actors.Where(predicate: actor => actor.StrikeAt is { } strike && (strike == at
                || (actor.StrikeHand is "both" && at > strike && at - strike <= SoundHands.LeadMilliseconds))
                && !actor.Aim.HasValue && actor.Hostile != victim.Hostile)
                .MinBy(keySelector: actor => SoundSpace.Distance(from: actor.At, to: victim.At));
    }
}
