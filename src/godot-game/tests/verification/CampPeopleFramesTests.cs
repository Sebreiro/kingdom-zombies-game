using System.Linq;
using Shouldly;
using Xunit;
using Frames = KingdomZombies.Foundation.Camp.CampPeopleFrames;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the places of the People tab (specification 17.9): the job list on the left and the people of the selected
/// row on the right, with one size for every row and button.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeopleFramesTests
{
    /// <summary>The places in the smallest window of the game, 1232 x 480 for the content of a tab.</summary>
    [Fact]
    public void Content_SmallestWindow_HasTheApprovedPlaces()
    {
        Frames.Reason(width: 1232).ShouldBe(expected: At(x: 16, y: 56, width: 1200, height: 48));
        Frames.Jobs(width: 1232, height: 480).ShouldBe(expected: At(x: 16, y: 112, width: 800, height: 352));
        Frames.Heading(width: 1232).ShouldBe(expected: At(x: 832, y: 112, width: 384, height: 32));
        Frames.Hint(width: 1232).ShouldBe(expected: At(x: 832, y: 144, width: 384, height: 24));
        Frames.Empty(width: 1232).ShouldBe(expected: At(x: 832, y: 144, width: 384, height: 72));
        Frames.People(width: 1232, height: 480).ShouldBe(expected: At(x: 832, y: 168, width: 384, height: 296));
        Frames.Jobs(width: 100, height: 100).ShouldBe(expected: Frames.Jobs(width: 1232, height: 480));
    }

    /// <summary>In a larger window only the lists grow. The parts never cross and stay inside the content.</summary>
    [Theory]
    [InlineData(1232, 480)]
    [InlineData(1232, 840)]
    [InlineData(1872, 840)]
    public void Content_EveryWindow_PartsNeverCross(int width, int height)
    {
        Rect[] parts = [Frames.Reason(width: width), Frames.Jobs(width: width, height: height),
            Frames.Heading(width: width), Frames.Hint(width: width), Frames.People(width: width, height: height)];
        for (int first = 0; first < parts.Length; first++)
        {
            (parts[first].X >= 16 && parts[first].X + parts[first].Width <= width - 16).ShouldBeTrue();
            (parts[first].Y + parts[first].Height).ShouldBeLessThanOrEqualTo(expected: height - 16);
            foreach (Rect other in parts.Skip(count: first + 1))
            {
                parts[first].Intersects(other: other).ShouldBeFalse(customMessage: parts[first] + " " + other);
            }
        }

        Frames.People(width: width, height: height).Width.ShouldBe(expected: 384);
    }

    /// <summary>
    /// A job line has its text, minus and plus beside each other, and the place of the scroll bar stays free. Both
    /// buttons are 48 x 48.
    /// </summary>
    [Fact]
    public void JobLine_HasTextMinusAndPlus()
    {
        Frames.Toggle(list: 800).ShouldBe(expected: At(x: 0, y: 0, width: 680, height: 52));
        Frames.Minus(list: 800).ShouldBe(expected: At(x: 688, y: 2, width: 48, height: 48));
        Frames.Plus(list: 800).ShouldBe(expected: At(x: 740, y: 2, width: 48, height: 48));
    }

    /// <summary>
    /// Six of the nine rows show whole in the smallest window. A row that the keyboard reaches is moved into view by
    /// the shortest way.
    /// </summary>
    [Fact]
    public void Scroll_ShowsTheReachedRow()
    {
        Frames.Length(rows: 0).ShouldBe(expected: 0);
        Frames.Length(rows: 1).ShouldBe(expected: 52);
        Frames.Length(rows: 9).ShouldBe(expected: 500);
        Frames.WholeRows(viewport: 352).ShouldBe(expected: 6);
        Frames.WholeRows(viewport: 331).ShouldBe(expected: 5);
        Frames.Reveal(index: 5, scroll: 0, viewport: 352).ShouldBe(expected: 0);
        Frames.Reveal(index: 8, scroll: 0, viewport: 352).ShouldBe(expected: 148);
        Frames.Reveal(index: 3, scroll: 148, viewport: 352).ShouldBe(expected: 148);
        Frames.Reveal(index: 1, scroll: 148, viewport: 352).ShouldBe(expected: 56);
    }

    private static Rect At(int x, int y, int width, int height)
    {
        return new Rect(x: x, y: y, width: width, height: height);
    }
}
