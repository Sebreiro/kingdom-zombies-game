using System;
using System.Text.Json;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The character motion of one living actor: the pose and bow configuration, the strike clock and the flinch of the
/// shared character presentation.
/// </summary>
internal sealed class ActorArtMotion
{
    internal ActorArtMotion(CharacterPresentation motion)
    {
        _motion = motion;
    }

    internal JsonElement Snapshot => _motion.Snapshot;

    internal (string Movement, bool Bow, bool Flinch, int Facing) Advance(EquipmentProjectionSubject subject,
            long elapsed, (double x, double y)? cursor)
    {
        (string movement, bool bow, int facing, bool freshStrike) = Configure(subject: subject, cursor: cursor);
        bool flinch = Step(subject: subject, elapsed: elapsed, bow: bow, freshStrike: freshStrike);
        return (movement, bow, flinch, facing);
    }

    private readonly CharacterPresentation _motion;
    private long _lastElapsed = -1;
    private double? _lastStrike;
    private double? _lastFlinch;

    private (string Movement, bool Bow, int Facing, bool FreshStrike) Configure(EquipmentProjectionSubject subject,
            (double x, double y)? cursor)
    {
        string movement = subject.Movement is "jump" && subject.Body is not "CH-01" ? "idle" : subject.Movement;
        EquipmentProjectionLayer left = subject.Left;
        EquipmentProjectionLayer right = subject.Right;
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

        return (movement, bow, aim.facing, freshStrike);
    }

    private bool Step(EquipmentProjectionSubject subject, long elapsed, bool bow, bool freshStrike)
    {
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

        return flinch;
    }
}
