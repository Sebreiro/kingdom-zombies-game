using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the volumes and the buttons belong to the chosen profile, with the real files: two profiles on one
/// computer, the first copy of the files that all profiles shared, and the folder of a profile.
/// </summary>
[Trait("Tier", "1")]
public sealed class ProfileSettingsTests : IDisposable
{
    /// <summary>Starts with an empty folder and the shipped settings.</summary>
    public ProfileSettingsTests()
    {
        _root = Path.Combine(path1: WorkspacePaths.Temp(purpose: "profile-settings"),
                path2: Guid.NewGuid().ToString(format: "N"));
        _ = Directory.CreateDirectory(path: _root);
        _sound = new SoundSettings(defaults: _shipped, apply: _applied.Add);
    }

    /// <summary>Deletes the files of the test.</summary>
    public void Dispose()
    {
        Directory.Delete(path: _root, recursive: true);
    }

    /// <summary>Each profile has its own volumes and its own buttons, as often as the players change.</summary>
    [Fact]
    public void Phase09_E050_TwoProfiles_KeepSeparateFiles()
    {
        Choose(profile: A);
        Change(master: 30, jump: 'K');
        Choose(profile: B);
        Change(master: 90, jump: 'J');
        foreach (int _ in Enumerable.Range(start: 0, count: 2))
        {
            Choose(profile: A);
            Used().ShouldBe(expected: (30, 'K'));
            Choose(profile: B);
            Used().ShouldBe(expected: (90, 'J'));
        }

        Files().ShouldBe(expected: [A + "/controls.json", A + "/preferences.json", B + "/controls.json",
            B + "/preferences.json"]);
    }

    /// <summary>
    /// Nobody loses the settings of before: every profile starts with them, and the shared files stay as they are, also
    /// when a profile changes its own.
    /// </summary>
    [Fact]
    public void FirstUse_CopiesTheSharedFiles()
    {
        Share(name: "preferences.json", text: """{"schema":1,"sound":{"masterPercent":40}}""");
        Share(name: "controls.json", text: """{"schema":1,"bindings":{"Jump":[70,null]}}""");
        foreach (string profile in new[] { A, B })
        {
            Choose(profile: profile);
            Used().ShouldBe(expected: (40, 'F'));
            File.ReadAllBytes(path: At(profile: profile, name: "controls.json")).ShouldBe(expected:
                    File.ReadAllBytes(path: Path.Combine(path1: _root, path2: "controls.json")));
            Change(master: 55, jump: 'K');
        }

        Shared().ShouldBe(expected: _shared);
    }

    /// <summary>A file from the time of one attack button keeps it for the right hand in a profile.</summary>
    [Fact]
    public void FirstUse_OlderButtons_AreReadAsBefore()
    {
        Share(name: "controls.json", text: """{"schema":1,"bindings":{"Attack":[86,null],"Interact":[84,null]}}""");
        Choose(profile: A);
        _controls.Current.Of(action: ControlAction.RightHand).First.ShouldBe(expected: 'V');
        _controls.Current.Of(action: ControlAction.Interact).First.ShouldBe(expected: 'T');
        _controls.Current.Of(action: ControlAction.LeftHand).ShouldBe(expected: ControlBindings.Defaults.Of(
                action: ControlAction.LeftHand));
        Shared().ShouldBe(expected: _shared);
    }

    /// <summary>After the copy the shared file has no effect on the profile any more.</summary>
    [Fact]
    public void FirstUse_HappensOnce()
    {
        Share(name: "preferences.json", text: """{"schema":1,"sound":{"masterPercent":40}}""");
        Choose(profile: A);
        Share(name: "preferences.json", text: """{"schema":1,"sound":{"masterPercent":70}}""");
        Choose(profile: A);
        Used().master.ShouldBe(expected: 40);
        File.WriteAllText(path: At(profile: A, name: "preferences.json"), contents: "{");
        Choose(profile: A);
        Used().master.ShouldBe(expected: _shipped.Master, customMessage: "a broken own file gives the defaults");
        Choose(profile: B);
        Used().master.ShouldBe(expected: 70);
    }

    /// <summary>
    /// The whole file of a newer game comes along. A copy that the computer refuses costs nothing in this session, and
    /// the next start tries it again.
    /// </summary>
    [Fact]
    public void FirstUse_NewerFileAndRefusedCopy_LoseNothing()
    {
        const string Newer = """{"schema":2,"sound":{"loud":true}}""";
        Share(name: "preferences.json", text: Newer);
        Choose(profile: A);
        Used().master.ShouldBe(expected: _shipped.Master);
        File.ReadAllText(path: At(profile: A, name: "preferences.json")).ShouldBe(expected: Newer);

        Share(name: "preferences.json", text: """{"schema":1,"sound":{"masterPercent":40}}""");
        string folder = Path.Combine(path1: _root, path2: B);
        var refused = new SoundPreferenceFile(directory: folder, publish: (_, _) =>
                throw new IOException(message: "Injected"), shared: _root);
        refused.Read(defaults: _shipped).Master.ShouldBe(expected: 40);
        Directory.GetFiles(path: folder).ShouldBeEmpty();
        Choose(profile: B);
        Used().master.ShouldBe(expected: 40);
        File.Exists(path: At(profile: B, name: "preferences.json")).ShouldBeTrue();
    }

    /// <summary>A shared file that is too large is not copied, and without any file nothing is written.</summary>
    [Fact]
    public void FirstUse_NothingToCopy_WritesNothing()
    {
        Choose(profile: A);
        Share(name: "preferences.json", text: new string(c: ' ',
                count: SoundPreferenceFile.MaximumBytes + 1));
        Choose(profile: B);
        Used().ShouldBe(expected: (_shipped.Master, ' '));
        Files().ShouldBe(expected: ["preferences.json"]);
    }

    /// <summary>Without a folder of a profile the shared files are used, and no change goes into them.</summary>
    [Fact]
    public void SharedFolder_AChange_IsNotWritten()
    {
        Share(name: "preferences.json", text: """{"schema":1,"sound":{"masterPercent":40}}""");
        _sound.Restore(file: new SoundPreferenceFile(directory: _root, shared: _root));
        _controls.Restore(file: new ControlBindingFile(directory: _root, shared: _root));
        _sound.Current.Master.ShouldBe(expected: 40);
        Change(master: 30, jump: 'K');
        (_sound.SaveFailed, _controls.SaveFailed).ShouldBe(expected: (true, true));
        Shared().ShouldBe(expected: _shared);
        Files().ShouldBe(expected: ["preferences.json"]);
    }

    /// <summary>Only 32 digits in small letters become a folder. No other text is a path.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("0123456789abcdef0123456789abcde")]
    [InlineData("0123456789abcdef0123456789abcdef0")]
    [InlineData("0123456789ABCDEF0123456789abcdef")]
    [InlineData("0123456789abcdef0123456789abcde ")]
    [InlineData("../../89abcdef0123456789abcdef01")]
    [InlineData("0123456789abcdef/123456789abcdef")]
    [InlineData("0123456789abcdef0123456789abcdeg")]
    public void Folder_WrongId_IsNull(string id)
    {
        LocalProfileService.Folder(directory: _root, playerId: id).ShouldBeNull();
    }

    /// <summary>
    /// A change that still waits for its half second goes to the profile of the player who made it. The next profile
    /// gets its own values, once, and nothing is written into its file.
    /// </summary>
    [Fact]
    public void Switch_ChangeStillWaits_GoesToTheOldProfile()
    {
        Choose(profile: B);
        Change(master: 90, jump: 'J');
        Choose(profile: A);
        Change(master: 30, jump: 'K');
        string other = File.ReadAllText(path: At(profile: B, name: "preferences.json"));
        _sound.Change(volumes: _sound.Current.With(bus: SoundBus.Master, percent: 45), now: 1_000);
        _sound.Tick(now: 1_100);
        _applied.Clear();
        Choose(profile: B);
        _applied.ShouldBe(expected: [_shipped.With(bus: SoundBus.Master, percent: 90)]);
        _sound.Tick(now: 1_600);
        _sound.Save();
        File.ReadAllText(path: At(profile: B, name: "preferences.json")).ShouldBe(expected: other);
        Choose(profile: A);
        Used().ShouldBe(expected: (45, 'K'));
    }

    /// <summary>
    /// The file of the old profile cannot be written. That concerns only the old profile: the next one is right,
    /// shows no error and is not written.
    /// </summary>
    [Fact]
    public void Switch_OldFileRefuses_NewProfileIsRight()
    {
        const string Other = """{"schema":1,"sound":{"masterPercent":90}}""";
        _ = Directory.CreateDirectory(path: Folder(profile: B));
        File.WriteAllText(path: At(profile: B, name: "preferences.json"), contents: Other);
        int tries = 0;
        _sound.Restore(file: new SoundPreferenceFile(directory: Folder(profile: A), publish: (_, _) =>
        {
            tries++;
            throw new UnauthorizedAccessException(message: "Injected");
        }, shared: _root));
        _sound.Change(volumes: _sound.Current.With(bus: SoundBus.Master, percent: 45), now: 1_000);
        Choose(profile: B);
        tries.ShouldBe(expected: 1);
        (_sound.SaveFailed, Used().master).ShouldBe(expected: (false, 90));
        _sound.Tick(now: 9_000);
        _sound.Save();
        _sound.SaveFailed.ShouldBeFalse();
        File.ReadAllText(path: At(profile: B, name: "preferences.json")).ShouldBe(expected: Other);
    }

    /// <summary>
    /// Only the main menu has the list of the profiles. During a run and after a join the player can still get another
    /// name, and the book can be read again, and neither changes the folder.
    /// </summary>
    [Fact]
    public void Switch_DuringARun_IsNotPossible()
    {
        var profiles = new LocalProfileService(directory: _root, copy: CampClockTests.Copy());
        profiles.Load().ShouldBeTrue();
        profiles.Create().ShouldBeTrue();
        string first = profiles.Profiles[0].PlayerId;
        profiles.Choose(playerId: first).ShouldBeTrue();
        var recovery = new RunRecovery(list: _ => { });
        recovery.Select(folder: Folder(profile: first)).ShouldBeTrue();
        profiles.Rename(displayName: "Nina").ShouldBeTrue();
        profiles.Load().ShouldBeTrue();
        profiles.Selected.ShouldNotBeNull().DisplayName.ShouldBe(expected: "Nina");
        recovery.Select(folder: Folder(profile: profiles.Selected.ShouldNotBeNull().PlayerId)).ShouldBeFalse();
        profiles.Choose(playerId: profiles.Profiles[1].PlayerId).ShouldBeTrue();
        recovery.Select(folder: Folder(profile: profiles.Selected.ShouldNotBeNull().PlayerId)).ShouldBeTrue();
    }

    /// <summary>The folder changes only with the profile, so a restore happens once for each choice.</summary>
    [Fact]
    public void Select_SameFolder_ChangesNothing()
    {
        var recovery = new RunRecovery(list: _ => { });
        recovery.Select(folder: null).ShouldBeFalse();
        recovery.Select(folder: Folder(profile: A)).ShouldBeTrue();
        recovery.Select(folder: Folder(profile: A)).ShouldBeFalse();
        recovery.Select(folder: Folder(profile: B)).ShouldBeTrue();
        recovery.Select(folder: null).ShouldBeTrue();
        recovery.Select(folder: Folder(profile: B)).ShouldBeTrue();
    }

    private const string A = "a123456789abcdef0123456789abcdef";
    private const string B = "b123456789abcdef0123456789abcdef";
    private static readonly SoundVolumes _shipped = new(master: 80, effects: 80, ambience: 60, music: 50);
    private readonly string _root;
    private readonly List<SoundVolumes> _applied = [];
    private readonly SoundSettings _sound;
    private readonly ControlSettings _controls = new();

    /// <summary>The bytes and the time of each shared file, as the test has written it.</summary>
    private readonly SortedDictionary<string, (string text, long time)> _shared = new(
            comparer: StringComparer.Ordinal);

    private string Folder(string profile)
    {
        return LocalProfileService.Folder(directory: _root, playerId: profile).ShouldNotBeNull();
    }

    private string At(string profile, string name)
    {
        return Path.Combine(path1: _root, path2: profile, path3: name);
    }

    /// <summary>Uses the settings of a profile, as the game does when a player chooses it.</summary>
    private void Choose(string profile)
    {
        _sound.Restore(file: new SoundPreferenceFile(directory: Folder(profile: profile), shared: _root));
        _controls.Restore(file: new ControlBindingFile(directory: Folder(profile: profile), shared: _root));
    }

    private void Change(int master, char jump)
    {
        _sound.Change(volumes: _sound.Current.With(bus: SoundBus.Master, percent: master), now: 0);
        _sound.Save();
        _ = _controls.Assign(action: ControlAction.Jump, field: ControlField.Primary, code: jump);
    }

    /// <summary>Gets the volume that the buses have and the button that jumps.</summary>
    private (int master, char jump) Used()
    {
        return (_applied[^1].Master, (char)_controls.Current.Of(action: ControlAction.Jump).First.ShouldNotBeNull());
    }

    private string[] Files()
    {
        return [.. Directory.GetFiles(path: _root, searchPattern: "*", searchOption: SearchOption.AllDirectories)
                .Select(selector: path => Path.GetRelativePath(relativeTo: _root, path: path).Replace(oldChar: '\\',
                        newChar: '/')).Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Writes a shared file with an old time, so a later write would show.</summary>
    private void Share(string name, string text)
    {
        string path = Path.Combine(path1: _root, path2: name);
        File.WriteAllText(path: path, contents: text);
        File.SetLastWriteTimeUtc(path: path, lastWriteTimeUtc: DateTime.UnixEpoch.AddDays(value: 20_000));
        _shared[key: name] = (text, File.GetLastWriteTimeUtc(path: path).Ticks);
    }

    private SortedDictionary<string, (string text, long time)> Shared()
    {
        var found = new SortedDictionary<string, (string text, long time)>(comparer: StringComparer.Ordinal);
        foreach (string path in Directory.GetFiles(path: _root))
        {
            found[key: Path.GetFileName(path: path)] = (File.ReadAllText(path: path),
                    File.GetLastWriteTimeUtc(path: path).Ticks);
        }

        return found;
    }
}
