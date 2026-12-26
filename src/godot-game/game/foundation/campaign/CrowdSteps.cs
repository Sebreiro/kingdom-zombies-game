using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Moves the legs of the characters that can be heard but have no figure, because they are too far away to be seen. So
/// the steps and landings of a horde are heard before it comes into the picture. A character that gets a figure is left
/// to it.
/// </summary>
internal sealed class CrowdSteps
{
    /// <summary>The facts are the numbers of the rig that the character would have.</summary>
    internal CrowdSteps(Func<EquipmentProjectionSubject, RigFacts> facts)
    {
        _facts = facts;
    }

    /// <summary>Gets how many characters were followed in the last frame.</summary>
    internal int Count => _walkers.Count;

    /// <summary>Moves on to a state and gives every audible moment of the characters without a figure.</summary>
    /// <param name="frame">The drawn state.</param>
    /// <param name="camera">The place in the state that is in the middle of the view.</param>
    /// <param name="drawn">Whether a character has a figure, which finds the moments itself.</param>
    /// <param name="beats">Takes the moments.</param>
    internal void Advance(EquipmentProjectionFrame frame, double camera, Func<EquipmentProjectionSubject, bool> drawn,
            RigBeats beats)
    {
        foreach (EquipmentProjectionSubject subject in frame.Actors.Where(predicate: subject => CrowdBudget.Hears(
                x: subject.At.x, camera: camera) && !drawn(arg: subject)))
        {
            (RigLegs legs, long? last) = _walkers.TryGetValue(key: subject.Id, value: out (RigLegs, long) known)
                    ? known : (new RigLegs(facts: _facts(arg: subject)), (long?)null);
            (double delta, bool steady) = RigMotion.Since(last: last, elapsed: frame.Elapsed);
            _moments.Clear();
            legs.Advance(subject: subject, facing: subject.Facing, elapsed: frame.Elapsed, delta: delta,
                    steady: steady, hurry: subject.StrikeAt.HasValue, beats: _moments);
            _followed[subject.Id] = (legs, frame.Elapsed);
            foreach (RigBeat beat in _moments)
            {
                beats.Add(actor: subject, beat: beat);
            }
        }

        (_walkers, _followed) = (_followed, _walkers);
        _followed.Clear();
    }

    private readonly Func<EquipmentProjectionSubject, RigFacts> _facts;
    private readonly List<RigBeat> _moments = [];
    private Dictionary<string, (RigLegs Legs, long At)> _walkers = new(comparer: StringComparer.Ordinal);
    private Dictionary<string, (RigLegs Legs, long At)> _followed = new(comparer: StringComparer.Ordinal);
}
