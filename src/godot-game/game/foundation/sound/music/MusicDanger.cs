using System;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Sound.Characters;

namespace KingdomZombies.Foundation.Sound.Music;

/// <summary>
/// Whether the moment is dangerous for the one who listens: a zombie comes near, stands very near or is at the camp,
/// or blows fall close by. The local survivor is the middle of it; a spectator's is the middle of the view.
/// </summary>
internal static class MusicDanger
{
    internal static bool Of(SoundScene scene)
    {
        EquipmentProjectionFrame frame = scene.Frame;
        double place = frame.Actors.FirstOrDefault(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id,
                y: scene.Local))?.At.x ?? scene.Listener.x;
        return frame.Actors.Any(predicate: actor => actor.Hostile
                ? Threat(actor: actor, place: place, camp: scene.Terrain.Camp)
                : Math.Abs(value: actor.At.x - place) < Approach && actor.FlinchAt is { } hit
                        && frame.Elapsed - hit is >= 0 and < FightMilliseconds);
    }

    private const double Beside = 8_000;
    private const double Approach = 16_000;
    private const double CampMargin = 4_000;
    private const double FightMilliseconds = 3_000;

    private static bool Threat(EquipmentProjectionSubject actor, double place, (double left, double right)? camp)
    {
        double distance = Math.Abs(value: actor.At.x - place);
        return distance < Beside || distance < Approach && actor.Movement is not "idle"
                || camp is { } ground && actor.At.x > ground.left - CampMargin
                        && actor.At.x < ground.right + CampMargin;
    }
}
