using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using Shouldly;
using Xunit;
using CampAudio = KingdomZombies.Foundation.Camp.Audio.FoundationCampAudio;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the sounds of the campaign and the silence of everything that must not be announced, and what the frame
/// record, the audit file and the log rule give to the scenario drivers.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignSoundTests
{
    /// <summary>Each cue has its route under its own category with one packed sample whose PCM is the right one.
    /// </summary>
    [Fact]
    public void Routes_PackagedCatalog_ResolveEveryCampaignCue()
    {
        CampAudioCatalog catalog = Catalog();
        ImmutableArray<CampAudioPack> packs = [.. CampAudio.PackPaths.Select(selector: path =>
                CampAudio.ParsePack(pack: Packaged(path: path)))];
        CampaignSounds.Cues.Select(selector: cue => (cue.Key, cue.Category, cue.RouteId)).ShouldBe(expected:
        [
            ("portal-destroyed", "AU-22", "portal.destroy.permanent-destruction"),
            ("victory", "AU-23", "outcome.victory"), ("defeat", "AU-23", "outcome.defeat"),
        ]);
        foreach (CampAudioCue cue in CampaignSounds.Cues)
        {
            CampAudioRoute route = catalog.Routes[cue.RouteId];
            (route.Category, route.CooldownMilliseconds, route.MaximumUnits).ShouldBe(
                    expected: (cue.Category, 100L, 40), customMessage: cue.Key);
            string variant = route.Variants.ShouldHaveSingleItem();
            CampAudioSample sample = packs.SelectMany(selector: pack => pack.Samples).Where(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: variant)).ShouldHaveSingleItem();
            using FileStream bank = File.OpenRead(path: InGame(path: sample.BankPath));
            byte[] pcm = new byte[sample.Length];
            _ = bank.Seek(offset: sample.Offset, origin: SeekOrigin.Begin);
            bank.ReadExactly(buffer: pcm);
            CampAudio.VerifyPcm(pcm: pcm, sample: sample);
        }
    }

    /// <summary>
    /// A portal that falls 40 u from the own survivor is heard once. It stays silent one subunit further, without a
    /// living survivor, when the news is 2 s old, and also when somebody comes near afterwards.
    /// </summary>
    [Fact]
    public void Destruction_Near_PlaysOnce()
    {
        CampaignSounds near = Primed();
        CampAudioPlay play = Take(sounds: near, elapsed: 10_100, at: 60_000, destroyed: 10_050).ShouldHaveSingleItem();
        (play.EventId, play.Kind, play.At, play.CueKey, play.RouteId, play.SampleId, play.Priority).ShouldBe(expected:
                (10_050L, "Campaign", 10_050L, "portal-destroyed", "portal.destroy.permanent-destruction",
                        "interface.r4364.full", 100));
        foreach (long later in new long[] { 10_100, 10_200, 20_100 })
        {
            Take(sounds: near, elapsed: later, at: 60_000, destroyed: 10_050).ShouldBeEmpty();
        }

        CampaignSounds far = Primed();
        Take(sounds: far, elapsed: 10_100, at: 59_999, destroyed: 10_050).ShouldBeEmpty();
        Take(sounds: far, elapsed: 10_200, at: 60_000, destroyed: 10_050).ShouldBeEmpty();
        Take(sounds: Primed(), elapsed: 10_100, at: 60_000, destroyed: 10_050, local: null).ShouldBeEmpty();
        Take(sounds: Primed(), elapsed: 12_049, at: 60_000, destroyed: 10_050).ShouldHaveSingleItem();
        Take(sounds: Primed(), elapsed: 12_050, at: 60_000, destroyed: 10_050).ShouldBeEmpty();
    }

    /// <summary>Two portals that fall within the cooldown of 100 ms are one sound.</summary>
    [Theory]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    public void Destruction_OfTwoPortals_KeepsTheCooldown(int apart, int plays)
    {
        CampaignSounds sounds = Primed();
        JsonElement world = World(elapsed: 10_500, at: 60_000, outcome: null, portals:
                [(100_000, 10_000), (100_000, 10_000 + apart)]);
        sounds.Take(world: world, sessionId: "run", local: Me).Length.ShouldBe(expected: plays);
    }

    /// <summary>
    /// What happened before the first world of a session is history, also when it is only 500 ms old. Another session
    /// starts again, and so does the player of sounds after a reset.
    /// </summary>
    [Fact]
    public void FirstWorld_PlaysNothing()
    {
        var sounds = new CampaignSounds(routes: Catalog().Routes);
        foreach (long elapsed in new long[] { 10_500, 10_600, 12_000 })
        {
            sounds.Take(world: World(elapsed: elapsed, at: 60_000, outcome: Ends(victory: 10_000),
                    portals: (100_000, 10_000)), sessionId: "run", local: Me).ShouldBeEmpty();
        }

        Take(sounds: sounds, elapsed: 12_100, at: 60_000, destroyed: 12_050).ShouldHaveSingleItem();
        sounds.Take(world: World(elapsed: 12_100, at: 60_000, outcome: null, portals: (100_000, 12_050)),
                sessionId: "other", local: Me).ShouldBeEmpty();
        sounds.Reset();
        Take(sounds: sounds, elapsed: 12_200, at: 60_000, destroyed: 12_150).ShouldBeEmpty();
    }

    /// <summary>
    /// The victory and the defeat are heard once each, everywhere and also by a spectator, also when the defeat comes
    /// five minutes after the victory. A closed card, a repeated world and a guest that joins play nothing.
    /// </summary>
    [Theory]
    [InlineData(Me)]
    [InlineData(null)]
    public void Outcome_EachEnd_PlaysOnce(string? local)
    {
        CampaignSounds sounds = Primed();
        Hear(sounds: sounds, elapsed: 10_100, outcome: Ends(victory: 10_050), local: local).ShouldBe(
                expected: ["10050:Campaign:outcome.victory"]);
        Hear(sounds: sounds, elapsed: 10_100, outcome: Ends(victory: 10_050), local: local).ShouldBeEmpty();
        Hear(sounds: sounds, elapsed: 10_300, outcome: Ends(victory: 10_050, dismissed: true), local: local)
                .ShouldBeEmpty();
        var joined = new CampaignSounds(routes: Catalog().Routes);
        Hear(sounds: joined, elapsed: 10_400, outcome: Ends(victory: 10_050), local: local).ShouldBeEmpty();
        foreach (CampaignSounds hearer in new[] { sounds, joined })
        {
            Hear(sounds: hearer, elapsed: 310_100, outcome: Ends(victory: 10_050, defeat: 310_050, dismissed: true),
                    local: local).ShouldBe(expected: ["310050:Campaign:outcome.defeat"]);
            Hear(sounds: hearer, elapsed: 310_200, outcome: Ends(victory: 10_050, defeat: 310_050, dismissed: true),
                    local: local).ShouldBeEmpty();
        }

        Hear(sounds: Primed(), elapsed: 12_050, outcome: Ends(victory: 10_050), local: local).ShouldBeEmpty();
        Hear(sounds: Primed(), elapsed: 12_050, outcome: Ends(defeat: 10_050), local: local).ShouldBeEmpty();
    }

    /// <summary>
    /// A sound belongs to its picture: a victory whose card was closed before anybody saw it is silent, and of a
    /// victory and a defeat in one moment only the defeat shows and is heard.
    /// </summary>
    [Fact]
    public void Victory_WithoutItsCard_IsSilent()
    {
        Hear(sounds: Primed(), elapsed: 10_100, outcome: Ends(victory: 10_050, dismissed: true)).ShouldBeEmpty();
        Hear(sounds: Primed(), elapsed: 10_100, outcome: Ends(victory: 10_050, defeat: 10_050)).ShouldBe(
                expected: ["10050:Campaign:outcome.defeat"]);
    }

    private const string Me = "survivor-01";

    /// <summary>Gives the sounds of a session whose first world, without an event, has been heard.</summary>
    private static CampaignSounds Primed()
    {
        var sounds = new CampaignSounds(routes: Catalog().Routes);
        sounds.Take(world: World(elapsed: 10_000, at: 60_000, outcome: null, portals: (100_000, null)),
                sessionId: "run", local: Me).ShouldBeEmpty();
        return sounds;
    }

    /// <summary>Hears a world with one portal at 100 u.</summary>
    private static ImmutableArray<CampAudioPlay> Take(CampaignSounds sounds, long elapsed, double at, long destroyed,
            string? local = Me)
    {
        return sounds.Take(world: World(elapsed: elapsed, at: at, outcome: null, portals: (100_000, destroyed)),
                sessionId: "run", local: local);
    }

    /// <summary>Hears a world with an end of the run, and gives the plays as the frame record writes them.</summary>
    private static string[] Hear(CampaignSounds sounds, long elapsed, object? outcome, string? local = Me)
    {
        return [.. sounds.Take(world: World(elapsed: elapsed, at: 60_000, outcome: outcome), sessionId: "run",
                local: local).Select(selector: play => FormattableString.Invariant(
                        formattable: $"{play.EventId}:{play.Kind}:{play.RouteId}"))];
    }

    private static JsonElement World(long elapsed, double at, object? outcome,
            params (double x, long? destroyed)[] portals)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
            Actors = new[] { new { Id = "survivor-02", X = 100_000.0 }, new { Id = Me, X = at } },
            Portals = portals.Select(selector: (portal, index) => new
            {
                Id = FormattableString.Invariant(formattable: $"right.portal.{index + 1}"),
                X = portal.x,
                DestroyedAt = portal.destroyed,
            }),
            Outcome = outcome,
        });
    }

    private static object Ends(long? victory = null, long? defeat = null, bool dismissed = false)
    {
        return new { VictoryAt = victory, Dismissed = dismissed, DefeatAt = defeat };
    }

    private static CampAudioCatalog Catalog()
    {
        return CampAudio.ParseCatalog(catalog: Packaged(path: CampAudio.CatalogPath));
    }

    private static string InGame(string path)
    {
        return Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game", path3: path);
    }

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: InGame(path: path));
    }
}
