using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Camp.Cues;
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
        _root.GetParent().RemoveChild(node: _root);
        _root.QueueFree();
    }

    internal FoundationActorArt(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets,
            string body, bool hostile)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _assets = assets;
        _state = assets.State();
        _motion = assets.Presentation();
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
    internal void Apply(FoundationEquipmentProjection.Subject subject, long elapsed, Vector2 at,
            (double x, double y)? cursor, string? work = null)
    {
        _gateway.RequireThread();
        _root.Position = at - new Vector2(x: 24, y: 48);
        _work = subject.DiedAt.HasValue ? null : work;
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

    private const int HandX = 34;
    private const int HandY = 26;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly CharacterPreview _composition;
    private readonly AppearanceState _state;
    private readonly CharacterPresentation _motion;
    private readonly Sprite2D _crown;
    private readonly FoundationAppearanceAssets _assets;
    private readonly double _collapse;
    private ImmutableArray<FoundationEquipmentProjection.Layer> _layers;
    private ImmutableHashSet<string> _broken = [];
    private JsonElement _wear;
    private long _lastElapsed = -1;
    private double? _lastStrike;
    private double? _lastFlinch;
    private string _lastPose = "";
    private string _bowStage = "inactive";
    private FoundationCampCueState.Art? _campArt;
    private string? _work;
    private string? _workAction;
    private long _workStart;
    private Sprite2D? _tool;
    private string? _toolKey;

    private string CorpsePose(double age)
    {
        return age >= _collapse ? "corpse" : age < _collapse / 2 ? "collapse-a" : "collapse-b";
    }

    private void DrawLiving(FoundationEquipmentProjection.Subject subject, long elapsed,
            (double x, double y)? cursor, bool wear)
    {
        string movement = subject.Movement is "jump" && subject.Body is not "CH-01" ? "idle" : subject.Movement;
        FoundationEquipmentProjection.Layer left = subject.Left;
        FoundationEquipmentProjection.Layer right = subject.Right;
        (double x, double y)? target = subject.Aim ?? cursor;
        bool bow = target.HasValue && FoundationEquipmentProjection.HasBow(subject: subject);
        string action = bow ? "bow" : subject.StrikeAt.HasValue && !subject.Aim.HasValue ? "melee" : "none";
        (double angle, int facing) aim = target is { } desired && bow ? FoundationEquipmentProjection.BowAngle(
                dx: desired.x - subject.At.x, dy: subject.At.y - desired.y, facing: subject.Facing)
                : (0, subject.Facing);
        bool freshStrike = subject.StrikeAt.HasValue && subject.StrikeAt != _lastStrike;
        if (freshStrike || !subject.StrikeAt.HasValue && _lastStrike.HasValue)
        {
            _motion.Configure(body: subject.Body, movement: movement, action: "none", leftItem: left.Item,
                    rightItem: right.Item, facing: aim.facing);
        }

        _motion.Configure(body: subject.Body, movement: movement, action: action,
                leftItem: action is "melee" && left.Broken ? "Empty" : left.Item,
                rightItem: action is "melee" && right.Broken ? "Empty" : right.Item, facing: aim.facing);
        if (bow)
        {
            bool ready = subject.ArrowReady && !subject.Aim.HasValue;
            _motion.ConfigureBow(aimRadians: aim.angle, leftArrows: ready && left.Item is "IT-02" ? 1 : 0,
                    rightArrows: ready && right.Item is "IT-02" ? 1 : 0, leftUsable: !left.Broken,
                    rightUsable: !right.Broken, stackIdentity: "committed-hand", intrinsicAmmunition: false,
                    holdUnloaded: true);
        }

        double delta = freshStrike && subject.StrikeAt is { } strike ? elapsed - strike
                : _lastElapsed < 0 ? 0 : elapsed - _lastElapsed;
        _motion.Advance(elapsedSeconds: Math.Clamp(value: delta / 1000, min: 0, max: 60));
        if (bow && subject.Aim.HasValue && subject.StrikeAt is { } release)
        {
            _motion.ReadCommittedBowRelease(ageSeconds: (elapsed - release) / 1000);
        }

        _lastElapsed = elapsed;
        _lastStrike = subject.StrikeAt;
        bool flinch = subject.FlinchAt is { } at && elapsed - at is >= 0 and < 250;
        if (flinch && subject.FlinchAt != _lastFlinch)
        {
            _motion.Flinch();
            _lastFlinch = subject.FlinchAt;
        }

        JsonElement sample = _motion.Snapshot;
        _bowStage = Text(sample: sample, field: "bowStage");
        bool working = _work is not null && movement is "idle" && !subject.StrikeAt.HasValue && !bow && !flinch;
        Finish(subject: subject, sample: sample, upper: flinch ? "hit" : bow ? "aim" : Text(sample: sample,
                field: "upperPose"), facing: aim.facing, work: WorkSample(elapsed: elapsed, working: working),
                wear: wear);
    }

    /// <summary>Draws the work pose and tool when working, otherwise the delivered pose without a tool.</summary>
    private void Finish(FoundationEquipmentProjection.Subject subject, JsonElement sample, string upper, int facing,
            (string Pose, double Angle, string? Tool)? work, bool wear)
    {
        string lower = Text(sample: sample, field: "lowerPose");
        if (work is { } pose)
        {
            Draw(subject: subject, upper: pose.Pose, lower: _work is "Gather" or "Carry" ? pose.Pose : lower,
                    facing: facing, track: default, wear: wear);
            Tool(key: pose.Tool, angle: pose.Angle, facing: facing);
            return;
        }

        Tool(key: null, angle: 0, facing: facing);
        Draw(subject: subject, upper: upper, lower: lower, facing: facing, track: sample, wear: wear);
    }

    private FoundationCampCueState.Art CampArt()
    {
        return _campArt ??= _assets.CampArt();
    }

    /// <summary>Gets the work-special sample at the age since the current action started, or null when idle.</summary>
    private (string Pose, double Angle, string? Tool)? WorkSample(long elapsed, bool working)
    {
        if (!working || _work is not { } action)
        {
            _workAction = null;
            return null;
        }

        if (!StringComparer.Ordinal.Equals(x: action, y: _workAction))
        {
            _workAction = action;
            _workStart = elapsed;
        }

        return CampArt().WorkPose(action: action, seconds: Math.Max(val1: 0, val2: elapsed - _workStart) / 1000.0);
    }

    /// <summary>Shows the hammer or axe component at the hand (mirrors the hub's WorkTool), or removes it.</summary>
    private void Tool(string? key, double angle, int facing)
    {
        _gateway.RequireThread();
        if (key is null)
        {
            _tool?.QueueFree();
            _tool = null;
            _toolKey = null;
            return;
        }

        if (_tool is null || !StringComparer.Ordinal.Equals(x: key, y: _toolKey))
        {
            _tool?.QueueFree();
            (int x, int y) pivot = CampArt().Pivot(component: key);
            _tool = new Sprite2D
            {
                Name = "WorkTool",
                Texture = _assets.Part(pack: FoundationCampCueState.Art.Work, key: key),
                Centered = false,
                Offset = new Vector2(x: -pivot.x, y: -pivot.y),
                ZIndex = 35,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            _root.AddChild(node: _tool);
            _toolKey = key;
        }

        _tool.Position = new Vector2(x: facing == 1 ? HandX : 48 - HandX, y: HandY);
        _tool.Scale = new Vector2(x: facing, y: 1);
        _tool.Rotation = (float)(facing * angle);
    }

    private void Draw(FoundationEquipmentProjection.Subject subject, string upper, string lower, int facing,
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
