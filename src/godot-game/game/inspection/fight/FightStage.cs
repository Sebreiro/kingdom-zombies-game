using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Foundation.Sound.Players;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Fight;

/// <summary>
/// The place of the fight page where a playing is seen and heard. The figures, the effects of hits and the sounds are
/// the ones of the game: they get the public world of each moment and know nothing of the hub. The music and the
/// outdoor sounds stay silent.
/// </summary>
internal sealed class FightStage : IDisposable
{
    /// <summary>Lets everything of the game go and gives the music and the outdoor sounds back.</summary>
    public void Dispose()
    {
        _gateway.RequireThread();
        _sound?.Dispose();
        _sound = null;
        _appearance?.Dispose();
        _appearance = null;
        _effects?.Dispose();
        _effects = null;
        foreach ((SoundBus bus, bool muted) in _muted)
        {
            AudioServer.SetBusMute(busIdx: Index(bus: bus), enable: muted);
        }

        _muted.Clear();
    }

    /// <summary>The most figures of a situation. The game may build only one of them in a call.</summary>
    internal const int Figures = 2;

    internal FightStage(Node2D root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        var frame = new Control
        {
            Name = "Stage",
            Position = new Vector2(x: FightPanel.Frame, y: FightPanel.Top),
            Size = new Vector2(x: StageWidth, y: FightPanel.Bottom - FightPanel.Frame - FightPanel.Top),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(node: frame);
        frame.AddChild(node: new ColorRect
        {
            Name = "Ground",
            Color = new Color(r: 0.23f, g: 0.2f, b: 0.16f),
            Position = new Vector2(x: 0, y: GroundLine),
            Size = new Vector2(x: frame.Size.X, y: frame.Size.Y - GroundLine),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        _world = new Node2D { Name = "World", Scale = new Vector2(x: Zoom, y: Zoom) };
        frame.AddChild(node: _world);
        _voices = new Control { Name = "Voices", MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(node: _voices);
    }

    /// <summary>Gets the names of the sounds that the page played last, for the metadata.</summary>
    internal string Heard => string.Join(separator: ",", values: _sound?.Observe().Played ?? []);

    /// <summary>
    /// Silences the music and the outdoor sounds, and loads the figures, the effects and the sounds of the game. When
    /// it fails, the caller disposes the stage, which gives the sounds back.
    /// </summary>
    internal void Open()
    {
        _gateway.RequireThread();
        SoundBuses.Create(gateway: _gateway);
        foreach (SoundBus bus in _silent)
        {
            int index = Index(bus: bus);
            _muted.Add(key: bus, value: AudioServer.IsBusMute(busIdx: index));
            AudioServer.SetBusMute(busIdx: index, enable: true);
        }

        _effects = new FightEffects(gateway: _gateway);
        _appearance = new FoundationAppearance(world: _world, gateway: _gateway, fight: _effects);
        _sound = GameSound.Load(gateway: _gateway);
        _sound.FallClip = _appearance.FallClip;
    }

    /// <summary>
    /// Shows the world of a playing at a time of the run. The place where a pushed body lies stays in the picture.
    /// </summary>
    internal void Show(FightRun run, double elapsed)
    {
        _gateway.RequireThread();
        if (_appearance is not { } appearance || _effects is not { } effects || _sound is not { } sound)
        {
            return;
        }

        effects.Settle();
        int side = run.Situation.Striker is null ? 0 : Math.Sign(value: run.Situation.Target.X);
        _world.Position = new Vector2(x: (StageWidth / 2f) - (side * Shift),
                y: GroundLine - (WorldCamera.GroundWorldPixels * Zoom));
        JsonElement world = FightWire.World(run: run, elapsed: (long)elapsed);
        _revision++;
        appearance.Project(readback: new FoundationRunReadback(roster: Roster(revision: _revision), world: world,
                views: [], feedback: null), local: null, aim: null);
        if (appearance.Drawn is not { } drawn)
        {
            return;
        }

        double now = Time.GetTicksMsec();
        effects.Advance(world: _world, elapsed: drawn.Elapsed, now: now);
        effects.Shake(world: _world, now: now);
        sound.Hear(frame: drawn, beats: appearance.Beats.Take(), world: world, local: null, camera: 0);
    }

    /// <summary>Plays the sounds that the last moment asked for. Call it in every frame.</summary>
    internal void Listen(double delta)
    {
        _gateway.RequireThread();
        _sound?.Advance(parent: _voices, delta: delta, taken: 0);
    }

    /// <summary>Forgets the hits and the sounds of the playing before.</summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        _effects?.Reset();
        _sound?.Reset();
    }

    /// <summary>How much the world is enlarged. A brute with its arm up still ends below the status line.</summary>
    private const float Zoom = 4;

    /// <summary>The width between the frame and the column.</summary>
    private const int StageWidth = FightPanel.Left - 4 - FightPanel.Frame;

    /// <summary>The ground line in the stage.</summary>
    private const int GroundLine = 232;

    /// <summary>How far the stage moves against the target, which gives room for its push and its fall.</summary>
    private const int Shift = 60;

    private static readonly SoundBus[] _silent = [SoundBus.Music, SoundBus.Ambience];

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _world;
    private readonly Control _voices;
    private readonly Dictionary<SoundBus, bool> _muted = [];
    private FightEffects? _effects;
    private FoundationAppearance? _appearance;
    private GameSound? _sound;
    private long _revision;

    private int Index(SoundBus bus)
    {
        _gateway.RequireThread();
        using StringName name = SoundBuses.Name(bus: bus);
        return AudioServer.GetBusIndex(busName: name);
    }

    private static FoundationSnapshot Roster(long revision)
    {
        return new FoundationSnapshot(sessionId: "hub", revision: revision, participants:
        [
            new FoundationParticipantState(bindingId: "local", label: "P1", slot: 1, ready: true,
                    actor: new FoundationActorState(sessionId: "hub", playerId: "player-1", actorId: "survivor-01",
                            positionSubunits: 0, facing: 1, elapsedMilliseconds: 0)),
        ]);
    }
}
