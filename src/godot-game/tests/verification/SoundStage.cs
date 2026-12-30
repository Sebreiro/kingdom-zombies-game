using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;

namespace KingdomZombies.Verification.Tests;

/// <summary>A small stage for the sound tests: characters whose state changes from frame to frame.</summary>
internal sealed class SoundStage
{
    internal const string Me = "me";
    internal const int FrameMilliseconds = 16;

    /// <summary>The time in which most zombies wind up a blow, in milliseconds.</summary>
    internal const double ZombieWindUp = 450;

    internal SoundStage(ulong seed = 1, string? local = Me)
    {
        Catalog = SoundCatalogReader.Read(document: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game", path3: SoundCatalogReader.DocumentPath)));
        Sounds = new CharacterSounds(catalog: Catalog, seed: seed);
        Local = local;
        Actors[Me] = Person(id: Me);
    }

    internal SoundCatalog Catalog { get; }
    internal CharacterSounds Sounds { get; }
    internal Dictionary<string, EquipmentProjectionSubject> Actors { get; } = new(comparer: StringComparer.Ordinal);
    internal List<EquipmentProjectionSubject> Corpses { get; } = [];
    internal List<EquipmentProjectionArrow> Arrows { get; } = [];
    internal List<EquipmentProjectionImpact> Impacts { get; } = [];
    internal SoundTerrain Terrain { get; set; } = SoundTerrain.Soil;

    /// <summary>Gets or sets what the camp shows at a moment of the run.</summary>
    internal Func<long, SoundCampWorld> Camp { get; set; } = _ => SoundCampWorld.None;
    internal string? Local { get; set; }

    /// <summary>Gets or sets whether the player lets blood show.</summary>
    internal bool Blood { get; set; } = true;

    /// <summary>Gets or sets who knows the clip in which a character falls.</summary>
    internal Func<EquipmentProjectionSubject, string?> FallClip { get; set; } = _ => null;
    internal long Elapsed { get; set; } = 100_000;
    internal double Now { get; set; } = 5_000;

    /// <summary>Gets every sound since the last <see cref="Take"/> with the time it started, in run time.</summary>
    internal List<(double At, SoundPlay Play)> Heard { get; } = [];

    internal List<string> Stopped { get; } = [];

    /// <summary>
    /// Makes a character. The blow of a zombie winds up, so <paramref name="landsAt"/> gives the time of its landing.
    /// </summary>
    internal static EquipmentProjectionSubject Person(string id, double x = 0, string right = "Empty",
            string left = "Empty", string body = "CH-01", bool hostile = false, double? strikeAt = null,
            double interval = 700, (double x, double y)? aim = null, double? flinchAt = null, double? diedAt = null,
            string movement = "idle", double y = 0, string? hand = null, double? landsAt = null,
            bool standIn = false, params string[] worn)
    {
        strikeAt ??= landsAt - ZombieWindUp;
        ImmutableArray<EquipmentProjectionLayer> layers =
        [
            .. worn.Select(selector: item => new EquipmentProjectionLayer(slot: Slot(item: item),
                    item: item.TrimEnd(trimChar: '!'), broken: item.EndsWith(value: '!'))),
            new(slot: "left", item: left.TrimEnd(trimChar: '!'), broken: left.EndsWith(value: '!')),
            new(slot: "right", item: right.TrimEnd(trimChar: '!'), broken: right.EndsWith(value: '!')),
        ];
        return new EquipmentProjectionSubject(id: id, body: body, at: (x, y), facing: 1, layers: layers,
                crowned: !hostile, hostile: hostile, movement: movement, strikeAt: strikeAt,
                strikeUntil: strikeAt + interval, aim: aim, flinchAt: flinchAt, diedAt: diedAt)
        {
            Stamina = 100,
            StandIn = standIn,
            StrikeHand = hand,
            StrikeTurn = hand is null ? null : 1,
            WindUp = landsAt is { } lands ? new EquipmentProjectionWindUp { At = lands - ZombieWindUp, LandsAt = lands }
                    : null,
        };
    }

    /// <summary>Draws one frame, or as many as the time holds.</summary>
    internal SoundStage Play(double milliseconds = FrameMilliseconds,
            params (string Actor, RigBeatKind Kind, double Strength)[] beats)
    {
        for (double left = milliseconds; left > 0; left -= FrameMilliseconds)
        {
            Elapsed += FrameMilliseconds;
            Now += FrameMilliseconds;
            _drawn.Begin();
            foreach ((string actor, RigBeatKind kind, double strength) in beats)
            {
                _drawn.Add(actor: Actors[actor], beat: new RigBeat(kind: kind, strength: strength));
            }

            _last = new SoundScene
            {
                Frame = new EquipmentProjectionFrame(revision: Elapsed, elapsed: Elapsed, origin: 0, ground: 0,
                        actors: [.. Actors.Values], corpses: [.. Corpses], arrows: [.. Arrows], impacts: [.. Impacts]),
                Beats = _drawn.Take(),
                Local = Local,
                Listener = (0, 0),
                Terrain = Terrain,
                Camp = Camp(arg: Elapsed),
                Blood = Blood,
                FallClip = FallClip,
                Now = Now,
            };
            Sounds.Hear(scene: _last);
            Heard.AddRange(collection: Sounds.Plays.Select(selector: play => ((double)Elapsed, play)));
            Stopped.AddRange(collection: Sounds.Stops);
            beats = [];
        }

        return this;
    }

    /// <summary>Hears the last frame again and again, as a guest does that waits for the host.</summary>
    internal void Wait(double milliseconds)
    {
        for (double left = milliseconds; left > 0; left -= FrameMilliseconds)
        {
            Now += FrameMilliseconds;
            Sounds.Hear(scene: (_last ?? throw new InvalidOperationException(message: "STAGE_EMPTY")) with
            {
                Now = Now,
                Beats = _drawn.Take(),
            });
            Heard.AddRange(collection: Sounds.Plays.Select(selector: play => ((double)Elapsed, play)));
        }
    }

    /// <summary>Gets the cues since the last call, with those of the breath and the moans left out.</summary>
    internal string[] Take()
    {
        string[] cues = [.. Heard.Select(selector: item => item.Play.Cue).Where(predicate: cue =>
                cue is not "zombie.moan" && !cue.StartsWith(value: "breath.",
                        comparisonType: StringComparison.Ordinal))];
        Heard.Clear();
        Stopped.Clear();
        return cues;
    }

    /// <summary>Gets when a cue was first heard after a moment, in milliseconds.</summary>
    internal double After(string cue, double moment)
    {
        return Heard.First(predicate: item => StringComparer.Ordinal.Equals(x: item.Play.Cue, y: cue)).At - moment;
    }

    private readonly RigBeats _drawn = new();
    private SoundScene? _last;

    private static string Slot(string item)
    {
        return item.TrimEnd(trimChar: '!') switch
        {
            "IT-14" or "IT-18" => "headwear",
            "IT-19" or "IT-20" => "armor",
            "IT-23" or "IT-24" => "backpack",
            "IT-12" => "legs",
            "IT-17" => "boots",
            "IT-30" => "cloak",
            _ => "torso",
        };
    }
}
