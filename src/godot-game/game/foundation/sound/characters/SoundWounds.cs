using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// What a blow does to a body: the hit, the blood, the cry and the death. The published hit says what hit and when, and
/// its number tells a new hit from one that was heard. The blow itself comes from the attacker that stands there, and
/// everything waits for the drawn contact. An arrow and a spit sound where they end, in <see cref="SoundBows"/>.
/// </summary>
internal static class SoundWounds
{
    /// <summary>
    /// Hears the blows that met a living character, and its cry. The characters of the frame before tell which hand
    /// of the attacker struck already.
    /// </summary>
    internal static void Hurt(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before,
            IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        double now = sheet.Scene.Frame.Elapsed;
        int fresh = actor.Hit is { } last && now - last.At < SoundSheet.FreshMilliseconds
                ? last.After(shown: before.Hit?.Number) : 0;
        EquipmentProjectionHit? hit = fresh > 0 ? actor.Hit : null;
        if (hit is { Kind: "kick" })
        {
            sheet.Put(source: actor.Id, at: actor.At, cue: "kick.hit",
                    delay: Math.Max(val1: 0, val2: hit.At + SoundHands.KickMilliseconds - now));
            hit = null;
        }

        double? flinch = sheet.Changed(at: actor.FlinchAt, before: before.FlinchAt).HasValue ? actor.FlinchAt : null;
        if ((hit?.At ?? flinch) is not { } at)
        {
            return;
        }

        bool single = hit is { Number: 1 } || (hit is not null && before.Hit is not null && fresh == 1);
        double contact = hit is { Kind: "arrow" or "spit" } && fresh == 1 ? 0 : Blows(sheet: sheet, victim: actor,
                at: at, hit: hit, single: single, earlier: before.FlinchAt, seen: seen);
        Bleed(sheet: sheet, victim: actor, delay: contact);
        if (!actor.Hostile || sheet.Random.Chance(share: ZombieCryShare))
        {
            sheet.Say(actor: actor, cue: actor.Hostile ? "zombie.hurt" : "hurt", delay: contact + 40);
        }
    }

    /// <summary>
    /// Hears a death: the last blow, the voice, the fall and the burst of a bloater. The characters of the frame
    /// before tell which blow was heard already. A body has no published hit, so the blow is the one that landed then.
    /// </summary>
    internal static void Death(SoundSheet sheet, EquipmentProjectionSubject corpse, double at,
            IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        double contact = Blows(sheet: sheet, victim: corpse, at: at, hit: null, single: false,
                earlier: seen.GetValueOrDefault(key: corpse.Survivor ?? corpse.Id)?.FlinchAt, seen: seen);
        Bleed(sheet: sheet, victim: corpse, delay: contact);
        sheet.Put(source: corpse.Id, at: corpse.At, cue: corpse.Hostile ? "zombie.death" : "death.breath",
                delay: contact + 30);
        sheet.Put(source: corpse.Id, at: corpse.At, cue: "death.fall", delay: Math.Clamp(
                value: at + FallMilliseconds - sheet.Scene.Frame.Elapsed, min: 0, max: FallMilliseconds));
        if (SoundStrikes.Bloated(actor: corpse))
        {
            sheet.Put(source: corpse.Id, at: corpse.At, cue: "zombie.burst", delay: contact + 60);
        }
    }

    private const double ZombieCryShare = 0.75;
    private const double ClothShare = 0.25;

    /// <summary>How much louder the hit of a heavy blow is.</summary>
    private const double HeavyGain = 1.2;

    /// <summary>The drawn body meets the ground 540 ms after the death; the sound needs 200 ms to its thump.</summary>
    private const double FallMilliseconds = 340;

    /// <summary>A little blood lands with every hit that takes health, unless this player switched the blood off.
    /// </summary>
    private static void Bleed(SoundSheet sheet, EquipmentProjectionSubject victim, double delay)
    {
        if (sheet.Scene.Blood)
        {
            sheet.Put(source: victim.Id, at: victim.At, cue: "blood.splat", delay: delay);
        }
    }

    /// <summary>
    /// Plays the blows of the attacker and gets the delay of the first contact. When nobody there can have struck it,
    /// for example because the attacker died in the same moment, the hit alone tells what is heard. Only one blow
    /// sounds for a <paramref name="single"/> new hit.
    /// </summary>
    private static double Blows(SoundSheet sheet, EquipmentProjectionSubject victim, double at,
            EquipmentProjectionHit? hit, bool single, double? earlier,
            IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        (EquipmentProjectionSubject Actor, double Start, ImmutableArray<SoundBlow> Blows)? found = Attacker(
                sheet: sheet, victim: victim, at: at, hit: hit);
        (double start, ImmutableArray<SoundBlow> blows) = found is { } attacker
                ? (attacker.Start, New(attacker: attacker, at: at, earlier: earlier, seen: seen))
                : hit is null ? (at, []) : (at, [Alone(victim: victim, hit: hit)]);
        if (single && blows.Length > 1)
        {
            blows = [blows.FirstOrDefault(predicate: blow => Fits(blow: blow, hit: hit)) ?? blows[0]];
        }

        foreach (SoundBlow blow in blows)
        {
            double delay = Delay(blow: blow);
            sheet.Put(source: victim.Id, at: victim.At, cue: Impact(sheet: sheet, victim: victim,
                    blow: blow, known: hit is not null || victim.DiedAt.HasValue), delay: delay,
                    gain: blow.Heavy ? HeavyGain : 1);
            if (found is { } wet && SoundStrikes.Bloated(actor: wet.Actor))
            {
                sheet.Put(source: victim.Id, at: victim.At, cue: "spit.hit", delay: delay, gain: 0.5);
            }
            else if (sheet.Random.Chance(share: ClothShare))
            {
                sheet.Put(source: victim.Id, at: victim.At, cue: "hit.cloth", delay: delay, gain: 0.7);
            }
        }

        return blows.IsEmpty ? 0 : Delay(blow: blows[0]);

        double Delay(SoundBlow blow)
        {
            return Math.Clamp(value: start + blow.Contact - sheet.Scene.Frame.Elapsed, min: 0, max: blow.Contact);
        }
    }

    /// <summary>
    /// Gets the blows of an attack that were not heard yet. A wound after the start of the strike comes from a second
    /// hand that joined the blow: the contacts still count from that start, and only the blow of the hand that joined
    /// sounds. When the frame with the first hand alone was never seen, the first blow is left out only if the wound
    /// before, at the start of the strike, already played it.
    /// </summary>
    private static ImmutableArray<SoundBlow> New(
            (EquipmentProjectionSubject Actor, double Start, ImmutableArray<SoundBlow> Blows) attacker, double at,
            double? earlier, IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        (EquipmentProjectionSubject actor, double start, ImmutableArray<SoundBlow> blows) = attacker;
        if (blows.Length < 2 || actor.StrikeHand is not "both" || at <= start)
        {
            return blows;
        }

        return SoundHands.Joined(actor: actor, before: seen.GetValueOrDefault(key: actor.Id)) is { } first
                ? [.. blows.Where(predicate: blow => blow.Right != (first is "right"))]
                : earlier == start ? [blows[^1]] : blows;
    }

    /// <summary>Makes the blow of a hit whose attacker is not there.</summary>
    private static SoundBlow Alone(EquipmentProjectionSubject victim, EquipmentProjectionHit hit)
    {
        return new SoundBlow
        {
            Right = true,
            Weapon = hit.Kind switch { "punch" => "fist", "thrust" => "knife", _ => "club" },
            Contact = victim.Hostile && !hit.Heavy ? SoundHands.LeadMilliseconds : 0,
            Heavy = hit.Heavy,
        };
    }

    private static bool Fits(SoundBlow blow, EquipmentProjectionHit? hit)
    {
        return hit is null || StringComparer.Ordinal.Equals(x: hit.Kind,
                y: Kind(blow: blow));
    }

    private static string Kind(SoundBlow blow)
    {
        return blow.Weapon switch { "fist" => "punch", "knife" => "thrust", _ => "swing" };
    }

    /// <summary>
    /// Gets the sound of a blow on a body. The place of a <paramref name="known"/> hit is the one where the picture
    /// shows it, so a blow that throws sparks clanks. A loss of health without a hit can have come from anywhere.
    /// </summary>
    private static string Impact(SoundSheet sheet, EquipmentProjectionSubject victim, SoundBlow blow,
            bool known)
    {
        string kind = Kind(blow: blow);
        if ((known ? SoundWear.Armor(actor: victim, kind: kind)
                : SoundWear.Armor(actor: victim, place: sheet.Random.Next())) is { } armor)
        {
            return "hit.armor." + armor;
        }

        return blow.Weapon switch
        {
            "fist" => victim.Hostile ? "hit.flesh.fist" : "zombie.claw",
            "knife" or "machete" => "hit.flesh.blade",
            _ => "hit.flesh.blunt",
        };
    }

    /// <summary>
    /// Finds the enemy whose blow landed at that moment and fits the hit, first on the side from which it came and
    /// then the nearest one.
    /// </summary>
    private static (EquipmentProjectionSubject Actor, double Start, ImmutableArray<SoundBlow> Blows)? Attacker(
            SoundSheet sheet, EquipmentProjectionSubject victim, double at, EquipmentProjectionHit? hit)
    {
        (EquipmentProjectionSubject Actor, double Start, ImmutableArray<SoundBlow> Blows)? best = null;
        (bool Wrong, double Distance) rank = default;
        foreach (EquipmentProjectionSubject actor in sheet.Scene.Frame.Actors)
        {
            if (actor.Hostile == victim.Hostile || SoundHands.Landed(actor: actor, at: at, heavy: hit?.Heavy)
                    is not { } landing)
            {
                continue;
            }

            (bool Wrong, double Distance) own = (hit is not null && (actor.At.x - victim.At.x) * hit.Side < 0,
                    SoundSpace.Distance(from: actor.At, to: victim.At));
            if (best is null || own.CompareTo(other: rank) < 0)
            {
                ImmutableArray<SoundBlow> blows = SoundHands.Blows(actor: actor, landing: landing);
                if (blows.Any(predicate: blow => Fits(blow: blow, hit: hit)))
                {
                    (best, rank) = ((actor, landing.Start, blows), own);
                }
            }
        }

        return best;
    }
}
