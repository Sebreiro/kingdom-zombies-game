using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>Draws the body, equipment, spent arrow and contact mark layers of a character preview.</summary>
internal sealed class CharacterGear
{
    internal CharacterGear(MainThreadGateway gateway, CharacterView view, CharacterArt art,
            CharacterSelectors selectors)
    {
        _gateway = gateway;
        _view = view;
        _art = art;
        _selectors = selectors;
    }

    internal void Contact(Node2D art, JsonElement pose, int facing)
    {
        _gateway.RequireThread();
        if (_view.Sample.ValueKind is JsonValueKind.Object
                && _view.Sample.GetProperty(propertyName: "contactVisible").GetBoolean())
        {
            Vector2 at = _art.Point(value: pose.GetProperty(propertyName: "anchors")
                    .GetProperty(propertyName: "rightHand"));
            var contact = new Polygon2D
            {
                Name = "Contact",
                Polygon = [new Vector2(x: 0, y: 0), new Vector2(x: 2, y: 0), new Vector2(x: 2, y: 2),
                    new Vector2(x: 0, y: 2)],
                Position = new Vector2(x: facing == 1 ? at.X : 48 - at.X, y: at.Y)
                        + _art.SegmentOffset(lower: false) * new Vector2(x: facing, y: 1),
                Color = new Color(r: 1, g: 0.95f, b: 0.8f),
                ZIndex = 30
            };
            art.AddChild(node: contact);
        }
    }

    internal void ProjectGear(Node2D art, JsonElement body, JsonElement pose, JsonElement lower, int facing,
            string poseId)
    {
        _gateway.RequireThread();
        var diagnostics = new List<string>();
        foreach (JsonElement slot in _view.Fits.GetProperty(propertyName: "slots").EnumerateArray())
        {
            string id = CharacterJson.Text(value: slot, name: "id");
            string item = _selectors.Selected(id: id);
            bool emptyArrows = item is "IT-02" && _view.Sample.ValueKind is JsonValueKind.Object
                    && CharacterJson.Text(value: _view.Sample, name: "action") is "bow"
                    && (!_view.Sample.GetProperty(propertyName: "nocked").GetBoolean());
            if (item is not "Empty" && !emptyArrows)
            {
                JsonElement fittedPose = id is "legs" or "boots" ? lower : pose;
                AddItem(art: art, body: body, pose: fittedPose, slot: id, itemId: item, facing: facing,
                        diagnostics: diagnostics);
            }
        }

        if (_view.Sample.ValueKind is JsonValueKind.Object
                && _view.Sample.GetProperty(propertyName: "released").GetBoolean())
        {
            AddSpentArrow(art: art, pose: pose, facing: facing);
        }

        string state = diagnostics.Count == 0 ? "Fitted — visual acceptance pending" : "Incomplete — "
                + string.Join(separator: "; ", values: diagnostics);
        _view.Root.GetNode<Label>(path: "Status").Text = _view.Body + " · " + poseId + " · " + state;
        _view.Root.SetMeta(name: "body", value: _view.Body);
        _view.Root.SetMeta(name: "pose", value: poseId);
        _view.Root.SetMeta(name: "facing", value: facing);
        _view.Root.SetMeta(name: "diagnostics", value: string.Join(separator: "\n", values: diagnostics));
        if (_view.Sample.ValueKind is JsonValueKind.Object)
        {
            _view.Root.GetNode<Label>(path: "Status").Text += " · "
                    + CharacterJson.Text(value: _view.Sample, name: "stage") + " · t="
                    + _view.Sample.GetProperty(propertyName: "actionSeconds").GetDouble().ToString(format: "F3",
                            provider: CultureInfo.InvariantCulture);
        }
    }

    internal void AddBody(Node2D art, JsonElement pose, int facing, JsonElement lower)
    {
        _gateway.RequireThread();
        foreach (string part in new[] { "lower", "upper", "head" })
        {
            JsonElement segment = part is "lower" ? lower : pose;
            string key = CharacterJson.Text(value: segment.GetProperty(propertyName: "bodyParts"), name: part);
            JsonElement definition = _view.Bodies.GetProperty(propertyName: "parts").EnumerateArray()
                    .First(predicate: value => StringComparer.Ordinal.Equals(
                            x: CharacterJson.Text(value: value, name: "key"), y: key));
            var sprite = new Sprite2D
            {
                Name = "Body_" + part,
                Centered = false,
                Texture = _art.Texture(pack: _view.Bodies, part: definition, atlas: _art.BodyAtlas()),
                Position = new Vector2(x: facing == 1 ? 0 : 48, y: 0)
                        + _art.SegmentOffset(lower: part is "lower") * new Vector2(x: facing, y: 1),
                Scale = new Vector2(x: facing, y: 1),
                ZIndex = 10,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            sprite.SetMeta(name: "part", value: key);
            art.AddChild(node: sprite);
        }

        if (_art.BowActive())
        {
            AddBowArms(art: art, pose: pose, facing: facing);
        }
    }

    internal void AddItem(Node2D art, JsonElement body, JsonElement pose, string slot, string itemId, int facing,
            List<string> diagnostics)
    {
        _gateway.RequireThread();
        JsonElement item;
        try
        {
            item = CharacterPreview.FitItem(fits: _view.Fits, body: _view.Body, item: itemId,
                    pose: CharacterJson.Text(value: pose, name: "id"), facing: facing);
        }
        catch (InvalidDataException error)
        {
            diagnostics.Add(item: error.Message);
            return;
        }

        foreach (JsonElement layer in item.GetProperty(propertyName: "layers").EnumerateArray())
        {
            string surface = CharacterJson.Text(value: layer, name: "surface");
            if (surface is "both" || StringComparer.Ordinal.Equals(x: surface,
                    y: facing == 1 ? "front" : "rear"))
            {
                AddLayer(art: art, body: body, pose: pose, item: item, layer: layer, slot: slot, facing: facing);
            }
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
    private readonly CharacterArt _art;
    private readonly CharacterSelectors _selectors;

    private void AddSpentArrow(Node2D art, JsonElement pose, int facing)
    {
        _gateway.RequireThread();
        JsonElement item = _view.Fits.GetProperty(propertyName: "items").EnumerateArray().Single(
                predicate: value => CharacterJson.Text(value: value, name: "id") is "IT-02");
        JsonElement definition = _view.Packs[0].GetProperty(propertyName: "parts").EnumerateArray().Single(
                predicate: value => CharacterJson.Text(value: value, name: "key") is "IT_02_master");
        Vector2 at = _art.Point(value: pose.GetProperty(propertyName: "anchors").GetProperty(
                propertyName: CharacterJson.Text(value: _view.Sample, name: "bowHand") + "Hand"));
        float angle = _view.Sample.GetProperty(propertyName: "aimRadians").GetSingle();
        float time = _view.Sample.GetProperty(propertyName: "actionSeconds").GetSingle()
                - _view.Sample.GetProperty(propertyName: "intervalSeconds").GetSingle() * 0.5f;
        at += new Vector2(x: MathF.Cos(x: angle), y: MathF.Sin(x: angle)) * Math.Clamp(value: time * 100,
                min: 0, max: 36) + _art.SegmentOffset(lower: false);
        var sprite = new Sprite2D
        {
            Name = "SpentArrow",
            Texture = _art.Texture(pack: _view.Packs[0], part: definition,
                    atlas: CharacterJson.Text(value: item, name: "atlas")),
            Position = new Vector2(
                    x: facing == 1 ? at.X : 48 - at.X, y: at.Y),
            Rotation = facing * angle,
            Scale = new Vector2(x: facing, y: 1),
            ZIndex = 31,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        sprite.SetMeta(name: "recoverable", value: false);
        sprite.SetMeta(name: "gameplay", value: false);
        art.AddChild(node: sprite);
    }

    private void AddBowArms(Node2D art, JsonElement pose, int facing)
    {
        _gateway.RequireThread();
        Sprite2D torso = art.GetNode<Sprite2D>(path: "Body_upper");
        using Image normal = torso.Texture.GetImage();
        JsonElement anchors = pose.GetProperty(propertyName: "anchors");
        JsonElement composition = _view.Bow.GetProperty(propertyName: "bodyComposition").EnumerateArray().Single(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: _view.Body));
        foreach (JsonElement rect in composition.GetProperty(propertyName: "retiredArms").EnumerateArray())
        {
            normal.FillRect(rect: new Rect2I(x: rect[0].GetInt32(), y: rect[1].GetInt32(),
                    width: rect[2].GetInt32(), height: rect[3].GetInt32()), color: Colors.Transparent);
        }

        var fitted = ImageTexture.CreateFromImage(image: normal);
        _view.OwnedTextures.Add(item: fitted);
        torso.Texture = fitted;
        JsonElement body = _view.Fits.GetProperty(propertyName: "bodies").EnumerateArray().First(predicate: value =>
                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: _view.Body));
        JsonElement aim = CharacterJson.FindPose(body: body, id: "aim");
        JsonElement part = _view.Bodies.GetProperty(propertyName: "parts").EnumerateArray().First(predicate: value =>
                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "key"),
                        y: CharacterJson.Text(value: aim.GetProperty(propertyName: "bodyParts"), name: "upper")));
        using Image source = _art.Texture(pack: _view.Bodies, part: part, atlas: _art.BodyAtlas()).GetImage();
        foreach (string hand in new[] { "left", "right" })
        {
            Vector2 shoulder = _art.Point(value: anchors.GetProperty(propertyName: hand + "Shoulder"));
            Vector2 grip = _art.Point(value: anchors.GetProperty(propertyName: hand + "Hand"));
            JsonElement rect = composition.GetProperty(propertyName: "armRect");
            using Image strip = source.GetRegion(region: new Rect2I(x: rect[0].GetInt32(), y: rect[1].GetInt32(),
                    width: rect[2].GetInt32(), height: rect[3].GetInt32()));
            strip.Resize(width: Math.Max(val1: 1, val2: (int)MathF.Round(x: (grip - shoulder).Length())), height: 3,
                    interpolation: Image.Interpolation.Nearest);
            var texture = ImageTexture.CreateFromImage(image: strip);
            _view.OwnedTextures.Add(item: texture);
            var arm = new Sprite2D
            {
                Name = "BowArm_" + hand,
                Texture = texture,
                Centered = false,
                Offset = new Vector2(x: 0, y: -1),
                Position = new Vector2(x: facing == 1 ? shoulder.X
                        : 48 - shoulder.X, y: shoulder.Y) + _art.SegmentOffset(lower: false)
                                * new Vector2(x: facing, y: 1),
                Scale = new Vector2(x: facing, y: 1),
                Rotation = facing * (grip - shoulder).Angle(),
                ZIndex = hand is "left" ? 9 : 11,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            arm.SetMeta(name: "logical_hand", value: hand);
            art.AddChild(node: arm);
        }
    }

    private void AddLayer(Node2D art, JsonElement body, JsonElement pose, JsonElement item, JsonElement layer,
            string slot, int facing)
    {
        _gateway.RequireThread();
        string anchor = CharacterJson.Text(value: layer, name: "anchor");
        anchor = anchor is "hand" ? slot + "Hand" : anchor;
        JsonElement anchors = pose.GetProperty(propertyName: "anchors");
        Vector2 at = _art.Point(value: anchors.GetProperty(propertyName: anchor));
        (Vector2 size, float angle) = FitGeometry(body: body, pose: pose, layer: layer, slot: slot,
                anchor: anchor, anchors: anchors, at: at);
        at += _art.SegmentOffset(lower: slot is "legs" or "boots");
        if (_view.Sample.ValueKind is JsonValueKind.Object && slot is "left" or "right")
        {
            angle += _view.Sample.GetProperty(propertyName: slot + "Angle").GetSingle();
        }

        if (_art.BowActive() && slot is "gloves")
        {
            angle = _view.Sample.GetProperty(propertyName: "aimRadians").GetSingle();
        }
        JsonElement pack = _view.Packs.First(predicate: value => value.GetProperty(propertyName: "items")
                .EnumerateArray().Any(predicate: value => StringComparer.Ordinal.Equals(
                        x: CharacterJson.Text(value: value, name: "id"),
                        y: CharacterJson.Text(value: item, name: "id"))));
        string key = CharacterJson.Text(value: layer, name: "part");
        bool broken = (_view.Composition ? _view.CompositionBroken?.Contains(item: slot) == true
                : _selectors.Selected(id: "Condition") is "Broken")
                && item.GetProperty(propertyName: "broken").ValueKind is JsonValueKind.String;
        if (broken && (slot is "left" or "right" or "headwear" || anchor is "torso"))
        {
            key = CharacterJson.Text(value: item, name: "broken");
        }

        JsonElement definition = pack.GetProperty(propertyName: "parts").EnumerateArray().First(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "key"), y: key));
        AddFittedSprite(art: art, item: item, layer: layer, slot: slot, facing: facing, at: at, size: size,
                angle: angle, pack: pack, definition: definition, key: key);
    }

    private (Vector2 Size, float Angle) FitGeometry(JsonElement body, JsonElement pose, JsonElement layer,
            string slot, string anchor, JsonElement anchors, Vector2 at)
    {
        _gateway.RequireThread();
        Vector2 size = _art.Point(value: layer.GetProperty(propertyName: "size"));
        float angle = 0;
        if (body.TryGetProperty(propertyName: "componentWidths", value: out JsonElement widths)
                && widths.TryGetProperty(propertyName: CharacterJson.Text(value: layer, name: "component"),
                        value: out JsonElement width))
        {
            size.X = width.GetInt32();
        }

        if (layer.GetProperty(propertyName: "end").ValueKind is JsonValueKind.String)
        {
            Vector2 delta = _art.Point(value: anchors.GetProperty(
                    propertyName: CharacterJson.Text(value: layer, name: "end"))) - at;
            size.Y = Math.Max(val1: 1, val2: MathF.Round(x: delta.Length()));
            angle = delta.Angle() - MathF.PI / 2;
        }
        else if (anchor is "torso")
        {
            size.X = body.GetProperty(propertyName: "width").GetInt32() + (slot is "armor" ? 2 : 0);
            size.Y = pose.GetProperty(propertyName: "torsoLength").GetInt32();
            angle = (_art.Point(value: anchors.GetProperty(propertyName: "hips")) - at).Angle() - MathF.PI / 2;
        }
        else if (slot is not ("left" or "right") && pose.TryGetProperty(propertyName: "unlinkedRotation",
                value: out JsonElement rotation))
        {
            angle = rotation.GetSingle();
        }

        return (size, angle);
    }

    private void AddFittedSprite(Node2D art, JsonElement item, JsonElement layer, string slot, int facing,
            Vector2 at, Vector2 size, float angle, JsonElement pack, JsonElement definition, string key)
    {
        _gateway.RequireThread();
        Texture2D source = _art.Texture(pack: pack, part: definition,
                atlas: CharacterJson.Text(value: item, name: "atlas"));
        using Image image = source.GetImage();
        image.Resize(width: (int)size.X, height: (int)size.Y, interpolation: Image.Interpolation.Nearest);
        bool hand = slot is "left" or "right";
        Vector2 pivot = hand ? _art.Point(value: layer.GetProperty(propertyName: "pivot"))
                : new Vector2(x: size.X / 2, y: slot is "headwear" or "face" ? size.Y / 2 : 0);
        var fitted = ImageTexture.CreateFromImage(image: image);
        _view.OwnedTextures.Add(item: fitted);
        var sprite = new Sprite2D
        {
            Name = slot + "_" + CharacterJson.Text(value: layer, name: "component"),
            Centered = false,
            Texture = fitted,
            Offset = -pivot.Round(),
            Position = new Vector2(x: facing == 1 ? at.X : 48 - at.X, y: at.Y),
            Scale = new Vector2(x: facing, y: 1),
            Rotation = facing * angle,
            ZIndex = LayerOrder(layer: layer, slot: slot, facing: facing),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        sprite.SetMeta(name: "slot", value: slot);
        sprite.SetMeta(name: "item", value: CharacterJson.Text(value: item, name: "id"));
        sprite.SetMeta(name: "part", value: key);
        sprite.SetMeta(name: "logical_hand", value: hand ? slot : "none");
        art.AddChild(node: sprite);
    }

    private int LayerOrder(JsonElement layer, string slot, int facing)
    {
        _gateway.RequireThread();
        string side = slot is "left" or "right" ? slot : CharacterJson.Text(value: layer, name: "side");
        bool far = side is "left" or "right" && !StringComparer.Ordinal.Equals(x: side,
                y: facing == 1 ? "right" : "left");
        return far && (slot is "left" or "right" or "gloves" || CharacterJson.Text(value: layer,
                name: "component").StartsWith(value: "sleeve", comparisonType: StringComparison.Ordinal))
                ? 8 : layer.GetProperty(propertyName: "z").GetInt32();
    }
}
