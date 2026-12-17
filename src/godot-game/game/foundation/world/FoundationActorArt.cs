using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>Owns one persistent survivor or corpse's authored native composition.</summary>
internal sealed class FoundationActorArt : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _composition.CloseComposition();
        _workTool.Dispose();
        _root.GetParent().RemoveChild(node: _root);
        _root.QueueFree();
    }

    internal FoundationActorArt(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets,
            string body, bool hostile)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _workTool = new ActorArtTool(root: root, gateway: gateway, assets: assets);
        _state = assets.State();
        _livingMotion = new ActorArtMotion(motion: assets.Presentation());
        _collapse = assets.CollapseMilliseconds;
        _composition = CharacterPreview.OpenComposition(root: root, gateway: gateway, read: assets.Read,
                body: body, animated: true);
        if (hostile)
        {
            root.Modulate = new Color(r: 0.78f, g: 0.9f, b: 0.73f);
        }

        _crown = new Sprite2D
        {
            Name = "Crown",
            Texture = assets.Crown,
            Centered = false,
            Position = new Vector2(x: 24, y: 5),
            ZIndex = 40,
            Visible = false,
        };
        root.AddChild(node: _crown);
    }

    /// <summary>
    /// Applies one subject. A living, standing survivor that is not striking, aiming or flinching poses with the
    /// work-special <paramref name="work"/> action (AN-11 to AN-13) and its tool; otherwise the delivered pose stays.
    /// </summary>
    internal void Apply(EquipmentProjectionSubject subject, long elapsed, Vector2 at,
            (double x, double y)? cursor, string? work = null)
    {
        _gateway.RequireThread();
        _root.Position = at - new Vector2(x: 24, y: 48);
        _workTool.Work = subject.DiedAt.HasValue ? null : work;
        bool wear = _layers.IsDefault || !Enumerable.SequenceEqual(first: subject.Layers, second: _layers)
                || _crown.Visible != subject.Crowned;
        if (wear)
        {
            _layers = subject.Layers;
            _state.Restore(body: subject.Body, kind: subject.DiedAt.HasValue ? "corpse" : "alive",
                    equipment: FoundationEquipmentProjection.Wear(subject: subject), selected: false);
            _crown.Visible = _state.Snapshot.GetProperty(propertyName: "equipment")
                    .TryGetProperty(propertyName: "crown", value: out _);
            _wear = FoundationEquipmentProjection.Fits(subject: subject);
            _broken = subject.Layers.Where(predicate: layer => layer.Broken)
                    .Select(selector: layer => layer.Slot).ToImmutableHashSet(equalityComparer: StringComparer.Ordinal);
        }

        if (subject.DiedAt is { } died)
        {
            string pose = CorpsePose(age: elapsed - died);
            Draw(subject: subject, upper: pose, lower: pose, facing: subject.Facing, track: default, wear: wear);
        }
        else
        {
            DrawLiving(subject: subject, elapsed: elapsed, cursor: cursor, wear: wear);
            _root.SetMeta(name: "bow_stage", value: _bowStage);
        }
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly CharacterPreview _composition;
    private readonly AppearanceState _state;
    private readonly ActorArtMotion _livingMotion;
    private readonly Sprite2D _crown;
    private readonly ActorArtTool _workTool;
    private readonly double _collapse;
    private ImmutableArray<EquipmentProjectionLayer> _layers;
    private ImmutableHashSet<string> _broken = [];
    private JsonElement _wear;
    private string _lastPose = "";
    private string _bowStage = "inactive";

    private string CorpsePose(double age)
    {
        return age >= _collapse ? "corpse" : age < _collapse / 2 ? "collapse-a" : "collapse-b";
    }

    private void DrawLiving(EquipmentProjectionSubject subject, long elapsed,
            (double x, double y)? cursor, bool wear)
    {
        (string movement, bool bow, bool flinch, int facing) = _livingMotion.Advance(subject: subject,
                elapsed: elapsed, cursor: cursor);
        JsonElement sample = _livingMotion.Snapshot;
        _bowStage = Text(sample: sample, field: "bowStage");
        bool working = _workTool.Work is not null && movement is "idle" && !subject.StrikeAt.HasValue && !bow
                && !flinch;
        Finish(subject: subject, sample: sample, upper: flinch ? "hit" : bow ? "aim" : Text(sample: sample,
                field: "upperPose"), facing: facing, work: _workTool.WorkSample(elapsed: elapsed, working: working),
                wear: wear);
    }

    /// <summary>Draws the work pose and tool when working, otherwise the delivered pose without a tool.</summary>
    private void Finish(EquipmentProjectionSubject subject, JsonElement sample, string upper, int facing,
            (string Pose, double Angle, string? Tool)? work, bool wear)
    {
        string lower = Text(sample: sample, field: "lowerPose");
        if (work is { } pose)
        {
            Draw(subject: subject, upper: pose.Pose, lower: _workTool.Work is "Gather" or "Carry" ? pose.Pose : lower,
                    facing: facing, track: default, wear: wear);
            _workTool.Tool(key: pose.Tool, angle: pose.Angle, facing: facing);
            return;
        }

        _workTool.Tool(key: null, angle: 0, facing: facing);
        Draw(subject: subject, upper: upper, lower: lower, facing: facing, track: sample, wear: wear);
    }

    private void Draw(EquipmentProjectionSubject subject, string upper, string lower, int facing,
            JsonElement track, bool wear)
    {
        _gateway.RequireThread();
        string pose = upper + "|" + lower + "|" + facing.ToString(provider: CultureInfo.InvariantCulture)
                + "|" + TrackKey(sample: track);
        if (!wear && StringComparer.Ordinal.Equals(x: pose, y: _lastPose))
        {
            return;
        }

        _composition.RestoreComposition(body: subject.Body, pose: upper, facing: facing, equipment: _wear,
                lowerPose: lower, sample: track, brokenSlots: _broken);
        _lastPose = pose;
    }

    private static string TrackKey(JsonElement sample)
    {
        if (sample.ValueKind != JsonValueKind.Object)
        {
            return "";
        }

        string[] fields = ["lowerOffset", "upperOffset", "leftAngle", "rightAngle", "flinchOffset",
            "transitionOffset", "nocked", "bowStage", "aimRadians"];
        string hold = Text(sample: sample, field: "action") is "bow"
                ? Math.Floor(d: sample.GetProperty(propertyName: "actionSeconds").GetDouble() * 30)
                        .ToString(provider: CultureInfo.InvariantCulture) : "";
        return string.Join(separator: "|", values: fields.Select(selector: field =>
                sample.GetProperty(propertyName: field).GetRawText())) + "|" + hold;
    }

    private static string Text(JsonElement sample, string field)
    {
        return sample.GetProperty(propertyName: field).GetString() ?? "idle";
    }
}
