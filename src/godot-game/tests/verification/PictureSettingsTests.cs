using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the switches of the blood and of the hit pause with the camera kick: both ship on, a change is in use and
/// saved at once, and a broken file never stops the game.
/// </summary>
[Trait("Tier", "1")]
public sealed class PictureSettingsTests
{
    /// <summary>
    /// The packaged preferences ship both switches on; a broken file throws with the file and the field.
    /// </summary>
    [Fact]
    public void PictureDefaults_PackagedPreferences_AreOn()
    {
        _shipped.ShouldBe(expected: new PictureSwitches(blood: true, shock: true));
        const string Place = "PICTURE_DEFAULTS content/config/local-preferences.json ";
        string shipped = Encoding.UTF8.GetString(bytes: Packaged());
        foreach ((string broken, string told) in new[] { ("{", "is not valid JSON"), ("[]", "is not a JSON object"),
            ("{}", "id "), (ConfigurationMutation.Without(json: shipped, path: "picture"), "picture "),
            (ConfigurationMutation.Without(json: shipped, path: "picture.hitPauseAndCameraKick"),
                "picture.hitPauseAndCameraKick "),
            (ConfigurationMutation.With(json: shipped, path: "picture.blood", raw: "1"), "picture.blood ") })
        {
            Should.Throw<InvalidDataException>(actual: () => PictureSwitches.ReadDefaults(
                    preferences: Encoding.UTF8.GetBytes(s: broken))).Message.ShouldStartWith(expected: Place + told);
        }
    }

    /// <summary>The saved switches are applied at the start and each change at once, beside its save.</summary>
    [Fact]
    public void PictureSettings_StartAndChange_ApplyAndSave()
    {
        string directory = Folder();
        List<PictureSwitches> applied = [];
        var settings = new PictureSettings(defaults: _shipped, apply: applied.Add);
        settings.Restore(file: new PicturePreferenceFile(directory: directory));
        applied.ShouldBe(expected: [_shipped, _shipped]);
        Directory.GetFiles(path: directory).ShouldBeEmpty();
        settings.Change(switches: _shipped with { Blood = false });
        applied[^1].ShouldBe(expected: new PictureSwitches(blood: false, shock: true));
        File.ReadAllText(path: Stored(directory: directory)).ShouldBe(expected:
                """{"schema":1,"picture":{"blood":false,"hitPauseAndCameraKick":true}}""");
        settings.Change(switches: settings.Current with { Shock = false });
        settings.SaveFailed.ShouldBeFalse();
        List<PictureSwitches> later = [];
        new PictureSettings(defaults: _shipped, apply: later.Add).Restore(file: new PicturePreferenceFile(
                directory: directory));
        later.ShouldBe(expected: [_shipped, new PictureSwitches(blood: false, shock: false)]);
    }

    /// <summary>A damaged file gives the defaults, and one bad switch gives only its own default.</summary>
    [Fact]
    public void PictureFile_Damaged_GivesTheDefaults()
    {
        string directory = Folder();
        var file = new PicturePreferenceFile(directory: directory);
        foreach (string damaged in new[] { "", "{", "null", "[]", "{}", """{"schema":1}""",
            """{"schema":1,"picture":[]}""", """{"schema":2,"picture":{"blood":false}}""",
            """{"schema":1,"picture":{}}""", """{"schema":1,"picture":{"blood":"no"}}""" })
        {
            File.WriteAllText(path: Stored(directory: directory), contents: damaged);
            file.Read(defaults: _shipped).ShouldBe(expected: _shipped, customMessage: damaged);
        }

        File.WriteAllText(path: Stored(directory: directory), contents:
                """{"schema":1,"picture":{"blood":false,"hitPauseAndCameraKick":0}}""");
        file.Read(defaults: _shipped).ShouldBe(expected: _shipped with { Blood = false });
    }

    /// <summary>A save that the computer refuses keeps the switch in use and is told on the page.</summary>
    [Fact]
    public void PictureSettings_RefusedSave_StaysInUse()
    {
        var settings = new PictureSettings(defaults: _shipped, apply: _ => { });
        settings.Restore(file: new PicturePreferenceFile(directory: Folder(), publish: (_, _) =>
                throw new IOException(message: "REFUSED")));
        settings.Change(switches: _shipped with { Shock = false });
        settings.SaveFailed.ShouldBeTrue();
        settings.Current.Shock.ShouldBeFalse();
    }

    /// <summary>
    /// The page switches each setting alone with Enter and goes back to its entry, in a run and from the settings of
    /// the start menu.
    /// </summary>
    [Fact]
    public void PicturePage_Enter_SwitchesOneSetting()
    {
        var picture = new PictureSettings(defaults: _shipped, apply: _ => { });
        var menu = new RunMenuModel(sound: new SoundSettings(defaults: new SoundVolumes(master: 80, effects: 80,
                ambience: 60, music: 50), apply: _ => { }), picture: picture);
        menu.Show(saves: true, seen: 0);
        _ = menu.Activate(entry: RunMenuEntry.Picture, now: 0);
        menu.Entries.ShouldBe(expected: [RunMenuEntry.Blood, RunMenuEntry.Shock, RunMenuEntry.Back]);
        _ = menu.Press(key: RunMenuKey.Accept, now: 0);
        picture.Current.ShouldBe(expected: new PictureSwitches(blood: false, shock: true));
        _ = menu.Press(key: RunMenuKey.Next, now: 0);
        _ = menu.Press(key: RunMenuKey.Accept, now: 0);
        picture.Current.ShouldBe(expected: new PictureSwitches(blood: false, shock: false));
        _ = menu.Press(key: RunMenuKey.Accept, now: 0);
        picture.Current.Shock.ShouldBeTrue();
        _ = menu.Press(key: RunMenuKey.Escape, now: 0);
        (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Main, RunMenuEntry.Picture));
        menu.Close();
        menu.ShowSettings();
        _ = menu.Activate(entry: RunMenuEntry.Picture, now: 0);
        menu.Page.ShouldBe(expected: RunMenuPage.Picture);
        _ = menu.Press(key: RunMenuKey.Escape, now: 0);
        (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Settings, RunMenuEntry.Picture));
        _ = menu.Press(key: RunMenuKey.Escape, now: 0);
        menu.Open.ShouldBeFalse();
    }

    /// <summary>The buttons of the page name the setting and its state.</summary>
    [Fact]
    public void PicturePage_Texts_NameTheState()
    {
        var switches = new PictureSwitches(blood: true, shock: false);
        (switches.Of(entry: RunMenuEntry.Blood), switches.Of(entry: RunMenuEntry.Shock),
                switches.Of(entry: RunMenuEntry.Back)).ShouldBe(expected: (true, false, null));
        var words = new RunMenuCopy(copy: CampClockTests.Copy(), controls: ControlBindingsTests.Words);
        string Text(RunMenuEntry entry, bool on)
        {
            return words.Entry(entry: entry, page: RunMenuPage.Picture, role: RunMenuRole.Solo, on: on);
        }

        (Text(entry: RunMenuEntry.Blood, on: true), Text(entry: RunMenuEntry.Blood, on: false)).ShouldBe(
                expected: ("Blood: On", "Blood: Off"));
        (Text(entry: RunMenuEntry.Shock, on: true), Text(entry: RunMenuEntry.Shock, on: false)).ShouldBe(
                expected: ("Hit pause and camera kick: On", "Hit pause and camera kick: Off"));
        words.Title(page: RunMenuPage.Picture, role: RunMenuRole.Solo).ShouldBe(expected: "Picture");
    }

    /// <summary>
    /// Each profile has its own switches, as often as the players change. A damaged file gives only its profile the
    /// shipped ones.
    /// </summary>
    [Fact]
    public void PictureSettings_TwoProfiles_KeepTheirSwitches()
    {
        string root = Folder();
        var settings = new PictureSettings(defaults: _shipped, apply: _ => { });
        Choose(settings: settings, root: root, profile: "ada");
        settings.Change(switches: _shipped with { Blood = false });
        Choose(settings: settings, root: root, profile: "bo");
        settings.Current.ShouldBe(expected: _shipped);
        settings.Change(switches: _shipped with { Shock = false });
        for (int turn = 0; turn < 2; turn++)
        {
            Choose(settings: settings, root: root, profile: "ada");
            settings.Current.ShouldBe(expected: new PictureSwitches(blood: false, shock: true));
            Choose(settings: settings, root: root, profile: "bo");
            settings.Current.ShouldBe(expected: new PictureSwitches(blood: true, shock: false));
        }

        File.WriteAllText(path: Stored(directory: Path.Combine(path1: root, path2: "bo")), contents: "{");
        Choose(settings: settings, root: root, profile: "bo");
        settings.Current.ShouldBe(expected: _shipped);
        Choose(settings: settings, root: root, profile: "ada");
        settings.Current.Blood.ShouldBeFalse();
        File.Exists(path: Stored(directory: root)).ShouldBeFalse();
    }

    /// <summary>
    /// The file that all profiles shared before gives each profile its first switches, and it stays as it is.
    /// </summary>
    [Fact]
    public void PictureSettings_SharedFile_GivesTheFirstSwitches()
    {
        const string Shared = """{"schema":1,"picture":{"blood":false,"hitPauseAndCameraKick":true}}""";
        string root = Folder();
        File.WriteAllText(path: Stored(directory: root), contents: Shared);
        var settings = new PictureSettings(defaults: _shipped, apply: _ => { });
        foreach (string profile in new[] { "ada", "bo" })
        {
            Choose(settings: settings, root: root, profile: profile);
            settings.Current.ShouldBe(expected: new PictureSwitches(blood: false, shock: true));
            settings.Change(switches: _shipped);
        }

        File.ReadAllText(path: Stored(directory: root)).ShouldBe(expected: Shared);
        Choose(settings: settings, root: root, profile: "ada");
        settings.Current.ShouldBe(expected: _shipped);
    }

    private static readonly PictureSwitches _shipped = PictureSwitches.ReadDefaults(preferences: Packaged());

    private static byte[] Packaged()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: PictureSwitches.DefaultsPath));
    }

    /// <summary>Uses the switches of a profile, as the game does when a player chooses it.</summary>
    private static void Choose(PictureSettings settings, string root, string profile)
    {
        settings.Restore(file: new PicturePreferenceFile(directory: Path.Combine(path1: root, path2: profile),
                shared: root));
    }

    private static string Stored(string directory)
    {
        return Path.Combine(path1: directory, path2: PicturePreferenceFile.FileName);
    }

    private static string Folder()
    {
        string directory = Path.Combine(path1: WorkspacePaths.Temp(purpose: "picture-settings"),
                path2: Guid.NewGuid().ToString(format: "N"));
        _ = Directory.CreateDirectory(path: directory);
        return directory;
    }
}
