using System;
using System.Collections.Generic;
using Frames = System.Collections.Immutable.ImmutableArray<string>;
using States = System.Collections.Generic.IReadOnlyDictionary<string, string>;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The pictures of the barracks, the sawmill and the workshop (pack camp-buildings): which part a Sites row of
/// these kinds draws, which working frame a working sawmill shows, and the two times of the presentation block of
/// buildings.json. <see cref="CampBuildingReader"/> reads it. No part is mirrored: each picture is drawn for the
/// side its site stands on.
/// </summary>
internal sealed class CampBuildingArt
{
    internal const string Pack = "camp-buildings";

    /// <summary>
    /// Gets the time of one pass through the working frames of a sawmill, in whole milliseconds of the world clock
    /// Elapsed (presentation.sawCycleMilliseconds). The cycle number is Elapsed divided by this time, and the first
    /// working frame shows at the start of each cycle.
    /// </summary>
    internal required long SawCycleMilliseconds { get; init; }

    /// <summary>
    /// Gets the time between two work sounds of a working workshop, in whole milliseconds of the world clock Elapsed
    /// (presentation.workshopSoundMilliseconds).
    /// </summary>
    internal required long WorkshopSoundMilliseconds { get; init; }

    /// <summary>Gets the art model the pack was read for: its damage steps choose the state picture.</summary>
    internal required CampArtModel Model { get; init; }

    /// <summary>Gets the part key of each state word (four states, frame, frame-damaged) by kind and level.</summary>
    internal required IReadOnlyDictionary<(string Kind, int Level), States> Levels { get; init; }

    /// <summary>Gets the part keys of the working frames in play order, by kind and level.</summary>
    internal required IReadOnlyDictionary<(string Kind, int Level), Frames> WorkingFrames { get; init; }

    /// <summary>Gets the part key of the site marker by kind.</summary>
    internal required IReadOnlyDictionary<string, string> Markers { get; init; }

    /// <summary>Gets the ground anchor of each part in sheet pixels from its left and top edge.</summary>
    internal required IReadOnlyDictionary<string, (int X, int Y)> Anchors { get; init; }

    /// <summary>
    /// Chooses the part a Sites row of the kind Barracks, Sawmill or Workshop draws, by the rule of a wall
    /// (<see cref="CampArtCatalog.Structure"/>): the marker while Unbuilt, the frame of the target level or its
    /// damaged frame below newFrameMaxHealthFraction, the level picture by health with the scaffold during an
    /// Upgrade or Repair, and the destroyed picture of the reported level, or the marker at level 0. Any other kind,
    /// and a level the pack does not have, gives null.
    /// </summary>
    internal CampArtPart? Structure(CampCueSite site)
    {
        if (PackKind(kind: site.Kind) is not { } kind)
        {
            return null;
        }

        double health = site.Health is { } now && site.Maximum is > 0 ? now / site.Maximum.Value : 1;
        bool scaffold = site.State is "Completed" && site.Order is "Upgrade" or "Repair";
        string frame = health < Model.FrameDamagedBelow ? "frame-damaged" : "frame";
        int target = Math.Max(val1: site.OrderTier ?? site.Tier, val2: 1);
        return site.State switch
        {
            "Unbuilt" => Marker(kind: kind),
            "Frame" => Level(kind: kind, level: target, state: frame, scaffold: false),
            "Completed" => Level(kind: kind, level: Math.Max(val1: site.Tier, val2: 1),
                    state: Model.Damage(health: health), scaffold: scaffold),
            _ => site.Tier >= 1 ? Level(kind: kind, level: site.Tier, state: "destroyed", scaffold: false)
                    : Marker(kind: kind),
        };
    }

    /// <summary>
    /// Chooses the working frame drawn over a completed building whose Works row says it works: the frame at the
    /// place of the world clock inside one cycle. The number of frames comes from the pack and the cycle time from
    /// buildings.json. A building that does not work, is not Completed or has no working frames gives null; a
    /// negative clock counts as 0.
    /// </summary>
    internal CampArtPart? Working(CampCueSite site, bool working, long elapsed)
    {
        if (!working || site.State is not "Completed" || PackKind(kind: site.Kind) is not { } kind
                || !WorkingFrames.TryGetValue(key: (kind, Math.Max(val1: site.Tier, val2: 1)),
                        value: out Frames frames) || frames.IsEmpty)
        {
            return null;
        }

        long inside = Math.Max(val1: elapsed, val2: 0) % SawCycleMilliseconds;
        return Part(key: frames[(int)(inside * frames.Length / SawCycleMilliseconds)], scaffold: false);
    }

    private static string? PackKind(string kind)
    {
        return kind switch
        {
            "Barracks" => "barracks",
            "Sawmill" => "sawmill",
            "Workshop" => "workshop",
            _ => null,
        };
    }

    private CampArtPart? Marker(string kind)
    {
        return Markers.TryGetValue(key: kind, value: out string? key) ? Part(key: key, scaffold: false) : null;
    }

    private CampArtPart? Level(string kind, int level, string state, bool scaffold)
    {
        return Levels.TryGetValue(key: (kind, level), value: out States? states)
                && states.TryGetValue(key: state, value: out string? key) ? Part(key: key, scaffold: scaffold) : null;
    }

    private CampArtPart? Part(string key, bool scaffold)
    {
        return Anchors.TryGetValue(key: key, value: out (int X, int Y) anchor)
                ? new CampArtPart(pack: Pack, key: key, anchorX: anchor.X, anchorY: anchor.Y, scaffold: scaffold)
                : null;
    }
}
