using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>The sounds of the feet and of what moves with the body, from the beats of the drawn motion.</summary>
internal static class SoundSteps
{
    internal static void Hear(SoundSheet sheet)
    {
        foreach ((EquipmentProjectionSubject actor, RigBeat beat) in sheet.Scene.Beats)
        {
            switch (beat.Kind)
            {
                case RigBeatKind.StepWalk:
                    Step(sheet: sheet, actor: actor, gait: "walk", force: beat.Strength, rustle: 0.33);
                    break;
                case RigBeatKind.StepRun:
                    Step(sheet: sheet, actor: actor, gait: "run", force: beat.Strength, rustle: 0.5);
                    break;
                case RigBeatKind.StepBack:
                    Step(sheet: sheet, actor: actor, gait: "back", force: beat.Strength, rustle: 0.25);
                    break;
                case RigBeatKind.Takeoff:
                    sheet.Say(actor: actor, cue: "jump.takeoff");
                    Rustle(sheet: sheet, actor: actor, share: 1, gain: 1);
                    if (!actor.Hostile && sheet.Random.Chance(share: EffortShare))
                    {
                        sheet.Say(actor: actor, cue: "effort.jump");
                    }

                    break;
                case RigBeatKind.Land:
                    bool heavy = beat.Strength >= HeavyLanding;
                    sheet.Say(actor: actor, cue: heavy ? "land.heavy" : "land.light",
                            gain: 0.6 + 0.4 * beat.Strength);
                    Rustle(sheet: sheet, actor: actor, share: 1, gain: 1);
                    break;
                case RigBeatKind.Turn:
                    sheet.Say(actor: actor, cue: "turn.scuff", gain: 0.8);
                    sheet.Say(actor: actor, cue: "cloth.turn", gain: 0.8);
                    break;
                case RigBeatKind.Skid:
                    sheet.Say(actor: actor, cue: "turn.skid", gain: 0.6 + 0.4 * beat.Strength);
                    sheet.Say(actor: actor, cue: "cloth.turn");
                    break;
            }
        }
    }

    private const double HeavyLanding = 0.55;
    private const double EffortShare = 0.4;

    /// <summary>The dragged part before the contact, which starts too early to be known, is left out.</summary>
    private const double BackLead = 0.06;
    private const double ZombieLead = 0.15;

    private static void Step(SoundSheet sheet, EquipmentProjectionSubject actor, string gait, double force,
            double rustle)
    {
        double gain = 0.95 + 0.15 * force;
        if (actor.Hostile)
        {
            sheet.Say(actor: actor, cue: "zombie.step", gain: gain, skip: ZombieLead);
            return;
        }

        sheet.Say(actor: actor, cue: "step." + sheet.Scene.Terrain.Under(x: actor.At.x) + "." + gait, gain: gain,
                skip: gait is "back" ? BackLead : 0);
        Rustle(sheet: sheet, actor: actor, share: rustle, gain: 0.7 + 0.3 * force);
    }

    private static void Rustle(SoundSheet sheet, EquipmentProjectionSubject actor, double share, double gain)
    {
        if (sheet.Random.Chance(share: share))
        {
            sheet.Say(actor: actor, cue: SoundWear.Loaded(actor: actor) && sheet.Random.Chance(share: 0.6)
                    ? "gear.move" : "cloth.move", gain: gain);
        }
    }
}
