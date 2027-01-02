using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Ground;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;
using KingdomZombies.Foundation.Sound.Music;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Sound.Players;

/// <summary>
/// The generated sounds of the game: hears each drawn frame, plays the sounds of the characters and keeps the music
/// and the outdoor bed going. It only reads what is drawn and never changes the run.
/// </summary>
internal sealed class GameSound : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _voices.Dispose();
        _music.Dispose();
        _ambience.Dispose();
        _bank.Dispose();
    }

    /// <summary>Gets or sets whether blood is heard; it follows the switch that shows it.</summary>
    internal bool Blood { get; set; } = true;

    /// <summary>Gets or sets who knows the clip in which the figure of a character falls.</summary>
    internal Func<EquipmentProjectionSubject, string?> FallClip { get; set; } = _ => null;

    internal static GameSound Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return new GameSound(gateway: gateway, bank: SoundBank.Load(gateway: gateway), seed: Time.GetTicksUsec())
        {
            _ground = GroundLoader.Load(gateway: gateway),
        };
    }

    /// <summary>Hears one drawn frame of a run; <paramref name="camera"/> is the middle of the view in subunits.
    /// </summary>
    internal void Hear(EquipmentProjectionFrame frame,
            IReadOnlyList<(EquipmentProjectionSubject Actor, RigBeat Beat)> beats, JsonElement? world, string? local,
            double camera)
    {
        _gateway.RequireThread();
        if (!ReferenceEquals(objA: frame, objB: _scene?.Frame))
        {
            _terrain = world is { } known ? SoundTerrain.Read(world: known, ground: _ground) : SoundTerrain.Soil;
        }

        _scene = new SoundScene
        {
            Frame = frame,
            Beats = beats,
            Local = local,
            Listener = (camera, frame.Ground),
            Terrain = _terrain,
            Camp = world is { } now ? SoundCampWorld.Read(world: now, times: _times.Value,
                    last: _scene?.Camp ?? SoundCampWorld.None) : SoundCampWorld.None,
            Blood = Blood,
            FallClip = FallClip,
            Now = Time.GetTicksMsec(),
        };
        _sounds.Hear(scene: _scene);
        _heard = true;
    }

    /// <summary>
    /// Plays what the last frame asked for and moves every sound on, once a frame and also in the menu.
    /// <paramref name="taken"/> is the number of the camp cues that play now.
    /// </summary>
    internal void Advance(Control parent, double delta, int taken)
    {
        _gateway.RequireThread();
        double now = Time.GetTicksMsec();
        int limit = Math.Max(val1: 0, val2: SoundVoices.Maximum - taken);
        Vector2 view = parent.GetViewportRect().Size;
        (double x, double y) listener = _scene?.Listener ?? (0, 0);
        _voices.Move(frame: _scene?.Frame, listener: listener, view: view, now: now, limit: limit);
        if (_heard)
        {
            foreach (string tag in _sounds.Stops)
            {
                _voices.Fade(tag: tag, now: now);
            }

            foreach (SoundPlay play in _sounds.Plays.OrderByDescending(keySelector: play => play.Rank))
            {
                _voices.Start(play: play, listener: listener, view: view, now: now, limit: limit, parent: parent);
            }
        }

        _heard = false;
        if (_sample && now - _sampledAt >= SampleMilliseconds)
        {
            _sampledAt = now;
            _voices.Start(play: Sample(), listener: listener, view: view, now: now, limit: limit,
                    parent: parent);
        }

        _sample = false;
        _director.Advance(moment: _scene is null ? MusicMoment.Menu : new MusicMoment
        {
            Running = true,
            Night = _scene.Terrain.Night,
            Danger = MusicDanger.Of(scene: _scene),
        }, delta: Math.Min(val1: delta, val2: LongestStep));
        _music.Follow(fader: _director.Music, parent: parent);
        _ambience.Follow(fader: _director.Ambience, parent: parent);
    }

    /// <summary>Asks for a short sound at the new effects volume; a dragged slider plays a few, not hundreds.
    /// </summary>
    internal void PlaySample()
    {
        _sample = true;
    }

    /// <summary>Ends the sounds of the run; the music goes on into the menu.</summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        _voices.Stop();
        _sounds.Clear();
        _scene = null;
        _heard = false;
        _terrain = SoundTerrain.Soil;
    }

    internal SoundObservation Observe()
    {
        _gateway.RequireThread();
        return new SoundObservation
        {
            Played = [.. _voices.Played],
            Started = _voices.Started,
            Voices = _voices.Playing,
            Piece = _director.Music.Target,
            Music = _music.Read(),
            Ambience = _ambience.Read(),
            LoadMilliseconds = _bank.LoadMilliseconds,
        };
    }

    private const double SampleMilliseconds = 140;
    private const double LongestStep = 0.25;
    private const string BuildingsPath = "content/config/buildings.json";

    private readonly MainThreadGateway _gateway;
    private readonly SoundBank _bank;

    /// <summary>
    /// The time of one stroke of the saw and the time between two sounds of a workshop, by the rules of the present
    /// run.
    /// </summary>
    private readonly RuleCache<(long saw, long workshop)> _times = new(source: RootResources.Rules, build: Times);

    /// <summary>The kinds of ground of the map, for the step of a foot.</summary>
    private GroundMap? _ground;
    private readonly CharacterSounds _sounds;
    private readonly SoundVoicePool _voices;
    private readonly SoundLoopPlayer _music;
    private readonly SoundLoopPlayer _ambience;
    private readonly MusicDirector _director = new();
    private SoundTerrain _terrain = SoundTerrain.Soil;
    private SoundScene? _scene;
    private bool _heard;
    private bool _sample;
    private double _sampledAt;

    private GameSound(MainThreadGateway gateway, SoundBank bank, ulong seed)
    {
        _gateway = gateway;
        _bank = bank;

        _sounds = new CharacterSounds(catalog: bank.Catalog, seed: seed);
        _voices = new SoundVoicePool(gateway: gateway, bank: bank);
        _music = new SoundLoopPlayer(gateway: gateway, bank: bank, bus: SoundBus.Music, loops: bank.Catalog.Music);
        _ambience = new SoundLoopPlayer(gateway: gateway, bank: bank, bus: SoundBus.Ambience,
                loops: bank.Catalog.Ambience);
    }

    private static (long saw, long workshop) Times()
    {
        return RootResources.Rules.Read(path: BuildingsPath)
                is { Length: > 0 and <= SoundCatalogReader.MaximumDocumentBytes } bytes
                ? CampBuildingReader.Presentation(buildings: bytes)
                : throw new InvalidDataException(message: "SOUND_FILE " + BuildingsPath);
    }

    private SoundPlay Sample()
    {
        SoundCue cue = _bank.Catalog.Cues[SoundCues.Sample];
        return new SoundPlay
        {
            Cue = cue.Id,
            Sample = cue.Samples[0],
            Source = "settings",
            Follows = false,
            At = (0, 0),
            Own = true,
            Level = cue.Gain,
            Reach = 1,
            Pitch = 1,
            Skip = 0,
            Rank = SoundRank.Of(cue: cue.Id) + SoundRank.Own,
        };
    }
}
