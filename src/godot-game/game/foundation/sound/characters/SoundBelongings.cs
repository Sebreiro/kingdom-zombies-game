using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>The sounds of a character's things: the bag or the pockets, taking, eating, dressing and breaking.
/// </summary>
internal sealed class SoundBelongings
{
    /// <summary>Hears what changed; the search of an open bag goes on only while the run does.</summary>
    internal void Hear(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before,
            bool running)
    {
        Wear(sheet: sheet, actor: actor, before: before);
        if (actor.Hostile)
        {
            return;
        }

        Bag(sheet: sheet, actor: actor, before: before, running: running);
        if (sheet.Changed(at: actor.ReachAt, before: before.ReachAt) is { } reach)
        {
            sheet.Say(actor: actor, cue: "hand.grab", delay: Math.Max(val1: 0, val2: GrabMilliseconds - reach));
        }

        if (sheet.Changed(at: actor.EatAt, before: before.EatAt) is { } meal)
        {
            sheet.Say(actor: actor, cue: "eat.bite");
            sheet.Say(actor: actor, cue: "eat.chew", delay: Math.Max(val1: 0, val2: 300 - meal));
            sheet.Say(actor: actor, cue: "eat.chew", delay: Math.Max(val1: 0, val2: 580 - meal));
            sheet.Say(actor: actor, cue: "eat.swallow", delay: Math.Max(val1: 0, val2: 880 - meal));
        }
    }

    internal void Clear()
    {
        _open.Clear();
    }

    /// <summary>Forgets the open bags of characters that are gone.</summary>
    internal void Keep(IReadOnlySet<string> ids)
    {
        foreach (string id in _open.Keys.Where(predicate: id => !ids.Contains(item: id)).ToArray())
        {
            _ = _open.Remove(key: id);
        }
    }

    private const double GrabMilliseconds = 180;
    private const double SettledMilliseconds = 8_000;

    private readonly Dictionary<string, (double Opened, double Next)> _open = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// Plays one sound for each kind of change, so putting on a whole outfit at once is one rustle. The hands of an
    /// archer change with every last arrow, so only a weapon that is taken up counts there.
    /// </summary>
    private static void Wear(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        if (actor.Layers.SequenceEqual(second: before.Layers))
        {
            return;
        }

        var was = before.Layers.ToDictionary(
                keySelector: layer => layer.Slot, comparer: StringComparer.Ordinal);
        var cues = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (EquipmentProjectionLayer layer in actor.Layers)
        {
            bool known = was.Remove(key: layer.Slot, value: out EquipmentProjectionLayer? old);
            if (known && StringComparer.Ordinal.Equals(x: old?.Item, y: layer.Item))
            {
                if (layer.Broken && old is { Broken: false })
                {
                    _ = cues.Add(item: SoundWear.Break(item: layer.Item));
                }
            }
            else if (SoundWear.Equip(slot: layer.Slot, item: layer.Item is "Empty" ? old?.Item ?? "Empty"
                    : layer.Item) is { } cue && !actor.Hostile && !(layer.Item is "Empty" && cue is "equip.weapon"))
            {
                _ = cues.Add(item: cue);
            }
        }

        foreach (EquipmentProjectionLayer gone in was.Values)
        {
            if (!actor.Hostile && gone.Slot is not ("left" or "right")
                    && SoundWear.Equip(slot: gone.Slot, item: gone.Item) is { } cue)
            {
                _ = cues.Add(item: cue);
            }
        }

        foreach (string cue in cues)
        {
            sheet.Say(actor: actor, cue: cue);
        }
    }

    /// <summary>Opens, searches and closes. A bag that stays open quiets down, so a long look is no long noise.
    /// </summary>
    private void Bag(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before,
            bool running)
    {
        double now = sheet.Scene.Now;
        string place = SoundWear.Pack(actor: actor) ? "bag" : "pocket";
        if (actor.BagOpen != before.BagOpen && sheet.Changed(at: actor.BagAt, before: before.BagAt).HasValue)
        {
            sheet.Say(actor: actor, cue: place + (actor.BagOpen ? ".open" : ".close"));
            _open[actor.Id] = (now, now + (place is "bag" ? 1_000 : 450));
        }

        if (!actor.BagOpen)
        {
            _ = _open.Remove(key: actor.Id);
            return;
        }

        if (!_open.TryGetValue(key: actor.Id, value: out (double Opened, double Next) search))
        {
            _open[actor.Id] = (now - SettledMilliseconds, now + 1_000);
        }
        else if (running && now >= search.Next)
        {
            double calm = Math.Clamp(value: (now - search.Opened) / SettledMilliseconds, min: 0, max: 1);
            sheet.Say(actor: actor, cue: place + ".search", gain: 1 - 0.55 * calm);
            _open[actor.Id] = (search.Opened, now + (1 + 1.5 * calm) * sheet.Random.Between(low: 750, high: 1_700));
        }
    }
}
