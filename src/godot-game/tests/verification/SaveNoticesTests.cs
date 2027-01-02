using System;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a player reads about the saves of the run, in the notices and in the line of the run menu. Each test
/// drives the real save service, and its worker does a job only when the test says so. A frame is 100 ms long.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveNoticesTests
{
    /// <summary>A failed save says in both forms what did not happen, and its notice stays.</summary>
    [Theory]
    [InlineData(SaveKind.Manual, "Not saved: ", "Not saved")]
    [InlineData(SaveKind.Dawn, "Autosave failed: ", "Autosave failed")]
    public void Failure_AnyKind_StaysWithItsReason(object kind, string text, string brief)
    {
        using var board = new Board();
        board.Fail(kind: (SaveKind)kind);
        board.Texts().ShouldBe(expected: [text + Reason]);
        for (int frame = 0; frame < 600; frame++)
        {
            board.Frame();
        }

        board.Texts().ShouldBe(expected: [text + Reason]);
        board.Ledger.Show(place: NoticePlace.Map, width: 300, now: board.Now).ShouldHaveSingleItem().Text.ShouldBe(
                expected: brief);
    }

    /// <summary>
    /// Only a good save of the same kind takes a failure back. The other kind has its own notice beside it.
    /// </summary>
    [Theory]
    [InlineData(SaveKind.Manual, SaveKind.Dawn, "Autosaved", "Saved")]
    [InlineData(SaveKind.Dawn, SaveKind.Manual, "Saved", "Autosaved")]
    public void GoodSave_SameKindOnly_RemovesTheFailure(object kind, object other, string kept, string removed)
    {
        using var board = new Board();
        board.Fail(kind: (SaveKind)kind);
        string failure = board.Texts().Single();
        board.Succeed(kind: (SaveKind)other);
        board.Texts().ShouldBe(expected: [failure, kept]);
        board.Succeed(kind: (SaveKind)kind);
        board.Texts().ShouldBe(expected: [kept, removed]);
    }

    /// <summary>
    /// D-11: the menu opens after an autosave failed and names the failure with its reason, and not the autosave of an
    /// earlier dawn.
    /// </summary>
    [Fact]
    public void Line_FailureBeforeTheMenu_ShowsItAndNothingOlder()
    {
        using var board = new Board();
        board.Succeed(kind: SaveKind.Dawn);
        board.Open();
        board.Line().ShouldBe(expected: ("", false));
        board.Close();
        board.Fail(kind: SaveKind.Dawn);
        board.Open();
        board.Line().ShouldBe(expected: ("Autosave failed: " + Reason, true));
    }

    /// <summary>
    /// A manual save fails while a dawn waits. The notice stands in the frame of the failure, although the save of the
    /// dawn already runs. The line says that a save runs, and then again that the other one failed.
    /// </summary>
    [Fact]
    public void ManualFails_WhileADawnWaits_IsNotHiddenByTheDawn()
    {
        using var board = new Board();
        board.Open();
        board.Bench.Fail(error: new IOException(message: "injected"));
        board.Bench.Save().ShouldBe(expected: SaveAnswer.Started);
        board.Bench.Save(kind: SaveKind.Dawn).ShouldBe(expected: SaveAnswer.Waiting);
        board.Frame();
        board.Settle();
        board.Bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Saving);
        board.Texts().ShouldBe(expected: ["Not saved: " + Reason, "Saving\u2026"]);
        board.Line().ShouldBe(expected: ("Saving\u2026", false));
        board.Bench.Fail(error: null);
        board.Settle();
        board.Line().ShouldBe(expected: ("Not saved: " + Reason, true));
        board.Frames(count: 5);
        board.Texts().ShouldBe(expected: ["Not saved: " + Reason, "Autosaved"]);
    }

    /// <summary>A good manual save before a waiting dawn gives two notices, the second one for the dawn.</summary>
    [Fact]
    public void ManualSucceeds_WhileADawnWaits_BothAreTold()
    {
        using var board = new Board();
        board.Bench.Save().ShouldBe(expected: SaveAnswer.Started);
        board.Bench.Save(kind: SaveKind.Dawn).ShouldBe(expected: SaveAnswer.Waiting);
        board.Frames(count: 6);
        board.Settle();
        board.Texts().ShouldBe(expected: ["Saved", "Saving\u2026"]);
        board.Frames(count: 5);
        board.Settle();
        board.Texts().ShouldBe(expected: ["Saved", "Autosaved"]);
    }

    /// <summary>
    /// A manual save after a failed autosave shows its own result in the line. The failure stays, and the next menu
    /// shows it again, because the line had shown it only before that save. Here the menu opened while a save ran, so
    /// the line never showed the failure.
    /// </summary>
    [Fact]
    public void ManualAfterAFailedDawn_LineShowsTheResultAndTheFailureStays()
    {
        using var board = new Board();
        board.Fail(kind: SaveKind.Dawn);
        board.Bench.Save().ShouldBe(expected: SaveAnswer.Started);
        board.Open();
        board.Line().ShouldBe(expected: ("Saving\u2026", false));
        board.Frames(count: 6);
        board.Settle();
        board.Line().ShouldBe(expected: ("Saved", false));
        board.Texts().ShouldBe(expected: ["Autosave failed: " + Reason, "Saved"]);
        board.Close();
        board.Texts().ShouldBe(expected: ["Autosave failed: " + Reason, "Saved"]);
        board.Open();
        board.Line().ShouldBe(expected: ("Autosave failed: " + Reason, true));
        board.Close();
        board.Texts().ShouldBe(expected: ["Saved"]);
    }

    /// <summary>A failure that the line showed goes away with the menu, also after another good save.</summary>
    [Fact]
    public void MenuCloses_LineShowedTheFailure_DismissesIt()
    {
        using var board = new Board();
        board.Fail(kind: SaveKind.Dawn);
        board.Open();
        board.Succeed(kind: SaveKind.Manual);
        board.Line().ShouldBe(expected: ("Saved", false));
        board.Texts()[0].ShouldBe(expected: "Autosave failed: " + Reason);
        board.Close();
        board.Texts().ShouldBe(expected: ["Saved"]);
        board.Open();
        board.Line().ShouldBe(expected: ("", false));
    }

    /// <summary>
    /// A page without the line shows no failure, so the failure stays when the menu closes there. That is the question
    /// of the victory card.
    /// </summary>
    [Fact]
    public void MenuCloses_OnAPageWithoutTheLine_KeepsTheFailure()
    {
        using var board = new Board();
        board.Fail(kind: SaveKind.Dawn);
        board.Open(page: RunMenuPage.Leave);
        board.Close();
        board.Texts().ShouldBe(expected: ["Autosave failed: " + Reason]);
    }

    /// <summary>Dismiss in the open menu clears the line with the notice.</summary>
    [Fact]
    public void Dismiss_MenuOpen_ClearsTheLineToo()
    {
        using var board = new Board();
        board.Open();
        board.Fail(kind: SaveKind.Manual);
        board.Line().ShouldBe(expected: ("Not saved: " + Reason, true));
        board.Ledger.Dismiss();
        board.Line().ShouldBe(expected: ("", false));
        board.Frame();
        board.Line().ShouldBe(expected: ("", false));
        board.Texts().ShouldBeEmpty();
        board.Close();
        board.Open();
        board.Line().ShouldBe(expected: ("", false));
    }

    /// <summary>The page of an exit save tells its own result, so it gives no notice.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExitSave_GoodOrFailed_GivesNoNotice(bool good)
    {
        using var board = new Board();
        board.Bench.Fail(error: good ? null : new IOException(message: "injected"));
        board.Bench.Save(kind: SaveKind.Exit).ShouldBe(expected: SaveAnswer.Started);
        board.Frame();
        board.Settle();
        board.Bench.Service.Report.Number.ShouldBe(expected: 1);
        board.Texts().ShouldBeEmpty();
    }

    /// <summary>
    /// A player saves and leaves at once. While the exit save runs and after it failed, no older "Saved" stands beside
    /// the page that says "The run was not saved". A failure from before stays, because only the player dismisses it.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExitSave_AfterAnotherSave_TakesItsNoticeAway(bool waits)
    {
        using var board = new Board();
        board.Fail(kind: SaveKind.Dawn);
        board.Bench.Save().ShouldBe(expected: SaveAnswer.Started);
        board.Frames(count: 6);
        if (!waits)
        {
            board.Settle();
            board.Texts().ShouldBe(expected: ["Autosave failed: " + Reason, "Saved"]);
        }

        board.Bench.Save(kind: SaveKind.Exit).ShouldBe(expected: waits ? SaveAnswer.Waiting : SaveAnswer.Started);
        board.Frame();
        if (waits)
        {
            board.Settle();
        }

        board.Bench.Service.Report.Kind.ShouldBe(expected: SaveKind.Exit);
        board.Texts().ShouldBe(expected: ["Autosave failed: " + Reason]);
        board.Bench.Fail(error: new IOException(message: "injected"));
        board.Settle();
        board.Bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Failed);
        board.Texts().ShouldBe(expected: ["Autosave failed: " + Reason]);
    }

    /// <summary>A save that fails right after a good one leaves only the failure, in the same frame.</summary>
    [Theory]
    [InlineData(SaveKind.Manual, SaveKind.Dawn, "Autosave failed: ")]
    [InlineData(SaveKind.Dawn, SaveKind.Manual, "Not saved: ")]
    [InlineData(SaveKind.Manual, SaveKind.Manual, "Not saved: ")]
    public void Failure_AfterAGoodSave_StandsAlone(object good, object bad, string text)
    {
        using var board = new Board();
        board.Succeed(kind: (SaveKind)good);
        board.Texts().ShouldHaveSingleItem();
        board.Fail(kind: (SaveKind)bad);
        board.Texts().ShouldBe(expected: [text + Reason]);
    }

    /// <summary>
    /// The end of a run clears everything. The next run starts with an empty ledger, and its menu tells nothing of the
    /// run before.
    /// </summary>
    [Fact]
    public void NextRun_AfterAFailure_StartsEmpty()
    {
        using var board = new Board();
        board.Open();
        board.Fail(kind: SaveKind.Manual);
        board.Ledger.Clear();
        board.Bench.Service.Step(session: null, run: null);
        board.Page = null;
        board.Frame();
        board.Texts().ShouldBeEmpty();
        board.Open();
        board.Line().ShouldBe(expected: ("", false));
        board.Succeed(kind: SaveKind.Manual);
        board.Texts().ShouldBe(expected: ["Saved"]);
    }

    /// <summary>
    /// A press that begins on Dismiss belongs to it until it ends, wherever the mouse goes. One that began elsewhere
    /// never does, so a dragged item that is released there goes back to its place.
    /// </summary>
    [Fact]
    public void Press_OnDismiss_ReachesNoSurface()
    {
        var press = new NoticePress();
        press.Moves().ShouldBeFalse();
        press.Takes(button: 1, pressed: true, over: true).ShouldBeTrue();
        press.Moves().ShouldBeTrue();
        press.Takes(button: 2, pressed: true, over: false).ShouldBeTrue();
        press.Takes(button: 1, pressed: false, over: false).ShouldBeTrue();
        press.Moves().ShouldBeTrue();
        press.Takes(button: 2, pressed: false, over: false).ShouldBeTrue();
        press.Moves().ShouldBeFalse();
        press.Takes(button: 1, pressed: true, over: false).ShouldBeFalse();
        press.Moves().ShouldBeFalse();
        press.Takes(button: 1, pressed: false, over: true).ShouldBeFalse();
        press.Takes(button: 1, pressed: true, over: true).ShouldBeTrue();
        press.Takes(button: 1, pressed: true, over: false).ShouldBeFalse(customMessage: "the release was lost");
        press.Takes(button: 1, pressed: true, over: true).ShouldBeTrue();
        press.Clear();
        press.Moves().ShouldBeFalse();
        press.Takes(button: 1, pressed: false, over: true).ShouldBeFalse();
    }

    private const string Reason = "The file could not be written.";

    /// <summary>One run with its notices and its menu, as the run flow connects them.</summary>
    private sealed class Board : IDisposable
    {
        public void Dispose()
        {
            Bench.Dispose();
        }

        internal Board()
        {
            Ledger = new NoticeLedger(measure: text => text.Length * 8);
            _notices = new SaveNotices(ledger: Ledger, copy: CampTabTests.English());
            Frame();
        }

        internal SaveServiceBench Bench { get; } = new();
        internal NoticeLedger Ledger { get; }
        internal long Now { get; private set; }

        /// <summary>Gets or sets the shown page of the run menu, or null while it is closed.</summary>
        internal RunMenuPage? Page { get; set; }

        internal void Frame()
        {
            Now += 100;
            Bench.Step();
            _notices.Follow(report: Bench.Service.Report, ended: Bench.Service.Ended, menu: Page, now: Now);
            Ledger.Show(place: NoticePlace.Stack, width: 272, now: Now);
        }

        internal void Frames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                Frame();
            }
        }

        /// <summary>Lets the worker do one job. The result comes in the next frame.</summary>
        internal void Settle()
        {
            Bench.Work.Dequeue()();
            Frame();
        }

        internal void Fail(SaveKind kind)
        {
            Bench.Fail(error: new IOException(message: "injected"));
            Bench.Save(kind: kind).ShouldBe(expected: SaveAnswer.Started);
            Frame();
            Settle();
            Bench.Fail(error: null);
        }

        /// <summary>Makes a save that needs long enough for its first notice.</summary>
        internal void Succeed(SaveKind kind)
        {
            Bench.Save(kind: kind).ShouldBe(expected: SaveAnswer.Started);
            Frames(count: 6);
            Settle();
        }

        internal void Open(RunMenuPage page = RunMenuPage.Main)
        {
            _seen = _notices.Seen;
            Page = page;
            Frame();
        }

        internal void Close()
        {
            Page = null;
            Frame();
        }

        internal string[] Texts()
        {
            return [.. Ledger.Shown.rows.Select(selector: row => row.Text)];
        }

        internal (string text, bool error) Line()
        {
            return RunMenuCopy.SaveLine(facts: new RunMenuFacts
            {
                Copy = CampTabTests.English(),
                Save = _notices.Line(report: Bench.Service.Report),
                Seen = _notices.Seen,
                Name = "Second summer",
                Address = null,
                Profile = null,
            }, seen: _seen, busy: false);
        }

        private readonly SaveNotices _notices;
        private long _seen;
    }
}
