using System;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// The breath of the local survivor; nobody else's is heard. A runner breathes with the steps. Someone short of
/// stamina pants, faster and louder the less is left, until enough has come back. At rest a calm breath is heard now
/// and then.
/// </summary>
internal sealed class SoundBreaths
{
    internal const int TiredFrom = 30;
    internal const int TiredUntil = 60;

    internal void Hear(SoundSheet sheet)
    {
        double now = sheet.Scene.Now;
        EquipmentProjectionSubject? own = sheet.Scene.Frame.Actors.FirstOrDefault(
                predicate: actor => sheet.Own(id: actor.Id));
        if (own is null)
        {
            Clear();
            return;
        }

        int stamina = own.Stamina ?? 100;
        _tired = stamina <= TiredFrom || _tired && stamina < TiredUntil;
        int steps = sheet.Scene.Beats.Count(predicate: beat => beat.Beat.Kind is RigBeatKind.StepRun
                && sheet.Own(id: beat.Actor.Id));
        _steps = steps > 0 ? _steps + steps : now - _ranAt > PauseMilliseconds ? 0 : _steps;
        _ranAt = steps > 0 ? now : _ranAt;
        _calmAt ??= now + sheet.Random.Between(low: 4_000, high: 12_000);
        if (_tired)
        {
            Pant(sheet: sheet, own: own, share: Math.Clamp(value: stamina / (double)TiredUntil, min: 0, max: 1));
        }
        else if (steps > 0 && _steps >= WarmSteps && _steps % 2 == 0)
        {
            Breathe(sheet: sheet, own: own, kind: "run", gain: 1);
        }
        else if (_steps == 0 && now >= _calmAt)
        {
            sheet.Say(actor: own, cue: "breath.calm.in");
            sheet.Say(actor: own, cue: "breath.calm.out", delay: 1_150);
        }

        if (_tired || _steps > 0 || now >= _calmAt)
        {
            _calmAt = now + sheet.Random.Between(low: 12_000, high: 25_000);
        }
    }

    internal void Clear()
    {
        _tired = false;
        _out = false;
        _steps = 0;
        _pantAt = 0;
        _calmAt = null;
    }

    private const int WarmSteps = 6;
    private const double PauseMilliseconds = 900;

    private bool _tired;
    private bool _out;
    private int _steps;
    private double _ranAt;
    private double _pantAt;
    private double? _calmAt;

    private void Pant(SoundSheet sheet, EquipmentProjectionSubject own, double share)
    {
        if (sheet.Scene.Now >= _pantAt)
        {
            Breathe(sheet: sheet, own: own, kind: "tired", gain: 1 - 0.55 * share);
            _pantAt = sheet.Scene.Now + 620 + 530 * share;
        }
    }

    private void Breathe(SoundSheet sheet, EquipmentProjectionSubject own, string kind, double gain)
    {
        sheet.Say(actor: own, cue: "breath." + kind + (_out ? ".out" : ".in"), gain: gain);
        _out = !_out;
    }
}
