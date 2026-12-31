using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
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
            (RunMenuEntry.Picture, RunMenuPage.Picture), (RunMenuEntry.Controls, RunMenuPage.Controls),
            (RunMenuEntry.Leave, RunMenuPage.Leave), (RunMenuEntry.Quit, RunMenuPage.Quit) })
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
        menu.Page.ShouldBe(expected: RunMenuPage.Saving, customMessage: "no frame shows a closed menu");
        menu.Show(saves: true, seen: 0);
        Press(menu: menu, keys: [RunMenuKey.Previous, RunMenuKey.Accept, RunMenuKey.Next, RunMenuKey.Accept])
                .ShouldBe(expected: RunMenuAction.QuitGame);
        menu.Page.ShouldBe(expected: RunMenuPage.Saving);
        foreach (RunMenuEntry way in new[] { RunMenuEntry.Leave, RunMenuEntry.Quit })
        {
            menu.Show(saves: false, seen: 0);
            _ = menu.Activate(entry: way, now: 0);
            Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(
                    expected: way is RunMenuEntry.Quit ? RunMenuAction.QuitGame : RunMenuAction.LeaveRun);
            menu.Open.ShouldBeFalse(customMessage: "a guest has nothing to save");
        }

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
                page is not (RunMenuPage.Controls or RunMenuPage.Saving)))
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
    /// A solo player and a host walk seven entries, and Save asks for a save without leaving its place. A guest walks
    /// the six others, and nothing reaches Save: no key, no click and no focus.
    /// </summary>
    [Fact]
    public void RunMenu_Save_IsForSoloAndHostOnly()
    {
        RunMenuModel menu = Menu();
        menu.Show(saves: true, seen: 3);
        menu.Seen.ShouldBe(expected: 3);
        menu.Entries.ShouldBe(expected: [RunMenuEntry.Resume, RunMenuEntry.Save, RunMenuEntry.Sound,
            RunMenuEntry.Picture, RunMenuEntry.Controls, RunMenuEntry.Leave, RunMenuEntry.Quit]);
        Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.SaveRun);
        (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Main, RunMenuEntry.Save));
        menu.Activate(entry: RunMenuEntry.Save, now: 0).ShouldBe(expected: RunMenuAction.SaveRun);
        Press(menu: menu, keys: [RunMenuKey.Escape]);

        menu.Show(saves: false, seen: 0);
        RunMenuEntry[] others = [RunMenuEntry.Resume, RunMenuEntry.Sound, RunMenuEntry.Picture, RunMenuEntry.Controls,
            RunMenuEntry.Leave, RunMenuEntry.Quit];
        menu.Entries.ShouldBe(expected: others);
        List<RunMenuEntry> walked = [];
        for (int index = 0; index < 6; index++)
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

    /// <summary>
    /// The line under Save game follows the report of this visit: a save that runs, its end, and why it failed. An
    /// exit save writes nothing here, and a guest never reads anything.
    /// </summary>
    [Fact]
    public void SaveLine_EveryReport_SaysWhatHappened()
    {
        (SaveKind? kind, SaveStage stage, SaveReason reason, string text, bool error)[] rows =
        [
            (null, SaveStage.Idle, SaveReason.None, "", false),
            (SaveKind.Manual, SaveStage.Saving, SaveReason.None, "Saving\u2026", false),
            (SaveKind.Manual, SaveStage.Done, SaveReason.None, "Saved", false),
            (SaveKind.Manual, SaveStage.Failed, SaveReason.Space, "Not saved: The disk is full.", true),
            (SaveKind.Dawn, SaveStage.Saving, SaveReason.None, "Saving\u2026", false),
            (SaveKind.Dawn, SaveStage.Done, SaveReason.None, "Autosaved", false),
            (SaveKind.Dawn, SaveStage.Failed, SaveReason.Access,
                "Autosave failed: The save folder cannot be written.", true),
            (SaveKind.Exit, SaveStage.Saving, SaveReason.None, "", false),
            (SaveKind.Exit, SaveStage.Done, SaveReason.None, "", false),
            (SaveKind.Exit, SaveStage.Failed, SaveReason.Write, "", false),
        ];
        foreach ((SaveKind? kind, SaveStage stage, SaveReason reason, string text, bool error) in rows)
        {
            var report = new SaveReport { Kind = kind, Stage = stage, Reason = reason, Number = 5 };
            foreach (string name in new[] { "Solo run", "Hosted run" })
            {
                RunMenuCopy.SaveLine(facts: Facts(report: report, name: name), seen: 4, busy: false)
                        .ShouldBe(expected: (text, error));
                RunMenuCopy.SaveLine(facts: Facts(report: report, name: name), seen: 5, busy: false)
                        .ShouldBe(expected: stage is SaveStage.Saving ? (text, error) : ("", false));
            }

            foreach (bool busy in new[] { true, false })
            {
                RunMenuCopy.SaveLine(facts: Facts(report: report, name: null), seen: 0, busy: busy)
                        .ShouldBe(expected: ("", false));
            }
        }

        string[] reasons = [.. Enum.GetValues<SaveReason>().Where(predicate: reason => reason is not (SaveReason.None
                or SaveReason.Release)).Select(selector: reason => RunMenuCopy.SaveLine(facts: Facts(
                        report: new SaveReport { Kind = SaveKind.Manual, Stage = SaveStage.Failed, Reason = reason,
                            Number = 1 }, name: "Run"), seen: 0, busy: false).text)];
        reasons.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 10);
    }

    /// <summary>
    /// A refused press shows for three seconds, then the line follows the report again. A new visit starts without it.
    /// </summary>
    [Fact]
    public void Busy_RefusedPress_ShowsForThreeSeconds()
    {
        RunMenuModel menu = Menu();
        menu.Show(saves: true, seen: 0);
        menu.Busy(now: 10_000).ShouldBeFalse();
        menu.Refuse(now: 10_000);
        RunMenuFacts facts = Facts(report: new SaveReport { Kind = SaveKind.Manual, Stage = SaveStage.Saving },
                name: "Run");
        foreach ((long now, string text) in new[] { (10_000L, "Saving in progress. Try again in a moment."),
            (12_999L, "Saving in progress. Try again in a moment."), (13_000L, "Saving\u2026") })
        {
            RunMenuCopy.SaveLine(facts: facts, seen: menu.Seen, busy: menu.Busy(now: now))
                    .ShouldBe(expected: (text, false));
        }

        menu.Refuse(now: 20_000);
        menu.Close();
        menu.Show(saves: true, seen: 0);
        menu.Busy(now: 20_001).ShouldBeFalse();
    }

    /// <summary>The card is at most 640 px high, and at least three buttons stay in view.</summary>
    [Theory]
    [InlineData(378, 181, 378)]
    [InlineData(401, 226, 401)]
    [InlineData(500, 226, 414)]
    [InlineData(500, 600, 168)]
    public void ScrollHeight_CardStaysBelowTheLimit(double rows, double beside, double height)
    {
        RunMenuModel.ScrollHeight(rows: rows, beside: beside).ShouldBe(expected: height);
    }

    /// <summary>
    /// A clock with one line moves nothing. A clock with three lines stays free above the card. The highest card, in
    /// the middle of its room, keeps 40 px to the lower edge of the view each time.
    /// </summary>
    [Theory]
    [InlineData(0, 40, 640)]
    [InlineData(32, 40, 640)]
    [InlineData(80, 88, 592)]
    public void CardRoom_HighClock_PushesTheCardDown(double clock, double from, double tallest)
    {
        (double top, double below, double height) = RunMenuRoom.Of(clock: clock, view: 720);
        height.ShouldBe(expected: tallest);
        double card = top + ((720 - top - below - height) / 2);
        (card, card + height).ShouldBe(expected: (from, 680));
        RunMenuModel.ScrollHeight(rows: 900, beside: 240, tallest: tallest).ShouldBe(expected: tallest - 240);
    }

    /// <summary>The frame around the chosen entry is whole at both ends of the list.</summary>
    [Theory]
    [InlineData(5, 0, 74, 0)]
    [InlineData(0, 220, 294, 74)]
    [InlineData(60, 100, 174, 60)]
    public void Scroll_ChosenEntry_ShowsItsWholeFrame(float now, float top, float bottom, float expected)
    {
        RunMenuRoom.Scroll(now: now, top: top, bottom: bottom, visible: 220).ShouldBe(expected: expected);
    }

    /// <summary>
    /// A host reads the name of the run and at most two addresses of its home network, else the first other one. The
    /// port shows only when it is not the usual one.
    /// </summary>
    [Fact]
    public void HostNote_Addresses_NamesWhatOthersCanReach()
    {
        string[] all = ["127.0.0.1", "169.254.3.4", "fe80::1", "192.168.1.20", "10.0.0.5", "172.16.0.9"];
        RunAdvert.Addresses(all: all).ShouldBe(expected: ["192.168.1.20", "10.0.0.5"]);
        RunAdvert.Addresses(all: ["127.0.0.1", "169.254.3.4", "fe80::1", "172.32.0.1", "8.8.4.4"])
                .ShouldBe(expected: ["172.32.0.1"]);
        RunAdvert.Addresses(all: ["8.8.4.4", "172.31.0.1"]).ShouldBe(expected: ["172.31.0.1"]);
        RunAdvert.Reachable(all: ["127.0.0.1", "::1", "169.254.3.4"], port: 47778).ShouldBeNull();
        RunAdvert.Reachable(all: all, port: 50001).ShouldBe(expected: "192.168.1.20:50001, 10.0.0.5:50001");
        RunMenuFacts facts = Facts(report: new SaveReport(), name: "Ada's camp") with
        {
            Address = RunAdvert.Reachable(all: all, port: 47778),
        };
        RunMenuCopy.HostNote(facts: facts).ShouldBe(
                expected: "Ada's camp\nAddress for manual join: 192.168.1.20, 10.0.0.5");
        RunMenuCopy.HostNote(facts: facts with { Address = null }).ShouldBe(expected: "Ada's camp");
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
    /// The start menu shows the settings page. Its sound page saves the volumes, leads back there by Back and by Escape
    /// and never shows the pages of a run; in a run the same page leads back to the first one.
    /// </summary>
    [Fact]
    public void RunMenu_SoundFromTheSettings_GoesBackToThem()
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
            menu.ShowSettings();
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Settings, RunMenuEntry.Sound));
            menu.Entries.ShouldBe(expected: [RunMenuEntry.Sound, RunMenuEntry.Picture, RunMenuEntry.Controls,
                RunMenuEntry.Back]);
            Press(menu: menu, keys: [RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.None);
            menu.Page.ShouldBe(expected: RunMenuPage.Sound);
            menu.Focused.ShouldBe(expected: RunMenuEntry.Master);
            Press(menu: menu, keys: [RunMenuKey.Lower]).ShouldBe(expected: RunMenuAction.None);
            Press(menu: menu, keys: leave).ShouldBe(expected: RunMenuAction.None);
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Settings, RunMenuEntry.Sound));
            file.Read(defaults: _defaults).ShouldBe(expected: sound.Current);
            Press(menu: menu, keys: leave).ShouldBe(expected: RunMenuAction.None);
            menu.Open.ShouldBeFalse();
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
            menu.ShowLeave(saves: true);
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Leave, RunMenuEntry.Stay));
            Press(menu: menu, keys: [stay]).ShouldBe(expected: RunMenuAction.None);
            menu.Open.ShouldBeFalse();
        }

        foreach (bool saves in new[] { false, true })
        {
            menu.ShowLeave(saves: saves);
            Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.LeaveRun);
            menu.Page.ShouldBe(expected: saves ? RunMenuPage.Saving : null);
        }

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
            () => Show(menu: menu, page: RunMenuPage.Quit), menu.ShowSettings, () => menu.ShowLeave(saves: true),
            () => menu.Follow(state: ExitState.Saving, target: ExitTarget.Menu),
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

    /// <summary>The Sound and the Settings page name the profile that is chosen now, whatever its name is.</summary>
    [Theory]
    [InlineData("Nina")]
    [InlineData("The \"old\" one")]
    [InlineData("A name with exactly forty letters in it.")]
    public void Note_Sound_NamesTheProfile(string profile)
    {
        RunMenuFacts facts = Facts(report: new SaveReport(), name: null) with { Profile = profile };
        foreach (RunMenuRole role in Enum.GetValues<RunMenuRole>())
        {
            _words.Note(page: RunMenuPage.Sound, role: role, facts: facts).ShouldBe(
                    expected: "The volumes belong to the profile \"" + profile + "\".");
            _words.Note(page: RunMenuPage.Settings, role: role, facts: facts).ShouldBe(
                    expected: "These settings belong to the profile \"" + profile + "\".");
        }

        _copy.Text(id: "menu.sound.save-failed").ShouldBe(
                expected: "These volumes could not be saved. They stay in use until you close the game.");
    }

    /// <summary>Each confirmation says what its own role loses, and every page and entry has a text.</summary>
    [Fact]
    public void RunMenuCopy_EveryPageAndRole_SaysWhatIsLost()
    {
        RunMenuFacts facts = Facts(report: new SaveReport(), name: null) with { Profile = "Ada" };
        _words.Title(page: RunMenuPage.Settings, role: RunMenuRole.Guest).ShouldBe(
                expected: "Settings");
        _words.Note(page: RunMenuPage.Settings, role: RunMenuRole.Guest, facts: facts).ShouldBe(
                expected: "These settings belong to the profile \"Ada\".");
        _words.Note(page: RunMenuPage.Sound, role: RunMenuRole.Guest, facts: facts).ShouldBe(
                expected: "The volumes belong to the profile \"Ada\".");
        const string Guest = "Leave the session";
        (RunMenuRole role, string title, string note, string leave, string quit)[] rows =
        [
            (RunMenuRole.Solo, "Leave this run?", "The run is saved first.", "Save and leave", "Save and quit"),
            (RunMenuRole.Host, "End this session?", "The run is saved first. Then the session ends for every player.",
                "Save and end session", "Save and quit"),
            (RunMenuRole.Guest, "Leave this session?",
                "The others keep playing. Your survivor returns to camp work with its belongings.", Guest, "Quit game"),
            (RunMenuRole.WaitingGuest, "Leave this session?",
                "The host does not answer right now. Your part in the session ends.", Guest, "Quit game"),
        ];
        rows.Select(selector: row => row.role).ShouldBe(expected: Enum.GetValues<RunMenuRole>());
        rows.Select(selector: row => row.note).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: 4);
        foreach ((RunMenuRole role, string title, string note, string leave, string quit) in rows)
        {
            foreach (RunMenuPage page in new[] { RunMenuPage.Leave, RunMenuPage.Quit })
            {
                bool quits = page is RunMenuPage.Quit;
                _words.Title(page: page, role: role).ShouldBe(
                        expected: quits ? "Quit the game?" : title);
                _words.Note(page: page, role: role, facts: facts).ShouldBe(expected: note);
                _words.Entry(entry: RunMenuEntry.Confirm, page: page, role: role, on: false)
                        .ShouldBe(expected: quits ? quit : leave);
                _words.Entry(entry: RunMenuEntry.Stay, page: page, role: role, on: false)
                        .ShouldBe(expected: "Keep playing");
            }
        }

        _words.Entry(entry: RunMenuEntry.Mute, page: RunMenuPage.Sound, role: RunMenuRole.Solo, on: true)
                .ShouldBe(expected: "Mute all: On");
        _words.Entry(entry: RunMenuEntry.Save, page: RunMenuPage.Main, role: RunMenuRole.Host, on: false)
                .ShouldBe(expected: "Save game");
        foreach (RunMenuRole role in Enum.GetValues<RunMenuRole>())
        {
            foreach (RunMenuPage page in Enum.GetValues<RunMenuPage>())
            {
                _words.Title(page: page, role: role).ShouldNotBeNullOrWhiteSpace();
                _words.Note(page: page, role: role, facts: facts).ShouldNotBeNullOrWhiteSpace();
                (_words.Keys(page: page).Length > 0).ShouldBe(expected: page is not RunMenuPage.Saving);
                string[] entries = [.. RunMenuModel.EntriesOf(page: page).Select(selector: entry =>
                        _words.Entry(entry: entry, page: page, role: role, on: false))];
                entries.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: entries.Length);
            }
        }
    }

    /// <summary>The page for the save has no entries, and no key, no click and no focus changes anything.</summary>
    [Fact]
    public void Saving_EveryKey_ChangesNothing()
    {
        RunMenuModel menu = Menu();
        Show(menu: menu, page: RunMenuPage.Leave);
        Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(expected: RunMenuAction.LeaveRun);
        menu.Entries.ShouldBeEmpty();
        RunMenuEntry focused = menu.Focused;
        foreach (RunMenuKey key in Enum.GetValues<RunMenuKey>())
        {
            menu.Press(key: key, now: 0).ShouldBe(expected: RunMenuAction.None);
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Saving, focused));
        }

        foreach (RunMenuEntry entry in Enum.GetValues<RunMenuEntry>())
        {
            menu.Focus(entry: entry);
            menu.Activate(entry: entry, now: 0).ShouldBe(expected: RunMenuAction.None);
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Saving, focused));
        }

        RunMenuFacts facts = Facts(report: new SaveReport(), name: "Run");
        _words.Title(page: RunMenuPage.Saving, role: RunMenuRole.Solo).ShouldBe(
                expected: "Saving the run\u2026");
        _words.Note(page: RunMenuPage.Saving, role: RunMenuRole.Solo, facts: facts).ShouldBe(
                expected: "The game goes on until the save is done.");
    }

    /// <summary>
    /// A failed exit save opens three choices with Retry in focus. Each is used by Enter and by a click, Escape goes
    /// back to play, and only Retry keeps a page open.
    /// </summary>
    [Fact]
    public void ExitFailed_ThreeChoices_StartOnRetry()
    {
        RunMenuEntry[] entries = [RunMenuEntry.Retry, RunMenuEntry.ReturnToPlay, RunMenuEntry.LeaveUnsaved];
        RunMenuAction[] actions = [RunMenuAction.RetrySave, RunMenuAction.StayInRun, RunMenuAction.LeaveUnsaved];
        foreach (bool click in new[] { true, false })
        {
            for (int choice = 0; choice < 3; choice++)
            {
                RunMenuModel menu = Failed();
                (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.ExitFailed, RunMenuEntry.Retry));
                menu.Entries.ShouldBe(expected: entries);
                RunMenuAction used = click ? menu.Activate(entry: entries[choice], now: 0) : Press(menu: menu,
                        keys: [.. Enumerable.Repeat(element: RunMenuKey.Next, count: choice), RunMenuKey.Accept]);
                used.ShouldBe(expected: actions[choice]);
                menu.Page.ShouldBe(expected: choice == 0 ? RunMenuPage.Saving : null);
            }
        }

        RunMenuModel escaped = Failed();
        Press(menu: escaped, keys: [RunMenuKey.Next, RunMenuKey.Next, RunMenuKey.Escape]).ShouldBe(
                expected: RunMenuAction.StayInRun);
        escaped.Open.ShouldBeFalse();

        RunMenuModel kept = Failed();
        Press(menu: kept, keys: [RunMenuKey.Next]);
        kept.Follow(state: ExitState.Failed, target: ExitTarget.Quit).ShouldBeFalse();
        kept.Focused.ShouldBe(expected: RunMenuEntry.ReturnToPlay, customMessage: "a later frame moves no focus");
    }

    /// <summary>The choices close with the way out for every target, and a lost camp closes them too.</summary>
    [Fact]
    public void Follow_ExitFailed_ClosesForEveryTarget()
    {
        foreach (ExitTarget target in Enum.GetValues<ExitTarget>())
        {
            foreach (ExitState end in new[] { ExitState.Leaving, ExitState.Done, ExitState.Idle })
            {
                RunMenuModel menu = Failed();
                menu.Follow(state: end, target: target).ShouldBeTrue();
                menu.Open.ShouldBeFalse();
            }

            RunMenuModel again = Failed();
            again.Follow(state: ExitState.Saving, target: target).ShouldBeTrue();
            again.Page.ShouldBe(expected: RunMenuPage.Saving);
        }
    }

    /// <summary>
    /// The player closes the window. On the question page the save starts without an answer, for a closed menu too.
    /// With the three choices open a second request moves neither the page nor the focus.
    /// </summary>
    [Fact]
    public void Follow_WindowCloses_AsksNothing()
    {
        foreach (RunMenuPage? page in new RunMenuPage?[] { null, RunMenuPage.Leave, RunMenuPage.Quit,
            RunMenuPage.Controls })
        {
            var bench = new RunExitBench();
            RunMenuModel menu = Menu();
            if (page is { } shown)
            {
                Show(menu: menu, page: shown);
            }

            bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
            menu.Follow(state: bench.Exit.State, target: bench.Exit.Target).ShouldBeTrue();
            menu.Page.ShouldBe(expected: RunMenuPage.Saving);
            bench.Ended.Single()(obj: SaveReason.Space);
            bench.Exit.Step();
            menu.Follow(state: bench.Exit.State, target: bench.Exit.Target).ShouldBeTrue();
            Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Next]);
            bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
            bench.Exit.Step();
            menu.Follow(state: bench.Exit.State, target: bench.Exit.Target).ShouldBeFalse();
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.ExitFailed, RunMenuEntry.LeaveUnsaved));
            bench.Calls.ShouldBe(expected: ["save"]);
        }
    }

    /// <summary>The page names the reason and the last good save, or says that the run has none.</summary>
    [Fact]
    public void ExitFailed_Texts_NameReasonAndLastSave()
    {
        RunMenuFacts facts = Facts(report: new SaveReport(), name: "Run") with
        {
            Exit = (ExitState.Failed, ExitTarget.Menu, SaveReason.Access),
        };
        _words.Title(page: RunMenuPage.ExitFailed, role: RunMenuRole.Host).ShouldBe(
                expected: "The run was not saved");
        _words.Note(page: RunMenuPage.ExitFailed, role: RunMenuRole.Host, facts: facts).ShouldBe(
                expected: "The save folder cannot be written.\nThis run has no save.");
        _words.Note(page: RunMenuPage.ExitFailed, role: RunMenuRole.Host, facts: facts with
        {
            LastSave = "Day 3",
        }).ShouldBe(expected: "The save folder cannot be written.\nLast good save: Day 3");
        RunMenuModel.EntriesOf(page: RunMenuPage.ExitFailed).Select(selector: entry => _words.Entry(entry: entry,
                page: RunMenuPage.ExitFailed, role: RunMenuRole.Host, on: false)).ShouldBe(
                        expected: ["Retry save", "Return to play", "Leave without saving"]);
        _words.Keys(page: RunMenuPage.ExitFailed).ShouldBe(
                expected: "Up / Down: choose. Enter: select. Esc: return to play.");
    }

    /// <summary>
    /// The page for the save opens with the save, also over another page and over a closed menu. It closes with the
    /// session, and only a game that ends keeps it. A page that never opened stays closed, and no other page closes.
    /// </summary>
    [Fact]
    public void Follow_Saving_KeepsPageAndStateEqual()
    {
        foreach (ExitTarget target in Enum.GetValues<ExitTarget>())
        {
            foreach (ExitState end in new[] { ExitState.Leaving, ExitState.Done, ExitState.Idle })
            {
                RunMenuModel menu = Menu();
                menu.Follow(state: end, target: target).ShouldBeFalse();
                menu.Open.ShouldBeFalse();
                menu.Show(saves: true, seen: 0);
                menu.Follow(state: end, target: target).ShouldBeFalse();
                menu.Page.ShouldBe(expected: RunMenuPage.Main);
                menu.Follow(state: ExitState.Saving, target: target).ShouldBeTrue();
                menu.Follow(state: ExitState.Saving, target: target).ShouldBeFalse();
                menu.Page.ShouldBe(expected: RunMenuPage.Saving);
                bool stays = target is ExitTarget.Quit && end is not ExitState.Idle;
                menu.Follow(state: end, target: target).ShouldBe(expected: !stays);
                menu.Page.ShouldBe(expected: stays ? RunMenuPage.Saving : null);
            }
        }
    }

    internal static RunMenuModel Menu()
    {
        return new RunMenuModel(sound: new SoundSettings(defaults: _defaults, apply: _ => { }));
    }

    private static readonly RunMenuCopy _words = new(copy: CampClockTests.Copy(),
            controls: ControlBindingsTests.Words);

    private static readonly FoundationCampCopy _copy = FoundationCampCopy.Parse(catalog: System.IO.File.ReadAllBytes(
            path: System.IO.Path.Combine(path1: ProofProtocol.Root,
                    path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01");
    private static readonly SoundVolumes _defaults = new(master: 80, effects: 80, ambience: 60, music: 50);

    private static RunMenuFacts Facts(SaveReport report, string? name)
    {
        return new RunMenuFacts
        {
            Copy = _copy,
            Save = report,
            Seen = 0,
            Name = name,
            Address = null,
            Profile = null,
        };
    }

    /// <summary>Opens the three choices as the game does.</summary>
    private static RunMenuModel Failed()
    {
        RunMenuModel menu = Menu();
        _ = menu.Follow(state: ExitState.Saving, target: ExitTarget.Menu);
        menu.Follow(state: ExitState.Failed, target: ExitTarget.Menu).ShouldBeTrue();
        return menu;
    }

    private static bool Allowed(RunMenuModel menu)
    {
        return FoundationInput.WorldAllowed(alive: true, focused: true, popup: false, panel: menu.Open,
                guiFocused: false);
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
        if (page is RunMenuPage.Settings)
        {
            menu.ShowSettings();
        }
        else if (page is RunMenuPage.ExitFailed)
        {
            _ = menu.Follow(state: ExitState.Failed, target: ExitTarget.Menu);
        }
        else if (page is not RunMenuPage.Main)
        {
            _ = menu.Activate(entry: Enum.Parse<RunMenuEntry>(value: page.ToString()), now: 0);
        }

        menu.Page.ShouldBe(expected: page);
    }
}
