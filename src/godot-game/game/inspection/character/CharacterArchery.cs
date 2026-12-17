using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>Poses the bow arms, applies the bow aim and draws the structural guard of a character preview.</summary>
internal sealed class CharacterArchery
{
    internal CharacterArchery(MainThreadGateway gateway, CharacterView view, CharacterArt art,
            CharacterSelectors selectors)
    {
        _gateway = gateway;
        _view = view;
        _art = art;
        _selectors = selectors;
    }

    internal void UpdateAim(bool guard)
    {
        _gateway.RequireThread();
        if (!StringComparer.Ordinal.Equals(x: _view.AimPreset, y: _selectors.Selected(id: "Aim")))
        {
            _view.AimPreset = _selectors.Selected(id: "Aim");
            _view.Aim = double.Parse(s: _view.AimPreset, provider: CultureInfo.InvariantCulture) * Math.PI / 180;
            _view.Root.GetNode<HSlider>(path: "Controls/Slots/ContinuousAim").SetValueNoSignal(
                    value: _view.Aim * 180 / Math.PI);
        }

        int arrows = int.Parse(s: _selectors.Selected(id: "Ammunition"), provider: CultureInfo.InvariantCulture);
        _view.Presentation?.ConfigureBow(aimRadians: _view.Aim,
                leftArrows: !guard && _selectors.Selected(id: "left") is "IT-02" ? arrows : 0,
                rightArrows: !guard && _selectors.Selected(id: "right") is "IT-02" ? arrows : 0,
                leftUsable: guard || _selectors.Selected(id: "Condition") is "Usable",
                rightUsable: guard || _selectors.Selected(id: "Condition") is "Usable",
                stackIdentity: _selectors.Selected(id: "ArrowStack"), intrinsicAmmunition: guard);
    }

    internal JsonElement BowPose(JsonElement pose)
    {
        _gateway.RequireThread();
        JsonNode candidate = JsonNode.Parse(json: pose.GetRawText())
                ?? throw new InvalidDataException(message: "BOW_POSE");
        JsonNode anchors = candidate["anchors"] ?? throw new InvalidDataException(message: "BOW_ANCHORS");
        double angle = _view.Sample.GetProperty(propertyName: "aimRadians").GetDouble();
        string bowHand = CharacterJson.Text(value: _view.Sample, name: "bowHand");
        foreach (string hand in new[] { "left", "right" })
        {
            Vector2 shoulder = _art.Point(value: pose.GetProperty(propertyName: "anchors")
                    .GetProperty(propertyName: hand + "Shoulder"));
            double reach = StringComparer.Ordinal.Equals(x: hand, y: bowHand) ? 11 : 5;
            double fraction = _view.Sample.GetProperty(propertyName: "actionSeconds").GetDouble()
                    / _view.Sample.GetProperty(propertyName: "intervalSeconds").GetDouble();
            double prepare = _view.Bow.GetProperty(propertyName: "prepareFraction").GetDouble();
            reach *= Math.Min(val1: 1, val2: 0.6 + fraction / prepare * 0.4);
            if (CharacterJson.Text(value: _view.Sample, name: "bowStage") is "recovery")
            {
                reach *= 1 - (fraction - _view.Bow.GetProperty(propertyName: "releaseFraction").GetDouble()) * 0.5;
            }
            anchors[hand + "Hand"] = new JsonArray(shoulder.X + Math.Cos(d: angle) * reach,
                    shoulder.Y + Math.Sin(a: angle) * reach);
        }

        return JsonSerializer.SerializeToElement(value: candidate);
    }

    internal void AddGuard(Node2D art, int facing)
    {
        _gateway.RequireThread();
        JsonElement guard = _view.Bow.GetProperty(propertyName: "guard");
        JsonElement composition = guard.GetProperty(propertyName: "composition");
        JsonElement frame = guard.GetProperty(propertyName: "frames").EnumerateArray().Single(predicate: value =>
                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"),
                        y: CharacterJson.Text(value: composition, name: "sourceFrame")));
        using Image source = _art.Texture(pack: _view.Bow, part: frame,
                atlas: "assets/common/donor-kit.png").GetImage();
        using Image upper = source.Duplicate() as Image ?? throw new InvalidDataException(message: "GUARD_IMAGE");
        foreach (JsonElement cutout in composition.GetProperty(propertyName: "upperCutouts").EnumerateArray())
        {
            upper.FillRect(rect: new Rect2I(x: cutout[0].GetInt32(), y: cutout[1].GetInt32(),
                    width: cutout[2].GetInt32(), height: cutout[3].GetInt32()), color: Colors.Transparent);
        }

        int split = composition.GetProperty(propertyName: "lowerLogicalY").GetInt32();
        int top = frame.GetProperty(propertyName: "offsetTopLeft")[1].GetInt32();
        upper.FillRect(rect: new Rect2I(x: 0, y: split - top, width: upper.GetWidth(),
                height: upper.GetHeight() - split + top), color: Colors.Transparent);
        Vector2 origin = new Vector2(x: 24, y: 8) + _art.Point(value: frame.GetProperty(propertyName: "offsetTopLeft"));
        Sprite2D torso = GuardLayer(art: art, name: "StructuralGuard", image: upper, at: origin,
                facing: facing, angle: 0, offset: Vector2.Zero);
        torso.SetMeta(name: "source", value: CharacterJson.Text(value: frame, name: "id"));
        torso.SetMeta(name: "loot", value: false);
        GuardLower(art: art, guard: guard, split: split, facing: facing);
        GuardArms(art: art, source: source, composition: composition, origin: origin, facing: facing);
    }

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
    private readonly CharacterArt _art;
    private readonly CharacterSelectors _selectors;

    private Sprite2D GuardLayer(Node2D art, string name, Image image, Vector2 at, int facing, float angle,
            Vector2 offset)
    {
        _gateway.RequireThread();
        var texture = ImageTexture.CreateFromImage(image: image);
        _view.OwnedTextures.Add(item: texture);
        var sprite = new Sprite2D
        {
            Name = name,
            Texture = texture,
            Centered = false,
            Offset = offset,
            Position = new Vector2(x: facing == 1 ? at.X : 48 - at.X, y: at.Y),
            Scale = new Vector2(x: facing, y: 1),
            Rotation = facing * angle,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        art.AddChild(node: sprite);
        return sprite;
    }

    private void GuardLower(Node2D art, JsonElement guard, int split, int facing)
    {
        _gateway.RequireThread();
        string movement = CharacterJson.Text(value: _view.Sample, name: "movement");
        JsonElement clip = guard.GetProperty(propertyName: "locomotion").EnumerateArray().Single(predicate: value =>
                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "movement"),
                        y: movement is "faster" or "walk" ? movement : "idle"));
        double seconds = _view.Sample.GetProperty(propertyName: "strideSeconds").GetDouble()
                / clip.GetProperty(propertyName: "stridePeriod").GetDouble()
                * clip.GetProperty(propertyName: "duration").GetDouble();
        JsonElement frame = clip.GetProperty(propertyName: "frames").EnumerateArray().Last(predicate: value =>
                value.GetProperty(propertyName: "seconds").GetDouble() <= seconds);
        using Image source = _art.Texture(pack: _view.Bow, part: frame,
                atlas: "assets/common/donor-kit.png").GetImage();
        Vector2 offset = _art.Point(value: frame.GetProperty(propertyName: "offsetTopLeft"));
        int y = split - (int)MathF.Round(x: offset.Y);
        using Image lower = source.GetRegion(region: new Rect2I(x: 0, y: y, width: source.GetWidth(),
                height: source.GetHeight() - y));
        Sprite2D sprite = GuardLayer(art: art, name: "GuardLower", image: lower,
                at: new Vector2(x: 24 + offset.X, y: 8 + offset.Y + y), facing: facing, angle: 0,
                offset: Vector2.Zero);
        sprite.SetMeta(name: "source", value: CharacterJson.Text(value: frame, name: "id"));
    }

    private void GuardArms(Node2D art, Image source, JsonElement composition, Vector2 origin, int facing)
    {
        _gateway.RequireThread();
        float angle = _view.Sample.GetProperty(propertyName: "aimRadians").GetSingle();
        JsonElement rect = composition.GetProperty(propertyName: "armRect");
        string bowHand = CharacterJson.Text(value: _view.Sample, name: "bowHand");
        Vector2 bowAt = origin;
        foreach (string hand in new[] { "left", "right" })
        {
            Vector2 shoulder = _art.Point(value: composition.GetProperty(propertyName: "shoulders")
                    .GetProperty(propertyName: hand));
            double fraction = _view.Sample.GetProperty(propertyName: "actionSeconds").GetDouble()
                    / _view.Sample.GetProperty(propertyName: "intervalSeconds").GetDouble();
            double scale = Math.Min(val1: 1, val2: 0.6 + fraction
                    / _view.Bow.GetProperty(propertyName: "prepareFraction").GetDouble() * 0.4);
            if (CharacterJson.Text(value: _view.Sample, name: "bowStage") is "recovery")
            {
                scale *= 1 - (fraction - _view.Bow.GetProperty(propertyName: "releaseFraction").GetDouble()) * 0.5;
            }

            int reach = Math.Max(val1: 1, val2: (int)Math.Round(a:
                    (StringComparer.Ordinal.Equals(x: hand, y: bowHand) ? 7 : 3) * scale));
            using Image arm = source.GetRegion(region: new Rect2I(x: rect[0].GetInt32(), y: rect[1].GetInt32(),
                    width: rect[2].GetInt32(), height: rect[3].GetInt32()));
            arm.Resize(width: reach, height: 2, interpolation: Image.Interpolation.Nearest);
            _ = GuardLayer(art: art, name: "GuardArm_" + hand, image: arm, at: origin + shoulder,
                    facing: facing, angle: angle, offset: new Vector2(x: 0, y: -1));
            if (StringComparer.Ordinal.Equals(x: hand, y: bowHand))
            {
                bowAt = origin + shoulder + new Vector2(x: MathF.Cos(x: angle), y: MathF.Sin(x: angle)) * reach;
            }
        }

        rect = composition.GetProperty(propertyName: "bowRect");
        using Image bow = source.GetRegion(region: new Rect2I(x: rect[0].GetInt32(), y: rect[1].GetInt32(),
                width: rect[2].GetInt32(), height: rect[3].GetInt32()));
        foreach (JsonElement row in composition.GetProperty(propertyName: "clearBowRows").EnumerateArray())
        {
            bow.FillRect(rect: new Rect2I(x: 0, y: row.GetInt32(), width: bow.GetWidth(), height: 1),
                    color: Colors.Transparent);
        }

        _ = GuardLayer(art: art, name: "GuardBow", image: bow, at: bowAt, facing: facing, angle: angle,
                offset: -_art.Point(value: composition.GetProperty(propertyName: "bowGrip")));
        if (_view.Sample.GetProperty(propertyName: "nocked").GetBoolean()
                || _view.Sample.GetProperty(propertyName: "released").GetBoolean())
        {
            GuardArrow(art: art, at: bowAt, facing: facing, angle: angle);
        }
    }

    private void GuardArrow(Node2D art, Vector2 at, int facing, float angle)
    {
        _gateway.RequireThread();
        JsonElement part = _view.Packs[0].GetProperty(propertyName: "parts").EnumerateArray().Single(
                predicate: value => CharacterJson.Text(value: value, name: "key") is "IT_02_master");
        using Image arrow = _art.Texture(pack: _view.Packs[0], part: part, atlas: "assets/equipment/items-01-10.png")
                .GetImage();
        bool released = _view.Sample.GetProperty(propertyName: "released").GetBoolean();
        if (released)
        {
            float fraction = _view.Bow.GetProperty(propertyName: "releaseFraction").GetSingle();
            float seconds = _view.Sample.GetProperty(propertyName: "actionSeconds").GetSingle()
                    - _view.Sample.GetProperty(propertyName: "intervalSeconds").GetSingle() * fraction;
            at += new Vector2(x: MathF.Cos(x: angle), y: MathF.Sin(x: angle)) * Math.Clamp(value: seconds * 100,
                    min: 0, max: 36);
        }

        Sprite2D sprite = GuardLayer(art: art, name: released ? "SpentArrow" : "GuardArrow", image: arrow,
                at: at, facing: facing, angle: angle, offset: new Vector2(x: 0, y: -1));
        sprite.SetMeta(name: "recoverable", value: false);
        sprite.SetMeta(name: "gameplay", value: false);
    }
}
