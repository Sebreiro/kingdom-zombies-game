using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Bows, arrows and spit in flight. A public draw creaks from its start until the arrow leaves or the string is let
/// down. An archer without one, such as another survivor, is heard at the release. Every arrow makes one sound where it
/// ends, and one that flies close by the local survivor is heard to pass. A spit splashes where it ends.
/// </summary>
internal sealed class SoundBows
{
    /// <summary>The share of a full draw from which a release sounds strong.</summary>
    internal const double FullShare = 0.5;

    internal void Hear(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        double? shot = actor.Aim.HasValue && !SoundStrikes.Spits(actor: actor)
                ? sheet.Changed(at: actor.StrikeAt, before: before.StrikeAt) : null;
        if (shot.HasValue)
        {
            _shooters.Add(item: actor);
            sheet.Say(actor: actor, cue: Power(actor: actor, before: before) >= FullShare ? "bow.release.full"
                    : "bow.release.weak");
        }

        if (actor.DrawAt == before.DrawAt)
        {
            return;
        }

        if (before.DrawAt is { } drawn)
        {
            sheet.Stop(tag: Tag(id: actor.Id));
            _ = _drawing.Remove(item: actor.Id);
            if (!shot.HasValue && !actor.DrawAt.HasValue && sheet.Scene.Frame.Elapsed - drawn > LetDownMilliseconds)
            {
                sheet.Say(actor: actor, cue: "bow.letdown");
            }
        }

        if (sheet.Changed(at: actor.DrawAt, before: before.DrawAt) is { } age and < LateDrawMilliseconds)
        {
            sheet.Say(actor: actor, cue: "bow.draw", delay: Math.Max(val1: 0, val2: -age), tag: Tag(id: actor.Id));
            _ = _drawing.Add(item: actor.Id);
        }
    }

    /// <summary>
    /// Stops the creaks that no change of their archer ends any more: of one who died or left in mid-draw, and of all
    /// of them after a break in the run.
    /// </summary>
    internal void Hush(SoundSheet sheet, bool primed)
    {
        foreach (string id in _drawing.Where(predicate: id => !primed || !sheet.Scene.Frame.Actors.Any(
                predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id, y: id))).ToArray())
        {
            sheet.Stop(tag: Tag(id: id));
            _ = _drawing.Remove(item: id);
        }
    }

    /// <summary>Hears the arrows after all actors of the frame. A spit makes no sound in the air.</summary>
    internal void Fly(SoundSheet sheet, bool primed)
    {
        EquipmentProjectionFrame frame = sheet.Scene.Frame;
        foreach (EquipmentProjectionArrow arrow in frame.Arrows.Where(predicate: arrow => arrow.Type is not "Spit"))
        {
            if (_arrows.Add(item: arrow.Id))
            {
                Leave(sheet: sheet, arrow: arrow, primed: primed);
            }

            if (primed && !_passed.Contains(item: arrow.Id) && Passes(sheet: sheet, arrow: arrow) is { } at)
            {
                _ = _passed.Add(item: arrow.Id);
                sheet.Put(source: Name(id: arrow.Id), at: at, cue: "arrow.pass");
            }
        }

        foreach (EquipmentProjectionImpact impact in frame.Impacts)
        {
            if (_ended.Add(item: impact.Id) && primed && frame.Elapsed - impact.Time < SoundSheet.FreshMilliseconds)
            {
                sheet.Put(source: Name(id: impact.Id), at: impact.At, cue: impact.Type is "Spit" ? "spit.hit"
                        : "arrow.hit." + Surface(sheet: sheet, impact: impact));
            }
        }

        _shooters.Clear();
        Forget(frame: frame);
    }

    /// <summary>Forgets the arrows. The next frame still stops the creaks that go on.</summary>
    internal void Clear()
    {
        _shooters.Clear();
        _arrows.Clear();
        _passed.Clear();
        _ended.Clear();
    }

    private const double LetDownMilliseconds = 120;
    private const double LateDrawMilliseconds = 250;
    private const double ShooterReach = 6_000;
    private const double PassReach = 2_600;
    private const double PassLead = 190;
    private const double ChestHeight = 1_300;

    private readonly List<EquipmentProjectionSubject> _shooters = [];
    private readonly HashSet<string> _drawing = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<long> _arrows = [];
    private readonly HashSet<long> _passed = [];
    private readonly HashSet<long> _ended = [];

    private static string Name(long id)
    {
        return FormattableString.Invariant(formattable: $"arrow-{id}");
    }

    private static string Tag(string id)
    {
        return "draw:" + id;
    }

    /// <summary>Gets how far the bow was drawn at the release, from 0 to 1; an archer without a public draw always
    /// draws fully.</summary>
    private static double Power(EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        return before is { DrawAt: { } from, DrawUntil: { } until } && actor.StrikeAt is { } shot && until > from
                ? Math.Clamp(value: (shot - from) / (until - from), min: 0, max: 1) : 1;
    }

    private static string Surface(SoundSheet sheet, EquipmentProjectionImpact impact)
    {
        return impact.Kind switch
        {
            "Terrain" => Terrain(target: impact.Target),
            "Portal" => "metal",
            "Shield" => "wood",
            "Defense" => sheet.Scene.Terrain.Structure(id: impact.Target),
            _ => sheet.Scene.Frame.Actors.Any(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id,
                    y: impact.Target) && SoundWear.Armor(actor: actor, place: 1) is "plate") ? "metal" : "flesh",
        };
    }

    private static string Terrain(string target)
    {
        return target is "ground" ? "ground"
                : target.Contains(value: "portal", comparisonType: StringComparison.Ordinal) ? "metal" : "wood";
    }

    /// <summary>
    /// Hears an arrow for the first time. One without a drawn archer near it, such as a tower guard's, brings its own
    /// release; the local survivor's own arrow never counts as passing by.
    /// </summary>
    private void Leave(SoundSheet sheet, EquipmentProjectionArrow arrow, bool primed)
    {
        EquipmentProjectionSubject? shooter = _shooters.Where(predicate: actor => SoundSpace.Distance(from: actor.At,
                to: arrow.At) < ShooterReach).MinBy(keySelector: actor => SoundSpace.Distance(from: actor.At,
                        to: arrow.At));
        if (shooter is null && primed)
        {
            sheet.Put(source: Name(id: arrow.Id), at: arrow.At, cue: "bow.release.full");
        }
        else if (!primed || shooter is not null && sheet.Own(id: shooter.Id))
        {
            _ = _passed.Add(item: arrow.Id);
        }
    }

    /// <summary>Gets the nearest point of a flight that is about to pass the listener closely, or null.</summary>
    private static (double x, double y)? Passes(SoundSheet sheet, EquipmentProjectionArrow arrow)
    {
        double speed = arrow.Velocity.x * arrow.Velocity.x + arrow.Velocity.y * arrow.Velocity.y;
        if (speed <= 0)
        {
            return null;
        }

        EquipmentProjectionSubject? own = sheet.Scene.Frame.Actors.FirstOrDefault(
                predicate: actor => sheet.Own(id: actor.Id));
        (double x, double y) = own?.At ?? sheet.Scene.Listener;
        y += ChestHeight;
        double time = ((x - arrow.At.x) * arrow.Velocity.x + (y - arrow.At.y) * arrow.Velocity.y) / speed;
        (double x, double y) near = (arrow.At.x + arrow.Velocity.x * time, arrow.At.y + arrow.Velocity.y * time);
        return time is >= 0 and <= PassLead && SoundSpace.Distance(from: near, to: (x, y)) < PassReach ? near : null;
    }

    private void Forget(EquipmentProjectionFrame frame)
    {
        if (_arrows.Count <= frame.Arrows.Length && _ended.Count <= frame.Impacts.Length)
        {
            return;
        }

        HashSet<long> flying = [.. frame.Arrows.Select(selector: arrow => arrow.Id)];
        _arrows.IntersectWith(other: flying);
        _passed.IntersectWith(other: flying);
        _ended.IntersectWith(other: frame.Impacts.Select(selector: impact => impact.Id));
    }
}
