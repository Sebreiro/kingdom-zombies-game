using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that no critical warning needs a sound: a hit, the coming night and a lost player show on the screen, and the
/// clock and the alarm stay in front of the run menu. A destroyed portal is no warning at all.
/// </summary>
[Trait("Tier", "1")]
public sealed class WarningTests
{
    /// <summary>
    /// E-53: each warning shows. The test reads the same values as the parts of the HUD that draw them. These parts
    /// take no sound setting at all, so the volume 0 and the muted sound that the test sets cannot change its result.
    /// They stand here to show the case, and nobody has looked at a window with them.
    /// </summary>
    [Theory]
    [InlineData("damage")]
    [InlineData("night")]
    [InlineData("lost player")]
    public void Phase09_E053_MasterVolumeZero_ShowsEachWarning(string warning)
    {
        foreach (bool muted in new[] { false, true })
        {
            Silence(muted: muted);
            switch (warning)
            {
                case "damage":
                    ShowsHit();
                    break;
                case "night":
                    ShowsNight();
                    break;
                default:
                    ShowsLostPlayer();
                    break;
            }
        }
    }

    /// <summary>
    /// The clock and the sign of the alarm lie in front of the run menu, also while a full screen is open below it.
    /// Without the menu they keep the height of the HUD around them.
    /// </summary>
    [Fact]
    public void Plate_MenuOpen_LiesAboveIt()
    {
        HudLayers.Plate(covered: false, menu: false).ShouldBe(expected: 15);
        HudLayers.Plate(covered: true, menu: false).ShouldBe(expected: 51);
        HudLayers.Plate(covered: false, menu: true).ShouldBe(expected: 58);
        HudLayers.Plate(covered: true, menu: true).ShouldBe(expected: 58);
        int menu = Layer(file: "menu/RunMenuPanel.cs", marks: "const int LayerZ = ");
        HudLayers.Plate(covered: false, menu: true).ShouldBeGreaterThan(expected: menu);
        Layer(file: "hud/HudRunScene.cs", marks: ["Name = \"DamageTint\"", "ZIndex = "]).ShouldBe(
                expected: HudLayers.AboveMenu);
        Layer(file: "notices/NoticePanel.cs", marks: "const int Layer = ").ShouldBe(
                expected: HudLayers.AboveMenu);
    }

    /// <summary>
    /// A portal that falls gives no notice and changes nothing about the clock. A later kind of notice for a portal
    /// fails this test (U-03).
    /// </summary>
    [Fact]
    public void DestroyedPortal_GivesNoMessage()
    {
        Enum.GetNames<NoticeKind>().ShouldBe(expected: ["Lost", "HostSilent", "WorldStopped", "SaveFailed",
            "Saving", "Saved", "Joined", "Left"]);
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 0);
        HudStateClockView before = Clock(session: session);
        CampVictoryTests.Destroy(session: session);
        CampSeamTests.Root(session: session).Camp.Territory.Portals.Count(predicate: portal => !portal.Active)
                .ShouldBe(expected: 1);
        HudStateClockView after = Clock(session: session);
        (after.Text, after.Warning).ShouldBe(expected: (before.Text, false));
    }

    /// <summary>Turns the sound off as a player does, and proves that nothing can be heard.</summary>
    private static void Silence(bool muted)
    {
        var defaults = SoundVolumes.ReadDefaults(preferences: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game", path3: SoundVolumes.DefaultsPath)));
        SoundVolumes? applied = null;
        var settings = new SoundSettings(defaults: defaults, apply: volumes => applied = volumes);
        settings.Change(volumes: defaults.With(bus: SoundBus.Master, percent: 0) with { Muted = muted }, now: 0);
        SoundVolumes heard = applied.ShouldNotBeNull();
        heard.Muted.ShouldBe(expected: muted);
        SoundGain.Decibels(amplitude: SoundGain.Amplitude(percent: heard.Percent(bus: SoundBus.Master)))
                .ShouldBe(expected: SoundGain.Silent);
    }

    /// <summary>A real blow lights the edges of the screen for 250 ms. The same state again does not.</summary>
    private static void ShowsHit()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "attacker", x: -7350);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: "attacker");
        FoundationHudState before = FightSight.Hud(session: session);
        session.AttackUncontrolled(survivorId: "attacker", sequence: 1).Hits.Single().Lethal.ShouldBeFalse();
        FoundationHudState hit = FightSight.Hud(session: session);
        var flash = new HudDamageFlash();
        flash.Observe(previous: null, next: before, now: 900);
        flash.Strength(now: 900).ShouldBe(expected: 0);
        flash.Observe(previous: before, next: hit, now: 1000);
        flash.Observe(previous: hit, next: hit, now: 1125);
        flash.Strength(now: 1000).ShouldBe(expected: 1);
        flash.Strength(now: 1125).ShouldBe(expected: 0.5f);
        flash.Strength(now: 1249).ShouldBeGreaterThan(expected: 0);
        flash.Strength(now: 1250).ShouldBe(expected: 0);
    }

    /// <summary>The clock warns from 30 s before the night on, and not a millisecond earlier.</summary>
    private static void ShowsNight()
    {
        HudStateClockView close = Clock(elapsed: 570_000);
        (close.Warning, close.Text).ShouldBe(expected: (true, "Day 3 · Night is close · Stage 1"));
        HudStateClockView early = Clock(elapsed: 569_999);
        (early.Warning, early.Text).ShouldBe(expected: (false, "Day 3 · Daylight · Stage 1"));
    }

    /// <summary>A lost player shows in play, over a full screen and over the map.</summary>
    private static void ShowsLostPlayer()
    {
        foreach ((NoticeFrame frame, NoticePlace place) in new[]
        {
            (new NoticeFrame { View = (1280, 720) }, NoticePlace.Stack),
            (new NoticeFrame { View = (1280, 720), Covered = true }, NoticePlace.LowerBand),
            (new NoticeFrame { View = (1280, 720), Map = true }, NoticePlace.Map),
        })
        {
            frame.Place.ShouldBe(expected: place);
            var ledger = new NoticeLedger(measure: text => text.Length * 8);
            string told = Fixture.English.Format(id: "notice.lost", arguments: CampCopyArgument.Label(name: "name",
                    value: "Ann"));
            ledger.Add(kind: NoticeKind.Lost, text: told, now: 0, brief: "Ann");
            NoticeRow row = ledger.Show(place: frame.Place, width: frame.Area.Width, now: 0).ShouldHaveSingleItem();
            (row.Kind, row.Text).ShouldBe(expected: (NoticeKind.Lost, told));
        }
    }

    /// <summary>Reads the clock of the third day, whose night begins at 600 s.</summary>
    private static HudStateClockView Clock(long elapsed)
    {
        using var world = JsonDocument.Parse(json: "{\"Elapsed\":" + elapsed.ToString(
                provider: CultureInfo.InvariantCulture) + ",\"Clock\":{\"Day\":3,\"Night\":false,\"PhaseStartedAt\":0,"
                + "\"PhaseEndsAt\":600000,\"Stage\":1}}");
        return FoundationHudState.ReadClock(world: world.RootElement, copy: Fixture.English).ShouldNotBeNull();
    }

    private static HudStateClockView Clock(FoundationSession session)
    {
        return FoundationHudState.ReadClock(world: session.ReadRunPublic().ShouldNotBeNull().world,
                copy: Fixture.English).ShouldNotBeNull();
    }

    /// <summary>
    /// Reads the height of a part that belongs to the engine from its source: the number behind these marks, which
    /// follow each other.
    /// </summary>
    private static int Layer(string file, params string[] marks)
    {
        string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation", path3: file));
        foreach (string mark in marks)
        {
            int at = source.IndexOf(value: mark, comparisonType: StringComparison.Ordinal);
            at.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: file + ": " + mark);
            source = source[(at + mark.Length)..];
        }

        return int.Parse(s: string.Concat(values: source.TakeWhile(predicate: char.IsAsciiDigit)),
                provider: CultureInfo.InvariantCulture);
    }
}
