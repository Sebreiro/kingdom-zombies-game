using System;
using System.IO;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Fight.Drawing;

/// <summary>
/// Everything that a hit does to the picture: blood, sparks, dust and spots on the ground, the stains of bodies and
/// weapons, the hit pause and the kick of the camera. <see cref="Impact"/> starts all of it. It is only a picture on
/// this machine: it changes no state and sends nothing. Main thread only.
/// </summary>
internal sealed class FightEffects : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Reset();
        _dots.Dispose();
        _stainShader.Dispose();
    }

    /// <summary>Reads the numbers and makes the pictures once.</summary>
    internal FightEffects(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _numbers = FightNumbersReader.Parse(bytes: Read(path: FightNumbersReader.DocumentPath,
                most: FightNumbersReader.MaximumBytes, gateway: gateway));
        _ledger = new FightLedger(numbers: _numbers);
        _dots = FightCanvas.Dots(gateway: gateway);
        _stainShader = StainPaint.Shader(gateway: gateway);
        Stains = new StainMemory(numbers: _numbers.Stains);
        Pause = new HitPause(length: _numbers.HitPause);
        Kick = new CameraKick(numbers: _numbers.Kick);
    }

    /// <summary>
    /// Gets or sets whether blood shows: drops, mist, spots and stains. Sparks, dust and fibres stay without it.
    /// </summary>
    internal bool Blood
    {
        get => _ledger.Blood;
        set => (_ledger.Blood, Stains.On) = (value, value);
    }

    /// <summary>Gets or sets whether a hit holds its actors for a moment and kicks the camera.</summary>
    internal bool Shock
    {
        get => Pause.On;
        set => (Pause.On, Kick.On) = (value, value);
    }

    /// <summary>Gets how stained each body and weapon is.</summary>
    internal StainMemory Stains { get; }

    /// <summary>Gets the drawn time of actors that a hit holds.</summary>
    internal HitPause Pause { get; }

    /// <summary>Gets the offset of the drawn world.</summary>
    internal CameraKick Kick { get; }

    /// <summary>Gets how many pieces of each kind there are.</summary>
    internal (int Drops, int Spots, int Sparks, int Dust) Counts => _ledger.Counts;

    /// <summary>
    /// Starts everything that belongs to one hit. Call it once for each hit, at the latest in the frame in which the
    /// blow touches the body; a time a little ahead waits for its moment.
    /// </summary>
    internal void Impact(FightImpact impact)
    {
        _gateway.RequireThread();
        _ledger.Start(impact: impact);
        FightColour colour = impact.Blood switch
        {
            FightBlood.Person => _numbers.Person,
            FightBlood.Zombie => _numbers.Zombie,
            _ => _numbers.Acid,
        };
        if (impact.Victim is { } victim)
        {
            Stains.Body(actor: victim, damage: impact.Damage, colour: colour, at: impact.At);
        }

        if (impact is { Attacker: { } striker, Weapon: { } weapon })
        {
            Stains.Weapon(actor: striker, item: weapon, damage: impact.Damage, colour: colour, at: impact.At);
        }

        if (impact.Force is not FightForce.Plain)
        {
            foreach (string actor in (ReadOnlySpan<string>)[impact.Victim ?? "", impact.Attacker ?? ""])
            {
                if (actor.Length > 0)
                {
                    Pause.Hold(actor: actor, at: impact.At);
                }
            }
        }

        Kick.Kick(way: impact.Way, strength: Strength(impact: impact), distance: impact.Distance,
                now: CameraKick.Start(now: _now, at: impact.At, elapsed: _elapsed));
    }

    /// <summary>
    /// Draws the pieces at the game time of the drawn state. The other time is the clock of the machine in
    /// milliseconds, on which the kick runs.
    /// </summary>
    internal void Advance(Node2D world, double elapsed, double now)
    {
        _gateway.RequireThread();
        (_now, _elapsed) = (now, elapsed);
        _ledger.Show(elapsed: elapsed);
        Stains.Fade(elapsed: elapsed);
        if (_layer is null)
        {
            if (_ledger.Ground.Count + _ledger.Air.Count == 0)
            {
                return;
            }

            _layer = new Node2D { Name = "FightEffects" };
            world.AddChild(node: _layer);
            _ground = new FightCanvas(parent: _layer, name: "Ground", layer: EffectLedger.StainLayer, dots: _dots,
                    gateway: _gateway);
            _air = new FightCanvas(parent: _layer, name: "Air", layer: AirZ, dots: _dots, gateway: _gateway);
        }

        _ground?.Draw(marks: _ledger.Ground);
        _air?.Draw(marks: _ledger.Air);
    }

    /// <summary>
    /// Lets the kick of a hit move the picture of this frame. It is the last thing of a frame, so that nothing of the
    /// game reads the moved place.
    /// </summary>
    internal void Shake(Node2D? world, double now)
    {
        _gateway.RequireThread();
        (double x, double y) kick = Kick.Offset(now: now);
        if (world is null || kick == (0, 0))
        {
            return;
        }

        Settle();
        _shaken = world;
        RenderingServer.FramePostDraw += Settle;
        FoundationView.Shake(world: world, kick: kick, gateway: _gateway);
    }

    /// <summary>Puts the world back after a picture, and at the start of a frame when there was no picture.</summary>
    internal void Settle()
    {
        _gateway.RequireThread();
        if (_shaken is not { } world)
        {
            return;
        }

        _shaken = null;
        RenderingServer.FramePostDraw -= Settle;
        if (GodotObject.IsInstanceValid(instance: world))
        {
            FoundationView.Settle(world: world, gateway: _gateway);
        }
    }

    /// <summary>Makes a paint for the stains of one body or of one weapon.</summary>
    internal StainPaint Paint(int seed)
    {
        _gateway.RequireThread();
        return new StainPaint(shader: _stainShader, seed: seed, opacity: _numbers.Stains.Opacity, gateway: _gateway);
    }

    /// <summary>Forgets every hit and removes the layer, because the world goes too.</summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        Settle();
        _ledger.Clear();
        Stains.Clear();
        Pause.Clear();
        Kick.Clear();
        _layer?.GetParent()?.RemoveChild(node: _layer);
        _layer?.QueueFree();
        (_layer, _ground, _air, _elapsed) = (null, null, null, null);
    }

    /// <summary>Reads a packaged table.</summary>
    internal static byte[] Read(string path, int most, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + path, flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length == 0 || length > (ulong)most)
        {
            throw new InvalidDataException(message: "PRESENTATION_BLOOD_SIZE " + path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        return (ulong)bytes.Length == length && file.GetError() is Error.Ok or Error.FileEof ? bytes
                : throw new InvalidDataException(message: "PRESENTATION_BLOOD_READ " + path);
    }

    /// <summary>In front of all characters, and just behind the splashes of acid and the arrows in flight.</summary>
    private const int AirZ = 44;

    private readonly MainThreadGateway _gateway;
    private readonly FightNumbers _numbers;
    private readonly FightLedger _ledger;
    private readonly ImageTexture _dots;
    private readonly Shader _stainShader;
    private Node2D? _shaken;
    private Node2D? _layer;
    private FightCanvas? _ground;
    private FightCanvas? _air;
    private double _now;
    private double? _elapsed;

    /// <summary>Gets how strong the kick of a hit is. A blow that takes no health and moves nobody has none.</summary>
    private static double Strength(FightImpact impact)
    {
        return impact.Force switch
        {
            FightForce.Kill => 1,
            FightForce.Down => 0.9,
            FightForce.Stagger => 0.65,
            _ => Math.Clamp(value: impact.Damage / 60, min: 0, max: 0.5),
        };
    }

}
