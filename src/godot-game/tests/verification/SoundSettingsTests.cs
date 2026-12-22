using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the volumes of this computer: the shipped defaults, the percentage-to-loudness curve, the local file that
/// never stops the game, and when a change is applied and saved.
/// </summary>
[Trait("Tier", "1")]
public sealed class SoundSettingsTests
{
    /// <summary>The packaged preferences ship 80/80/60/50 like the sound catalog; a broken file throws.</summary>
    [Fact]
    public void SoundDefaults_PackagedPreferences_MatchTheCatalog()
    {
        _shipped.ShouldBe(expected: new SoundVolumes(master: 80, effects: 80, ambience: 60, music: 50));
        using var catalog = JsonDocument.Parse(utf8Json: Packaged(path: "content/audio/events.json"));
        JsonElement mix = catalog.RootElement.GetProperty(propertyName: "defaults");
        mix.GetProperty(propertyName: "masterPercent").GetInt32().ShouldBe(expected: _shipped.Master);
        mix.GetProperty(propertyName: "effectsPercent").GetInt32().ShouldBe(expected: _shipped.Effects);
        mix.GetProperty(propertyName: "ambiencePercent").GetInt32().ShouldBe(expected: _shipped.Ambience);
        foreach (string broken in new[] { "{", "[]", "{}", """{"audio":{"masterPercent":80}}""",
            """{"audio":{"masterPercent":81,"effectsPercent":80,"ambiencePercent":60,"musicPercent":50}}""",
            """{"audio":{"masterPercent":"80","effectsPercent":80,"ambiencePercent":60,"musicPercent":50}}""" })
        {
            Should.Throw<InvalidDataException>(actual: () => SoundVolumes.ReadDefaults(
                    preferences: System.Text.Encoding.UTF8.GetBytes(s: broken))).Message.ShouldContain(
                            expected: SoundVolumes.DefaultsPath);
        }
    }

    /// <summary>Loudness rises with every step, from silence at 0 % to the unchanged sound at 100 %.</summary>
    [Fact]
    public void SoundGain_EveryStep_RisesFromSilenceToUnity()
    {
        double[] levels = [.. Enumerable.Range(start: 0, count: 21).Select(selector: step => SoundGain.Decibels(
                amplitude: SoundGain.Amplitude(percent: step * SoundVolumes.Step)))];
        levels[0].ShouldBe(expected: SoundGain.Silent);
        levels[^1].ShouldBe(expected: 0);
        levels.Zip(second: levels.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.Second > pair.First);
        SoundGain.Amplitude(percent: 80).ShouldBe(expected: 0.8);
        SoundGain.Amplitude(percent: 50).ShouldBe(expected: 0.5);
        SoundGain.Amplitude(percent: 45).ShouldBe(expected: 0.405, tolerance: 1e-9);
        SoundGain.Amplitude(percent: 10).ShouldBe(expected: 0.02, tolerance: 1e-9);
        SoundGain.Amplitude(percent: -5).ShouldBe(expected: 0);
        SoundGain.Amplitude(percent: 500).ShouldBe(expected: 1);
    }

    /// <summary>Each bus changes alone in whole steps from 0 to 100; muting keeps the percentages.</summary>
    [Fact]
    public void SoundVolumes_Changes_StayValidAndIndependent()
    {
        foreach (SoundBus bus in Enum.GetValues<SoundBus>())
        {
            SoundVolumes changed = _shipped.With(bus: bus, percent: 33);
            changed.Percent(bus: bus).ShouldBe(expected: 35);
            Enum.GetValues<SoundBus>().Where(predicate: other => other != bus).ShouldAllBe(elementPredicate: other =>
                    changed.Percent(bus: other) == _shipped.Percent(bus: other));
            _shipped.With(bus: bus, percent: 105).Percent(bus: bus).ShouldBe(expected: 100);
            _shipped.With(bus: bus, percent: -5).Percent(bus: bus).ShouldBe(expected: 0);
        }

        (_shipped with { Muted = true }).Percent(bus: SoundBus.Master).ShouldBe(expected: 80);
        _ = Should.Throw<ArgumentOutOfRangeException>(actual: () => new SoundVolumes(master: 101, effects: 80,
                ambience: 60, music: 50));
        _ = Should.Throw<ArgumentOutOfRangeException>(actual: () => new SoundVolumes(master: 82, effects: 80,
                ambience: 60, music: 50));
    }

    /// <summary>The saved file has its own version and holds only the sound values, and reads back equal.</summary>
    [Fact]
    public void SoundPreferences_SavedFile_ReadsBackEqual()
    {
        string directory = Folder();
        var file = new SoundPreferenceFile(directory: directory);
        file.Read(defaults: _shipped).ShouldBe(expected: _shipped);
        var chosen = new SoundVolumes(master: 100, effects: 0, ambience: 5, music: 95, muted: true);
        file.Write(volumes: chosen).ShouldBeTrue();
        file.Write(volumes: chosen).ShouldBeTrue();
        File.ReadAllText(path: Path.Combine(path1: directory, path2: "preferences.json")).ShouldBe(expected:
                """{"schema":1,"sound":{"masterPercent":100,"effectsPercent":0,"ambiencePercent":5"""
                        + ""","musicPercent":95,"muted":true}}""");
        new SoundPreferenceFile(directory: directory).Read(defaults: _shipped).ShouldBe(expected: chosen);
        Directory.GetFiles(path: directory).Length.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A corrupt, empty, oversized or newer file gives the defaults, and one bad value gives only its own default.
    /// </summary>
    [Fact]
    public void SoundPreferences_DamagedFile_FallsBackToDefaults()
    {
        string directory = Folder();
        string path = Path.Combine(path1: directory, path2: "preferences.json");
        var file = new SoundPreferenceFile(directory: directory);
        foreach (string damaged in new[] { "", "{", "null", "[]", "7", "{}", """{"schema":1}""",
            """{"schema":1,"sound":[]}""", """{"schema":"1","sound":{"masterPercent":10}}""",
            """{"schema":1.5,"sound":{"masterPercent":10}}""", """{"schema":2,"sound":{"masterPercent":10}}""",
            """{"schema":1,"sound":{}}""", new(c: ' ', count: SoundPreferenceFile.MaximumBytes + 1) })
        {
            File.WriteAllText(path: path, contents: damaged);
            file.Read(defaults: _shipped).ShouldBe(expected: _shipped, customMessage: damaged[..Math.Min(
                    val1: damaged.Length, val2: 40)]);
        }

        File.WriteAllText(path: path, contents: """
                {"schema":1,"extra":true,"sound":{"masterPercent":101,"effectsPercent":"5","ambiencePercent":-1,
                "musicPercent":32,"muted":"yes"}}
                """);
        file.Read(defaults: _shipped).ShouldBe(expected: _shipped.With(bus: SoundBus.Music, percent: 30));
        File.WriteAllText(path: path, contents: """{"schema":1,"sound":{"masterPercent":1e99,"muted":true}}""");
        file.Read(defaults: _shipped).ShouldBe(expected: _shipped with { Muted = true });
    }

    /// <summary>
    /// The file of a newer game is not touched by reading or by a save without a change; a change keeps a copy of it,
    /// also of its next version, and an own file is never copied.
    /// </summary>
    [Fact]
    public void SoundPreferences_NewerFile_IsKeptBeforeAChange()
    {
        string directory = Folder();
        string path = Path.Combine(path1: directory, path2: "preferences.json");
        string copy = Path.Combine(path1: directory, path2: "preferences.schema-2.json");
        var file = new SoundPreferenceFile(directory: directory);
        SoundVolumes quiet = _shipped.With(bus: SoundBus.Master, percent: 10);
        foreach (string newer in new[] { """{"schema":2,"sound":[1]}""", """{"schema":2,"sound":[2]}""" })
        {
            File.WriteAllText(path: path, contents: newer);
            var settings = new SoundSettings(defaults: _shipped, apply: _ => { });
            settings.Restore(file: file);
            settings.Save();
            File.ReadAllText(path: path).ShouldBe(expected: newer);
            settings.Change(volumes: quiet, now: 0);
            settings.Save();
            settings.SaveFailed.ShouldBeFalse();
            file.Read(defaults: _shipped).ShouldBe(expected: quiet);
            File.ReadAllText(path: copy).ShouldBe(expected: newer);
        }

        file.Write(volumes: _shipped).ShouldBeTrue();
        File.ReadAllText(path: copy).ShouldBe(expected: """{"schema":2,"sound":[2]}""");
        Directory.GetFiles(path: directory).Length.ShouldBe(expected: 2);
        File.WriteAllText(path: path, contents: """{"schema":3}""");
        _ = Directory.CreateDirectory(path: Path.Combine(path1: directory, path2: "preferences.schema-3.json"));
        file.Write(volumes: quiet).ShouldBeFalse();
        File.ReadAllText(path: path).ShouldBe(expected: """{"schema":3}""");
    }

    /// <summary>A refused save reports it, keeps the previous file whole and leaves no temporary file.</summary>
    [Fact]
    public void SoundPreferences_RefusedSave_KeepsThePreviousFile()
    {
        string directory = Folder();
        new SoundPreferenceFile(directory: directory).Write(volumes: _shipped).ShouldBeTrue();
        var refused = new SoundPreferenceFile(directory: directory, publish: (_, _) =>
                throw new UnauthorizedAccessException(message: "Injected"));
        SoundVolumes louder = _shipped.With(bus: SoundBus.Master, percent: 100);
        refused.Write(volumes: louder).ShouldBeFalse();
        refused.Read(defaults: louder).ShouldBe(expected: _shipped);
        Directory.GetFiles(path: directory).Length.ShouldBe(expected: 1);
        var settings = new SoundSettings(defaults: _shipped, apply: _ => { });
        settings.Restore(file: refused);
        settings.Change(volumes: louder, now: 0);
        settings.Save();
        settings.SaveFailed.ShouldBeTrue();
        settings.Current.ShouldBe(expected: louder);
        settings.Restore(file: new SoundPreferenceFile(directory: directory));
        settings.SaveFailed.ShouldBeFalse();
        settings.Current.ShouldBe(expected: _shipped);
    }

    /// <summary>A change is applied at once and saved once settled; only effects changes raise the sample.</summary>
    [Fact]
    public void SoundSettings_Changes_ApplyAtOnceAndSaveWhenSettled()
    {
        string directory = Folder();
        var file = new SoundPreferenceFile(directory: directory);
        List<SoundVolumes> applied = [];
        int samples = 0;
        var settings = new SoundSettings(defaults: _shipped, apply: applied.Add) { EffectsChanged = () => samples++ };
        settings.Restore(file: file);
        applied.ShouldBe(expected: [_shipped, _shipped]);
        SoundVolumes quiet = _shipped.With(bus: SoundBus.Effects, percent: 75);
        settings.Change(volumes: quiet, now: 1000);
        settings.Change(volumes: quiet, now: 1400);
        applied[^1].ShouldBe(expected: quiet);
        applied.Count.ShouldBe(expected: 3);
        samples.ShouldBe(expected: 1);
        settings.Tick(now: 1499);
        file.Read(defaults: _shipped).ShouldBe(expected: _shipped);
        settings.Tick(now: 1500);
        file.Read(defaults: _shipped).ShouldBe(expected: quiet);
        settings.Change(volumes: quiet with { Muted = true }, now: 2000);
        settings.Change(volumes: (quiet with { Muted = true }).With(bus: SoundBus.Music, percent: 0), now: 2100);
        samples.ShouldBe(expected: 1);
        settings.Save();
        file.Read(defaults: _shipped).ShouldBe(expected: settings.Current);
    }

    private static readonly SoundVolumes _shipped = SoundVolumes.ReadDefaults(preferences: Packaged(
            path: SoundVolumes.DefaultsPath));

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }

    private static string Folder()
    {
        string directory = Path.Combine(path1: WorkspacePaths.Temp(purpose: "sound-settings"),
                path2: Guid.NewGuid().ToString(format: "N"));
        _ = Directory.CreateDirectory(path: directory);
        return directory;
    }
}
