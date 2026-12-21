using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Layer = KingdomZombies.Foundation.Camp.Cues.CampArtLayer;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the realistic world proportions of specification 17.3 against the packaged art, without Godot: next to the
/// unchanged 2 u survivor (about 1.75 m) the tier 2 and 3 main hall is drawn 8 u wide and 3.875 u tall on the ground
/// line with a door of about 2 m, its chest, crates and fire are drawn on their own at the prop scale with the chest
/// inside the 4 u stash reach, and every other structure part keeps its authored size.
/// </summary>
[Trait("Tier", "1")]
public sealed class WorldProportionTests
{
    /// <summary>
    /// A completed main building keeps its baked part key (the frames.ndjson evidence) but draws the facade, the
    /// crates, the fire and the closed chest of its tier's sourceComposition, with the damage suffix on the facade
    /// and the crates; tier 1 has no hall, only its crates, fire and chest.
    /// </summary>
    [Fact]
    public void MainBuilding_Completed_ComposesItsParts()
    {
        Art art = Phase07WorldCueTests.Packaged();
        (int Tier, double Health, string Key, string[] Layers)[] cases =
        [
            (2, 1000, "tier-2-intact", ["wood", "boxes", "fire", "chest-closed"]),
            (3, 1000, "tier-3-intact", ["metal", "boxes", "fire", "chest-closed"]),
            (2, 300, "tier-2-damage-heavy", ["wood-damage-heavy", "boxes-damage-heavy", "fire", "chest-closed"]),
            (3, 500, "tier-3-damage-light", ["metal-damage-light", "boxes-damage-light", "fire", "chest-closed"]),
            (1, 1000, "tier-1-intact", ["boxes", "fire", "chest-closed"]),
        ];
        foreach ((int tier, double health, string key, string[] keys) in cases)
        {
            CampArtPart part = art.Structure(site: MainRow(tier: tier, state: "Completed", health: health))
                    .ShouldNotBeNull();
            (part.Pack, part.Key).ShouldBe(expected: (Art.MainBuildings, key));
            ImmutableArray<Layer> layers = CampArtLayout.Layers(model: art.Model, part: part);
            layers.Select(selector: layer => layer.Key).ShouldBe(expected: keys, customMessage: key);
            layers.Select(selector: layer => layer.Pack).Distinct(comparer: StringComparer.Ordinal).ShouldBe(
                    expected: [Art.MainBuildings]);
        }
    }

    /// <summary>
    /// The hall facade is drawn at 1 world px per art px (half its former size): 128 × 62 world px, that is 8 u wide
    /// and 3.875 u tall, centred on the main X with its bottom on the ground line.
    /// </summary>
    [Fact]
    public void MainBuilding_Facade_StandsOnTheGroundAtHallScale()
    {
        Art art = Phase07WorldCueTests.Packaged();
        foreach (int tier in new[] { 2, 3 })
        {
            Layer facade = Layers(art: art, tier: tier)[0];
            Near(actual: facade.Scale, expected: 1.0);
            Near(actual: facade.X, expected: -64);
            Near(actual: facade.Y, expected: -62);
            Near(actual: facade.Width, expected: 128);
            Near(actual: facade.Height, expected: 62);
            Near(actual: facade.Y + facade.Height, expected: 0);
            Near(actual: facade.Width / FoundationSpectator.PixelsPerUnit, expected: 8);
            Near(actual: facade.Height / FoundationSpectator.PixelsPerUnit, expected: 3.875);
        }
    }

    /// <summary>
    /// The crates, the fire and the chest are drawn at 0.7 world px per art px, each standing on the ground line at
    /// its canvas position scaled by the hall factor about the canvas centre.
    /// </summary>
    [Fact]
    public void MainBuilding_Props_StandOnTheGroundAtPropScale()
    {
        Art art = Phase07WorldCueTests.Packaged();
        ImmutableArray<Layer> hall = Layers(art: art, tier: 2);
        Layer boxes = Find(layers: hall, key: "boxes");
        Layer fire = Find(layers: hall, key: "fire");
        Layer chest = Find(layers: hall, key: "chest-closed");
        Near(actual: boxes.X, expected: -73.8);
        Near(actual: boxes.Y, expected: -14);
        Near(actual: fire.X, expected: -11.9);
        Near(actual: fire.Y, expected: -11.2);
        Near(actual: chest.X, expected: 53.45);
        Near(actual: chest.Y, expected: -13.3);
        Near(actual: chest.Width, expected: 16.1);
        Near(actual: chest.Height, expected: 13.3);
        Layer camp = Find(layers: Layers(art: art, tier: 1), key: "boxes");
        Near(actual: camp.X, expected: -71.8);
        Near(actual: camp.Y, expected: -14);
        foreach (Layer prop in hall.Skip(count: 1).Concat(second: Layers(art: art, tier: 1)))
        {
            Near(actual: prop.Scale, expected: 0.7);
            Near(actual: prop.Y + prop.Height, expected: 0);
        }
    }

    /// <summary>
    /// The chest's centre is 61.5 world px (3.84 u) from the main X, inside the unchanged 4 u stash reach
    /// (inventory.json mainBuildingUnits); before 17.3 it was drawn 7.7 u out, beyond the reach.
    /// </summary>
    [Fact]
    public void MainBuilding_Chest_IsInsideTheStashReach()
    {
        Art art = Phase07WorldCueTests.Packaged();
        foreach (int tier in new[] { 1, 2, 3 })
        {
            Layer chest = Find(layers: Layers(art: art, tier: tier), key: "chest-closed");
            double centre = chest.X + (chest.Width / 2);
            Near(actual: centre, expected: 61.5);
            double subunits = centre / FoundationSpectator.PixelsPerUnit * 1000;
            subunits.ShouldBeLessThanOrEqualTo(expected: art.StructureReach(id: "main", main: true));
            art.StructureReach(id: "main", main: true).ShouldBe(expected: 4000);
        }
    }

    /// <summary>
    /// The measured door openings (wood 36, metal 38 art px) at the hall scale are 2.25 u and 2.375 u: at least the
    /// 2 u survivor and at most 2.4 m (2.743 u).
    /// </summary>
    [Fact]
    public void MainBuilding_Door_IsAboutTwoMetres()
    {
        Art art = Phase07WorldCueTests.Packaged();
        (int Tier, int Door, double Units)[] doors = [(2, WoodDoorArtPixels, 2.25), (3, MetalDoorArtPixels, 2.375)];
        foreach ((int tier, int door, double units) in doors)
        {
            double height = door * Layers(art: art, tier: tier)[0].Scale / FoundationSpectator.PixelsPerUnit;
            Near(actual: height, expected: units);
            height.ShouldBeGreaterThanOrEqualTo(expected: 2);
            height.ShouldBeLessThanOrEqualTo(expected: 2.4 / MetresPerUnit);
        }
    }

    /// <summary>
    /// TopPixels measures the tallest drawn layer: the composed hall 62, tier 1's crates 14, a main frame 88 at the
    /// hall scale, tier 3 rubble 88 as one layer at (-80, -88), tier 1 rubble 62 at the prop scale; wall and tower
    /// parts keep one layer at 2 world px per art px about their DT-10 anchor.
    /// </summary>
    [Fact]
    public void TopPixels_MeasuresTheTallestDrawnLayer()
    {
        Art art = Phase07WorldCueTests.Packaged();
        art.TopPixels(site: MainRow(tier: 2, state: "Completed", health: 1000)).ShouldBe(expected: 62);
        art.TopPixels(site: MainRow(tier: 3, state: "Completed", health: 1000)).ShouldBe(expected: 62);
        art.TopPixels(site: MainRow(tier: 1, state: "Completed", health: 1000)).ShouldBe(expected: 14);
        CampCueSite frame = MainRow(tier: 2, state: "Frame", health: 1000);
        art.Structure(site: frame).ShouldNotBeNull().Key.ShouldBe(expected: "main-2-frame");
        art.TopPixels(site: frame).ShouldBe(expected: 88);
        CampCueSite ruin = MainRow(tier: 3, state: "Destroyed", health: 0);
        CampArtPart rubble = art.Structure(site: ruin).ShouldNotBeNull();
        rubble.Key.ShouldBe(expected: "tier-3-defeated");
        Layer single = CampArtLayout.Layers(model: art.Model, part: rubble).ShouldHaveSingleItem();
        Near(actual: single.Scale, expected: 1.0);
        Near(actual: single.X, expected: -80);
        Near(actual: single.Y, expected: -88);
        art.TopPixels(site: ruin).ShouldBe(expected: 88);
        art.TopPixels(site: MainRow(tier: 1, state: "Destroyed", health: 0)).ShouldBe(expected: 62);
        foreach (string kind in new[] { "Wall", "Tower" })
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                CampCueSite site = MainRow(tier: tier, state: "Completed", health: 1000) with
                {
                    Kind = kind,
                    Id = kind,
                };
                CampArtPart part = art.Structure(site: site).ShouldNotBeNull();
                Layer layer = CampArtLayout.Layers(model: art.Model, part: part).ShouldHaveSingleItem();
                int height = art.Region(pack: part.Pack, key: part.Key).ShouldNotBeNull().Height;
                Near(actual: layer.Scale, expected: 2);
                Near(actual: layer.X, expected: -part.AnchorX * 2);
                Near(actual: layer.Y, expected: -part.AnchorY * 2);
                art.TopPixels(site: site).ShouldBe(expected: height * 2);
            }
        }
    }

    private const int WoodDoorArtPixels = 36;
    private const int MetalDoorArtPixels = 38;
    private const double MetresPerUnit = 0.875;
    private const double Tolerance = 1e-6;

    private static ImmutableArray<Layer> Layers(Art art, int tier)
    {
        CampArtPart part = art.Structure(site: MainRow(tier: tier, state: "Completed", health: 1000)).ShouldNotBeNull();
        return CampArtLayout.Layers(model: art.Model, part: part);
    }

    private static CampCueSite MainRow(int tier, string state, double health)
    {
        return new CampCueSite(id: "main", kind: "Main", x: 0, tier: tier, state: state, health: health,
                maximum: 1000, order: null, orderTier: null, workDone: null, workTotal: null, workers: 0,
                waiting: null);
    }

    private static Layer Find(ImmutableArray<Layer> layers, string key)
    {
        return layers.Single(predicate: layer => StringComparer.Ordinal.Equals(x: layer.Key, y: key));
    }

    private static void Near(double actual, double expected)
    {
        actual.ShouldBe(expected: expected, tolerance: Tolerance);
    }
}
