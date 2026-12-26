using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Layer = KingdomZombies.Foundation.Camp.Cues.CampArtLayer;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the realistic world proportions of specification 17.3 against the packaged art, without Godot: next to the
/// unchanged 2 u survivor (about 1.75 m) the tier 2 and 3 main hall is drawn 8 u wide and 3.875 u tall on the ground
/// line with a door of about 2 m, its chest, crates and fire are drawn on their own at the prop scale with the chest
/// inside the 4 u stash reach, and every other structure part keeps its authored size. Camp archers are
/// survivors whose arrow leaves at the character release height, and the tier 3 main-building archers stand on tower-1
/// platforms;
/// stumps, berry bushes, rabbits, deer and their carcasses are drawn at real size with their base on the ground, and
/// an animal's arrow box follows its drawn size.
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
        Art art = CampWorldCueTests.Packaged();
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
        Art art = CampWorldCueTests.Packaged();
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
        Art art = CampWorldCueTests.Packaged();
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
        Art art = CampWorldCueTests.Packaged();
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
        Art art = CampWorldCueTests.Packaged();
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
    /// hall scale, tier 3 rubble 88 as one layer at (-80, -88), tier 1 rubble 11 (its crates' rubble at the prop
    /// scale); wall and tower parts keep one layer at 2 world px per art px about their DT-10 anchor, and the
    /// barracks, the sawmill and the workshop have one layer at 1 world px per art px about their own anchor.
    /// </summary>
    [Fact]
    public void TopPixels_MeasuresTheTallestDrawnLayer()
    {
        Art art = CampWorldCueTests.Packaged();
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
        art.TopPixels(site: MainRow(tier: 1, state: "Destroyed", health: 0)).ShouldBe(expected: 11);
        foreach ((string kind, int levels, int scale) in new[]
        {
            ("Wall", 3, 2), ("Tower", 3, 2), ("Barracks", 3, 1), ("Sawmill", 3, 1), ("Workshop", 1, 1),
        })
        {
            for (int tier = 1; tier <= levels; tier++)
            {
                CampCueSite site = MainRow(tier: tier, state: "Completed", health: 1000) with
                {
                    Kind = kind,
                    Id = kind,
                };
                CampArtPart part = art.Structure(site: site).ShouldNotBeNull();
                ImmutableArray<Layer> layers = CampArtLayout.Layers(model: art.Model, part: part);
                Layer layer = kind is "Wall" or "Tower" ? layers[0] : layers.ShouldHaveSingleItem();
                int height = art.Region(pack: part.Pack, key: part.Key).ShouldNotBeNull().Height;
                Near(actual: layer.Scale, expected: scale);
                Near(actual: layer.X, expected: -part.AnchorX * scale);
                Near(actual: layer.Y, expected: -part.AnchorY * scale);
                art.TopPixels(site: site).ShouldBe(expected: height * scale);
            }
        }
    }

    /// <summary>
    /// The wall and tower art is authored for the right side of the camp, looking away from it. A left wall or tower
    /// is the same part mirrored about its ground anchor in every state (marker, frame, tier and ruin), so it looks
    /// away from the camp as well; a right one, the main building and the camp buildings are drawn as authored.
    /// </summary>
    [Fact]
    public void Structures_OnTheLeft_AreDrawnMirrored()
    {
        Art art = CampWorldCueTests.Packaged();
        (int Tier, string State)[] states =
        [
            (0, "Unbuilt"), (0, "Frame"), (1, "Completed"), (2, "Completed"), (3, "Completed"), (2, "Destroyed"),
        ];
        foreach (string kind in new[] { "Wall", "Tower" })
        {
            foreach ((int tier, string state) in states)
            {
                CampArtPart right = art.Structure(site: Defense(kind: kind, side: "Right", tier: tier, state: state))
                        .ShouldNotBeNull();
                CampArtPart left = art.Structure(site: Defense(kind: kind, side: "Left", tier: tier, state: state))
                        .ShouldNotBeNull();
                string detail = kind + " " + state + " " + tier.ToString(provider: CultureInfo.InvariantCulture);
                right.Mirrored.ShouldBeFalse(customMessage: detail);
                (left.Key, left.AnchorX, left.AnchorY, left.Mirrored).ShouldBe(
                        expected: (right.Key, right.AnchorX, right.AnchorY, true), customMessage: detail);
                ImmutableArray<Layer> away = CampArtLayout.Layers(model: art.Model, part: right);
                ImmutableArray<Layer> flipped = CampArtLayout.Layers(model: art.Model, part: left);
                flipped.Length.ShouldBe(expected: away.Length, customMessage: detail);
                foreach ((Layer authored, Layer mirrored) in away.Zip(second: flipped))
                {
                    authored.Mirrored.ShouldBeFalse(customMessage: detail);
                    mirrored.Mirrored.ShouldBeTrue(customMessage: detail);
                    Near(actual: mirrored.X, expected: -(authored.X + authored.Width));
                    Near(actual: mirrored.Y, expected: authored.Y);
                    Near(actual: mirrored.Width, expected: authored.Width);
                    Near(actual: mirrored.Scale, expected: authored.Scale);
                }
            }
        }

        Layers(art: art, tier: 2).Any(predicate: layer => layer.Mirrored).ShouldBeFalse();
        art.Structure(site: Defense(kind: "Barracks", side: "Left", tier: 1, state: "Completed")).ShouldNotBeNull()
                .Mirrored.ShouldBeFalse();
    }

    /// <summary>
    /// Destroyed tier 1 keeps its baked part key but draws its crates' rubble at the prop scale, centred where the
    /// intact crates stood and standing on the ground line, so the ruin does not jump when tier 1 falls.
    /// </summary>
    [Fact]
    public void MainBuilding_TierOneRubble_LiesWhereItsCratesStood()
    {
        Art art = CampWorldCueTests.Packaged();
        CampArtPart ruin = art.Structure(site: MainRow(tier: 1, state: "Destroyed", health: 0)).ShouldNotBeNull();
        (ruin.Pack, ruin.Key).ShouldBe(expected: (Art.MainBuildings, "tier-1-defeated"));
        Layer rubble = CampArtLayout.Layers(model: art.Model, part: ruin).ShouldHaveSingleItem();
        Layer crates = Find(layers: Layers(art: art, tier: 1), key: "boxes");
        rubble.Key.ShouldBe(expected: "boxes-rubble");
        Near(actual: rubble.Scale, expected: crates.Scale);
        Near(actual: rubble.X + (rubble.Width / 2), expected: crates.X + (crates.Width / 2));
        Near(actual: rubble.Y + rubble.Height, expected: 0);
    }

    /// <summary>
    /// The scale table: the hall, its rubble and the main frames at 0.5; the chest, crates, fire and tier 1 rubble at
    /// 0.35; berry layers at 0.625; the scaffold, walls, towers, trees, the fruit tree and the portal
    /// keep 1; rabbits 0.25 and deer 0.625; every factor at least 0.2.
    /// </summary>
    [Fact]
    public void Scale_Table_GivesEachPartItsFactor()
    {
        (string Pack, string Key, double Factor)[] parts =
        [
            (Art.MainBuildings, "wood", 0.5), (Art.MainBuildings, "metal-damage-heavy", 0.5),
            (Art.MainBuildings, "tier-2-defeated", 0.5), (Art.Defenses, "main-3-frame", 0.5),
            (Art.Environment, "stump", 0.5), (Art.MainBuildings, "chest-closed", 0.35),
            (Art.MainBuildings, "boxes-rubble", 0.35), (Art.MainBuildings, "fire", 0.35),
            (Art.MainBuildings, "tier-1-defeated", 0.35), (Art.Environment, "berry-base", 0.625),
            (Art.Environment, "berry-stock-2", 0.625),
            (Art.MainBuildings, "scaffold", 1), (Art.Defenses, "wall-3", 1), (Art.Defenses, "tower-2", 1),
            (Art.Environment, "trunk-oak", 1), (Art.Environment, "fruit-base", 1),
            (Art.Environment, "portal-back", 1),
        ];
        foreach ((string pack, string key, double factor) in parts)
        {
            CampArtScale.Of(pack: pack, key: key).ShouldBe(expected: factor, tolerance: Tolerance,
                    customMessage: pack + "/" + key);
            CampArtScale.Of(pack: pack, key: key).ShouldBeGreaterThanOrEqualTo(expected: 0.2);
        }

        CampArtScale.Species(species: "rabbit").ShouldBe(expected: 0.25, tolerance: Tolerance);
        CampArtScale.Species(species: "deer").ShouldBe(expected: 0.625, tolerance: Tolerance);
        double[] factors =
        [
            CampArtScale.Hall, CampArtScale.Prop, CampArtScale.Stump, CampArtScale.Bush,
            CampArtScale.Rabbit, CampArtScale.Deer,
        ];
        factors.ShouldAllBe(elementPredicate: factor => factor >= 0.2);
    }

    /// <summary>
    /// A camp archer is drawn as a survivor standing at its post, and Core releases its arrow at the character release
    /// height above those feet: the tier 3 main-building archers, which stand on tower-1 watch platforms at their
    /// ±11 u posts, and the socket archers of every tower tier, which have no platform.
    /// </summary>
    [Fact]
    public void Archers_ReleaseAboveTheirDrawnFeet()
    {
        Art art = CampWorldCueTests.Packaged();
        FoundationSession main = CampOrderTests.Plain();
        CampAttachmentTests.Building(session: main, tier: 3);
        CampCueSite hall = MainRow(tier: 3, state: "Completed", health: 1000) with
        {
            X = CampAttachmentTests.MainX,
        };
        ImmutableArray<GuardMount> mounts = CampGuardTests.Mounts(session: main);
        mounts.Length.ShouldBe(expected: 2);
        foreach (GuardMount mount in mounts)
        {
            CampGuardPost post = ReleasesAboveFeet(art: art, session: main, mount: mount, site: hall);
            Math.Abs(value: post.X - CampAttachmentTests.MainX).ShouldBe(expected: 11_000m);
            CampArtPart platform = post.Platform.ShouldNotBeNull();
            (platform.Pack, platform.Key, platform.AnchorX, platform.AnchorY).ShouldBe(
                    expected: (Art.Defenses, "tower-1", 22, 48));
        }

        foreach (int tier in new[] { 1, 2, 3 })
        {
            FoundationSession session = CampOrderTests.Plain();
            CampGuardTests.Tower(session: session, id: TowerId, x: CampGuardTests.TowerX, tier: tier);
            CampCueSite tower = MainRow(tier: tier, state: "Completed", health: 1000) with
            {
                Id = TowerId,
                Kind = "Tower",
                X = CampGuardTests.TowerX,
            };
            ImmutableArray<GuardMount> sockets = CampGuardTests.Mounts(session: session);
            sockets.Length.ShouldBe(expected: tier);
            foreach (GuardMount mount in sockets)
            {
                ReleasesAboveFeet(art: art, session: session, mount: mount, site: tower).Platform.ShouldBeNull();
            }
        }
    }

    /// <summary>
    /// A berry bush scales about its base's bottom-centre and keeps its base on the ground; the fruit tree and the
    /// portal keep their authored map positions × 2.
    /// </summary>
    [Fact]
    public void Plants_ScaleAboutTheirBase()
    {
        Art art = CampWorldCueTests.Packaged();
        ImmutableArray<string> bush = art.Plant(row: JsonSerializer.SerializeToElement(value: new
        {
            Id = "left.berry.1",
            Food = "berries",
            X = -10_000L,
            Stock = 1000L,
        }));
        bush.Length.ShouldBeGreaterThan(expected: 1);
        ImmutableArray<Layer> layers = CampArtLayout.Nodes(model: art.Model, ids: bush);
        Layer bushBase = layers[0];
        bushBase.Key.ShouldBe(expected: "berry-base");
        Near(actual: bushBase.X, expected: -178.75);
        Near(actual: bushBase.Y, expected: -25);
        Near(actual: bushBase.Scale, expected: 1.25);
        Near(actual: bushBase.Y + bushBase.Height, expected: 0);
        Near(actual: layers[1].X, expected: -168.75);
        Near(actual: layers[1].Y, expected: -20);
        Layer fruit = CampArtLayout.Nodes(model: art.Model, ids: ["left.fruit.1.base"]).ShouldHaveSingleItem();
        (fruit.X, fruit.Y, fruit.Scale).ShouldBe(expected: (-352d, -208d, 2d));
        Layer portal = CampArtLayout.Nodes(model: art.Model, ids: ["right.portal.1.0", "right.portal.1.1"])[0];
        (portal.X, portal.Y, portal.Scale).ShouldBe(expected: (1556d, -136d, 2d));
        CampArtLayout.Nodes(model: art.Model, ids: []).ShouldBeEmpty();
    }

    /// <summary>
    /// Rabbits and their carcasses carry the 0.25 factor and deer and theirs 0.625, standing and moving; an inactive
    /// portal's ruin sprite keeps factor 1.
    /// </summary>
    [Fact]
    public void Wildlife_CarriesItsSpeciesFactor()
    {
        Art art = CampWorldCueTests.Packaged();
        foreach ((string id, string species, double factor) in new[] { ("w1", "rabbit", 0.25), ("w2", "deer", 0.625) })
        {
            CampArtSprite standing = art.Animal(row: Animal(id: id, species: species, x: -40_000), elapsed: 0);
            standing.Clip.ShouldBeNull();
            Near(actual: standing.Factor, expected: factor);
            CampArtSprite moving = art.Animal(row: Animal(id: id, species: species, x: -39_000), elapsed: 1000);
            moving.Clip.ShouldNotBeNull();
            Near(actual: moving.Factor, expected: factor);
        }

        Near(actual: art.Carcass(lootId: "carcass.right.wildlife.1.d1.rabbit.1").ShouldNotBeNull().Factor,
                expected: 0.25);
        Near(actual: art.Carcass(lootId: "carcass.left.wildlife.1.d3.deer.2").ShouldNotBeNull().Factor,
                expected: 0.625);
        CampArtSprite ruin = art.Portal(row: JsonSerializer.SerializeToElement(value: new
        {
            Id = "right.portal.1",
            X = 100_000,
            Health = 0,
            Maximum = 2500,
            DestroyedAt = 5000,
        })).Ruin.ShouldNotBeNull();
        Near(actual: ruin.Factor, expected: 1);
    }

    /// <summary>A cleared clearing measures its stump at its factor (20 world px), an intact one its trees.</summary>
    [Fact]
    public void Clearing_StumpTopFollowsItsFactor()
    {
        Art art = CampWorldCueTests.Packaged();
        CampCueSite cleared = MainRow(tier: 0, state: "Completed", health: 1000) with
        {
            Id = ClearingId,
            Kind = "Clearing",
        };
        art.TopPixels(site: cleared).ShouldBe(expected: 20);
        int trees = art.Model.Clearings[ClearingId].Top;
        art.TopPixels(site: cleared with { State = "Unbuilt" }).ShouldBe(expected: trees * 2);
    }

    /// <summary>
    /// An animal's arrow box follows its drawn size (specification 17.3): a rabbit 0.4 u wide and 0.4 u tall, a deer
    /// 2 u wide and 1.5 u tall; any other species fails closed with WILDLIFE_SPECIES.
    /// </summary>
    [Fact]
    public void AnimalBox_SizeFollowsTheDrawnSpecies()
    {
        CampWildlifeResources.BoxSize(species: "rabbit").ShouldBe(expected: (200L, 400L));
        CampWildlifeResources.BoxSize(species: "deer").ShouldBe(expected: (1000L, 1500L));
        Should.Throw<InvalidOperationException>(actual: () => CampWildlifeResources.BoxSize(species: "wolf"))
                .Message.ShouldBe(expected: "WILDLIFE_SPECIES wolf");
    }

    /// <summary>
    /// An animal's arrow box is centred on its X and rises from the ground contact by its species' size.
    /// </summary>
    [Fact]
    public void AnimalBox_StandsOnTheGroundCentredOnTheAnimal()
    {
        FoundationSession session = CampWildlifeTests.Authored();
        session.Step(elapsedMilliseconds: 0);
        RunWorld world = CampSeamTests.Root(session: session).World;
        decimal ground = world.Origin.Y + world.GroundContactSubunits;
        (string Species, decimal X, decimal HalfWidth, decimal Height)[] cases =
        [
            ("rabbit", -12_000m, 200m, 400m), ("deer", 9_500m, 1000m, 1500m),
        ];
        foreach ((string species, decimal x, decimal halfWidth, decimal height) in cases)
        {
            var animal = new CampAnimal(id: "w." + species, species: species, zone: "left.wildlife.1", day: 1, x: x,
                    facing: 1, health: 10);
            CampWildlifeResources.Box(world: world, animal: animal).ShouldBe(expected: (x - halfWidth, ground,
                    x + halfWidth, ground + height), customMessage: species);
        }
    }

    /// <summary>
    /// A player shot aimed at the middle of the smaller rabbit box and of the larger deer box, as a hunter aims, hits
    /// the animal. HuntDuty itself is covered by CampHuntTests and the camp.headless.hunting case.
    /// </summary>
    [Fact]
    public void AnimalBox_ShotAtBoxCentre_Hits()
    {
        foreach (string animalId in new[] { "left.wildlife.1.d1.rabbit.1", "left.wildlife.1.d1.deer.1" })
        {
            FoundationSession session = CampWildlifeTests.Hunting();
            CampWildlifeTests.Place(session: session, animalId: animalId, x: -11_000);
            CampWildlifeTests.Shoot(session: session, sequence: 1).Status
                    .ShouldBe(expected: CombatStatus.Accepted);
            session.Step(elapsedMilliseconds: 500);
            ProjectileImpact impact = CampSeamTests.Root(session: session).Combat.Impacts.ShouldHaveSingleItem();
            (impact.Kind, impact.TargetId).ShouldBe(expected: (ProjectileKind.Wildlife, animalId));
        }
    }

    /// <summary>
    /// A deer's 1.5 u box stays below the 1.6 u character release height (specification 17.3): the arrow of a hunter
    /// to a point beyond the deer at the release height flies over it, while an arrow that descends toward a point
    /// 1 u above the ground beyond the deer, as a defending NPC's arrow does, strikes it.
    /// </summary>
    [Fact]
    public void AnimalBox_ArcToReleaseHeight_FliesOverADeer()
    {
        (long Height, bool Hits)[] shots = [(RunProjectiles.ReleaseHeightSubunits, false), (1000, true)];
        foreach ((long height, bool hits) in shots)
        {
            FoundationSession session = CampWildlifeTests.Hunting();
            CampWildlifeTests.Place(session: session, animalId: DeerId, x: -11_000);
            WorldPoint feet = CampWildlifeTests.Ground(session: session);
            RunPublication root = CampSeamTests.Root(session: session);
            ProjectileArrow arrow = RunProjectiles.Launch(current: root, shooter: SurvivorsMeleeTests.Survivor(
                    session: session), aim: new CombatAim(x: -14_000, y: feet.Y + height), damage: 22)
                    .ShouldNotBeNull();
            session.Revisions.TryPublish(participants: root.Snapshot.Participants, combat: root.Combat.WithFlight(
                    arrows: [arrow], impacts: [])).ShouldBeTrue();
            session.Step(elapsedMilliseconds: 600);
            CampSeamTests.Root(session: session).Combat.Impacts.Any(predicate: impact =>
                    impact.Kind == ProjectileKind.Wildlife).ShouldBe(expected: hits, customMessage: height.ToString(
                            provider: CultureInfo.InvariantCulture));
        }
    }

    private const string TowerId = "left.tower.1";
    private const string DeerId = "left.wildlife.1.d1.deer.1";
    private const string ClearingId = "left.clearing.1";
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
        return new CampCueSite(id: "main", kind: "Main", side: "Center", x: 0, tier: tier, state: state,
                health: health, maximum: 1000, order: null, orderTier: null, workDone: null, workTotal: null,
                workers: 0, waiting: null);
    }

    /// <summary>A wall or tower row on one side of the camp, 25 u from the main building.</summary>
    private static CampCueSite Defense(string kind, string side, int tier, string state)
    {
        return MainRow(tier: tier, state: state, health: state is "Destroyed" ? 0 : 1000) with
        {
            Kind = kind,
            Id = side.ToLowerInvariant() + "." + kind.ToLowerInvariant() + ".1",
            Side = side,
            X = side is "Left" ? -25_000 : 25_000,
        };
    }

    /// <summary>
    /// Asserts that Core releases a mount's arrow at the character release height above the feet of the archer drawn at
    /// its post; returns the post.
    /// </summary>
    private static CampGuardPost ReleasesAboveFeet(Art art, FoundationSession session, GuardMount mount,
            CampCueSite site)
    {
        RunWorld world = CampGuardTests.Root(session: session).World;
        CampGuardPost post = art.Post(guard: Guard(id: mount.SlotId, structure: site.Id), sites: [site]);
        (decimal x, decimal y) release = GuardGeometry.Release(mount: mount, world: world);
        release.ShouldBe(expected: (post.X, world.Origin.Y + world.GroundContactSubunits + post.HeightSubunits
                + RunProjectiles.ReleaseHeightSubunits), customMessage: mount.SlotId);
        return post;
    }

    private static JsonElement Guard(string id, string structure)
    {
        string? target = null;
        return JsonSerializer.SerializeToElement(value: new { Id = id, StructureId = structure, TargetId = target });
    }

    private static JsonElement Animal(string id, string species, long x)
    {
        return JsonSerializer.SerializeToElement(value: new { Id = id, Species = species, X = x, Facing = 1 });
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
