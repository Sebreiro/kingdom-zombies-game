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
    /// <summary>The packaged preferences ship both switches on; a broken file throws.</summary>
    [Fact]
    public void PictureDefaults_PackagedPreferences_AreOn()
    {
        _shipped.ShouldBe(expected: new PictureSwitches(blood: true, shock: true));
        foreach (string broken in new[] { "{", "[]", "{}", """{"picture":{"blood":true}}""",
            """{"picture":{"blood":1,"hitPauseAndCameraKick":true}}""" })
        {
            Should.Throw<InvalidDataException>(actual: () => PictureSwitches.ReadDefaults(
                    preferences: Encoding.UTF8.GetBytes(s: broken))).Message.ShouldContain(
                            expected: PictureSwitches.DefaultsPath);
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
    /// The page switches each setting alone with Enter and goes back to its entry. Over the start menu Escape closes
    /// it.
    /// </summary>
    [Fact]
    public void PicturePage_Enter_SwitchesOneSetting()
    {
        var picture = new PictureSettings(defaults: _shipped, apply: _ => { });
        var menu = new RunMenuModel(sound: new SoundSettings(defaults: new SoundVolumes(master: 80, effects: 80,
                ambience: 60, music: 50), apply: _ => { }), picture: picture);
        menu.Show();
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
        menu.ShowPicture();
        menu.Page.ShouldBe(expected: RunMenuPage.Picture);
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
        RunMenuCopy.Switch(text: Text(entry: RunMenuEntry.Blood), on: true).ShouldBe(expected: "Blood: On");
        RunMenuCopy.Switch(text: Text(entry: RunMenuEntry.Shock), on: false).ShouldBe(
                expected: "Hit pause and camera kick: Off");
        RunMenuCopy.Title(page: RunMenuPage.Picture, role: RunMenuRole.Solo).ShouldBe(expected: "Picture");
    }

    private static readonly PictureSwitches _shipped = PictureSwitches.ReadDefaults(preferences: File.ReadAllBytes(
            path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                    path3: PictureSwitches.DefaultsPath)));

    private static string Text(RunMenuEntry entry)
    {
        return RunMenuCopy.Entry(entry: entry, page: RunMenuPage.Picture, role: RunMenuRole.Solo, muted: false);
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
