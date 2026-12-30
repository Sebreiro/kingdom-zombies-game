using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Fight.Drawing;

/// <summary>
/// Brings the hits of the drawn state onto the figures. A hit that shakes or kills holds its actors as soon as it is
/// known, from the moment of the contact on, so their pose stops exactly there. The rest starts in the frame of the
/// contact, when the figures have taken their pose and can tell where the blow met. A hit on a character without a
/// figure is too far away to be seen. Main thread only.
/// </summary>
internal sealed class FightStage
{
    /// <summary>The root holds the figures and has the places of the world layer.</summary>
    internal FightStage(FightEffects effects, Node2D root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _effects = effects;
        _root = root;
        byte[] combat = FightEffects.Read(path: FightHarm.CombatPath, most: FightHarm.MaximumBytes, gateway: gateway);
        byte[] zombies = FightEffects.Read(path: FightHarm.ZombiesPath, most: FightHarm.MaximumBytes, gateway: gateway);
        _harm = FightHarm.Parse(combat: combat, zombies: zombies);
    }

    /// <summary>Finds the new hits. Call it before the figures take their poses.</summary>
    internal void Follow(EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        _frame = frame;
        _hits.Follow(frame: frame);
        foreach (FightHit hit in _hits.Fresh)
        {
            _effects.Pause.Hold(hit: hit, elapsed: frame.Elapsed);
        }
    }

    /// <summary>
    /// Starts the impacts whose blow lands in this frame. Call it after the figures took their poses.
    /// </summary>
    internal void Land(string? own, double camera, Func<EquipmentProjectionSubject, RigPlaces?> find)
    {
        _gateway.RequireThread();
        if (_frame is not { } frame)
        {
            return;
        }

        foreach (FightHit hit in _hits.Due())
        {
            if (Find(id: hit.Victim, frame: frame) is not { } victim || find(arg: victim) is not { } body)
            {
                continue;
            }

            double viewer = frame.Actors.FirstOrDefault(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id,
                    y: own))?.At.x ?? camera;
            RigPlaces? striker = hit.Blow is { Kick: false } blow && Find(id: blow.Actor.Id, frame: frame) is { } actor
                    ? find(arg: actor) : null;
            _effects.Impact(impact: FightImpacts.Make(hit: hit, victim: victim, at: Place(hit: hit, body: body,
                    striker: striker, helmet: FightPlaces.Wear(actor: victim, place: hit.Place) is FightWear.Helmet),
                    ground: WorldCamera.GroundWorldPixels,
                    distance: Math.Abs(value: victim.At.x - viewer) / 1000, damage: _harm.Of(hit: hit, victim: victim),
                    elapsed: frame.Elapsed));
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly FightEffects _effects;
    private readonly Node2D _root;
    private readonly FightHits _hits = new();
    private readonly FightHarm _harm;
    private EquipmentProjectionFrame? _frame;

    private static EquipmentProjectionSubject? Find(string id, EquipmentProjectionFrame frame)
    {
        return frame.Actors.FirstOrDefault(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id, y: id))
                ?? frame.Corpses.FirstOrDefault(predicate: corpse => StringComparer.Ordinal.Equals(
                        x: corpse.Survivor ?? corpse.Id, y: id));
    }

    /// <summary>Gets where the blow meets the drawn body, in pixels of the world layer.</summary>
    private (double x, double y) Place(FightHit hit, RigPlaces body, RigPlaces? striker, bool helmet)
    {
        _gateway.RequireThread();
        Transform2D world = _root.GetGlobalTransform().AffineInverse();
        (Vector2 middle, float radius) = body.Part(place: hit.Place);
        middle = world * middle;
        if (hit.Shot is { } shot && _frame is { } frame)
        {
            return Struck(at: FoundationAppearanceCrowd.Point(frame: frame, position: shot.at, gateway: _gateway),
                    head: world * body.Part(place: FightPlace.Head).middle, middle: middle, hips: world * body.Part(
                            place: FightPlace.Hips).middle, radius: radius * RigNames.WorldScale);
        }

        ((double x, double y), (double x, double y))? line = null;
        if (hit.Blow is { } blow && striker is not null)
        {
            (Vector2 hand, Vector2 tip) = striker.Blow(right: blow.Right, armed: blow.Item is not null);
            (hand, tip) = ((world * hand) - middle, (world * tip) - middle);
            line = ((hand.X, hand.Y), (tip.X, tip.Y));
        }

        (double x, double y) = FightPlaces.Contact(radius: radius * RigNames.WorldScale, blow: line, side: hit.Side,
                helmet: helmet);
        return (middle.X + x, middle.Y + y);
    }

    /// <summary>
    /// Keeps the end of an arrow or a spit on the drawn body, which may stand a little beside its place in the rules.
    /// </summary>
    private static (double x, double y) Struck(Vector2 at, Vector2 head, Vector2 middle, Vector2 hips, float radius)
    {
        float left = Math.Min(val1: Math.Min(val1: head.X, val2: hips.X), val2: middle.X) - (radius / 2);
        float right = Math.Max(val1: Math.Max(val1: head.X, val2: hips.X), val2: middle.X) + (radius / 2);
        float top = Math.Min(val1: Math.Min(val1: head.Y, val2: hips.Y), val2: middle.Y);
        float low = Math.Max(val1: Math.Max(val1: head.Y, val2: hips.Y), val2: middle.Y);
        return (Math.Clamp(value: at.X, min: left, max: right), Math.Clamp(value: at.Y, min: top, max: low));
    }
}
