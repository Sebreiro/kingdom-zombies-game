using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.World;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// One camp archer as the character it is drawn with (specification 17.4): the survivor body in a coat, a cap,
/// trousers and boots with a bow in the left hand. It turns the post, the target and the seen arrows into the
/// projected subject the character art takes, so an archer aims, releases and nocks like a survivor with a bow. It
/// aims along the start of the arc that meets the target, where its arrow leaves.
/// </summary>
internal sealed class CampArcher
{
    /// <summary>The layer of an archer: in front of the plants and the banner of a rally, behind the zombies.</summary>
    internal const int Layer = 4;

    /// <summary>
    /// Gets the archer at one moment. A release starts the firing interval as the subject's strike; the strike keeps
    /// the last aim until it ends, so an archer whose target just fell finishes the shot. Without a target and a strike
    /// the archer stands idle and looks the way its post faces. A clock that went back forgets the release.
    /// </summary>
    internal EquipmentProjectionSubject Subject(CampGuardPost post, decimal ground, (double X, double Y)? target,
            bool released, long elapsed)
    {
        if (released)
        {
            _releasedAt = elapsed;
        }
        else if (elapsed < _releasedAt)
        {
            _releasedAt = null;
        }

        bool striking = _releasedAt is { } start && elapsed < start + post.IntervalMilliseconds;
        (double X, double Y) at = ((double)post.X, (double)(ground + post.HeightSubunits));
        _aim = target is { } point ? ArrowPath.Sight(release: ArrowPath.Release(feet: at), target: point)
                : striking ? _aim : null;
        long? strike = striking && _aim.HasValue ? _releasedAt : null;
        return new EquipmentProjectionSubject(id: post.Slot, body: RigBodies.Survivor,
                at: at, facing: post.Facing, layers: _outfit,
                crowned: false, hostile: false, movement: "idle", strikeAt: strike,
                strikeUntil: strike + post.IntervalMilliseconds, aim: _aim, arrowReady: true);
    }

    private static readonly ImmutableArray<EquipmentProjectionLayer> _outfit =
    [
        new(slot: "headwear", item: "IT-14", broken: false), new(slot: "torso", item: "IT-13", broken: false),
        new(slot: "legs", item: "IT-12", broken: false), new(slot: "boots", item: "IT-17", broken: false),
        new(slot: "left", item: "IT-07", broken: false),
    ];

    private long? _releasedAt;
    private (double X, double Y)? _aim;
}
