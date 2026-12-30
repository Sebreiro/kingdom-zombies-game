using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Inspection.Fight;

/// <summary>
/// Writes the public world that the host sends at a moment of a playing: the survivors as rows and the zombies in
/// chunks. The figures, the sounds and the effects of the game read it as they read a run.
/// </summary>
internal static class FightWire
{
    /// <summary>
    /// Gives the public world of one situation as a JSON text, so a test can read it without the engine. The time
    /// counts from the beginning of the blow. The numbers around the world tell the plan of the playing.
    /// </summary>
    internal static string Wire(byte[] combat, byte[] zombies, string id, int number, int age)
    {
        var rules = new FightRules(read: path => path is FightRules.CombatPath ? combat : zombies);
        var situation = FightSituation.Find(id: id);
        var run = new FightRun(situation: situation, outcome: rules.Outcome(situation: situation), number: number,
                from: 10_000);
        return JsonSerializer.Serialize(value: new
        {
            run.Striker,
            run.Target,
            run.Begins,
            run.Lands,
            run.Length,
            run.Situation.Clip,
            run.Situation.Rise,
            World = World(run: run, elapsed: run.Begins + age),
        });
    }

    /// <summary>Gives the ID of every situation in the order of the page.</summary>
    internal static string[] Ids()
    {
        return [.. FightSituation.All.Select(selector: row => row.Id)];
    }

    /// <summary>Writes the world at a time of the run.</summary>
    internal static JsonElement World(FightRun run, long elapsed)
    {
        bool dead = run.Situation.Kills && elapsed >= run.Lands;
        var living = new List<Dictionary<string, object?>>();
        var actors = new List<Dictionary<string, object?>>();
        if (run.Situation.Striker is { } striker)
        {
            Dictionary<string, object?> row = Striker(run: run, striker: striker, elapsed: elapsed);
            (striker.Archetype is null ? actors : living).Add(item: row);
        }

        if (!dead)
        {
            Dictionary<string, object?> row = Target(run: run, elapsed: elapsed);
            (run.Situation.Target.Archetype is null ? actors : living).Add(item: row);
        }

        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
            OriginX = 0,
            Ground = 0,
            Actors = actors,
            Hostiles = living,
            Corpses = Array.Empty<object>(),
            Bodies = dead ? [Body(run: run)] : Array.Empty<object>(),
            Arrows = Array.Empty<object>(),
            Spits = Array.Empty<object>(),
            Impacts = Array.Empty<object>(),
            Loot = Array.Empty<object>(),
        });
    }

    /// <summary>How long the host shows a hit.</summary>
    private const int HitMilliseconds = 1000;

    /// <summary>How long the host shows a flinch of a zombie.</summary>
    private const int FlinchMilliseconds = 300;

    /// <summary>The survivors wear a shirt, trousers and boots.</summary>
    private static readonly (string Slot, string Item)[] _clothes =
            [("torso", "IT-11"), ("legs", "IT-12"), ("boots", "IT-17")];

    private static readonly (string Slot, string Item)[] _rags = [("legs", "IT-12")];

    /// <summary>Writes the figure that strikes, with its blow in the air and its wait after it.</summary>
    private static Dictionary<string, object?> Striker(FightRun run, FightFighter striker, long elapsed)
    {
        bool begun = elapsed >= run.Begins && elapsed < run.Begins + run.Outcome.Interval;
        bool winds = begun && run.Outcome.WindUp > 0 && elapsed < run.Lands;
        bool shoves = run.Situation.Move is FightMove.Shove;
        if (striker.Archetype is not null)
        {
            Dictionary<string, object?> zombie = Chunk(id: run.Striker, fighter: striker, x: striker.X);
            if (begun)
            {
                zombie["Strikes"] = new[] { new object?[] { 0, run.Begins, run.Begins + run.Outcome.Interval, null,
                    null, 1 } };
            }

            if (winds)
            {
                zombie["WindUps"] = new[] { new object[] { 0, run.Begins, run.Lands } };
            }

            return zombie;
        }

        Dictionary<string, object?> person = Person(id: run.Striker, fighter: striker, x: striker.X);
        if (begun && shoves)
        {
            person["ShoveAt"] = run.Begins;
        }
        else if (begun)
        {
            person["StrikeAt"] = run.Begins;
            person["StrikeUntil"] = run.Begins + run.Outcome.Interval;
            person["StrikeHand"] = "right";
            person["StrikeTurn"] = 1;
            person["Strike"] = 1;
            person["StrikeHeavy"] = run.Situation.Move is FightMove.Heavy;
            person["WindUp"] = winds ? new { Hand = "right", At = run.Begins, LandsAt = run.Lands } : null;
        }

        return person;
    }

    /// <summary>Writes the figure that is hit, with the push, the hit and the fall.</summary>
    private static Dictionary<string, object?> Target(FightRun run, long elapsed)
    {
        FightFighter target = run.Situation.Target;
        long age = run.Situation.Striker is null ? -1 : elapsed - run.Lands;
        int side = run.Situation.Striker is { } striker ? Math.Sign(value: striker.X - target.X) : 1;
        FightOutcome outcome = run.Outcome;
        int x = target.X + (int)(target.Pace * (elapsed - run.From) / 1000)
                - (age >= 0 ? side * outcome.Push * 100 : 0);
        bool heavy = run.Situation.Move is FightMove.Heavy;
        bool hit = age is >= 0 and < HitMilliseconds;
        bool falls = age >= 0 && age < outcome.Down;
        bool flinches = outcome.Damage > 0 && age is >= 0 and < FlinchMilliseconds;
        if (target.Archetype is null)
        {
            Dictionary<string, object?> person = Person(id: run.Target, fighter: target, x: x);
            person["FlinchAt"] = flinches ? run.Lands : null;
            person["Hit"] = hit ? new
            {
                At = run.Lands,
                outcome.Kind,
                Heavy = heavy,
                Side = side,
                outcome.Effect,
                outcome.Push,
                Number = run.Hit,
            } : null;
            person["Fall"] = falls ? new { At = run.Lands, Until = run.Lands + outcome.Down, Side = side } : null;
            return person;
        }

        Dictionary<string, object?> zombie = Chunk(id: run.Target, fighter: target, x: x);
        if (flinches)
        {
            zombie["Flinches"] = new[] { new object[] { 0, run.Lands } };
        }

        if (hit)
        {
            int look = HostileFights.Kinds.IndexOf(item: outcome.Kind) + (heavy ? 8 : 0) + (side > 0 ? 16 : 0)
                    + (32 * HostileFights.Effects.IndexOf(item: outcome.Effect));
            zombie["Hits"] = new[] { new object[] { 0, run.Lands, look, outcome.Push, run.Hit } };
        }

        if (falls)
        {
            zombie["Falls"] = new[] { new object[] { 0, run.Lands, run.Lands + outcome.Down, side } };
        }

        return zombie;
    }

    private static Dictionary<string, object?> Person(string id, FightFighter fighter, int x)
    {
        IEnumerable<(string Slot, string Item)> worn = _clothes.Concat(second: fighter.Armor);
        return new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
        {
            ["Id"] = id,
            ["Hostile"] = false,
            ["BindingId"] = null,
            ["X"] = x,
            ["Y"] = 0,
            ["Facing"] = fighter.Facing,
            ["Movement"] = fighter.Pace == 0 ? "idle" : "walk",
            ["AimX"] = null,
            ["AimY"] = null,
            ["DrawAt"] = null,
            ["DrawUntil"] = null,
            ["Fatigue"] = 0,
            ["StrikeAt"] = null,
            ["StrikeUntil"] = null,
            ["StrikeHand"] = null,
            ["StrikeTurn"] = null,
            ["Strike"] = 0,
            ["StrikeHeavy"] = false,
            ["WindUp"] = null,
            ["ShoveAt"] = null,
            ["Hit"] = null,
            ["Fall"] = null,
            ["Hurt"] = fighter.Hurt,
            ["FlinchAt"] = null,
            ["ArrowReady"] = false,
            ["BagAt"] = null,
            ["BagOpen"] = false,
            ["EatAt"] = null,
            ["ReachAt"] = null,
            ["Equipment"] = Held(fighter: fighter, worn: worn).Select(selector: layer => new
            {
                layer.Slot,
                DefinitionId = layer.Item,
                Broken = false,
            }).ToArray(),
        };
    }

    /// <summary>Writes a chunk with one living zombie. The lists of a fight are missing without a value.</summary>
    private static Dictionary<string, object?> Chunk(string id, FightFighter fighter, int x)
    {
        return new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
        {
            ["Id"] = "h.0",
            ["Ids"] = new[] { id },
            ["X"] = new[] { x / 10 },
            ["Bits"] = new[] { Bits(fighter: fighter) + (fighter.Hurt ? 128 : 0) },
            ["Looks"] = new[] { Look(fighter: fighter) },
            ["Strikes"] = Array.Empty<object>(),
            ["Flinches"] = Array.Empty<object>(),
            ["Heights"] = Array.Empty<object>(),
        };
    }

    /// <summary>Writes the chunk with the body of a zombie that the blow killed.</summary>
    private static object Body(FightRun run)
    {
        FightFighter target = run.Situation.Target;
        return new
        {
            Id = "b.0",
            Ids = new[] { run.Target },
            Targets = new[] { "corpse-" + run.Target },
            X = new[] { target.X / 10 },
            Bits = new[] { Bits(fighter: target with { Pace = 0 }) },
            Looks = new[] { Look(fighter: target) },
            Heights = Array.Empty<object>(),
            Died = new[] { run.Lands },
        };
    }

    private static int Bits(FightFighter fighter)
    {
        return (fighter.Facing > 0 ? 1 : 0) + (fighter.Pace == 0 ? 0 : 2)
                + (HostileRows.Archetypes.IndexOf(item: fighter.Archetype ?? "") << 3);
    }

    /// <summary>Gets the letters of what a zombie wears and holds.</summary>
    private static string Look(FightFighter fighter)
    {
        return string.Concat(values: Held(fighter: fighter, worn: _rags.Concat(second: fighter.Armor)).Select(
                selector: layer =>
                {
                    int at = HostileRows.Letters.IndexOf(item: (layer.Slot, layer.Item));
                    return (char)(at < 26 ? 'A' + at : 'a' + at - 26);
                }));
    }

    private static IEnumerable<(string Slot, string Item)> Held(FightFighter fighter,
            IEnumerable<(string Slot, string Item)> worn)
    {
        return fighter.Weapon is { } weapon ? worn.Append(element: ("right", weapon)) : worn;
    }
}
