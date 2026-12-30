using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Attacks as their attacker makes them: the swing, the kick and the voice. A swing is loudest when the drawn blow
/// lands. The rules count the damage of a person's strike at its start and the drawn blow lands a moment later; the
/// blow of a zombie and the heavy blow of a player wind up first, and one that is cancelled falls silent. A spit only
/// leaves the mouth here: it flies, and <see cref="SoundBows"/> hears where it ends. What a blow does to a body is in
/// <see cref="SoundWounds"/>.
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

    /// <summary>Gets whether this is the acid bloater: it gurgles, its blows are wet and its body bursts.</summary>
    internal static bool Bloated(EquipmentProjectionSubject actor)
    {
        return actor.Hostile && StringComparer.Ordinal.Equals(x: actor.Body, y: Bloater);
    }

    /// <summary>
    /// Hears a strike of a person or of a test stand-in that begins, a spit and a kick; a shot belongs to the bow and a
    /// blow with a wind-up to <see cref="WindUp"/>. A second hand that joins the blow of the first one leaves the start
    /// of the strike as it is, and then only its own blow sounds.
    /// </summary>
    internal static void Strike(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        if (sheet.Changed(at: actor.ShoveAt, before: before.ShoveAt) is { } since and < SoundHands.KickMilliseconds)
        {
            Swing(sheet: sheet, actor: actor, cue: "kick.swing",
                    lead: SoundHands.KickMilliseconds - Math.Max(val1: 0, val2: since) - KickPeak);
        }

        string? heard = SoundHands.Joined(actor: actor, before: before);
        if ((heard is null ? sheet.Changed(at: actor.StrikeAt, before: before.StrikeAt)
                : sheet.Scene.Frame.Elapsed - actor.StrikeAt) is not { } age)
        {
            return;
        }

        if (Spits(actor: actor))
        {
            sheet.Say(actor: actor, cue: "spit.release", delay: Math.Max(val1: 0,
                    val2: SoundHands.LeadMilliseconds - Math.Max(val1: 0, val2: age)));
            return;
        }

        if ((actor.Hostile && !actor.StandIn) || actor.Aim.HasValue || actor.StrikeHeavy)
        {
            return;
        }

        foreach (SoundBlow blow in SoundHands.Blows(actor: actor).Where(predicate: blow => heard is null
                || blow.Right != (heard is "right")))
        {
            Swing(sheet: sheet, actor: actor, cue: Cue(blow: blow),
                    lead: blow.Contact - Math.Max(val1: 0, val2: age) - Peak(blow: blow));
        }

        if (heard is null && sheet.Random.Chance(share: EffortShare))
        {
            sheet.Say(actor: actor, cue: "effort.strike");
        }
    }

    /// <summary>
    /// Hears a blow that winds up: the voice of a zombie at its beginning, and each swing so early that it is loudest
    /// at the landing. It must be asked in every frame, also when nothing about the character changed, because the
    /// swing starts in the middle of the wind-up. A blow that landed before anybody heard of it has no swing.
    /// </summary>
    internal static void WindUp(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        if (actor.WindUp is not { } windUp)
        {
            return;
        }

        bool fresh = before.WindUp?.At != windUp.At;
        bool claws = false;
        var landing = new SoundLanding { Start = windUp.At, At = windUp.LandsAt, Heavy = windUp.Hand is not null };
        foreach (SoundBlow blow in SoundHands.Blows(actor: actor, landing: landing))
        {
            claws = actor.Hostile && blow.Weapon is "fist";
            double peak = Peak(blow: blow);
            if (sheet.Reached(moment: windUp.At + blow.Contact - peak, fresh: fresh) is { } late && late <= peak)
            {
                sheet.Say(actor: actor, cue: Cue(blow: blow), gain: claws ? ClawSwing : 1, skip: late / 1_000,
                        tag: Tag(id: actor.Id, blow: windUp));
            }
        }

        if (fresh && actor.Hostile && sheet.Scene.Frame.Elapsed < windUp.LandsAt)
        {
            sheet.Say(actor: actor, cue: Bloated(actor: actor) ? "spit.gather" : "zombie.attack",
                    gain: claws ? 1 : 0.8);
        }
    }

    /// <summary>
    /// Lets the swing of every blow fade that was in the air in the last frame and is cancelled now, because its
    /// attacker staggers, fell, died or left. A blow whose interval is over at its landing is gone too, but it landed.
    /// </summary>
    internal static void Cancel(SoundSheet sheet, IReadOnlyDictionary<string, EquipmentProjectionSubject> seen)
    {
        double now = sheet.Scene.Frame.Elapsed;
        foreach ((string id, EquipmentProjectionSubject before) in seen)
        {
            if (before.WindUp is not { } blow || !sheet.Ahead(moment: blow.LandsAt))
            {
                continue;
            }

            EquipmentProjectionSubject? actor = sheet.Find(id: id);
            if (actor?.WindUp?.At != blow.At && (actor is null || now < blow.LandsAt || blow.Hand is not null
                    || (actor.StrikeAt == before.StrikeAt && now < actor.StrikeUntil)))
            {
                sheet.Stop(tag: Tag(id: id, blow: blow));
            }
        }
    }

    private const double ClawSwing = 0.55;
    private const double EffortShare = 0.4;

    /// <summary>The time from the start of the kick sound to its loudest moment.</summary>
    private const double KickPeak = 130;

    private static string Tag(string id, EquipmentProjectionWindUp blow)
    {
        return FormattableString.Invariant(formattable: $"blow:{id}:{blow.At}");
    }

    private static string Cue(SoundBlow blow)
    {
        return (blow.Heavy ? "heavy." : "swing.") + blow.Weapon + (blow.Right ? ".right" : ".left");
    }

    /// <summary>Plays a swing that is due in a time; the part that is late already is left out.</summary>
    private static void Swing(SoundSheet sheet, EquipmentProjectionSubject actor, string cue, double lead)
    {
        sheet.Say(actor: actor, cue: cue, delay: Math.Max(val1: 0, val2: lead),
                skip: Math.Max(val1: 0, val2: -lead) / 1_000);
    }

    /// <summary>Gets the milliseconds from the start of a swing sound to its loudest moment.</summary>
    private static double Peak(SoundBlow blow)
    {
        return (blow.Weapon, blow.Heavy) switch
        {
            ("fist", false) => 95,
            ("knife", false) => 80,
            ("machete", false) => 125,
            ("club", false) => 145,
            (_, false) => 150,
            ("fist", true) => 160,
            ("knife", true) => 140,
            ("machete", true) => 185,
            ("club", true) => 270,
            (_, true) => 235,
        };
    }
}
