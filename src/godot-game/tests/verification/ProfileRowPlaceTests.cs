using KingdomZombies.Foundation.Menu;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves how wide the list of the profiles is in the main menu.</summary>
[Trait("Tier", "1")]
public sealed class ProfileRowPlaceTests
{
    /// <summary>A short name keeps the width of the other fields. A longer one has room for its whole text, and the row
    /// never leaves the window.</summary>
    [Theory]
    [InlineData(100, 0, 640)]
    [InlineData(600, 0, 640)]
    [InlineData(601, -1, 641)]
    [InlineData(1100, -250, 890)]
    [InlineData(5000, -280, 920)]
    public void Edges_FollowTheText(float text, float left, float right)
    {
        (float start, float end) = ProfileRowPlace.Edges(text: text, frame: 40);
        start.ShouldBe(expected: left, tolerance: 0.5);
        end.ShouldBe(expected: right, tolerance: 0.5);
        (end - start).ShouldBeGreaterThanOrEqualTo(expected: System.Math.Min(val1: text + 40, val2: 1200));
    }
}
