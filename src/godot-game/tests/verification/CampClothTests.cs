using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Cloth;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>What hangs in the camp, the wind over it, its wear, and the arrows that go through it.</summary>
[Trait("Tier", "1")]
public sealed class CampClothTests
{
    /// <summary>Two flags fly on a standing main building, each held along its pole, beside four pieces of washing.
    /// </summary>
    [Fact]
    public void Pieces_StandingMainBuilding_HasTwoFlagsAndTheWashing()
    {
        ImmutableArray<CampCueSite> sites = [Hall(health: 100)];
        ImmutableArray<Vector2> poles = CampClothPlan.Poles(sites: sites, top: _ => 5);

        ImmutableArray<CampClothPiece> pieces = CampClothPlan.Pieces(sites: sites, poles: poles);

        poles.ShouldBe(expected: [new Vector2(x: -1.5f, y: -5), new Vector2(x: 5.5f, y: -5)]);
        pieces.Select(selector: piece => (piece.Id, piece.Kind)).ShouldBe(expected:
        [
            ("Flag1", CampClothKind.Flag), ("Flag2", CampClothKind.Flag), ("Sheet", CampClothKind.Washing),
            ("Shirt", CampClothKind.Washing), ("Trousers", CampClothKind.Washing), ("Towel", CampClothKind.Washing),
        ]);
        pieces.ShouldAllBe(elementPredicate: piece => piece.Colours.Length == piece.Shape.Cells.Length
                && piece.Shape.Pins.Length > 0 && piece.Wear < 0.001);
        ClothShape cut = pieces[0].Shape;
        cut.Pins.ShouldAllBe(elementPredicate: pin => cut.Points[pin].X > -0.001f);
        cut.Points.Min(selector: point => point.X).ShouldBeLessThan(expected: -0.5f);
    }

    /// <summary>Without a standing main building only the washing hangs there.</summary>
    [Theory]
    [InlineData("Main", "Building")]
    [InlineData("Barracks", "Completed")]
    public void Poles_NoStandingMainBuilding_HasNoFlag(string kind, string state)
    {
        ImmutableArray<CampCueSite> sites = [Hall(health: 100) with { Kind = kind, State = state }];
        ImmutableArray<Vector2> poles = CampClothPlan.Poles(sites: sites, top: _ => 5);

        poles.ShouldBeEmpty();
        CampClothPlan.Pieces(sites: sites, poles: poles).ShouldAllBe(elementPredicate: piece =>
                piece.Kind == CampClothKind.Washing);
    }

    /// <summary>A damaged building has worn flags, and more damage never brings cloth back.</summary>
    [Fact]
    public void Lost_MoreWear_KeepsTheHolesOfLess()
    {
        ImmutableArray<CampCueSite> sites = [Hall(health: 40)];
        CampClothPiece flag = CampClothPlan.Pieces(sites: sites, poles: CampClothPlan.Poles(sites: sites,
                top: _ => 5))[0];
        flag.Wear.ShouldBe(expected: 0.6, tolerance: 0.001);
        ClothWear.Lost(shape: flag.Shape, share: 0, seed: 1).ShouldBeEmpty();
        ImmutableArray<int> before = [];
        for (double share = 0.1; share <= 1; share += 0.1)
        {
            ImmutableArray<int> lost = ClothWear.Lost(shape: flag.Shape, share: share, seed: 1);
            before.Except(second: lost).ShouldBeEmpty();
            before = lost;
        }

        before.Length.ShouldBeInRange(from: flag.Shape.Cells.Length / 3, to: flag.Shape.Cells.Length * 9 / 10);
    }

    /// <summary>
    /// The wind always blows to the left, swells to gusts and falls to a breeze within every minute, and never jumps.
    /// </summary>
    [Fact]
    public void Wind_TenMinutes_SwellsAndFallsToTheLeft()
    {
        for (int minute = 0; minute < 10; minute++)
        {
            float[] blows = [.. Enumerable.Range(start: 0, count: 1200).Select(selector: index => ClothWind.At(
                    place: Vector2.Zero, seconds: (minute * 60) + (index / 20.0), flutter: 0).X)];
            blows.Max().ShouldBeInRange(from: -1, to: -0.3f);
            blows.Min().ShouldBeInRange(from: -4, to: -2.6f);
            blows.Zip(second: blows.Skip(count: 1), resultSelector: (one, next) => Math.Abs(value: next - one)).Max()
                    .ShouldBeLessThan(expected: 0.15f);
        }
    }

    /// <summary>The washing hangs on the line between its posts, and the line stays above the heads.</summary>
    [Fact]
    public void OnLine_AnyMoment_HangsBetweenThePosts()
    {
        for (int second = 0; second < 60; second++)
        {
            foreach (float x in new[] { CampClothPlan.LineLeft, CampClothPlan.LineRight })
            {
                CampClothPlan.OnLine(x: x, seconds: second).ShouldBe(expected: new Vector2(x: x,
                        y: -CampClothPlan.LineHeight));
            }

            CampClothPlan.OnLine(x: (CampClothPlan.LineLeft + CampClothPlan.LineRight) / 2, seconds: second).Y
                    .ShouldBeInRange(from: -CampClothPlan.LineHeight - 0.1f, to: -CampClothPlan.LineHeight + 0.2f);
        }
    }

    /// <summary>
    /// An arrow tears one hole in a cloth however many frames it needs to cross it. Another arrow tears another one,
    /// and an arrow that passes above tears none.
    /// </summary>
    [Fact]
    public void Fly_ArrowThroughAFlag_TearsOneHole()
    {
        ImmutableArray<CampCueSite> sites = [Hall(health: 100)];
        CampClothPiece flag = CampClothPlan.Pieces(sites: sites, poles: CampClothPlan.Poles(sites: sites,
                top: _ => 5))[0];
        var sheet = new ClothSheet(shape: flag.Shape, settings: flag.Settings);
        var arrows = new CampClothArrows();

        Cross(arrows: arrows, sheet: sheet, arrow: 7, height: -1).ShouldBe(expected: 0);
        sheet.Torn.ShouldBe(expected: 0);
        Cross(arrows: arrows, sheet: sheet, arrow: 8, height: 0.35f).ShouldBe(expected: 1);
        int torn = sheet.Torn;
        torn.ShouldBeGreaterThan(expected: 0);
        Cross(arrows: arrows, sheet: sheet, arrow: 8, height: 0.35f).ShouldBe(expected: 0);
        Cross(arrows: arrows, sheet: sheet, arrow: 9, height: 0.6f).ShouldBe(expected: 1);
        sheet.Torn.ShouldBeGreaterThan(expected: torn);
        arrows.Keep(flying: new HashSet<long>());
        Cross(arrows: arrows, sheet: sheet, arrow: 8, height: 0.2f).ShouldBe(expected: 1);
    }

    private static int Cross(CampClothArrows arrows, ClothSheet sheet, long arrow, float height)
    {
        int holes = 0;
        for (int frame = 0; frame < 12; frame++)
        {
            var from = new Vector2(x: -2 + (frame * 0.25f), y: height);
            holes += arrows.Fly(arrow: arrow, cloth: "Flag1", sheet: sheet, from: from, to: from
                    + new Vector2(x: 0.25f, y: 0), velocity: new Vector2(x: 15, y: 0)) ? 1 : 0;
        }

        return holes;
    }

    private static CampCueSite Hall(double health)
    {
        return new CampCueSite(id: "site.main", kind: "Main", side: "Center", x: 2000, tier: 1, state: "Completed",
                health: health, maximum: 100, order: null, orderTier: null, workDone: null, workTotal: null,
                workers: 0, waiting: null);
    }
}
