using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using KingdomZombies.Foundation.Cloth;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>The cloth simulation of the cloak, the flags and the washing.</summary>
[Trait("Tier", "1")]
public sealed class ClothSheetTests
{
    /// <summary>
    /// A cloth in the wind never leaves its held points, never stretches much, and never gets a place that is no
    /// number, over one minute with gusts.
    /// </summary>
    [Fact]
    public void Step_OneMinuteOfWind_StaysHungAndKeepsItsSize()
    {
        ClothSheet sheet = Hung();
        ImmutableArray<Vector2> held = [.. sheet.Shape.Pins.Select(selector: pin => sheet.Points[pin])];
        ImmutableArray<ClothLink> links = sheet.Shape.Links();
        float longest = 0;
        for (int step = 0; step < 60 * 120; step++)
        {
            sheet.Step(step: Air(step: step));
            longest = MathF.Max(x: longest, y: links.Max(selector: link => Vector2.Distance(
                    value1: sheet.Points[link.From], value2: sheet.Points[link.To]) / link.Rest));
        }

        sheet.Shape.Pins.Select(selector: pin => sheet.Points[pin]).ShouldBe(expected: held);
        sheet.Points.ToArray().ShouldAllBe(elementPredicate: point => float.IsFinite(f: point.X)
                && float.IsFinite(f: point.Y));
        longest.ShouldBeLessThan(expected: 1.6f);
        sheet.Torn.ShouldBe(expected: 0);
    }

    /// <summary>The wind keeps a cloth moving, so it never hangs like a board.</summary>
    [Fact]
    public void Step_Wind_KeepsTheLowerEdgeMoving()
    {
        ClothSheet sheet = Hung();
        var places = new Vector2[20];
        for (int look = 0; look < places.Length; look++)
        {
            for (int step = 0; step < 60; step++)
            {
                sheet.Step(step: Air(step: (look * 60) + step));
            }

            places[look] = sheet.Points[^1];
        }

        (places.Max(selector: place => place.X) - places.Min(selector: place => place.X)).ShouldBeGreaterThan(
                expected: 0.1f);
    }

    /// <summary>The same steps give the same cloth to the last bit.</summary>
    [Fact]
    public void Step_SameInput_GivesTheSameCloth()
    {
        ClothSheet first = Hung();
        ClothSheet second = Hung();
        for (int step = 0; step < 600; step++)
        {
            first.Step(step: Air(step: step));
            second.Step(step: Air(step: step));
        }

        second.Points.ToArray().ShouldBe(expected: first.Points.ToArray());
    }

    /// <summary>Free cloth trails behind a holder that moves on, and hangs below it again later.</summary>
    [Fact]
    public void Carry_MovingHolder_LeavesTheClothBehind()
    {
        ClothSheet sheet = Hung(settings: _still);
        float before = sheet.Points[^1].X;
        for (int step = 0; step < 60; step++)
        {
            sheet.Carry(by: new Vector2(x: 6 / 120f, y: 0));
            sheet.Step(step: Air(step: step));
        }

        sheet.Points[^1].X.ShouldBeLessThan(expected: before - 0.2f);
        for (int step = 60; step < 1260; step++)
        {
            sheet.Step(step: Air(step: step));
        }

        sheet.Points[^1].X.ShouldBeGreaterThan(expected: before - 0.2f);
    }

    /// <summary>
    /// A hole takes cloth away and makes the threads round it weak; mending brings all of it back.
    /// </summary>
    [Fact]
    public void Pierce_Hit_TearsAHoleUntilItIsMended()
    {
        ClothSheet sheet = Hung();
        int version = sheet.Version;
        Vector2 middle = (sheet.Points[0] + sheet.Points[^1]) / 2;
        int struck = sheet.Find(at: middle).ShouldNotBeNull();

        sheet.Pierce(at: middle, radius: 0.1f, velocity: new Vector2(x: 5, y: 0)).ShouldBeTrue();

        sheet.Shows(cell: struck).ShouldBeFalse();
        sheet.Find(at: middle).ShouldBeNull();
        sheet.Torn.ShouldBeGreaterThan(expected: 0);
        sheet.Version.ShouldBeGreaterThan(expected: version);

        sheet.Mend();

        sheet.Torn.ShouldBe(expected: 0);
        sheet.Find(at: middle).ShouldNotBeNull();
        for (int step = 0; step < 240; step++)
        {
            sheet.Step(step: Air(step: step));
        }

        sheet.Torn.ShouldBe(expected: 0);
    }

    /// <summary>What passes beside a cloth tears nothing.</summary>
    [Fact]
    public void Pierce_BesideTheCloth_ChangesNothing()
    {
        ClothSheet sheet = Hung();

        sheet.Pierce(at: new Vector2(x: 5, y: 5), radius: 0.1f, velocity: Vector2.One).ShouldBeFalse();

        sheet.Torn.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Cloth that hangs on nothing any more falls, fades and is gone after its time, and the rest stays.
    /// </summary>
    [Fact]
    public void Step_ScrapWithoutAHold_FallsAndIsGone()
    {
        ClothSheet sheet = Hung();
        int across = sheet.Shape.Columns - 1;
        sheet.Lose(cells: [.. Enumerable.Range(start: across * 3, count: across)]);
        sheet.Torn.ShouldBe(expected: across);
        float before = sheet.Points[^1].Y;

        for (int step = 0; step < 120; step++)
        {
            sheet.Step(step: Air(step: step));
        }

        sheet.Points[^1].Y.ShouldBeGreaterThan(expected: before + 0.5f);
        sheet.Presence(point: sheet.Points.Length - 1).ShouldBe(expected: 1);
        for (int step = 120; step < 6 * 120; step++)
        {
            sheet.Step(step: Air(step: step));
        }

        sheet.Presence(point: sheet.Points.Length - 1).ShouldBe(expected: 0);
        Enumerable.Range(start: 0, count: across * 3).ShouldAllBe(elementPredicate: cell => sheet.Shows(cell: cell));
        Enumerable.Range(start: across * 3, count: sheet.Shape.Cells.Length - (across * 3)).ShouldAllBe(
                elementPredicate: cell => !sheet.Shows(cell: cell));
    }

    /// <summary>Whoever walks through a cloth takes it along.</summary>
    [Fact]
    public void Step_BodyWalksThrough_TakesTheClothAlong()
    {
        ClothSheet calm = Hung(settings: _still);
        ClothSheet pushed = Hung(settings: _still);
        for (int step = 0; step < 30; step++)
        {
            calm.Step(step: Air(step: step));
            pushed.Step(step: Air(step: step) with
            {
                Bodies =
                [
                    new ClothBody
                    {
                        At = new Vector2(x: 0.3f + (step * 2 / 120f), y: 0.6f), Radius = 0.5f,
                        Velocity = new Vector2(x: 2, y: 0),
                    },
                ],
            });
        }

        pushed.Points[^1].X.ShouldBeGreaterThan(expected: calm.Points[^1].X + 0.1f);
    }

    /// <summary>Cloth that nobody holds up lies on the ground and does not go through it.</summary>
    [Fact]
    public void Step_Floor_StopsTheCloth()
    {
        ClothSheet sheet = Hung();
        for (int step = 0; step < 240; step++)
        {
            sheet.Step(step: Air(step: step) with { Floor = 0.4f });
        }

        sheet.Points.ToArray().Max(selector: point => point.Y).ShouldBeLessThanOrEqualTo(expected: 0.4f);
    }

    /// <summary>
    /// A cloth that is thrown forward stops in front of the wearer and keeps its width: every column has a limit of
    /// its own under its place in the uppermost row.
    /// </summary>
    [Fact]
    public void Step_Front_StopsEveryColumnUnderItsOwnPlace()
    {
        ClothSheet sheet = Hung();
        for (int step = 0; step < 120; step++)
        {
            sheet.Carry(by: new Vector2(x: -8 / 120f, y: 0));
            sheet.Step(step: Air(step: step) with { Front = 0.05f });
        }

        for (int point = 0; point < sheet.Points.Length; point++)
        {
            sheet.Points[point].X.ShouldBeLessThanOrEqualTo(expected: sheet.Points[point % sheet.Shape.Columns].X
                    + 0.0501f);
        }

        (sheet.Points[^1].X - sheet.Points[^sheet.Shape.Columns].X).ShouldBeGreaterThan(expected: 0.3f);
    }

    /// <summary>A cloth that hangs anew at another place is still there and keeps its holes.</summary>
    [Fact]
    public void Hang_AnotherPlace_KeepsTheHoles()
    {
        ClothSheet sheet = Hung();
        sheet.Pierce(at: new Vector2(x: 0.35f, y: 0.55f), radius: 0.06f, velocity: Vector2.Zero).ShouldBeTrue();
        int torn = sheet.Torn;
        foreach (int pin in sheet.Shape.Pins)
        {
            sheet.Pin(point: pin, at: sheet.Shape.Points[pin] + new Vector2(x: 3, y: -1));
        }

        sheet.Hang();

        sheet.Torn.ShouldBe(expected: torn);
        Vector2.Distance(value1: sheet.Points[^1], value2: sheet.Shape.Points[^1] + new Vector2(x: 3, y: -1))
                .ShouldBeLessThan(expected: 0.001f);
    }

    /// <summary>
    /// The cloth of a body that lies is laid along the body: in the pose of its wearer and not below the held points.
    /// </summary>
    [Fact]
    public void Hang_PoseOfAWearer_LiesInThatPose()
    {
        ClothSheet sheet = Hung();
        Matrix3x2 lying = Matrix3x2.CreateRotation(radians: MathF.PI / 2)
                * Matrix3x2.CreateTranslation(position: new Vector2(x: 2, y: -0.1f));

        sheet.Hang(pose: lying);

        int last = sheet.Points.Length - 1;
        Vector2.Distance(value1: sheet.Points[last], value2: Vector2.Transform(position: sheet.Shape.Points[last],
                matrix: lying)).ShouldBeLessThan(expected: 0.001f);
    }

    /// <summary>
    /// A cloak that gets room for a backpack, or loses it, goes on as the old cut hung, with its holes and its motion.
    /// It has its new width at once and is not folded.
    /// </summary>
    [Theory]
    [InlineData(1.6f)]
    [InlineData(0.5f)]
    public void Replace_OtherWidth_GoesOnWithoutAFold(float share)
    {
        ClothSheet before = Hung();
        for (int step = 0; step < 240; step++)
        {
            before.Step(step: Air(step: step));
        }

        int middle = (4 * before.Shape.Columns) + 2;
        before.Pierce(at: (before.Points[middle] + before.Points[middle + before.Shape.Columns + 1]) / 2,
                radius: 0.06f, velocity: Vector2.Zero).ShouldBeTrue();
        var after = new ClothSheet(shape: before.Shape with
        {
            Points = [.. before.Shape.Points.Select(selector: point => point with { X = point.X * share })],
        }, settings: new ClothSettings());

        after.Replace(other: before);

        after.Torn.ShouldBe(expected: before.Torn);
        after.Points[^1].ShouldBe(expected: before.Points[^1]);
        for (int row = 0; row < after.Shape.Rows; row++)
        {
            int first = row * after.Shape.Columns;
            int last = first + after.Shape.Columns - 1;
            Vector2.Distance(value1: after.Points[first], value2: after.Points[last]).ShouldBe(
                    expected: share * Vector2.Distance(value1: before.Points[first], value2: before.Points[last]),
                    tolerance: 0.001);
        }

        Vector2 corner = after.Points[^after.Shape.Columns];
        after.Step(step: Air(step: 240));
        Vector2.Distance(value1: after.Points[^after.Shape.Columns], value2: corner).ShouldBeLessThan(expected: 0.1f);
    }

    /// <summary>
    /// A torn corner that lies far behind a walker does not pull the hem back when a backpack is put on or taken off.
    /// </summary>
    [Theory]
    [InlineData(1.6f)]
    [InlineData(0.5f)]
    public void Replace_ScrapFarBehind_LeavesTheHemWhereItHangs(float share)
    {
        ClothSheet before = Hung();
        before.Pierce(at: (before.Points[^1] + before.Points[^(before.Shape.Columns + 2)]) / 2, radius: 0.06f,
                velocity: Vector2.Zero).ShouldBeTrue();
        for (int step = 0; step < 540; step++)
        {
            before.Carry(by: new Vector2(x: 0.03f, y: 0));
            before.Step(step: Air(step: step));
        }

        Vector2.Distance(value1: before.Points[^1], value2: before.Points[^3]).ShouldBeGreaterThan(expected: 3);
        var after = new ClothSheet(shape: before.Shape with
        {
            Points = [.. before.Shape.Points.Select(selector: point => point with { X = point.X * share })],
        }, settings: new ClothSettings());

        after.Replace(other: before);

        after.Points[^1].ShouldBe(expected: before.Points[^1]);
        float fading = before.Presence(point: before.Points.Length - 1);
        fading.ShouldBeInRange(from: 0.1f, to: 0.9f);
        after.Presence(point: after.Points.Length - 1).ShouldBe(expected: fading);
        for (int column = 3; column <= before.Shape.Columns; column++)
        {
            Vector2.Distance(value1: after.Points[^column], value2: before.Points[^column]).ShouldBeLessThan(
                    expected: 0.5f);
        }
    }

    /// <summary>
    /// A frame is cut into steps of at most 1/120 second. A long stop counts as a tenth of a second, and no time gives
    /// no step.
    /// </summary>
    [Theory]
    [InlineData(1 / 60.0, 2, 1 / 120.0)]
    [InlineData(1 / 144.0, 1, 1 / 144.0)]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 0, 0)]
    [InlineData(5, 12, 1 / 120.0)]
    public void Divide_FrameTime_GivesShortSteps(double seconds, int count, double each)
    {
        (int actual, float length) = ClothStep.Divide(seconds: seconds);

        actual.ShouldBe(expected: count);
        ((double)length).ShouldBe(expected: each, tolerance: 1e-6);
    }

    private static readonly ClothSettings _still = new() { Drag = 1, Flutter = 0 };

    private static ClothSheet Hung(ClothSettings? settings = null)
    {
        return new ClothSheet(shape: ClothShape.Of(picture: [.. Enumerable.Repeat(element: "######", count: 10)],
                cell: 0.1f, pins: [0, 1, 2, 3, 4, 5, 6]), settings: settings ?? new ClothSettings());
    }

    private static ClothStep Air(int step)
    {
        return new ClothStep { Seconds = 1 / 120f, Time = step / 120.0 };
    }
}
