using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Notices;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which notices show, where, in which form and how long. Every letter is 8 px wide here, so a box in a row is
/// 8 px for each letter and 24 px more.
/// </summary>
[Trait("Tier", "1")]
public sealed class NoticeLedgerTests
{
    /// <summary>The most important notice is the first, whatever came first. Equal ones keep their order.</summary>
    [Fact]
    public void Show_AnyOrder_SortsByImportance()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Left, text: "Dan left", now: 0);
        ledger.Add(kind: NoticeKind.Joined, text: "Bob joined", now: 0);
        ledger.Add(kind: NoticeKind.Joined, text: "Cat joined", now: 0);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving 1", now: 0);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved 1", now: 600);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving 2", now: 600);
        ledger.Add(kind: NoticeKind.SaveFailed, text: "Failed", now: 600);
        ledger.Add(kind: NoticeKind.HostSilent, text: "Silent", now: 600);
        ledger.Add(kind: NoticeKind.Lost, text: "Ann lost", now: 600);
        ledger.Add(kind: NoticeKind.Lost, text: "Eve lost", now: 600);
        Texts(rows: ledger.Show(place: NoticePlace.LowerBand, width: 5000, now: 600)).ShouldBe(expected: ["Ann lost",
            "Eve lost", "Silent", "Failed", "Bob joined", "Cat joined", "Dan left"]);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved 1", now: 600);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving 3", now: 600);
        Texts(rows: ledger.Show(place: NoticePlace.LowerBand, width: 5000, now: 600)).Skip(count: 4).Take(count: 2)
                .ShouldBe(expected: ["Saved 1", "Saving 3"]);
    }

    /// <summary>A stack has three notices, and a failed save as a fourth one beside three others.</summary>
    [Theory]
    [InlineData(NoticePlace.Stack)]
    [InlineData(NoticePlace.SitePanel)]
    public void Stack_ManyNotices_HoldsThreeAndTheFailure(object place)
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Lost, text: "Ann lost connection", now: 0, brief: "Ann");
        ledger.Add(kind: NoticeKind.Joined, text: "Bob joined", now: 0, brief: "Bob");
        ledger.Add(kind: NoticeKind.Joined, text: "Cat joined", now: 0, brief: "Cat");
        ledger.Add(kind: NoticeKind.Joined, text: "Dan joined", now: 0, brief: "Dan");
        Texts(rows: ledger.Show(place: (NoticePlace)place, width: 272, now: 0)).ShouldBe(expected:
                ["Ann lost connection", "Bob joined", "Cat joined"]);
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 0, brief: Brief);
        ledger.Show(place: (NoticePlace)place, width: 272, now: 0).ShouldBe(expected:
        [
            Row(kind: NoticeKind.Lost, text: "Ann lost connection", left: 0, width: 272),
            Row(kind: NoticeKind.SaveFailed, text: Failed, left: 0, width: 272),
            Row(kind: NoticeKind.Joined, text: "Bob joined", left: 0, width: 272),
            Row(kind: NoticeKind.Joined, text: "Cat joined", left: 0, width: 272),
        ]);
    }

    /// <summary>
    /// A save of 80 ms is readable for half a second, and its result has its whole 3 s from then on. A result after
    /// 700 ms shows at once.
    /// </summary>
    [Theory]
    [InlineData(80, 500)]
    [InlineData(700, 700)]
    public void Saving_ShortOrLongSave_IsReadable(long result, long shown)
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 0);
        Kinds(rows: Stack(ledger: ledger, now: result - 1)).ShouldBe(expected: [NoticeKind.Saving]);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved", now: result);
        if (result < shown)
        {
            Kinds(rows: Stack(ledger: ledger, now: shown - 1)).ShouldBe(expected: [NoticeKind.Saving]);
        }

        Kinds(rows: Stack(ledger: ledger, now: shown)).ShouldBe(expected: [NoticeKind.Saved]);
        Kinds(rows: Stack(ledger: ledger, now: shown + 2999)).ShouldBe(expected: [NoticeKind.Saved]);
        Stack(ledger: ledger, now: shown + 3000).ShouldBeEmpty();
    }

    /// <summary>A failure stands at once in the place of the save that ran, and the next save gets its own.</summary>
    [Fact]
    public void Failure_ShortSave_TakesItsRowAtOnce()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 0);
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 80, brief: Brief);
        Kinds(rows: Stack(ledger: ledger, now: 80)).ShouldBe(expected: [NoticeKind.SaveFailed]);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 80);
        Kinds(rows: Stack(ledger: ledger, now: 80)).ShouldBe(expected: [NoticeKind.SaveFailed, NoticeKind.Saving]);
    }

    /// <summary>A player who came or left shows for 4 s from the moment it happened.</summary>
    [Theory]
    [InlineData(NoticeKind.Joined)]
    [InlineData(NoticeKind.Left)]
    public void Player_CameOrLeft_ShowsFourSeconds(object kind)
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: (NoticeKind)kind, text: "Bob", now: 1000);
        Stack(ledger: ledger, now: 4999).ShouldHaveSingleItem();
        Stack(ledger: ledger, now: 5000).ShouldBeEmpty();
    }

    /// <summary>
    /// A lost connection has 6 s on the screen. The third one here shows for a moment, is away for almost 12 s and then
    /// gets the rest of its time.
    /// </summary>
    [Fact]
    public void Lost_AwayForTenSeconds_GetsTheRestOfItsTime()
    {
        NoticeLedger ledger = Lost(count: 3);
        Band(ledger: ledger, now: 0).Length.ShouldBe(expected: 3);
        foreach ((long now, int first) in new[] { (100L, 1), (5999L, 1), (6000L, 2), (11_899L, 2), (11_900L, 3),
            (17_799L, 3) })
        {
            Band(ledger: ledger, now: now, width: 492).ShouldHaveSingleItem().Text.ShouldStartWith(
                    expected: "Player " + first, customMessage: "at " + now);
        }

        Band(ledger: ledger, now: 17_800, width: 492).ShouldBeEmpty();
    }

    /// <summary>The host is silent until somebody says that it answers again.</summary>
    [Fact]
    public void HostSilent_AnyTime_StaysUntilItIsRemoved()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.HostSilent, text: Silent, now: 0);
        Stack(ledger: ledger, now: 600_000).ShouldHaveSingleItem().Warning.ShouldBeTrue();
        ledger.Remove(kind: NoticeKind.HostSilent);
        Stack(ledger: ledger, now: 600_001).ShouldBeEmpty();
    }

    /// <summary>The notice of a silent host can be asked for in each frame. It is one row, and one removal ends it.
    /// </summary>
    [Fact]
    public void HostSilent_AskedForAgain_StaysOneRow()
    {
        NoticeLedger ledger = Ledger();
        foreach (long now in new long[] { 0, 16, 5000 })
        {
            ledger.Add(kind: NoticeKind.HostSilent, text: Silent, now: now);
            Texts(rows: Stack(ledger: ledger, now: now)).ShouldBe(expected: [Silent]);
        }

        ledger.Remove(kind: NoticeKind.HostSilent);
        Stack(ledger: ledger, now: 5001).ShouldBeEmpty();
    }

    /// <summary>
    /// UI 34: a player is lost while a failed save is open over the inventory. The lost connection stands first and is
    /// counted for its 6 s, although the screen shows it in the lower band.
    /// </summary>
    [Fact]
    public void Lost_BesideAFailedSaveOverTheInventory_HasItsWholeTime()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 0, brief: Brief);
        Texts(rows: Band(ledger: ledger, now: 0)).ShouldBe(expected: [Failed]);
        ledger.Add(kind: NoticeKind.Lost, text: "Ann lost connection", now: 1000, brief: "Ann");
        foreach (long now in new long[] { 1000, 4000, 6999 })
        {
            Texts(rows: Band(ledger: ledger, now: now)).ShouldBe(expected: ["Ann lost connection", Failed]);
        }

        Texts(rows: Band(ledger: ledger, now: 7000)).ShouldBe(expected: [Failed]);
    }

    /// <summary>
    /// A failed save stays, a later failure replaces its text, and only a dismissal or the end removes it.
    /// </summary>
    [Fact]
    public void SaveFailed_AnyTime_StaysUntilItIsDismissed()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.SaveFailed, text: "first", now: 0, brief: Brief);
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 10, brief: Brief);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved", now: 20);
        Stack(ledger: ledger, now: 600_000).ShouldBe(expected: [Row(kind: NoticeKind.SaveFailed, text: Failed, left: 0,
                width: 272)]);
        ledger.Dismiss();
        Stack(ledger: ledger, now: 600_001).ShouldBeEmpty();
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 600_002, brief: Brief);
        ledger.Clear();
        (Stack(ledger: ledger, now: 600_003).IsEmpty, ledger.Shown.rows.IsEmpty).ShouldBe(expected: (true, true));
    }

    /// <summary>Three lost connections with long names share the band alike, and only the names are cut.</summary>
    [Fact]
    public void LowerBand_ThreeLost_ShareItAlike()
    {
        ImmutableArray<NoticeRow> rows = Band(ledger: Lost(count: 3), now: 0);
        rows.Select(selector: row => (row.Left, row.Width)).ShouldBe(expected: [(0, 256), (272, 256), (544, 256)]);
        rows[0].Text.ShouldBe(expected: "Player 1 wit\u2026 lost connection");
        rows.ShouldAllBe(elementPredicate: row => row.Warning && row.Text.Length * 8 + 24 <= 256);
    }

    /// <summary>Beside two lost connections a failed save has its short form, at the right end.</summary>
    [Fact]
    public void LowerBand_TwoLostAndAFailure_ShowsItsShortForm()
    {
        NoticeLedger ledger = Lost(count: 2);
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 0, brief: Brief);
        ImmutableArray<NoticeRow> rows = Band(ledger: ledger, now: 0);
        rows.Select(selector: row => (row.Left, row.Width)).ShouldBe(expected: [(0, 268), (284, 268), (568, 232)]);
        rows[2].ShouldBe(expected: Row(kind: NoticeKind.SaveFailed, text: Brief, left: 568, width: 232));
    }

    /// <summary>A failed save shows its reason in a row where the whole text fits.</summary>
    [Theory]
    [InlineData(NoticePlace.LowerBand, 800, Failed, 384)]
    [InlineData(NoticePlace.Map, 632, Failed, 384)]
    [InlineData(NoticePlace.Map, 383, Brief, 232)]
    public void Row_FailureAlone_ShowsItsReasonWhereItFits(object place, int width, string text, int box)
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 0, brief: Brief);
        ledger.Show(place: (NoticePlace)place, width: width, now: 0).ShouldBe(expected: [Row(
                kind: NoticeKind.SaveFailed, text: text, left: width - box, width: box)]);
    }

    /// <summary>In a band of 492 px two lost connections take turns, each for its full 6 s.</summary>
    [Fact]
    public void LowerBand_TwoLostInANarrowOne_TakeTurns()
    {
        NoticeLedger ledger = Lost(count: 2);
        foreach ((long now, int player) in new[] { (0L, 1), (5999L, 1), (6000L, 2), (11_999L, 2) })
        {
            NoticeRow row = Band(ledger: ledger, now: now, width: 492).ShouldHaveSingleItem();
            row.Text.ShouldBe(expected: "Player " + player + LongName + " lost connection");
        }

        Band(ledger: ledger, now: 12_000, width: 492).ShouldBeEmpty();
    }

    /// <summary>
    /// The map has room for three lost connections of 200 px. A failed save fits beside one of them, waits beside two
    /// and comes back.
    /// </summary>
    [Fact]
    public void Map_LostAndAFailure_FailureWaitsAndComesBack()
    {
        ImmutableArray<NoticeRow> Map(NoticeLedger ledger, long now)
        {
            return ledger.Show(place: NoticePlace.Map, width: 632, now: now);
        }

        Map(ledger: Lost(count: 3), now: 0).Select(selector: row => (row.Left, row.Width)).ShouldBe(expected:
                [(0, 200), (216, 200), (432, 200)]);
        const string Longer = "Autosave failed: The save folder cannot be written.";
        NoticeLedger ledger = Lost(count: 1);
        ledger.Add(kind: NoticeKind.SaveFailed, text: Longer, now: 0, brief: Brief);
        Texts(rows: Map(ledger: ledger, now: 0))[1].ShouldBe(expected: Brief);
        ledger.Add(kind: NoticeKind.Lost, text: "Player 9" + LongName + " lost connection", now: 1000,
                brief: "Player 9" + LongName);
        Kinds(rows: Map(ledger: ledger, now: 1000)).ShouldBe(expected: [NoticeKind.Lost, NoticeKind.Lost]);
        Kinds(rows: Map(ledger: ledger, now: 6000)).ShouldBe(expected: [NoticeKind.Lost, NoticeKind.SaveFailed]);
        Map(ledger: ledger, now: 7000).ShouldHaveSingleItem().Text.ShouldBe(expected: Longer);
    }

    /// <summary>
    /// The end of a name gives way to a sign, letter by letter. A letter of two units is never halved.
    /// The sign ~ stands for the three points here.
    /// </summary>
    [Theory]
    [InlineData(NoticePlace.LowerBand, 216, "ABCDEFGHIJ", "ABCDEFG~ lost connection")]
    [InlineData(NoticePlace.LowerBand, 192, "ABC EFGHIJKLM", "ABC~ lost connection")]
    [InlineData(NoticePlace.LowerBand, 60, "ABCDEFGHIJ", "~ lost connection")]
    public void Row_LongName_IsCut(object place, int width, string name, string text)
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Lost, text: name + " lost connection", now: 0, brief: name);
        ledger.Show(place: (NoticePlace)place, width: width, now: 0).ShouldBe(expected: [Row(kind: NoticeKind.Lost,
                text: text.Replace(oldChar: '~', newChar: '\u2026'), left: 0, width: width)]);
        string emoji = string.Concat(values: Enumerable.Repeat(element: "\U0001F9DF", count: 12));
        ledger = Ledger();
        ledger.Add(kind: NoticeKind.Joined, text: emoji + " joined", now: 0, brief: emoji);
        string cut = ledger.Show(place: (NoticePlace)place, width: 240, now: 0).ShouldHaveSingleItem().Text;
        cut.ShouldBe(expected: string.Concat(values: Enumerable.Repeat(element: "\U0001F9DF", count: 9))
                + "\u2026 joined");
    }

    /// <summary>What ended while it had no place never shows later.</summary>
    [Fact]
    public void Row_EndedWithoutAPlace_NeverShows()
    {
        NoticeLedger ledger = Lost(count: 3);
        ledger.Add(kind: NoticeKind.Joined, text: "Bob joined", now: 0);
        ledger.Add(kind: NoticeKind.Left, text: "Cat left", now: 0);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 0);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved", now: 0);
        foreach (long now in new long[] { 0, 1000, 5999 })
        {
            Kinds(rows: Band(ledger: ledger, now: now)).ShouldAllBe(elementPredicate: kind => kind == NoticeKind.Lost);
        }

        Band(ledger: ledger, now: 6000).ShouldBeEmpty();
    }

    /// <summary>The defeat screen shows no notice, and what was open is gone for good.</summary>
    [Fact]
    public void Hidden_OpenNotices_AreDropped()
    {
        NoticeLedger ledger = All();
        ledger.Show(place: NoticePlace.Hidden, width: 0, now: 600).ShouldBeEmpty();
        Stack(ledger: ledger, now: 601).ShouldBeEmpty();
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 700, brief: Brief);
        ledger.Show(place: NoticePlace.Hidden, width: 0, now: 700).ShouldBeEmpty();
        Stack(ledger: ledger, now: 701).ShouldBeEmpty();
    }

    /// <summary>
    /// All kinds that one player can have are open at once: a guest can have a silent host, and a host can have a world
    /// that stands still. Each place shows what fits, the most important first. The text about the world is longer, so
    /// the failed save beside it waits, and shorter notices take the room.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AllKinds_EachPlace_ShowsWhatFits(bool hosting)
    {
        NoticeKind still = hosting ? NoticeKind.WorldStopped : NoticeKind.HostSilent;
        NoticeRow row = hosting ? Row(kind: still, text: Stopped, left: 192, width: 376)
                : Row(kind: still, text: Silent, left: 192, width: 296);
        foreach (NoticePlace place in new[] { NoticePlace.Stack, NoticePlace.SitePanel })
        {
            NoticeLedger stack = All(hosting: hosting);
            ImmutableArray<NoticeRow> rows = stack.Show(place: place, width: 272, now: 600);
            Kinds(rows: rows).ShouldBe(expected: [NoticeKind.Lost, still, NoticeKind.SaveFailed, NoticeKind.Saved]);
            rows[index: 1].Warning.ShouldBeTrue();
            stack.Shown.place.ShouldBe(expected: place);
        }

        NoticeRow lost = Row(kind: NoticeKind.Lost, text: "Ann lost connection", left: 0, width: 176);
        NoticeRow[] rest = hosting ? [Row(kind: NoticeKind.Saved, text: "Autosaved", left: 704, width: 96),
            Row(kind: NoticeKind.Saving, text: "Saving\u2026", left: 608, width: 80)]
                : [Row(kind: NoticeKind.SaveFailed, text: Brief, left: 568, width: 232)];
        Band(ledger: All(hosting: hosting), now: 600).ShouldBe(expected:
        [
            lost,
            row,
            .. rest,
        ]);
        All(hosting: hosting).Show(place: NoticePlace.Map, width: 632, now: 600).ShouldBe(expected: hosting
                ? [lost, row] : [lost, row, Row(kind: NoticeKind.Saved, text: "Autosaved", left: 536, width: 96)]);
        All(hosting: hosting).Show(place: NoticePlace.Hidden, width: 0, now: 600).ShouldBeEmpty();
    }

    /// <summary>
    /// A failure takes every older result of a save away at once, also one that still waited for its turn. A player
    /// must not read "Saved" below "Not saved". What comes after the failure stands beside it.
    /// </summary>
    [Fact]
    public void SaveFailed_OlderResults_GoAtOnce()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Saved, text: "Autosaved", now: 0);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 10);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved", now: 20);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 30);
        ledger.Add(kind: NoticeKind.Joined, text: "Bob joined", now: 30);
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 40, brief: Brief);
        foreach (long now in new long[] { 40, 510, 2000 })
        {
            Kinds(rows: Stack(ledger: ledger, now: now)).ShouldBe(expected: [NoticeKind.SaveFailed,
                NoticeKind.Joined]);
        }

        ledger.Add(kind: NoticeKind.Saved, text: "Autosaved", now: 2000);
        Kinds(rows: Stack(ledger: ledger, now: 2000)).ShouldBe(expected: [NoticeKind.SaveFailed, NoticeKind.Saved,
            NoticeKind.Joined]);
    }

    /// <summary>The same good result stands once. Another one, of an autosave, stands beside it.</summary>
    [Fact]
    public void Saved_TheSameTwice_StandsOnce()
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Saved, text: "Saved", now: 0);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving", now: 1000);
        ledger.Add(kind: NoticeKind.Saved, text: "Saved", now: 1100);
        Kinds(rows: Stack(ledger: ledger, now: 1100)).ShouldBe(expected: [NoticeKind.Saving]);
        ledger.Add(kind: NoticeKind.Saved, text: "Autosaved", now: 1600);
        Texts(rows: Stack(ledger: ledger, now: 1600)).ShouldBe(expected: ["Saved", "Autosaved"]);
        Texts(rows: Stack(ledger: ledger, now: 4499)).ShouldBe(expected: ["Saved", "Autosaved"]);
        Texts(rows: Stack(ledger: ledger, now: 4500)).ShouldBe(expected: ["Autosaved"]);
    }

    private const string Failed = "Autosave failed: The disk is full.";
    private const string Brief = "Autosave failed";
    private const string Silent = "The host does not answer. Waiting\u2026";
    private const string Stopped = "The world has stopped. Load an earlier save.";
    private const string LongName = " with a name that is long";

    private static NoticeLedger Ledger()
    {
        return new NoticeLedger(measure: text => text.Length * 8);
    }

    private static NoticeLedger Lost(int count)
    {
        NoticeLedger ledger = Ledger();
        for (int player = 1; player <= count; player++)
        {
            string name = "Player " + player + LongName;
            ledger.Add(kind: NoticeKind.Lost, text: name + " lost connection", now: 0, brief: name);
        }

        return ledger;
    }

    private static NoticeLedger All(bool hosting = false)
    {
        NoticeLedger ledger = Ledger();
        ledger.Add(kind: NoticeKind.Joined, text: "Bob joined", now: 0, brief: "Bob");
        ledger.Add(kind: NoticeKind.Left, text: "Cat left", now: 0, brief: "Cat");
        ledger.Add(kind: NoticeKind.SaveFailed, text: Failed, now: 0, brief: Brief);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving\u2026", now: 0);
        ledger.Add(kind: NoticeKind.Saved, text: "Autosaved", now: 600);
        ledger.Add(kind: NoticeKind.Saving, text: "Saving\u2026", now: 600);
        ledger.Add(kind: hosting ? NoticeKind.WorldStopped : NoticeKind.HostSilent, text: hosting ? Stopped : Silent,
                now: 600);
        ledger.Add(kind: NoticeKind.Lost, text: "Ann lost connection", now: 600, brief: "Ann");
        return ledger;
    }

    private static ImmutableArray<NoticeRow> Stack(NoticeLedger ledger, long now)
    {
        return ledger.Show(place: NoticePlace.Stack, width: 272, now: now);
    }

    private static ImmutableArray<NoticeRow> Band(NoticeLedger ledger, long now, int width = 800)
    {
        return ledger.Show(place: NoticePlace.LowerBand, width: width, now: now);
    }

    private static NoticeRow Row(NoticeKind kind, string text, int left, int width)
    {
        return new NoticeRow
        {
            Kind = kind,
            Text = text,
            Dismiss = kind is NoticeKind.SaveFailed,
            Warning = kind is NoticeKind.Lost or NoticeKind.HostSilent or NoticeKind.WorldStopped
                    or NoticeKind.SaveFailed,
            Left = left,
            Width = width,
        };
    }

    private static string[] Texts(ImmutableArray<NoticeRow> rows)
    {
        return [.. rows.Select(selector: row => row.Text)];
    }

    private static NoticeKind[] Kinds(ImmutableArray<NoticeRow> rows)
    {
        return [.. rows.Select(selector: row => row.Kind)];
    }
}
