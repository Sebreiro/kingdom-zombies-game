using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>Plays the work pose clip of a character preview and draws its tool, payload and effects.</summary>
internal sealed class CharacterWork
{
    internal CharacterWork(MainThreadGateway gateway, CharacterView view, CharacterArt art,
            CharacterSelectors selectors)
    {
        _gateway = gateway;
        _view = view;
        _art = art;
        _selectors = selectors;
    }

    internal void WorkControls(Node slots)
    {
        _gateway.RequireThread();
        if (_view.Work.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        _selectors.AddSelector(parent: slots, id: "WorkAction", label: "Work / specialist pose",
                values: _view.Empty.Concat(
                        second: _view.Work.GetProperty(propertyName: "actions").EnumerateArray().Select(
                                selector: clip => CharacterJson.Text(value: clip, name: "id"))));
        _selectors.AddSelector(parent: slots, id: "WorkEvents", label: "Preview event behavior",
                values: ["Silent restore", "Trigger events"]);
        _selectors.AddSelector(parent: slots, id: "WorkRestore", label: "Restore sample",
                values: ["Start", "Middle", "End"]);
        _selectors.AddSelector(parent: slots, id: "WorkHand", label: "Work tool hand", values: ["Left", "Right"]);
        _selectors.AddSelector(parent: slots, id: "WorkTransfer", label: "Actual sample transfer",
                values: ["Empty", "Plant", "Carried", "Delivered", "Equipped"]);
        _selectors.AddSelector(parent: slots, id: "SpitContact", label: "Projectile sample path",
                values: ["Clear", "First contact"]);
    }

    internal void CancelWork()
    {
        _gateway.RequireThread();
        _workClip = default;
        _workSelection = "";
        _workElapsed = 0;
        _workEventCount = 0;
        _workEventCycle = -1;
        _workImpact = false;
        _workOriginReady = false;
        _workOriginX = default;
        _workOriginY = default;
        _workEvents.Clear();
        _view.WorkGeneration = checked(_view.WorkGeneration + 1);
        if (_view.Controls.TryGetValue(key: "WorkAction", value: out OptionButton? control))
        {
            control.Select(idx: 0);
        }
    }

    internal (JsonElement Upper, JsonElement Lower) WorkPose(JsonElement body, JsonElement pose, JsonElement lower)
    {
        _gateway.RequireThread();
        if (_view.Work.ValueKind is not JsonValueKind.Object || _selectors.Selected(id: "WorkAction") is "Empty")
        {
            if (_workClip.ValueKind is JsonValueKind.Object || _workSelection.Length > 0)
            {
                CancelWork();
            }

            return (pose, lower);
        }

        if (_selectors.Selected(id: "Action") is not "None")
        {
            CancelWork();
            return (pose, lower);
        }

        JsonElement clip = _view.Work.GetProperty(propertyName: "actions").EnumerateArray().Single(
                predicate: value => StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"),
                        y: _selectors.Selected(id: "WorkAction")));
        if (!StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: clip, name: "body"), y: _view.Body))
        {
            _workClip = default;
            _workSelection = "";
            _view.Root.SetMeta(name: "work", value: JsonSerializer.Serialize(value: new
            {
                available = false,
                requiredBody = CharacterJson.Text(value: clip, name: "body"),
            }));
            return (pose, lower);
        }

        string selection = _view.Body + "|" + _selectors.Selected(id: "WorkAction") + "|"
                + _selectors.Selected(id: "WorkEvents") + "|" + _selectors.Selected(id: "WorkRestore");
        if (!StringComparer.Ordinal.Equals(x: selection, y: _workSelection))
        {
            _workClip = clip;
            _workSelection = selection;
            _workElapsed = clip.GetProperty(propertyName: "duration").GetDouble()
                    * (_selectors.Selected(id: "WorkRestore") is "Middle" ? 0.5
                            : _selectors.Selected(id: "WorkRestore") is "End" ? 0.999999 : 0);
            _view.WorkGeneration = checked(_view.WorkGeneration + 1);
            _workEventCount = 0;
            _workEventCycle = -1;
            _workImpact = false;
            _workOriginReady = false;
            _workEvents.Clear();
            WorkEvent();
        }

        string id = CharacterJson.Text(value: WorkSample(), name: "pose");
        pose = CharacterJson.FindPose(body: body, id: id);
        if (_selectors.Selected(id: "WorkAction") is "Sit" or "Stand" or "Burst")
        {
            lower = pose;
        }

        return (pose, lower);
    }

    internal void AdvanceWork(double elapsed)
    {
        if (_workClip.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        double duration = _workClip.GetProperty(propertyName: "duration").GetDouble();
        if (CharacterJson.Text(value: _workClip, name: "id") is "Spit")
        {
            duration += 0.6;
        }

        double next = _workElapsed + elapsed;
        if (_workClip.GetProperty(propertyName: "loop").GetBoolean() && next >= duration)
        {
            _view.WorkGeneration = checked(_view.WorkGeneration + (long)Math.Floor(d: next / duration));
            _workEventCycle = -1;
            next %= duration;
        }

        _workElapsed = Math.Min(val1: next, val2: duration);
        WorkEvent();
        if (next >= duration && !_workClip.GetProperty(propertyName: "persistent").GetBoolean()
                && !_workClip.GetProperty(propertyName: "loop").GetBoolean())
        {
            CancelWork();
        }
    }

    internal void ProjectWork(Node2D art, JsonElement body, JsonElement pose, int facing)
    {
        _gateway.RequireThread();
        if (_workClip.ValueKind is not JsonValueKind.Object)
        {
            _view.Root.SetMeta(name: "work", value: JsonSerializer.Serialize(value: new
            {
                available = false,
                action = "Empty",
                elapsed = _workElapsed,
                generation = _view.WorkGeneration,
                eventCount = _workEventCount,
                events = _workEvents,
                firstContact = _workImpact,
            }));
            return;
        }

        string id = CharacterJson.Text(value: _workClip, name: "id");
        WorkEvent();
        WorkTool(art: art, pose: pose, facing: facing);
        WorkPayload(art: art, pose: pose, facing: facing);
        if (id is "Spit")
        {
            ProjectSpit(art: art, body: body, facing: facing);
        }

        if (id is "Burst") { ProjectBurst(art: art, facing: facing); }

        if (id is "Eat" && _selectors.Selected(id: "WorkEvents") is "Trigger events" && _workElapsed < 0.2
                && _selectors.Selected(id: "WorkTransfer") is "Carried")
        {
            art.AddChild(node: new Label
            {
                Name = "FoodFeedback",
                Text = "Food used",
                Position = new Vector2(x: 8, y: -8),
                Scale = new Vector2(x: 0.25f, y: 0.25f)
            });
        }

        _view.Root.SetMeta(name: "work", value: JsonSerializer.Serialize(value: new
        {
            available = true,
            action = id,
            body = _view.Body,
            pose = CharacterJson.Text(value: WorkSample(), name: "pose"),
            elapsed = _workElapsed,
            generation = _view.WorkGeneration,
            eventCount = _workEventCount,
            events = _workEvents,
            firstContact = _workImpact,
            inventoryMutation = false,
            toolInventoryItem = false,
            freeCapacity = false,
            gameplayEvents = 0,
            acidDamage = 0,
            corpseIndependent = true,
            transfer = _selectors.Selected(id: "WorkTransfer"),
        }));
    }

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
    private readonly CharacterArt _art;
    private readonly CharacterSelectors _selectors;
    private JsonElement _workClip;
    private string _workSelection = "";
    private double _workElapsed;
    private long _workEventCount;
    private long _workEventCycle = -1;
    private bool _workImpact;
    private bool _workOriginReady;
    private float _workOriginX;
    private float _workOriginY;
    private readonly List<string> _workEvents = [];

    private JsonElement WorkSample()
    {
        double time = _workElapsed;
        JsonElement samples = _workClip.GetProperty(propertyName: "samples");
        foreach (JsonElement sample in samples.EnumerateArray())
        {
            time -= sample.GetProperty(propertyName: "duration").GetDouble();
            if (time < 0)
            {
                return sample;
            }
        }

        return samples[samples.GetArrayLength() - 1];
    }

    private void WorkEvent()
    {
        if (CharacterJson.Text(value: _workClip, name: "id") is "Eat"
                && _selectors.Selected(id: "WorkTransfer") is not "Carried")
        {
            return;
        }

        JsonElement row = _workClip.GetProperty(propertyName: "event");
        if (_selectors.Selected(id: "WorkEvents") is "Trigger events" && row.ValueKind is JsonValueKind.Object
                && _workElapsed >= row.GetProperty(propertyName: "time").GetDouble()
                && _workEventCycle != _view.WorkGeneration)
        {
            RecordWorkEvent(sound: CharacterJson.Text(value: row, name: "sound"));
            _workEventCycle = _view.WorkGeneration;
        }
    }

    private void RecordWorkEvent(string sound)
    {
        if (_workEvents.Count >= 16)
        {
            _workEvents.RemoveAt(index: 0);
        }

        _workEvents.Add(item: sound);
        _workEventCount = checked(_workEventCount + 1);
    }

    private Sprite2D WorkSprite(Node2D art, string name, string key, Vector2 at, int facing, float angle = 0)
    {
        _gateway.RequireThread();
        JsonElement part = _view.Work.GetProperty(propertyName: "components").EnumerateArray().Single(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "key"), y: key));
        var sprite = new Sprite2D
        {
            Name = name,
            Texture = _art.Texture(pack: _view.Work, part: part, atlas: "assets/characters/work-special.png"),
            Centered = false,
            Offset = -_art.Point(value: part.GetProperty(propertyName: "pivot")),
            Position = new Vector2(x: facing == 1 ? at.X : 48 - at.X, y: at.Y),
            Scale = new Vector2(x: facing, y: 1),
            Rotation = facing * angle,
            ZIndex = 35
        };
        sprite.SetMeta(name: "part", value: key);
        sprite.SetMeta(name: "gameplay", value: false);
        sprite.SetMeta(name: "recoverable", value: false);
        art.AddChild(node: sprite);
        return sprite;
    }

    private void WorkTool(Node2D art, JsonElement pose, int facing)
    {
        _gateway.RequireThread();
        JsonElement tool = _workClip.GetProperty(propertyName: "tool");
        if (tool.ValueKind is not JsonValueKind.String)
        {
            return;
        }

        string hand = _selectors.Selected(id: "WorkHand") is "Left" ? "left" : "right";
        Vector2 at = _art.Point(
                value: pose.GetProperty(propertyName: "anchors").GetProperty(propertyName: hand + "Hand"))
                + _art.SegmentOffset(lower: false);
        string key = tool.GetString() is "axe" ? "axe.0" : "hammer";
        Sprite2D sprite = WorkSprite(art: art, name: "WorkTool", key: key, at: at, facing: facing,
                angle: WorkSample().GetProperty(propertyName: "angle").GetSingle());
        sprite.SetMeta(name: "logical_hand", value: hand);
        sprite.SetMeta(name: "inventory_item", value: false);
    }

    private void WorkPayload(Node2D art, JsonElement pose, int facing)
    {
        _gateway.RequireThread();
        string transfer = _selectors.Selected(id: "WorkTransfer");
        string id = CharacterJson.Text(value: _workClip, name: "id");
        if (transfer is not ("Plant" or "Carried") || id is "Eat" or "Spit" or "Burst")
        {
            return;
        }

        JsonElement pack = _view.Packs[0];
        JsonElement part = pack.GetProperty(propertyName: "parts").EnumerateArray().Single(
                predicate: value => CharacterJson.Text(value: value, name: "key") is "IT_08_master");
        Vector2 at = transfer is "Plant" ? new Vector2(x: 38, y: 29)
                : _art.Point(value: pose.GetProperty(propertyName: "anchors").GetProperty(propertyName: "rightHand"))
                        + _art.SegmentOffset(lower: false);
        var payload = new Sprite2D
        {
            Name = "WorkPayload",
            Texture = _art.Texture(pack: pack, part: part,
                    atlas: "assets/equipment/items-01-10.png"),
            Position = new Vector2(x: facing == 1 ? at.X : 48 - at.X,
                    y: at.Y),
            Scale = new Vector2(x: facing, y: 1),
            ZIndex = 34
        };
        payload.SetMeta(name: "item", value: "IT-08");
        payload.SetMeta(name: "sample_transfer", value: transfer);
        art.AddChild(node: payload);
    }

    private void ProjectSpit(Node2D art, JsonElement body, int facing)
    {
        _gateway.RequireThread();
        double time = _workElapsed - 0.6;
        if (time < 0)
        {
            return;
        }

        if (!_workOriginReady)
        {
            JsonElement release = CharacterJson.FindPose(body: body, id: "strike");
            Vector2 origin = _art.Point(value: release.GetProperty(propertyName: "anchors")
                    .GetProperty(propertyName: "face"))
                    + new Vector2(x: 1, y: 1) + _art.SegmentOffset(lower: false);
            _workOriginX = origin.X;
            _workOriginY = origin.Y;
            _workOriginReady = true;
        }

        var capturedOrigin = new Vector2(x: _workOriginX, y: _workOriginY);
        bool contact = _selectors.Selected(id: "SpitContact") is "First contact" && time >= 0.5;
        if (contact && !_workImpact)
        {
            _workImpact = true;
            if (_selectors.Selected(id: "WorkEvents") is "Trigger events")
            {
                RecordWorkEvent(sound: "AU-08");
            }
        }

        if (!contact && !_workImpact && time < 3)
        {
            Sprite2D sprite = WorkSprite(art: art, name: "SpitProjectile", key: "spit."
                    + ((int)(time / 0.1) % 4).ToString(provider: CultureInfo.InvariantCulture),
                    at: capturedOrigin + new Vector2(x: (float)time * 16, y: 0), facing: facing);
            sprite.SetMeta(name: "mouth", value: capturedOrigin);
            sprite.SetMeta(name: "first_hit_only", value: true);
        }
        else if (_workImpact && time is >= 0.5 and < 0.9)
        {
            _ = WorkSprite(art: art, name: "SpitImpact", key: "splash."
                    + Math.Min(val1: 3, val2: (int)((time - 0.5) / 0.1)).ToString(
                            provider: CultureInfo.InvariantCulture), at: capturedOrigin + new Vector2(x: 8, y: 0),
                    facing: facing);
        }
    }

    private void ProjectBurst(Node2D art, int facing)
    {
        _gateway.RequireThread();
        double time = _workElapsed - 0.1;
        if (time is >= 0 and < 0.4)
        {
            _ = WorkSprite(art: art, name: "BloaterBurst", key: "splash."
                    + Math.Min(val1: 3, val2: (int)(time / 0.1)).ToString(provider: CultureInfo.InvariantCulture),
                    at: new Vector2(x: 24, y: 29), facing: facing);
        }

        if (time is >= 0 and < 1.5)
        {
            _ = WorkSprite(art: art, name: "CosmeticStain", key: "stain."
                    + Math.Min(val1: 3, val2: (int)(time / 0.375)).ToString(provider: CultureInfo.InvariantCulture),
                    at: new Vector2(x: 24, y: 38), facing: facing);
        }
    }
}
