using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Core.Population;

/// <summary>Composes detached authored presentation tracks using only caller-supplied elapsed seconds.</summary>
public sealed class CharacterPresentation
{
    /// <summary>Loads the required bounded bow definition without changing legacy melee consumers.</summary>
    public CharacterPresentation(byte[] animation, byte[] items, byte[] combat, byte[] bow)
    {
        _definitions = new CharacterDefinitionCheck(animation: animation, items: items, combat: combat,
                bow: bow);
    }

    /// <summary>Validates and detaches bounded animation, item and accepted combat configuration bytes.</summary>
    public CharacterPresentation(byte[] animation, byte[] items, byte[] combat)
    {
        _definitions = new CharacterDefinitionCheck(animation: animation, items: items, combat: combat);
    }

    /// <summary>Returns a detached sample with logical hand IDs independent of facing and draw order.</summary>
    public JsonElement Snapshot
    {
        get
        {
            JsonElement lower = _definitions.Sample(clip: _movement, time: _stride);
            JsonElement upper = _definitions.Sample(clip: "melee", time: _actionTime / Interval());
            double flinch = _flinch > 0 ? -1 : 0;
            return JsonSerializer.SerializeToElement(value: new
            {
                body = _body,
                movement = _movement,
                action = _action,
                leftItem = _left,
                rightItem = _right,
                facing = _facing,
                generation = _generation,
                strideSeconds = _stride,
                actionSeconds = _actionTime,
                intervalSeconds = Interval(),
                lowerPose = CharacterDefinitionCheck.Text(row: lower, name: "pose"),
                upperPose = MeleeActive() ? CharacterDefinitionCheck.Text(row: upper, name: "pose")
                        : _action is "bow" ? "idle" : CharacterDefinitionCheck.Text(row: lower, name: "pose"),
                stage = CharacterDefinitionCheck.Text(row: lower, name: "stage"),
                lowerOffset = lower.GetProperty(propertyName: "offset"),
                upperOffset = MeleeActive() ? upper.GetProperty(propertyName: "offset")
                        : JsonSerializer.SerializeToElement(value: _zeroOffset),
                leftAngle = Angle(item: _left, sample: upper),
                rightAngle = Angle(item: _right, sample: upper),
                flinchOffset = flinch,
                transitionOffset = _transition > 0 ? 1 : 0,
                contactReady = _action is "melee" && _actionTime / Interval() >= _definitions.ContactFraction
                        && !_contactAccepted,
                contactVisible = _contact > 0,
                releaseSound = CharacterDefinitionCheck.Text(row: _definitions.Attacks[AttackKey()],
                        name: "releaseSound"),
                impactSound = CharacterDefinitionCheck.Text(row: _definitions.Attacks[AttackKey()],
                        name: "impactSound"),
                bowHand = BowHand(),
                aimRadians = _aim,
                nocked = BowReady() && !_released,
                released = _released,
                bowStage = BowStage(),
                leftArrows = _leftArrows,
                rightArrows = _rightArrows,
                spentVisualArrows = _spent,
                stackIdentity = _stack,
                intrinsicAmmunition = _intrinsicAmmunition,
                fallback = _action is "bow" && !BowReady() && !_released && !_holdUnloaded
                        ? "melee-or-fists" : "none",
                pickupCreated = false,
                gameplayEvents = 0,
                nextSampleSeconds = Math.Min(val1: _definitions.Remaining(clip: _movement, time: _stride),
                        val2: _action is "bow" ? Math.Max(val1: 0.0000001,
                                val2: Interval() * (_released ? 1 : _definitions.Bow.GetProperty(
                                        propertyName: "releaseFraction").GetDouble()) - _actionTime)
                                : _action is "melee" ? _definitions.Remaining(clip: "melee",
                                        time: _actionTime / Interval()) * Interval() : 60),
            });
        }
    }

    /// <summary>Applies one current selection; facing changes preserve current track phases.</summary>
    public void Configure(string body, string movement, string action, string leftItem, string rightItem, int facing)
    {
        if (!_definitions.Animation.GetProperty(propertyName: "bodies").EnumerateArray().Any(predicate: value =>
                StringComparer.Ordinal.Equals(x: value.GetString(), y: body))
                || movement is not ("idle" or "walk" or "faster" or "jump")
                || action is not ("none" or "melee" or "bow") || facing is not (-1 or 1)
                || action is "bow" && _definitions.Bow.ValueKind is not JsonValueKind.Object
                || movement is "jump" && body is not "CH-01" || !Hand(item: leftItem) || !Hand(item: rightItem))
        {
            throw new InvalidDataException(message: "ANIMATION_SELECTION");
        }

        bool replacement = !StringComparer.Ordinal.Equals(x: body, y: _body)
                || !StringComparer.Ordinal.Equals(x: movement, y: _movement)
                || !StringComparer.Ordinal.Equals(x: action, y: _action)
                || !StringComparer.Ordinal.Equals(x: leftItem, y: _left)
                || !StringComparer.Ordinal.Equals(x: rightItem, y: _right);
        if (!StringComparer.Ordinal.Equals(x: movement, y: _movement))
        {
            _stride = 0;
            _transition = _definitions.Timing(name: "weightShiftSeconds");
        }

        if (replacement)
        {
            _generation = checked(_generation + 1);
            _actionTime = 0;
            _contact = 0;
            _contactAccepted = false;
            _spent = 0;
            _released = false;
            _committedBow = false;
            _intrinsicAmmunition = false;
            _holdUnloaded = false;
        }

        _body = body;
        _movement = movement;
        _action = action;
        _left = leftItem;
        _right = rightItem;
        _facing = facing;
    }

    /// <summary>Reconciles actual stacks immediately; aiming preserves both track phases.</summary>
    public void ConfigureBow(double aimRadians, int leftArrows, int rightArrows, bool leftUsable, bool rightUsable,
            string stackIdentity)
    {
        ConfigureBow(aimRadians: aimRadians, leftArrows: leftArrows, rightArrows: rightArrows,
                leftUsable: leftUsable, rightUsable: rightUsable, stackIdentity: stackIdentity,
                intrinsicAmmunition: false);
    }

    /// <summary>Reconciles loaded, unloaded or intrinsic bow presentation without changing gameplay state.</summary>
    public void ConfigureBow(double aimRadians, int leftArrows, int rightArrows, bool leftUsable, bool rightUsable,
            string stackIdentity, bool intrinsicAmmunition, bool holdUnloaded = false)
    {
        if (_definitions.Bow.ValueKind is not JsonValueKind.Object || !double.IsFinite(d: aimRadians)
                || Math.Abs(value: aimRadians) > Math.PI / 2 || leftArrows < 0
                || leftArrows > _definitions.MaximumArrows || rightArrows < 0
                || rightArrows > _definitions.MaximumArrows || stackIdentity is null
                || stackIdentity.Length is 0 or > 128
                || !stackIdentity.IsNormalized() || stackIdentity.Any(predicate: char.IsControl)
                || intrinsicAmmunition && (_action is not "bow" || leftArrows != 0 || rightArrows != 0
                        || !(_left is "IT-07" && _right is "Empty" || _right is "IT-07" && _left is "Empty")))
        {
            throw new InvalidDataException(message: "BOW_SELECTION");
        }

        if (_leftArrows != leftArrows || _rightArrows != rightArrows || _leftUsable != leftUsable
                || _rightUsable != rightUsable || !StringComparer.Ordinal.Equals(x: _stack, y: stackIdentity)
                || _intrinsicAmmunition != intrinsicAmmunition)
        {
            _generation = checked(_generation + 1);
            _actionTime = 0;
            _spent = 0;
            _released = false;
            _committedBow = false;
        }

        _aim = aimRadians;
        _leftArrows = leftArrows;
        _rightArrows = rightArrows;
        _leftUsable = leftUsable;
        _rightUsable = rightUsable;
        _stack = stackIdentity;
        _intrinsicAmmunition = intrinsicAmmunition;
        _holdUnloaded = holdUnloaded;
    }

    /// <summary>Releases one visual arrow in the current generation without creating gameplay events.</summary>
    public bool TryRelease(long generation)
    {
        if (generation != _generation || !BowReady() || _released
                || _actionTime < Interval() * _definitions.Bow.GetProperty(propertyName: "releaseFraction").GetDouble())
        {
            return false;
        }

        _released = true;
        _spent = checked(_spent + 1);
        return true;
    }

    /// <summary>Advances independent layers without movement, damage or hidden clocks.</summary>
    public void Advance(double elapsedSeconds)
    {
        if (!double.IsFinite(d: elapsedSeconds) || elapsedSeconds is < 0 or > 60)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(elapsedSeconds));
        }

        double length = _definitions.Length(clip: _movement);
        _stride = _movement is "jump" ? Math.Min(val1: length - 0.0000001, val2: _stride + elapsedSeconds)
                : (_stride + elapsedSeconds) % length;
        _flinch = Math.Max(val1: 0, val2: _flinch - elapsedSeconds);
        _transition = Math.Max(val1: 0, val2: _transition - elapsedSeconds);
        _contact = Math.Max(val1: 0, val2: _contact - elapsedSeconds);
        if (_action is "melee" or "bow" && !_committedBow)
        {
            double interval = Interval();
            double next = _actionTime + elapsedSeconds;
            if (next >= interval)
            {
                _generation = checked(_generation + (long)Math.Floor(d: next / interval));
                _contactAccepted = false;
                _released = false;
            }

            _actionTime = next % interval;
        }
    }

    /// <summary>Starts a small visual-only overlay without modifying either track's time or generation.</summary>
    public void Flinch()
    {
        _flinch = _definitions.Timing(name: "flinchSeconds");
    }

    /// <summary>Accepts one current-generation preview contact; never creates a gameplay attack or hit.</summary>
    public bool TryContact(long generation)
    {
        if (generation != _generation || _action is not "melee" || _contactAccepted
                || _actionTime / Interval() < _definitions.ContactFraction)
        {
            return false;
        }

        _contactAccepted = true;
        _contact = _definitions.Timing(name: "contactSeconds");
        return true;
    }

    /// <summary>Samples the recovery of a shot already accepted by the run authority.</summary>
    public void ReadCommittedBowRelease(double ageSeconds)
    {
        if (_action is not "bow" || !double.IsFinite(d: ageSeconds) || ageSeconds < 0 || ageSeconds >= Interval())
        {
            return;
        }

        double release = _definitions.Bow.GetProperty(propertyName: "releaseFraction").GetDouble();
        _actionTime = Interval() * release + ageSeconds * (1 - release);
        _released = true;
        _committedBow = true;
    }

    private static readonly int[] _zeroOffset = [0, 0];
    private readonly CharacterDefinitionCheck _definitions;
    private string _body = "CH-01";
    private string _movement = "idle";
    private string _action = "none";
    private string _left = "Empty";
    private string _right = "Empty";
    private int _facing = 1;
    private long _generation;
    private double _stride;
    private double _actionTime;
    private double _flinch;
    private double _transition;
    private double _contact;
    private bool _contactAccepted;
    private double _aim;
    private int _leftArrows;
    private int _rightArrows;
    private int _spent;
    private bool _leftUsable = true;
    private bool _rightUsable = true;
    private bool _released;
    private bool _committedBow;
    private bool _intrinsicAmmunition;
    private bool _holdUnloaded;
    private string _stack = "initial";

    private string AttackKey()
    {
        if (_action is "bow" && (BowReady() || _released))
        {
            return "IT-07";
        }

        return _definitions.Intervals.TryGetValue(key: _left, value: out double left) && left == Interval() ? _left
                : _definitions.Intervals.TryGetValue(key: _right, value: out double right) && right == Interval()
                        ? _right : "Empty";
    }

    private static bool Hand(string item)
    {
        return item is "Empty" or "IT-02" or "IT-03" or "IT-04" or "IT-05" or "IT-06" or "IT-07"
                or "IT-08" or "IT-09" or "IT-10";
    }

    private double Interval()
    {
        if (_action is "bow" && (BowReady() || _released))
        {
            return _definitions.Intervals["IT-07"];
        }

        double left = (_action is not "bow" || _leftUsable)
                && _left is "IT-03" or "IT-04" or "IT-05" or "IT-06" ? _definitions.Intervals[_left] : 0;
        double right = (_action is not "bow" || _rightUsable)
                && _right is "IT-03" or "IT-04" or "IT-05" or "IT-06" ? _definitions.Intervals[_right] : 0;
        return left + right > 0 ? Math.Max(val1: left, val2: right) : _definitions.Intervals["Empty"];
    }

    private double Angle(string item, JsonElement sample)
    {
        if (_action is "bow" && (BowReady() || _released))
        {
            return _aim;
        }

        string profile = item is "IT-03" ? "knife" : item is "IT-04" ? "club"
                : item is "IT-05" ? "machete" : item is "IT-06" ? "bat" : "fists";
        return MeleeActive() ? sample.GetProperty(propertyName: "angles").GetProperty(propertyName: profile)
                .GetDouble() : 0;
    }

    private bool MeleeActive()
    {
        return _action is "melee" || _action is "bow" && !BowReady() && !_released;
    }

    private string BowHand()
    {
        return _left is "IT-07" ? "left" : _right is "IT-07" ? "right" : "none";
    }

    private bool BowReady()
    {
        return _action is "bow" && (_intrinsicAmmunition || _left is "IT-07" && _leftUsable && _right is "IT-02"
                && _rightArrows > _spent || _right is "IT-07" && _rightUsable && _left is "IT-02"
                        && _leftArrows > _spent);
    }

    private string BowStage()
    {
        if (_action is not "bow")
        {
            return "inactive";
        }

        if (!BowReady() && !_released)
        {
            return _holdUnloaded ? "aim" : "inactive";
        }

        double fraction = _actionTime / _definitions.Intervals["IT-07"];
        return _released ? "recovery" : fraction < _definitions.Bow.GetProperty(
                propertyName: "prepareFraction").GetDouble() ? "prepare" : "aim";
    }
}
