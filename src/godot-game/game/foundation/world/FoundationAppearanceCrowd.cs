using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Owns the figures of the characters and bodies of the drawn state, survivors and zombies alike. Only those near the
/// camera have one, and <see cref="CrowdBudget"/> says when they are built and when they move. Those farther away are
/// only heard, see <see cref="CrowdSteps"/>. A rig that nobody needs
/// waits outside the world for the next actor with the same body.
/// </summary>
internal sealed class FoundationAppearanceCrowd : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _cast.Clear();
        foreach (RigActor rig in _pool.Values.SelectMany(selector: rigs => rigs))
        {
            rig.Dispose();
        }

        _pool.Clear();
    }

    /// <summary>
    /// The root holds the figures, the beats take what they do that sounds, and the effects show the hits on them.
    /// </summary>
    internal FoundationAppearanceCrowd(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets,
            RigBeats beats, FightEffects fight)
    {
        gateway.RequireThread();
        _fight = fight;
        _stage = new FightStage(effects: fight, root: root, gateway: gateway);
        _root = root;
        _gateway = gateway;
        _assets = assets;
        _beats = beats;
        _cast = new AppearanceCast<FoundationActorArt>(create: Create, fall: (art, corpse) =>
                art.Die(name: FoundationActorNode.Name(actorId: corpse.Id), corpse: corpse, frame: _frame),
                retire: Retire);
        _steps = new CrowdSteps(facts: subject => assets.Facts(body: subject.Body,
                node: FoundationActorNode.Name(actorId: subject.Id)));
    }

    /// <summary>Gets how many figures exist, had a turn, lie still and wait for reuse in the last frame.</summary>
    internal CrowdReport Report { get; private set; } = new();

    /// <summary>
    /// Shows a state. The aim is the live pointer of the player's own character, the works name the camp work that a
    /// character does, and the prey is what a hunter aims at.
    /// </summary>
    internal void Project(EquipmentProjectionFrame frame, string? own, (double x, double y)? aim,
            IReadOnlyDictionary<string, string> works, IReadOnlyDictionary<string, (double x, double y)> prey)
    {
        _gateway.RequireThread();
        _frame = frame;
        double camera = Camera(frame: frame);
        _stage.Follow(frame: frame);
        Build(frame: frame, own: own, camera: camera);
        var settled = new List<(EquipmentProjectionSubject Subject, FoundationActorArt Art)>();
        var moving = new List<(EquipmentProjectionSubject Subject, FoundationActorArt Art)>();
        foreach (EquipmentProjectionSubject subject in frame.Actors.Concat(second: frame.Corpses))
        {
            if (_cast.Find(subject: subject) is { } art)
            {
                (art.Rest is not null ? settled : moving).Add(item: (subject, art));
            }
        }

        ImmutableArray<bool> turns = CrowdBudget.Turns(rigs: [.. moving.Select(selector: item =>
                (CrowdBudget.Always(subject: item.Subject, own: own, elapsed: frame.Elapsed),
                        frame.Elapsed - (item.Art.TurnedAt ?? double.NegativeInfinity)))],
                frame: frame.Elapsed - _elapsed);
        _elapsed = frame.Elapsed;
        foreach (((EquipmentProjectionSubject subject, FoundationActorArt art), bool turn) in moving.Zip(second: turns)
                .Concat(second: settled.Select(selector: item => (item, true))))
        {
            Vector2 at = Point(frame: frame, position: subject.At, gateway: _gateway);
            int layer = subject.Hostile ? 0 : SurvivorZ;
            if (!turn)
            {
                art.Place(at: at, layer: layer);
                continue;
            }

            art.Apply(subject: subject, elapsed: frame.Elapsed, at: at,
                    cursor: StringComparer.Ordinal.Equals(x: subject.Id, y: own) ? aim : null,
                    work: works.GetValueOrDefault(key: subject.Id),
                    target: ArcherSight.For(archer: subject, frame: frame, prey: prey), layer: layer,
                    rest: _rests.GetValueOrDefault(key: subject.Id), drawn: _fight.Pause.Drawn(actor: Character(
                            subject: subject), elapsed: frame.Elapsed));
            Finish(subject: subject, art: art, elapsed: frame.Elapsed);
        }

        _stage.Land(own: own, camera: camera, find: subject => _cast.Find(subject: subject)?.Places);
        Forget(corpses: frame.Corpses);
        _steps.Advance(frame: frame, camera: camera, drawn: subject => _cast.Find(subject: subject) is not null,
                beats: _beats);
        Report = new CrowdReport
        {
            Heard = _steps.Count,
            Built = settled.Count + moving.Count,
            Animated = turns.Count(predicate: turn => turn),
            Settled = settled.Count,
            Pooled = _pool.Values.Sum(selector: rigs => rigs.Count),
            Bodies = _assets.Rigs.Loaded,
            Elapsed = frame.Elapsed,
        };
    }

    /// <summary>Gets the clip in which the figure of a character falls, or null for one that stands.</summary>
    internal string? FallClip(EquipmentProjectionSubject subject)
    {
        _gateway.RequireThread();
        return subject.Fall is null ? null : RigTumble.Falls(subject: subject, offset: _assets.Facts(body: subject.Body,
                node: FoundationActorNode.Name(actorId: subject.Id)).Offset);
    }

    /// <summary>Gets the place in the state that is in the middle of the view.</summary>
    internal double Camera(EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        return (WorldCamera.At(worldOffsetX: _root.GetGlobalTransformWithCanvas().Origin.X,
                viewportWidth: _root.GetViewportRect().Size.X) * 1000 / 16) + frame.Origin;
    }

    /// <summary>Gets a place of the state in pixels of the world layer.</summary>
    internal static Vector2 Point(EquipmentProjectionFrame frame, (double x, double y) position,
            MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return new Vector2(x: (float)((position.x - frame.Origin) * 16 / 1000),
                y: WorldCamera.GroundWorldPixels - (float)((position.y - frame.Ground) * 16 / 1000));
    }

    /// <summary>
    /// What a survivor adds to the layer of the characters. A survivor stands in front of the rocks of a portal, while
    /// a zombie comes out from behind them.
    /// </summary>
    private const int SurvivorZ = 2;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly RigBeats _beats;
    private readonly AppearanceCast<FoundationActorArt> _cast;
    private readonly CrowdSteps _steps;
    private readonly FightEffects _fight;
    private readonly FightStage _stage;

    /// <summary>The rigs that wait for reuse, by body. They are outside the scene tree.</summary>
    private readonly Dictionary<string, Stack<RigActor>> _pool = new(comparer: StringComparer.Ordinal);
    private long _elapsed;
    private EquipmentProjectionFrame _frame = new(revision: 0, elapsed: 0, origin: 0, ground: 0, actors: [],
            corpses: [], arrows: []);

    /// <summary>
    /// How each body lies, for as long as it is in the world. Its figure goes when the player walks away, and the next
    /// one lies in the same way.
    /// </summary>
    private readonly Dictionary<string, RigRest> _rests = new(comparer: StringComparer.Ordinal);

    /// <summary>Gets the ID that a character keeps when it is dead: its stains and its pause go on under it.</summary>
    private static string Character(EquipmentProjectionSubject subject)
    {
        return subject.Survivor ?? subject.Id;
    }

    /// <summary>
    /// Shows the blood on a figure that took its pose, and keeps how it rests and what sounded. Before the first hit of
    /// a run nobody asks for blood.
    /// </summary>
    private void Finish(EquipmentProjectionSubject subject, FoundationActorArt art, long elapsed)
    {
        _gateway.RequireThread();
        if (_fight.Stains.Count > 0)
        {
            art.Stain(fight: _fight, actor: Character(subject: subject), elapsed: elapsed);
        }

        if (art.Rest is { } rest)
        {
            _rests[subject.Id] = rest;
        }

        foreach (RigBeat beat in art.Beats)
        {
            _beats.Add(actor: subject, beat: beat);
        }
    }

    private void Forget(ImmutableArray<EquipmentProjectionSubject> corpses)
    {
        if (_rests.Count == 0)
        {
            return;
        }

        var there = corpses.Select(selector: corpse => corpse.Id).ToHashSet(comparer: StringComparer.Ordinal);
        foreach (string id in _rests.Keys.Where(predicate: id => !there.Contains(item: id)).ToArray())
        {
            _ = _rests.Remove(key: id);
        }
    }

    /// <summary>
    /// Hands the figures of the dead to their bodies, gives back those that are gone or far from the camera, and builds
    /// the missing ones near it.
    /// </summary>
    private void Build(EquipmentProjectionFrame frame, string? own, double camera)
    {
        _gateway.RequireThread();
        ulong start = Time.GetTicksUsec();
        IEnumerable<EquipmentProjectionSubject> missing = frame.Actors.Concat(second: frame.Corpses).Where(
                predicate: subject => CrowdBudget.Near(x: subject.At.x, camera: camera)
                        && _cast.Find(subject: subject) is null);
        _cast.Follow(frame: frame, order: CrowdBudget.Order(subjects: missing, own: own, camera: camera),
                may: made => CrowdBudget.Builds(built: made, microseconds: Time.GetTicksUsec() - start),
                stays: subject => CrowdBudget.Keeps(x: subject.At.x, camera: camera));
    }

    private FoundationActorArt Create(EquipmentProjectionSubject subject)
    {
        _gateway.RequireThread();
        var node = new Node2D { Name = FoundationActorNode.Name(actorId: subject.Id) };
        _root.AddChild(node: node);
        RigActor? waiting = null;
        _ = _pool.GetValueOrDefault(key: subject.Body)?.TryPop(result: out waiting);
        return new FoundationActorArt(root: node, gateway: _gateway, assets: _assets, body: subject.Body,
                waiting: waiting);
    }

    /// <summary>Gives a figure back that is gone or far away.</summary>
    private void Retire(FoundationActorArt art)
    {
        if (!_pool.TryGetValue(key: art.Body, value: out Stack<RigActor>? waiting))
        {
            waiting = new Stack<RigActor>();
            _pool.Add(key: art.Body, value: waiting);
        }

        if (CrowdBudget.Pools(waiting: waiting.Count, fallen: art.Fallen))
        {
            waiting.Push(item: art.Release());
        }
        else
        {
            art.Dispose();
        }
    }
}
