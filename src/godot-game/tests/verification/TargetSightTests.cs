using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a press of the mouse on the open list of targets means only what the player has seen there for half a
/// second, and that a place where nothing moved answers at once.
/// </summary>
[Trait("Tier", "1")]
public sealed class TargetSightTests
{
    /// <summary>
    /// Somebody walks away and his row goes, so the rows above it slide down. The press was aimed at the row of this
    /// person and now lies on the rally. It sends no squad.
    /// </summary>
    [Fact]
    public void Press_RowSlidUnderThePointer_SendsNoSquad()
    {
        int sent = 0;
        var choice = new TargetChoice();
        void Press()
        {
            if (choice.Point(x: 360, y: 558) is TargetKey.Choose)
            {
                _ = choice.Take(find: () => [(TargetKind.Rally, "left.rally", 1)], copy: TargetWorld.English,
                        send: () => ++sent > 0, use: _ => TargetWorld.Never());
            }
        }

        void Show(long now, ImmutableArray<TargetRow> rows)
        {
            choice.Show(rows: rows);
            choice.Sight.See(picture: Of(rows: rows), now: now);
        }

        var rally = new TargetRow { Kind = TargetKind.Rally, Id = "left.rally", Enabled = true };
        var people = new TargetRow { Kind = TargetKind.Nearby, Id = TargetRow.NearbyId, Enabled = true };
        Show(now: 1000, rows: [rally, people]);
        foreach (long now in new[] { 2000L, 2016, 2499 })
        {
            Show(now: now, rows: [rally]);
            Press();
            (sent, choice.Open).ShouldBe(expected: (0, true), customMessage: "at " + now);
        }

        Show(now: 2500, rows: [rally]);
        Press();
        (sent, choice.Open).ShouldBe(expected: (1, false), customMessage: "he has seen it for half a second");
    }

    /// <summary>
    /// The list does what the sight says: a press on a row chooses it, one on the title does nothing and one beside the
    /// list closes it. Where something has just moved a press does none of this and leaves the focus where it was. The
    /// panel has no other way to ask what lies under the pointer.
    /// </summary>
    [Fact]
    public void Point_InTheOpenList_AsksTheSight()
    {
        var choice = new TargetChoice();
        ImmutableArray<TargetRow> rows = Named(ids: "a b c");
        choice.Show(rows: rows);
        choice.Point(x: 360, y: 558).ShouldBe(expected: TargetKey.Taken, customMessage: "it was not drawn yet");
        choice.Sight.See(picture: Of(rows: rows), now: 0);
        (int y, TargetKey key, int focus)[] presses = [(558, TargetKey.Choose, 2), (470, TargetKey.Choose, 0),
            (414, TargetKey.Taken, 0), (300, TargetKey.Close, 0), (514, TargetKey.Choose, 1)];
        foreach ((int y, TargetKey key, int focus) in presses)
        {
            (choice.Point(x: 360, y: y), choice.Focus).ShouldBe(expected: (key, focus), customMessage: "at " + y);
        }

        choice.Show(rows: Named(ids: "a b"));
        choice.Sight.See(picture: Of(rows: choice.Rows), now: 1000);
        foreach ((int y, _, _) in presses[..^2])
        {
            (choice.Point(x: 360, y: y), choice.Focus).ShouldBe(expected: (TargetKey.Taken, 1));
        }

        choice.Sight.Refused.ShouldBe(expected: 4);
    }

    /// <summary>The rows from top to bottom before and after a change, and what each place means at once.</summary>
    [Theory]
    [InlineData("a b c", "a b", "- - - -", "the bottom row goes")]
    [InlineData("a b c", "b c", "- - b c", "the top row goes and the others keep their places")]
    [InlineData("b c", "a b c", "- - b c", "a new row above them")]
    [InlineData("a b", "a b c", "- - - -", "a new row below them")]
    [InlineData("a b", "a b", "beside title a b", "nothing changed")]
    [InlineData("a b", "b a", "beside title - -", "the order changed")]
    public void Press_AfterAChange_MeansOnlyWhatStayed(string before, string after, string places, string reason)
    {
        var sight = new TargetSight();
        sight.See(picture: Picture(ids: before), now: 1000);
        sight.See(picture: Picture(ids: after), now: 5000);
        int[] heights = [426, 470, 514, 558];
        string[] found = [.. heights.Select(selector: y => Name(press: sight.Press(x: 360, y: y)))];
        found.ShouldBe(expected: places.Split(separator: ' '), customMessage: reason);
    }

    /// <summary>A list that has just opened answers at once, also when it was open a moment ago.</summary>
    [Fact]
    public void Press_JustOpened_AnswersAtOnce()
    {
        var sight = new TargetSight();
        sight.Press(x: 360, y: 558).ShouldBeNull(customMessage: "no picture of it was drawn");
        sight.See(picture: Picture(ids: "a b"), now: 1000);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "b");
        sight.See(picture: Picture(ids: "a"), now: 1016);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "-");
        sight.Forget();
        sight.See(picture: Picture(ids: "a"), now: 1032);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "a");
    }

    /// <summary>
    /// Rows that come and go start the wait anew each time. It does not help that the first row stands there again.
    /// </summary>
    [Fact]
    public void Press_SeveralMoves_WaitsForTheLastOne()
    {
        var sight = new TargetSight();
        foreach ((long now, string ids) in new[] { (0L, "a b"), (1000, "a"), (1300, "a b"), (1400, "a"),
            (1500, "a b") })
        {
            sight.See(picture: Picture(ids: ids), now: now);
        }

        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "-");
        sight.See(picture: Picture(ids: "a b"), now: 1999);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "-",
                customMessage: "another one stood there until 1500");
        sight.See(picture: Picture(ids: "a b"), now: 2000);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "b");
    }

    /// <summary>
    /// A row with another text or another use is the same target and answers at once. A text with more lines makes its
    /// row higher, and this pushes the rows above it away.
    /// </summary>
    [Fact]
    public void Press_ChangedText_MovesOnlyTheRowsAbove()
    {
        ImmutableArray<TargetRow> rows = Named(ids: "a b c");
        ImmutableArray<TargetRow> told = [rows[index: 0], rows[index: 1] with { Text = "2", Enabled = false },
            rows[index: 2]];
        var sight = new TargetSight();
        sight.See(picture: Of(rows: rows), now: 0);
        sight.See(picture: Of(rows: told), now: 1000);
        Name(press: sight.Press(x: 360, y: 514)).ShouldBe(expected: "b");
        sight.See(picture: Of(rows: told, heights: [44, 64, 44]), now: 2000);
        int[] heights = [558, 514, 485, 470, 440];
        heights.Select(selector: y => Name(press: sight.Press(x: 360, y: y))).ShouldBe(expected: ["c", "b", "-", "a",
            "-"]);
    }

    /// <summary>
    /// A press beside the list closes it. Where the list stood a moment ago, or where it stands only since a moment, a
    /// press does nothing.
    /// </summary>
    [Fact]
    public void Press_BesideTheList_ClosesItOnlyWhereItWasBesideAllTheTime()
    {
        var sight = new TargetSight();
        sight.See(picture: Picture(ids: "a b c"), now: 0);
        sight.See(picture: Picture(ids: "a"), now: 1000);
        (int x, int y, string expected)[] places = [(100, 558, "beside"), (360, 400, "-"), (360, 300, "beside"),
            (700, 558, "beside")];
        foreach ((int x, int y, string expected) in places)
        {
            Name(press: sight.Press(x: x, y: y)).ShouldBe(expected: expected, customMessage: x + " " + y);
        }

        sight.See(picture: Picture(ids: "a", left: TargetLayout.Right), now: 3000);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "-", customMessage: "the list changed its side");
        Name(press: sight.Press(x: 700, y: 558)).ShouldBe(expected: "-", customMessage: "the list has just come here");
        sight.See(picture: Picture(ids: "a", left: TargetLayout.Right), now: 3500);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "beside");
        Name(press: sight.Press(x: 700, y: 558)).ShouldBe(expected: "a");
    }

    /// <summary>
    /// The record says whether a press means something everywhere, and how many presses meant nothing. A press on the
    /// frame or beside the list means something and does not count.
    /// </summary>
    [Fact]
    public void Record_TellsARefusedPressFromAnIgnoredOne()
    {
        var sight = new TargetSight();
        sight.Still.ShouldBeFalse(customMessage: "a closed list");
        sight.See(picture: Picture(ids: "a b"), now: 0);
        _ = sight.Press(x: 360, y: 558);
        _ = sight.Press(x: 360, y: 470);
        _ = sight.Press(x: 100, y: 558);
        (sight.Still, sight.Refused).ShouldBe(expected: (true, 0));
        sight.See(picture: Picture(ids: "a"), now: 1000);
        _ = sight.Press(x: 360, y: 558);
        _ = sight.Press(x: 360, y: 514);
        (sight.Still, sight.Refused).ShouldBe(expected: (false, 2));
        sight.See(picture: Picture(ids: "a"), now: 1499);
        sight.Still.ShouldBeFalse();
        sight.See(picture: Picture(ids: "a"), now: 1500);
        _ = sight.Press(x: 360, y: 558);
        (sight.Still, sight.Refused).ShouldBe(expected: (true, 2));
        sight.Forget();
        (sight.Still, sight.Refused).ShouldBe(expected: (false, 0));
    }

    /// <summary>Scrolled rows move too.</summary>
    [Fact]
    public void Press_ScrolledRows_Wait()
    {
        var sight = new TargetSight();
        sight.See(picture: Picture(ids: "a b c d e f g"), now: 0);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "e");
        sight.See(picture: Picture(ids: "a b c d e f g", scroll: 88), now: 1000);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "-");
        sight.See(picture: Picture(ids: "a b c d e f g", scroll: 88), now: 1500);
        Name(press: sight.Press(x: 360, y: 558)).ShouldBe(expected: "g");
    }

    /// <summary>The edges of the list, of its rows and of its frame.</summary>
    [Theory]
    [InlineData(199, 558, "beside")]
    [InlineData(200, 558, "title")]
    [InlineData(215, 558, "title")]
    [InlineData(216, 558, "b")]
    [InlineData(503, 558, "b")]
    [InlineData(504, 558, "title")]
    [InlineData(519, 558, "title")]
    [InlineData(520, 558, "beside")]
    [InlineData(360, 439, "beside")]
    [InlineData(360, 440, "title")]
    [InlineData(360, 491, "title")]
    [InlineData(360, 492, "a")]
    [InlineData(360, 535, "a")]
    [InlineData(360, 536, "b")]
    [InlineData(360, 579, "b")]
    [InlineData(360, 580, "title")]
    [InlineData(360, 595, "title")]
    [InlineData(360, 596, "beside")]
    public void At_EachEdge_NamesWhatIsThere(int x, int y, string expected)
    {
        Name(press: Picture(ids: "a b").At(x: x, y: y)).ShouldBe(expected: expected);
    }

    /// <summary>
    /// Gets the picture of some rows as the panel places them, each 44 px high if nothing else is given.
    /// </summary>
    internal static TargetPicture Of(ImmutableArray<TargetRow> rows, int left = TargetLayout.Left, int scroll = 0,
            ImmutableArray<int>? heights = null)
    {
        ImmutableArray<int> high = heights ?? [.. Enumerable.Repeat(element: TargetLayout.Row(lines: 1),
                count: rows.Length)];
        return new TargetPicture
        {
            List = TargetLayout.Frame(left: left, shown: TargetLayout.Shown(rows: high), viewWidth: 1280),
            Rows = rows,
            Heights = high,
            Scroll = scroll,
        };
    }

    /// <summary>Gives a press one word: the target, the frame with its title, the world beside, or nothing.</summary>
    private static string Name((bool inside, TargetKind kind, string? id)? press)
    {
        return press is not { } found ? "-" : found.inside ? found.id ?? "title" : "beside";
    }

    private static ImmutableArray<TargetRow> Named(string ids)
    {
        return [.. ids.Split(separator: ' ').Select(selector: id => new TargetRow { Id = id, Enabled = true })];
    }

    private static TargetPicture Picture(string ids, int left = TargetLayout.Left, int scroll = 0)
    {
        return Of(rows: Named(ids: ids), left: left, scroll: scroll);
    }
}
