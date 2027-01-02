using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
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
            FoundationCampCopy copy, MainThreadGateway gateway, double? camera = null, bool ownLiving = true,
            bool cameraPlaced = false, EquipmentProjectionFrame? drawn = null)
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
        }

        ProjectLabels(world: world, snapshot: snapshot, local: local, copy: copy, drawn: drawn);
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
        float camera = previous < 0 ? target : (float)WorldCamera.Follow(shown: shown, target: target,
                seconds: seconds, settings: PresentationSettings.Current);
        camera = float.IsFinite(f: camera) ? camera : target;
        Place(world: world, camera: Math.Clamp(value: camera,
                min: -(float)FoundationSpectator.CameraLimitPixels,
                max: (float)FoundationSpectator.CameraLimitPixels));
        world.SetMeta(name: "projection_tick", value: now);
    }

    private const string KickMeta = "place_before_kick";
    private const float MarkerTop = CampCueStyle.ActorTopPixels;
    private const float LabelHeight = 32;

    private static float Zoom => (float)WorldCamera.Zoom;

    /// <summary>
    /// Shows the label above each living survivor of a player. All widths are known before the first label gets its
    /// place, because a label moves up from the ones that it would cover.
    /// </summary>
    private static void ProjectLabels(Node2D world, FoundationSnapshot snapshot, FoundationParticipantState local,
            FoundationCampCopy copy, EquipmentProjectionFrame? drawn)
    {
        var labels = new List<(Label label, float offset)>();
        var boxes = new List<(int slot, float left, float width, float height)>();
        foreach (FoundationParticipantState participant in snapshot.Participants.Where(predicate: participant =>
                participant.Ready))
        {
            bool own = participant == local;
            Node2D actor = world.GetNode<Node2D>(path: own ? "Player"
                    : FoundationActorNode.Name(actorId: participant.Actor.ActorId));
            Label label = actor.GetNode<Label>(path: "Marker");
            label.Visible = FoundationPresentation.HasLabel(drawn: drawn, participant: participant);
            if (!label.Visible) { continue; }
            Vector2 size = Write(label: label, text: FoundationPresentation.LabelText(copy: copy,
                    participant: participant, own: own, measure: text => Measure(label: label, text: text)), own: own);
            float trail = (float)(FoundationPresentation.Trail(drawn: drawn, participant: participant)
                    * FoundationSpectator.PixelsPerUnit / 1000) * Zoom;
            float figure = actor.GetGlobalTransformWithCanvas().Origin.X + trail;
            float offset = FoundationPresentation.MarkerOffset(actorScreenX: figure, markerWidth: size.X,
                    viewportWidth: world.GetViewportRect().Size.X);
            labels.Add(item: (label, trail + offset));
            boxes.Add(item: (participant.Slot, figure + offset, size.X, size.Y));
        }

        foreach (((Label label, float offset), (int slot, _, _, float height)) in labels.Zip(second: boxes))
        {
            label.Position = new Vector2(x: offset, y: LabelHeight - MarkerTop - height
                    - FoundationPresentation.LabelOffset(boxes: boxes, slot: slot)) / Zoom;
        }
    }

    /// <summary>Writes a label and gets its size in pixels of the screen.</summary>
    private static Vector2 Write(Label label, string text, bool own)
    {
        label.Text = text;
        label.Modulate = own ? new Color(r: 0.941f, g: 0.769f, b: 0.416f) : new Color(r: 0.957f, g: 0.949f, b: 0.91f);
        label.Scale = new Vector2(x: 1 / Zoom, y: 1 / Zoom);
        float width = FoundationPresentation.LabelWidth(text: Measure(label: label, text: text));
        label.Size = new Vector2(x: width, y: LabelHeight);
        var size = new Vector2(x: width, y: Math.Max(val1: LabelHeight, val2: label.GetMinimumSize().Y));
        label.Size = size;
        return size;
    }

    private static float Measure(Label label, string text)
    {
        return label.GetThemeFont(name: "font").GetStringSize(text: text,
                fontSize: label.GetThemeFontSize(name: "font_size")).X;
    }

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
