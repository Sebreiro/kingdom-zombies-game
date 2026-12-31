using System;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>The time of a save is the one that the clock on the wall showed when it was written.</summary>
[Trait("Tier", "1")]
public sealed class LocalClockTests
{
    /// <summary>A summer save keeps its hour in winter, and the shift changes in the right second.</summary>
    [Theory]
    [InlineData(1_790_000_000, 7200)]
    [InlineData(1_798_000_000, 3600)]
    [InlineData(1_774_745_999, 3600)]
    [InlineData(1_774_746_000, 7200)]
    [InlineData(0, 3600)]
    public void Shift_PlaceWithSummerTime_IsTheOneOfThatMoment(long seconds, long expected)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(id: "Europe/Berlin");
        LocalClock.Shift(seconds: seconds, zone: zone).ShouldBe(expected: expected);
    }

    /// <summary>A place on world time has no shift.</summary>
    [Fact]
    public void Shift_WorldTime_IsNothing()
    {
        LocalClock.Shift(seconds: 1_790_000_000, zone: TimeZoneInfo.Utc).ShouldBe(expected: 0);
    }
}
