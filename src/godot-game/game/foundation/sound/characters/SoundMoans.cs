using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// The moans of the zombies in hearing range. One timer serves all of them, so a horde of forty moans more often than
/// a single zombie but never turns into a wall of voices.
/// </summary>
internal sealed class SoundMoans
{
    internal const double ShortestMilliseconds = 900;

    internal void Hear(SoundSheet sheet)
    {
        ImmutableArray<EquipmentProjectionSubject> near = [.. sheet.Scene.Frame.Actors.Where(
                predicate: actor => actor.Hostile && sheet.Distance(actor: actor) < Range)];
        if (near.IsEmpty)
        {
            _next = null;
            return;
        }

        double now = sheet.Scene.Now;
        _next ??= now + sheet.Random.Between(low: 600, high: 4_000);
        if (now < _next)
        {
            return;
        }

        int voice = sheet.Random.Pick(count: near.Length, previous: _voice);
        _voice = voice;
        sheet.Say(actor: near[voice], cue: "zombie.moan");
        _next = now + Math.Max(val1: ShortestMilliseconds, val2: sheet.Random.Between(low: 4_000, high: 14_000)
                / Math.Min(val1: near.Length, val2: 8));
    }

    internal void Clear()
    {
        _next = null;
        _voice = -1;
    }

    private const double Range = 34_000;

    private double? _next;
    private int _voice = -1;
}
