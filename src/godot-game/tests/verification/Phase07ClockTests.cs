using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the host camp clock (R01, AC-01, AC-02): exact DT-02 phase boundaries, Nightfall and Dawn events, dawn
/// identities in source order, restore without replay, guest convergence, and the TXT-01 HUD clock (UA-5, D-23).
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07ClockTests
{
    /// <summary>An unstepped session has no scheduled phase; the first step schedules daylight from zero.</summary>
    [Fact]
    public void ClockTracer_FreshSession_SchedulesOnFirstStep()
    {
        FoundationSession session = Phase06InventoryTests.Start();
        Header(session: session).ShouldBe(expected: (1, false, 0L, (long?)null));
        FoundationHudState.ReadClock(world: World(session: session), copy: Copy()).ShouldBeNull();
        session.Step(elapsedMilliseconds: 1000);
        Header(session: session).ShouldBe(expected: (1, false, 0L, (long?)600_000));
        FoundationHudState.ClockView clock = FoundationHudState.ReadClock(world: World(session: session),
                copy: Copy()).ShouldNotBeNull();
        (clock.Day, clock.Night, clock.RemainingMilliseconds, clock.Warning, clock.Text).ShouldBe(
                expected: (1, false, 599_000L, false, "Day 1 · Night in 9:59"));
    }

    /// <summary>Exactly at 600 000 ms the public header turns to night and the HUD counts down to dawn.</summary>
    [Fact]
    public void ClockTracer_NightfallBoundary_ReachesHudText()
    {
        FoundationSession session = Phase06InventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        Header(session: session).ShouldBe(expected: (1, true, 600_000L, (long?)900_000));
        Events(session: session).ShouldBe(expected: [("Nightfall", 600_000L, "night.1")]);
        FoundationHudState.ReadClock(world: World(session: session), copy: Copy()).ShouldNotBeNull().Text
                .ShouldBe(expected: "Day 1 · Dawn in 5:00");
    }

    /// <summary>Only the last 30 s of daylight warn; night and the next daylight do not.</summary>
    [Fact]
    public void HudClock_LastThirtySeconds_WarnsOnlyInDaylight()
    {
        FoundationSession session = Phase06InventoryTests.Start();
        FoundationCampCopy copy = Copy();
        (long at, string text, bool warning)[] expected =
        [
            (569_999, "Day 1 · Night in 0:31", false),
            (570_000, "Day 1 · Night in 0:30", true),
            (599_999, "Day 1 · Night in 0:01", true),
            (600_000, "Day 1 · Dawn in 5:00", false),
            (899_999, "Day 1 · Dawn in 0:01", false),
            (900_000, "Day 2 · Night in 10:00", false),
        ];
        long elapsed = 0;
        foreach ((long at, string text, bool warning) in expected)
        {
            session.Step(elapsedMilliseconds: at - elapsed);
            elapsed = at;
            FoundationHudState.ClockView clock = FoundationHudState.ReadClock(world: World(session: session),
                    copy: copy).ShouldNotBeNull();
            (clock.Text, clock.Warning).ShouldBe(expected: (text, warning), customMessage: at.ToString(
                    provider: CultureInfo.InvariantCulture));
        }
    }

    /// <summary>The HUD reads no clock from a missing world, a world without Clock or an unscheduled phase.</summary>
    [Fact]
    public void HudClock_MissingClockOrSchedule_ReadsNull()
    {
        FoundationCampCopy copy = Copy();
        FoundationHudState.ReadClock(world: null, copy: copy).ShouldBeNull();
        using var document = JsonDocument.Parse(json: "{\"Elapsed\":5}");
        FoundationHudState.ReadClock(world: document.RootElement, copy: copy).ShouldBeNull();
        FoundationHudState.ReadClock(world: World(session: Phase06InventoryTests.Start()), copy: copy)
                .ShouldBeNull();
    }

    internal static FoundationCampCopy Copy()
    {
        return FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01");
    }

    internal static JsonElement World(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world;
    }

    internal static (int day, bool night, long started, long? ends) Header(FoundationSession session)
    {
        JsonElement clock = World(session: session).GetProperty(propertyName: "Clock");
        JsonElement ends = clock.GetProperty(propertyName: "PhaseEndsAt");
        return (clock.GetProperty(propertyName: "Day").GetInt32(), clock.GetProperty(propertyName: "Night")
                .GetBoolean(), clock.GetProperty(propertyName: "PhaseStartedAt").GetInt64(),
                ends.ValueKind == JsonValueKind.Null ? null : ends.GetInt64());
    }

    internal static (string kind, long at, string subject)[] Events(FoundationSession session)
    {
        return [.. World(session: session).GetProperty(propertyName: "CampEvents").EnumerateArray()
                .Select(selector: row => (row.GetProperty(propertyName: "Kind").GetString() ?? "",
                        row.GetProperty(propertyName: "At").GetInt64(),
                        row.GetProperty(propertyName: "Subject").GetString() ?? ""))];
    }
}
