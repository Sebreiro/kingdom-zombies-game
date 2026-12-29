using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the in-run menu without the engine: Escape never leaves the run, leaving and quitting need a second
/// confirmation, the sound page changes and saves the volumes, and the open menu takes the world's input.
/// </summary>
[Trait("Tier", "1")]
public sealed class RunMenuModelTests
{
    /// <summary>Escape steps back page by page to the entry that opened it, then closes; it never acts.</summary>
    [Fact]
    public void RunMenu_Escape_StepsBackAndNeverLeaves()
    {
        RunMenuModel menu = Menu();
        menu.Open.ShouldBeFalse();
        menu.Entries.ShouldBeEmpty();
        Press(menu: menu, keys: [RunMenuKey.Escape]).ShouldBe(expected: RunMenuAction.None);
        foreach ((RunMenuEntry entry, RunMenuPage page) in new[] { (RunMenuEntry.Sound, RunMenuPage.Sound),
            (RunMenuEntry.Controls, RunMenuPage.Controls), (RunMenuEntry.Leave, RunMenuPage.Leave),
            (RunMenuEntry.Quit, RunMenuPage.Quit) })
        {
            menu.Show(saves: true, seen: 0);
            menu.Page.ShouldBe(expected: RunMenuPage.Main);
            menu.Focused.ShouldBe(expected: RunMenuEntry.Resume);
            menu.Activate(entry: entry, now: 0).ShouldBe(expected: RunMenuAction.None);
            menu.Page.ShouldBe(expected: page);
            Press(menu: menu, keys: [RunMenuKey.Escape]).ShouldBe(expected: RunMenuAction.None);
            menu.Page.ShouldBe(expected: RunMenuPage.Main);
            menu.Focused.ShouldBe(expected: entry);
            Press(menu: menu, keys: [RunMenuKey.Escape]).ShouldBe(expected: RunMenuAction.None);
            menu.Open.ShouldBeFalse();
        }

        menu.Show(saves: true, seen: 0);
        Press(menu: menu, keys: [RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.None);
        menu.Open.ShouldBeFalse();
    }

    /// <summary>
    /// Enter on Leave or Quit only opens the confirmation with the harmless entry focused; the drivers' key path
    /// Up, Up, Enter, Up, Enter leaves the run.
    /// </summary>
    [Fact]
    public void RunMenu_LeaveAndQuit_NeedASeparateConfirmation()
    {
        RunMenuModel menu = Menu();
        menu.Show(saves: true, seen: 0);
        Press(menu: menu, keys: [RunMenuKey.Previous, RunMenuKey.Previous, RunMenuKey.Accept])
                .ShouldBe(expected: RunMenuAction.None);
        menu.Page.ShouldBe(expected: RunMenuPage.Leave);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Stay);
        Press(menu: menu, keys: [RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.None);
        menu.Page.ShouldBe(expected: RunMenuPage.Main);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Leave);
        Press(menu: menu, keys: [RunMenuKey.Accept, RunMenuKey.Previous, RunMenuKey.Accept])
                .ShouldBe(expected: RunMenuAction.LeaveRun);
        menu.Open.ShouldBeFalse();
        menu.Show(saves: true, seen: 0);
        Press(menu: menu, keys: [RunMenuKey.Previous, RunMenuKey.Accept, RunMenuKey.Next, RunMenuKey.Accept])
                .ShouldBe(expected: RunMenuAction.QuitGame);
        menu.Show(saves: true, seen: 0);
        menu.Activate(entry: RunMenuEntry.Confirm, now: 0).ShouldBe(expected: RunMenuAction.None);
        menu.Page.ShouldBe(expected: RunMenuPage.Main);
    }

    /// <summary>
    /// The focus walks every entry of each page in order and wraps; foreign entries are refused. The
    /// controls page moves its own focus.
    /// </summary>
    [Fact]
    public void RunMenu_Focus_WrapsThroughEveryEntry()
    {
        RunMenuModel menu = Menu();
        foreach (RunMenuPage page in Enum.GetValues<RunMenuPage>().Where(predicate: page =>
                page is not RunMenuPage.Controls))
        {
            Show(menu: menu, page: page);
            List<RunMenuEntry> walked = [];
            for (int index = 0; index < menu.Entries.Length; index++)
            {
                walked.Add(item: menu.Focused);
                _ = menu.Press(key: RunMenuKey.Next, now: 0);
            }

            walked.ShouldBe(expected: menu.Entries);
            menu.Focused.ShouldBe(expected: menu.Entries[0]);
            _ = menu.Press(key: RunMenuKey.Previous, now: 0);
            menu.Focused.ShouldBe(expected: menu.Entries[^1]);
            RunMenuEntry foreign = Enum.GetValues<RunMenuEntry>().First(predicate: entry => !menu.Entries.Contains(
                    item: entry));
            menu.Focus(entry: foreign);
            menu.Focused.ShouldBe(expected: menu.Entries[^1]);
            menu.Close();
        }
    }

    /// <summary>
    /// A solo player and a host walk six entries, and Save asks for a save without leaving its place. A guest walks the
    /// five others, and nothing reaches Save: no key, no click and no focus.
    /// </summary>
    [Fact]
    public void RunMenu_Save_IsForSoloAndHostOnly()
    {
        RunMenuModel menu = Menu();
        menu.Show(saves: true, seen: 3);
        menu.Seen.ShouldBe(expected: 3);
        menu.Entries.ShouldBe(expected: [RunMenuEntry.Resume, RunMenuEntry.Save, RunMenuEntry.Sound,
            RunMenuEntry.Controls, RunMenuEntry.Leave, RunMenuEntry.Quit]);
        Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.SaveRun);
        (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Main, RunMenuEntry.Save));
        menu.Activate(entry: RunMenuEntry.Save, now: 0).ShouldBe(expected: RunMenuAction.SaveRun);
        Press(menu: menu, keys: [RunMenuKey.Escape]);

        menu.Show(saves: false, seen: 0);
        RunMenuEntry[] others = [RunMenuEntry.Resume, RunMenuEntry.Sound, RunMenuEntry.Controls, RunMenuEntry.Leave,
            RunMenuEntry.Quit];
        menu.Entries.ShouldBe(expected: others);
        List<RunMenuEntry> walked = [];
        for (int index = 0; index < 5; index++)
        {
            walked.Add(item: menu.Focused);
            Press(menu: menu, keys: [RunMenuKey.Next]);
        }

        walked.ShouldBe(expected: others);
        menu.Focus(entry: RunMenuEntry.Save);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Resume);
        menu.Activate(entry: RunMenuEntry.Save, now: 0).ShouldBe(expected: RunMenuAction.None);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Resume);
    }

    /// <summary>Left and Right move only the focused slider by 5 %, and stop at 0 and 100.</summary>
    [Fact]
    public void RunMenu_SoundPage_ChangesOneVolumeByStep()
    {
        var sound = new SoundSettings(defaults: _defaults, apply: _ => { });
        var menu = new RunMenuModel(sound: sound);
        Show(menu: menu, page: RunMenuPage.Sound);
        Press(menu: menu, keys: [RunMenuKey.Raise, RunMenuKey.Next, RunMenuKey.Lower, RunMenuKey.Lower]);
        sound.Current.ShouldBe(expected: new SoundVolumes(master: 85, effects: 70, ambience: 60, music: 50));
        Press(menu: menu, keys: [.. Enumerable.Repeat(element: RunMenuKey.Lower, count: 30)]);
        sound.Current.Effects.ShouldBe(expected: 0);
        menu.Turn(bus: SoundBus.Music, percent: 97, now: 0);
        sound.Current.Music.ShouldBe(expected: 95);
        _ = menu.Activate(entry: RunMenuEntry.Mute, now: 0);
        sound.Current.Muted.ShouldBeTrue();
        SoundVolumes before = sound.Current;
        Press(menu: menu, keys: [RunMenuKey.Lower, RunMenuKey.Raise]);
        sound.Current.ShouldBe(expected: before);
        _ = menu.Activate(entry: RunMenuEntry.Reset, now: 0);
        sound.Current.ShouldBe(expected: _defaults);
        menu.Close();
        menu.Turn(bus: SoundBus.Music, percent: 0, now: 0);
        sound.Current.ShouldBe(expected: _defaults);
    }

    /// <summary>Back, Escape and an ended run each save the changed volumes at once.</summary>
    [Fact]
    public void RunMenu_LeavingTheSoundPage_SavesTheVolumes()
    {
        string directory = System.IO.Path.Combine(path1: WorkspacePaths.Temp(purpose: "run-menu"),
                path2: Guid.NewGuid().ToString(format: "N"));
        var file = new SoundPreferenceFile(directory: directory);
        var sound = new SoundSettings(defaults: _defaults, apply: _ => { });
        sound.Restore(file: file);
        var menu = new RunMenuModel(sound: sound);
        foreach (Action<RunMenuModel> leave in new Action<RunMenuModel>[]
        {
            model => model.Activate(entry: RunMenuEntry.Back, now: 0),
            model => model.Press(key: RunMenuKey.Escape, now: 0),
            model => model.Close(),
        })
        {
            Show(menu: menu, page: RunMenuPage.Sound);
            _ = menu.Press(key: RunMenuKey.Lower, now: 0);
            file.Read(defaults: _defaults).ShouldNotBe(expected: sound.Current);
            leave(obj: menu);
            file.Read(defaults: _defaults).ShouldBe(expected: sound.Current);
        }
    }

    /// <summary>
    /// The start menu shows the sound page alone: Back and Escape close it, save the volumes and never show the pages
    /// of a run; in a run the same page leads back to the first one.
    /// </summary>
    [Fact]
    public void RunMenu_SoundPageAlone_ClosesInsteadOfGoingBack()
    {
        string directory = System.IO.Path.Combine(path1: WorkspacePaths.Temp(purpose: "run-menu"),
                path2: Guid.NewGuid().ToString(format: "N"));
        var file = new SoundPreferenceFile(directory: directory);
        var sound = new SoundSettings(defaults: _defaults, apply: _ => { });
        sound.Restore(file: file);
        var menu = new RunMenuModel(sound: sound);
        foreach (RunMenuKey[] leave in new RunMenuKey[][] { [RunMenuKey.Escape], [RunMenuKey.Previous,
            RunMenuKey.Accept] })
        {
            menu.ShowSound();
            menu.Page.ShouldBe(expected: RunMenuPage.Sound);
            menu.Focused.ShouldBe(expected: RunMenuEntry.Master);
            Press(menu: menu, keys: [RunMenuKey.Lower]).ShouldBe(expected: RunMenuAction.None);
            Press(menu: menu, keys: leave).ShouldBe(expected: RunMenuAction.None);
            menu.Open.ShouldBeFalse();
            file.Read(defaults: _defaults).ShouldBe(expected: sound.Current);
        }

        sound.Current.Master.ShouldBe(expected: 70);
        Show(menu: menu, page: RunMenuPage.Sound);
        Press(menu: menu, keys: [RunMenuKey.Escape]).ShouldBe(expected: RunMenuAction.None);
        menu.Page.ShouldBe(expected: RunMenuPage.Main);
    }

    /// <summary>
    /// The victory card opens the leave question alone, with the harmless entry focused. Keep playing and Escape go
    /// back to the card, the confirmation leaves the run, and in the normal menu the same page leads back as before.
    /// </summary>
    [Fact]
    public void RunMenu_LeaveQuestionAlone_GoesBackToTheCard()
    {
        RunMenuModel menu = Menu();
        foreach (RunMenuKey stay in new[] { RunMenuKey.Accept, RunMenuKey.Escape })
        {
            menu.ShowLeave();
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Leave, RunMenuEntry.Stay));
            Press(menu: menu, keys: [stay]).ShouldBe(expected: RunMenuAction.None);
            menu.Open.ShouldBeFalse();
        }

        menu.ShowLeave();
        Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.LeaveRun);
        menu.Open.ShouldBeFalse();
        Show(menu: menu, page: RunMenuPage.Leave);
        Press(menu: menu, keys: [RunMenuKey.Escape]).ShouldBe(expected: RunMenuAction.None);
        (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Main, RunMenuEntry.Leave));
    }

    /// <summary>A lost run closes the menu on every page, also on a page that stands alone, and saves the volumes.
    /// </summary>
    [Fact]
    public void RunMenu_CloseFromEveryPage_LeavesNothingOpen()
    {
        string directory = System.IO.Path.Combine(path1: WorkspacePaths.Temp(purpose: "run-menu"),
                path2: Guid.NewGuid().ToString(format: "N"));
        var file = new SoundPreferenceFile(directory: directory);
        var sound = new SoundSettings(defaults: _defaults, apply: _ => { });
        sound.Restore(file: file);
        var menu = new RunMenuModel(sound: sound);
        Action[] pages =
        [
            () => menu.Show(saves: true, seen: 0), () => Show(menu: menu, page: RunMenuPage.Sound),
            () => Show(menu: menu, page: RunMenuPage.Leave),
            () => Show(menu: menu, page: RunMenuPage.Quit), menu.ShowSound, menu.ShowLeave,
        ];
        int percent = 10;
        foreach (Action open in pages)
        {
            open();
            menu.Open.ShouldBeTrue();
            percent += 10;
            sound.Change(volumes: sound.Current.With(bus: SoundBus.Music, percent: percent), now: percent);
            menu.Close();
            (menu.Open, menu.Page).ShouldBe(expected: (false, null));
            file.Read(defaults: _defaults).Music.ShouldBe(expected: percent);
        }
    }

    /// <summary>
    /// The open menu counts as a panel: a held walk key, a jump and a click stop at once, and a key that stayed down
    /// moves the survivor again only after a new press.
    /// </summary>
    [Fact]
    public void RunMenu_Open_TakesTheWorldsInput()
    {
        RunMenuModel menu = Menu();
        var input = new FoundationInput();
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 1);
        menu.Show(saves: true, seen: 0);
        input.SetContext(gameplay: Allowed(menu: menu));
        input.Direction.ShouldBe(expected: 0);
        input.Mouse(pressed: true);
        input.TakeClick(world: true).ShouldBeFalse();
        menu.Close();
        input.SetContext(gameplay: Allowed(menu: menu));
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 0);
        input.TakeClick(world: true).ShouldBeFalse();
        input.Set(key: 68, pressed: false);
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 1);
    }

    /// <summary>Each confirmation says what its own role loses, and every page and entry has a text.</summary>
    [Fact]
    public void RunMenuCopy_EveryPageAndRole_SaysWhatIsLost()
    {
        string[] losses = [.. Enum.GetValues<RunMenuRole>().Select(selector: role => RunMenuCopy.Note(
                page: RunMenuPage.Leave, role: role))];
        losses.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 4);
        losses[(int)RunMenuRole.Solo].ShouldContain(expected: "progress is lost");
        losses[(int)RunMenuRole.Host].ShouldContain(expected: "every player");
        losses[(int)RunMenuRole.Guest].ShouldContain(expected: "keep playing");
        losses[(int)RunMenuRole.WaitingGuest].ShouldNotContain(expected: "keep playing");
        RunMenuCopy.Entry(entry: RunMenuEntry.Mute, page: RunMenuPage.Sound, role: RunMenuRole.Solo, muted: true,
                copy: _copy).ShouldBe(expected: "Mute all: On");
        RunMenuCopy.Entry(entry: RunMenuEntry.Save, page: RunMenuPage.Main, role: RunMenuRole.Host, muted: false,
                copy: _copy).ShouldBe(expected: "Save game");
        foreach (RunMenuRole role in Enum.GetValues<RunMenuRole>())
        {
            foreach (RunMenuPage page in Enum.GetValues<RunMenuPage>())
            {
                RunMenuCopy.Title(page: page, role: role).ShouldNotBeNullOrWhiteSpace();
                RunMenuCopy.Note(page: page, role: role).ShouldNotBeNullOrWhiteSpace();
                RunMenuCopy.Keys(page: page).ShouldNotBeNullOrWhiteSpace();
                string[] entries = [.. RunMenuModel.EntriesOf(page: page).Select(selector: entry =>
                        RunMenuCopy.Entry(entry: entry, page: page, role: role, muted: false, copy: _copy))];
                entries.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: entries.Length);
            }
        }
    }

    private static readonly FoundationCampCopy _copy = FoundationCampCopy.Parse(catalog: System.IO.File.ReadAllBytes(
            path: System.IO.Path.Combine(path1: ProofProtocol.Root,
                    path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01");
    private static readonly SoundVolumes _defaults = new(master: 80, effects: 80, ambience: 60, music: 50);

    private static bool Allowed(RunMenuModel menu)
    {
        return FoundationInput.WorldAllowed(alive: true, focused: true, popup: false, panel: menu.Open,
                guiFocused: false);
    }

    private static RunMenuModel Menu()
    {
        return new RunMenuModel(sound: new SoundSettings(defaults: _defaults, apply: _ => { }));
    }

    private static RunMenuAction Press(RunMenuModel menu, RunMenuKey[] keys)
    {
        RunMenuAction last = RunMenuAction.None;
        foreach (RunMenuKey key in keys)
        {
            last.ShouldBe(expected: RunMenuAction.None);
            last = menu.Press(key: key, now: 0);
        }

        return last;
    }

    private static void Show(RunMenuModel menu, RunMenuPage page)
    {
        menu.Show(saves: true, seen: 0);
        if (page is not RunMenuPage.Main)
        {
            _ = menu.Activate(entry: Enum.Parse<RunMenuEntry>(value: page.ToString()), now: 0);
        }

        menu.Page.ShouldBe(expected: page);
    }
}
