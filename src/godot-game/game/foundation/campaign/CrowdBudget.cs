using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Decides what a crowd may cost. Only characters and bodies near the camera have a rig, so the work follows what a
/// player can see and not how many zombies the world has. The nearest are built first, for a fixed time in each frame,
/// and a large crowd moves in turns.
/// </summary>
internal static class CrowdBudget
{
    /// <summary>
    /// A rig is built up to this distance from the camera. The view ends at 16 u. Farther characters are still heard,
    /// see <see cref="Hears"/>.
    /// </summary>
    internal const int NearSubunits = 28_000;

    /// <summary>A rig that exists is kept up to this distance, so one at the edge does not come and go.</summary>
    internal const int KeepSubunits = 30_000;

    /// <summary>The time in a frame after which no further rig is started.</summary>
    internal const int BuildMicroseconds = 3_000;

    /// <summary>Up to this many rigs, all of them move in every frame.</summary>
    internal const int EveryFrame = 60;

    /// <summary>Up to this many rigs, each of them moves in every second frame, and above it in every third.</summary>
    internal const int EverySecond = 120;

    /// <summary>The longest step that a rig motion accepts. It cuts a longer one and loses its sounds.</summary>
    internal const int LongestWaitMilliseconds = 250;

    /// <summary>How many rigs of each body wait for reuse.</summary>
    internal const int PoolPerBody = 16;

    internal static bool Near(double x, double camera)
    {
        return Math.Abs(value: x - camera) <= NearSubunits;
    }

    /// <summary>Gets whether a rig that exists stays.</summary>
    internal static bool Keeps(double x, double camera)
    {
        return Math.Abs(value: x - camera) <= KeepSubunits;
    }

    /// <summary>Gets whether a character is near enough that any sound of it can be heard.</summary>
    internal static bool Hears(double x, double camera)
    {
        return Math.Abs(value: x - camera) < SoundSpace.Audible;
    }

    /// <summary>
    /// Gets the order to build in: the player's own character, the characters of the other players, who have a label
    /// over their heads, and then the nearest to the camera.
    /// </summary>
    internal static IEnumerable<EquipmentProjectionSubject> Order(IEnumerable<EquipmentProjectionSubject> subjects,
            string? own, double camera)
    {
        return subjects.OrderBy(keySelector: subject => StringComparer.Ordinal.Equals(x: subject.Id, y: own) ? 0
                : subject.Binding is not null ? 1 : 2)
                .ThenBy(keySelector: subject => Math.Abs(value: subject.At.x - camera))
                .ThenBy(keySelector: subject => subject.Id, comparer: StringComparer.Ordinal);
    }

    /// <summary>Gets whether a frame that built so many rigs in this time may start another one.</summary>
    internal static bool Builds(int built, double microseconds)
    {
        return built == 0 || microseconds < BuildMicroseconds;
    }

    /// <summary>
    /// Gets whether a rig that is not needed waits for reuse. The rig of a body does not: the things of its hands have
    /// left the skeleton for good.
    /// </summary>
    internal static bool Pools(int waiting, bool fallen)
    {
        return !fallen && waiting < PoolPerBody;
    }

    /// <summary>Gets in how many frames each rig of a crowd moves once.</summary>
    internal static int Every(int rigs)
    {
        return rigs <= EveryFrame ? 1 : rigs <= EverySecond ? 2 : 3;
    }

    /// <summary>
    /// Gets whether a character moves in every frame of any crowd: the player's own one, one of another player, and one
    /// that strikes, winds up a blow, still answers to a hit or lies on the ground. The host shows a hit for longer
    /// than the body answers to it.
    /// </summary>
    internal static bool Always(EquipmentProjectionSubject subject, string? own, long elapsed)
    {
        return subject.Binding is not null || StringComparer.Ordinal.Equals(x: subject.Id, y: own)
                || subject.StrikeAt <= elapsed && elapsed < subject.StrikeUntil
                || subject.FlinchAt <= elapsed && elapsed - subject.FlinchAt < RigReaction.Milliseconds
                || (subject.Hit is { } hit && elapsed - hit.At < RigReaction.Length(hit: hit))
                || subject.Fall is not null || elapsed < subject.WindUp?.LandsAt;
    }

    /// <summary>
    /// Gets which rigs move in this frame. Each one tells whether it always moves and how much game time in
    /// milliseconds has passed since it last did. Those that waited longest come first, so the turns go round also when
    /// rigs come and go. One that could wait too long until the next frame moves too, and so does one from the time
    /// before a restored state.
    /// </summary>
    internal static ImmutableArray<bool> Turns(ImmutableArray<(bool Always, double Waited)> rigs, double frame)
    {
        int every = Every(rigs: rigs.Length);
        double patience = LongestWaitMilliseconds - Math.Max(val1: frame, val2: LongFrameMilliseconds);
        int[] queue = [.. Enumerable.Range(start: 0, count: rigs.Length).Where(predicate: index => !rigs[index].Always)
                .OrderByDescending(keySelector: index => rigs[index].Waited)];
        bool[] turns = [.. rigs.Select(selector: rig => rig.Always || rig.Waited < 0 || rig.Waited > patience)];
        foreach (int index in queue.Take(count: (queue.Length + every - 1) / every))
        {
            turns[index] = true;
        }

        return [.. turns];
    }

    /// <summary>
    /// A frame that is this long is still expected at any time: a rig waits only as long as such a frame leaves it
    /// within its longest wait.
    /// </summary>
    private const int LongFrameMilliseconds = 130;
}
