using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;
using KingdomZombies.Foundation.Sound.Music;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Hears the public worlds of a real session as the scene does it for one player: through the sounds of the camp, of
/// the work, of the campaign and of the characters, and it looks at the cues in the world and at the danger music.
/// </summary>
internal sealed class CampaignEars
{
    internal CampaignEars(string local)
    {
        _local = local;
        CampAudioCatalog catalog = FoundationCampAudio.ParseCatalog(catalog: Packaged(
                path: FoundationCampAudio.CatalogPath));
        _ledger = new CampAudioLedger(routes: catalog.Routes);
        _progress = new CampAudioProgress(routes: catalog.Routes);
        _campaign = new CampaignSounds(routes: catalog.Routes);
        _characters = new CharacterSounds(catalog: SoundCatalogReader.Read(document: Packaged(
                path: SoundCatalogReader.DocumentPath)), seed: 1);
    }

    /// <summary>Gets every play of the camp, the work and the campaign as <c>{time}:{route}</c>.</summary>
    internal List<string> Played { get; } = [];

    /// <summary>Gets every sound of the characters with the time of its frame.</summary>
    internal List<(long At, SoundPlay Play)> Characters { get; } = [];

    /// <summary>Gets every work bar, marker and interruption that showed in the world.</summary>
    internal List<string> Cues { get; } = [];

    /// <summary>Gets the zombies of the last heard frame.</summary>
    internal IEnumerable<EquipmentProjectionSubject> Zombies =>
            _frame?.Actors.Where(predicate: actor => actor.Hostile) ?? [];

    /// <summary>Gets the middle of the view of the last heard frame.</summary>
    internal double Middle { get; private set; }

    /// <summary>Gets whether the last heard frame asks for the danger music.</summary>
    internal bool Danger { get; private set; }

    /// <summary>Hears the newest public world.</summary>
    /// <param name="session">The session to hear.</param>
    /// <param name="middle">The middle of the view; without it the own survivor stands there.</param>
    internal void Hear(FoundationSession session, double? middle = null)
    {
        JsonElement world = CampClockTests.World(session: session);
        const string Run = "run";
        IEnumerable<CampAudioPlay> plays = _ledger.Take(world: world, sessionId: Run)
                .Concat(second: _progress.Take(world: world, sessionId: Run, local: _local,
                        variant: (route, _) => route))
                .Concat(second: _campaign.Take(world: world, sessionId: Run, local: _local));
        Played.AddRange(collection: plays.Select(selector: play => FormattableString.Invariant(
                formattable: $"{play.At}:{play.RouteId}")));
        _frame = FoundationEquipmentProjection.Read(revision: session.Snapshot.Revision, world: world);
        Middle = middle ?? _frame.Actors.Single(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id,
                y: _local)).At.x;
        Cues.AddRange(collection: _cues.Build(copy: _copy, world: world, local: _local,
                worldOffsetX: (Screen / 2) - ((Middle - _frame.Origin) * PixelsPerSubunit), viewportWidth: Screen,
                sessionId: Run, art: _art, names: []).Select(selector: cue => cue.Key));
        _beats.Begin();
        _steps.Advance(frame: _frame, camera: Middle, drawn: _ => false, beats: _beats);
        var scene = new SoundScene
        {
            Frame = _frame,
            Beats = _beats.Take(),
            Local = _local,
            Listener = (Middle, _frame.Ground),
            Terrain = SoundTerrain.Read(world: world),
            Now = _frame.Elapsed,
        };
        _characters.Hear(scene: scene);
        Characters.AddRange(collection: _characters.Plays.Select(selector: play => (_frame.Elapsed, play)));
        Danger = MusicDanger.Of(scene: scene);
    }

    private const double Screen = 1_280;
    private const double PixelsPerSubunit = 0.04;

    private readonly string _local;
    private readonly CampAudioLedger _ledger;
    private readonly CampAudioProgress _progress;
    private readonly CampaignSounds _campaign;
    private readonly CharacterSounds _characters;
    private readonly RigBeats _beats = new();

    /// <summary>Nobody has a figure here, so the far legs make the steps of everybody.</summary>
    private readonly CrowdSteps _steps = new(facts: _ => RigSamples.Facts());
    private readonly FoundationCampCueState _cues = new();
    private readonly CampArtCatalog _art = CampWorldCueTests.Packaged();
    private readonly Foundation.Camp.FoundationCampCopy _copy = CampClockTests.Copy();
    private EquipmentProjectionFrame? _frame;

    private static byte[] Packaged(string path)
    {
        byte[] document = File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game", path3: path));
        document.ShouldNotBeEmpty();
        return document;
    }
}
