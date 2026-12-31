using System;
using System.Linq;
using KingdomZombies.Foundation.Style;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves where the buttons of a start screen go when a text is longer than the delivered one.</summary>
[Trait("Tier", "1")]
public sealed class LongTextPlanTests
{
    /// <summary>A text as wide as its button fits, and one that is wider does not.</summary>
    [Fact]
    public void Fits_OneButtonTooNarrow_IsFalse()
    {
        LongTextPlan.Fits(buttons: [(240, 240), (144, 100)]).ShouldBeTrue();
        LongTextPlan.Fits(buttons: [(240, 240), (144, 145)]).ShouldBeFalse();
        LongTextPlan.Fits(buttons: []).ShouldBeTrue();
    }

    /// <summary>The parts of a row are equal, have the gap between them and fill the room from edge to edge.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void Shares_FillTheRoomInEqualParts(int count)
    {
        (float left, float right)[] places = [.. LongTextPlan.Shares(count: count, left: -560, right: 560)];
        places.Length.ShouldBe(expected: count);
        places[0].left.ShouldBe(expected: -560, tolerance: 0.01);
        places[^1].right.ShouldBe(expected: 560, tolerance: 0.01);
        places.ShouldAllBe(elementPredicate: place => MathF.Abs(x: place.right - place.left - places[0].right
                + places[0].left) < 0.01f);
        foreach (((float _, float right), (float left, float _)) in places.Zip(second: places.Skip(count: 1)))
        {
            (left - right).ShouldBe(expected: LongTextPlan.Gap, tolerance: 0.01);
        }
    }

    /// <summary>A button at the right end keeps its place, grows to the left for a longer text, and leaves its
    /// neighbour the least room.</summary>
    [Theory]
    [InlineData(100, 976)]
    [InlineData(144, 976)]
    [InlineData(500.4, 619)]
    [InlineData(2000, 216)]
    public void Edge_GrowsToTheLeft(float needed, float expected)
    {
        LongTextPlan.Edge(left: 976, right: 1120, needed: needed, least: 200).ShouldBe(expected: expected,
                tolerance: 0.01);
    }
}
