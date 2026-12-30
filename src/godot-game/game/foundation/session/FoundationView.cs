using System;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Session;

/// <summary>
/// Places the camera, the actor nodes and their names from authoritative fixed-point state. The figures of the
/// characters are the work of the run appearance.
/// </summary>
internal static class FoundationView
{
    /// <summary>
    /// Places the local actor and the camera for this frame. The game calls it before it poses the rigs, which test
    /// whether they are in view, and then projects the roster with <c>cameraPlaced</c> set.
    /// </summary>
    internal static void ProjectCamera(Node2D world, FoundationSnapshot snapshot, string bindingId,
            MainThreadGateway gateway, double? camera = null)
    {
        gateway.RequireThread();
        FoundationParticipantState local = FoundationPresentation.Local(snapshot: snapshot, bindingId: bindingId)
                ?? throw new InvalidOperationException(message: "PRESENTATION_LOCAL_NOT_READY");
        Project(world: world, actor: local.Actor, gateway: gateway);
        if (camera is { } at)
        {
            Place(world: world, camera: at);
        }
    }

    /// <summary>
    /// Projects each ready actor while following only the locally assigned actor. The names go with the drawn
    /// figures, which on a guest are a little behind the newest places.
    /// </summary>
    internal static void ProjectRoster(Node2D world, FoundationSnapshot snapshot, string bindingId,
            MainThreadGateway gateway, double? camera = null, bool ownLiving = true, bool cameraPlaced = false,
            EquipmentProjectionFrame? drawn = null)
    {
        gateway.RequireThread();
        FoundationParticipantState local = FoundationPresentation.Local(snapshot: snapshot, bindingId: bindingId)
                ?? throw new InvalidOperationException(message: "PRESENTATION_LOCAL_NOT_READY");
        if (!cameraPlaced)
        {
            ProjectCamera(world: world, snapshot: snapshot, bindingId: bindingId, gateway: gateway, camera: camera);
        }

        foreach (Node child in world.GetChildren())
        {
            string childName = child.Name;
            if (childName.StartsWith(value: "Actor_", comparisonType: StringComparison.Ordinal)
                    && !snapshot.Participants.Any(predicate: p => p.Ready && p != local
                            && StringComparer.Ordinal.Equals(x: FoundationActorNode.Name(actorId: p.Actor.ActorId),
                                    y: childName)))
            {
                world.RemoveChild(node: child);
                child.QueueFree();
            }
        }

        foreach (FoundationParticipantState participant in snapshot.Participants.Where(predicate: participant =>
                participant.Ready))
        {
            bool own = participant == local;
            string name = own ? "Player" : FoundationActorNode.Name(actorId: participant.Actor.ActorId);
            Node2D? remote = world.GetNodeOrNull<Node2D>(path: name);
            if (remote is null)
            {
                remote = (Node2D)world.GetNode<Node2D>(path: "Player").Duplicate();
                remote.Name = name;
                world.AddChild(node: remote);
            }

            remote.Position = new Vector2(x: participant.Actor.PositionSubunits
                    * (float)FoundationSpectator.PixelsPerUnit / 1000, y: WorldCamera.GroundWorldPixels);
            remote.Visible = !own || ownLiving;
            Turn(actor: remote, facing: participant.Actor.Facing);
            Color color = own ? new Color(r: 0.941f, g: 0.769f, b: 0.416f)
                    : new Color(r: 0.957f, g: 0.949f, b: 0.91f);
            Label marker = remote.GetNode<Label>(path: "Marker");
            marker.Text = "P" + participant.Slot.ToString(provider: CultureInfo.InvariantCulture)
                    + (own ? " · You" : "");
            marker.Modulate = color;
            marker.Scale = new Vector2(x: 1 / Zoom, y: 1 / Zoom);
            float trail = (float)(FoundationPresentation.Trail(drawn: drawn, participant: participant)
                    * FoundationSpectator.PixelsPerUnit / 1000) * Zoom;
            marker.Position = new Vector2(x: trail + FoundationPresentation.MarkerOffset(
                    actorScreenX: remote.GetGlobalTransformWithCanvas().Origin.X + trail, markerWidth: marker.Size.X,
                    viewportWidth: world.GetViewportRect().Size.X), y: -MarkerTop - FoundationPresentation.LabelOffset(
                            snapshot: snapshot, participant: participant)) / Zoom;
        }
    }

    /// <summary>
    /// Moves the world a little beside its place for one picture. The game calls it as the last thing of a frame, and
    /// <see cref="Settle"/> as soon as the picture is drawn. The place of the world is where the camera is stored, so
    /// the smoothing, the aim, the crowd and the sounds of the next frame never see the kick. The node itself has to
    /// move: the skins of the rigs take their place from it, and moving only its canvas item tears them apart.
    /// </summary>
    internal static void Shake(Node2D world, (double x, double y) kick, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Settle(world: world, gateway: gateway);
        if (kick != (0, 0))
        {
            world.SetMeta(name: KickMeta, value: world.Position);
            world.Position += new Vector2(x: (float)kick.x, y: (float)kick.y);
        }
    }

    /// <summary>Puts the world back to exactly the place that it had before the kick.</summary>
    internal static void Settle(Node2D world, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (world.HasMeta(name: KickMeta))
        {
            world.Position = world.GetMeta(name: KickMeta).AsVector2();
            world.RemoveMeta(name: KickMeta);
        }
    }

    /// <summary>
    /// Reads position and facing, then projects them at sixteen world pixels per unit; the world node enlarges them
    /// by the world zoom.
    /// </summary>
    internal static void Project(Node2D world, FoundationActorState actor, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Node2D player = world.GetNode<Node2D>(path: "Player");
        float x = actor.PositionSubunits * (float)FoundationSpectator.PixelsPerUnit / 1000;
        x = float.IsFinite(f: x) ? x : 0;
        player.Position = new Vector2(x: x, y: WorldCamera.GroundWorldPixels);
        Turn(actor: player, facing: actor.Facing);
        float target = Math.Clamp(value: x, min: -(float)FoundationSpectator.CameraLimitPixels,
                max: (float)FoundationSpectator.CameraLimitPixels);
        double now = Time.GetTicksMsec();
        double previous = world.GetMeta(name: "projection_tick", @default: -1).AsDouble();
        double seconds = Math.Clamp(value: (now - previous) / 1000, min: 0, max: 0.25);
        double shown = WorldCamera.At(worldOffsetX: world.Position.X);
        float camera = previous < 0 ? target : (float)(shown + ((target - shown) * (1 - Math.Exp(d: -seconds / 0.15))));
        camera = float.IsFinite(f: camera) ? camera : target;
        Place(world: world, camera: Math.Clamp(value: camera,
                min: -(float)FoundationSpectator.CameraLimitPixels,
                max: (float)FoundationSpectator.CameraLimitPixels));
        world.SetMeta(name: "projection_tick", value: now);
    }

    private const float Zoom = (float)WorldCamera.Zoom;
    private const string KickMeta = "place_before_kick";
    private const float MarkerTop = CampCueStyle.ActorTopPixels;

    private static void Place(Node2D world, double camera)
    {
        (double x, double y) = WorldCamera.Offset(camera: camera);
        world.Scale = new Vector2(x: Zoom, y: Zoom);
        world.Position = new Vector2(x: (float)x, y: (float)y);
    }

    /// <summary>Notes the side an actor faces for the draw observer.</summary>
    private static void Turn(Node2D actor, int facing)
    {
        actor.SetMeta(name: "facing", value: facing);
    }
}
