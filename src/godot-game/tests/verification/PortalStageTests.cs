using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which look a portal has for its health, its time of destruction and the time of the world, and how often it
/// may blink.
/// </summary>
[Trait("Tier", "1")]
public sealed class PortalStageTests
{
    /// <summary>A public row at exactly 75 % of its health shows the first debris and the darker loop.</summary>
    [Fact]
    public void PortalTracer_DamagedRow_GivesDebrisAndDarkerLoop()
    {
        var row = new PortalRow { Id = "right.portal.1", X = 100_000, Health = 1500, Maximum = 2000 };
        PortalLook look = PortalStage.Of(health: PortalStage.Amount(value: row.Health),
                maximum: PortalStage.Amount(value: row.Maximum), destroyedAt: row.DestroyedAt, elapsed: 4500)
                .ShouldNotBeNull();
        (look.Stage, look.Clip, look.Seconds, look.Debris).ShouldBe(expected: ("Damaged", "portal_idle", 0.5, 6));
        PortalStage.Brightness(look: look, elapsed: 4500, lastFlash: null).ShouldBe(expected: 0.75);
    }

    /// <summary>Both borders belong to the worse stage, also when the health has a fraction.</summary>
    [Fact]
    public void Health_AroundTheSteps_ChoosesTheStage()
    {
        (decimal Health, decimal Maximum, string Stage, int Debris, double Brightness)[] cases =
        [
            (2000, 2000, "Intact", 0, 1), (1501, 2000, "Intact", 0, 1), (1500.001m, 2000, "Intact", 0, 1),
            (1500, 2000, "Damaged", 6, 0.75), (801, 2000, "Damaged", 6, 0.75), (800.001m, 2000, "Damaged", 6, 0.75),
            (800, 2000, "BadlyDamaged", 13, 0.5), (1, 2000, "BadlyDamaged", 13, 0.5),
            (3, 3, "Intact", 0, 1), (2.251m, 3, "Intact", 0, 1), (2.25m, 3, "Damaged", 6, 0.75),
            (1.201m, 3, "Damaged", 6, 0.75), (1.2m, 3, "BadlyDamaged", 13, 0.5),
            (0.001m, 3, "BadlyDamaged", 13, 0.5),
        ];
        foreach ((decimal health, decimal maximum, string stage, int debris, double brightness) in cases)
        {
            PortalLook look = Living(health: health, maximum: maximum);
            (look.Stage, look.Debris, look.Brightness).ShouldBe(expected: (stage, debris, brightness),
                    customMessage: health + " of " + maximum);
        }
    }

    /// <summary>Numbers that no real host sends must not stop a frame.</summary>
    [Fact]
    public void Health_HugeNumbers_StopNoFrame()
    {
        Living(health: decimal.MaxValue, maximum: decimal.MaxValue).Stage.ShouldBe(expected: "Intact");
        PortalStage.Amount(value: 1e300).ShouldBe(expected: 1e15m);
        PortalStage.Amount(value: double.PositiveInfinity).ShouldBe(expected: 1e15m);
        PortalStage.Amount(value: -5).ShouldBe(expected: 0);
        PortalStage.Amount(value: 1500.25).ShouldBe(expected: 1500.25m);
    }

    /// <summary>A badly damaged portal is dark for a moment, but no more than three times in a second.</summary>
    [Fact]
    public void BadlyDamaged_Flicker_StaysBelowThreeASecond()
    {
        PortalLook look = Living(health: 1, maximum: 2000);
        double[] shown = [.. Enumerable.Range(start: 0, count: 1000).Select(selector: step => PortalStage.Brightness(
                look: look, elapsed: step * 10, lastFlash: null))];
        shown.Distinct().Order().ShouldBe(expected: [0.35, 0.5]);
        shown.Take(count: 11).ShouldBe(expected: [.. Enumerable.Repeat(element: 0.35, count: 10), 0.5]);
        shown.Zip(second: shown.Skip(count: 1)).Count(predicate: pair => pair.Second < pair.First)
                .ShouldBeInRange(from: 10, to: 17);
        PortalStage.Brightness(look: Living(health: 1000, maximum: 2000), elapsed: 0, lastFlash: null)
                .ShouldBe(expected: 0.75, customMessage: "a damaged portal does not flicker");
    }

    /// <summary>The sixteen pictures of the loop follow the time of the world and repeat after two seconds.</summary>
    [Fact]
    public void Loop_Pictures_RepeatAfterTwoSeconds()
    {
        JsonElement clip = Clip(name: "portal_idle");
        clip.GetProperty(propertyName: "stop").GetDouble().ShouldBe(expected: PortalStage.LoopMilliseconds / 1000.0);
        ImmutableArray<double> times = Times(clip: clip);
        times.Length.ShouldBe(expected: 16);
        new[] { 0L, 124, 125, 1999, 2000 }.Select(selector: elapsed => PortalStage.Picture(times: times,
                seconds: Living(health: 2000, maximum: 2000, elapsed: elapsed).Seconds))
                .ShouldBe(expected: [0, 0, 1, 15, 0]);
    }

    /// <summary>A row without a maximum has no look, living or destroyed.</summary>
    [Fact]
    public void Row_WithoutMaximum_IsNotDrawn()
    {
        foreach (decimal maximum in new[] { 0m, -1 })
        {
            PortalStage.Of(health: 0, maximum: maximum, destroyedAt: null, elapsed: 0).ShouldBeNull();
            PortalStage.Of(health: 0, maximum: maximum, destroyedAt: 0, elapsed: 0).ShouldBeNull();
        }
    }

    /// <summary>The clip ends at 7.571 s, and the ruin stays for ever. A time in the future counts as age 0.</summary>
    [Fact]
    public void Destruction_AgeSteps_EndsInTheRuin()
    {
        (long Age, string Stage)[] cases = [(0, "Destroying"), (7570, "Destroying"), (7571, "Ruin"),
            (86_400_000, "Ruin"), (-500, "Destroying")];
        foreach ((long age, string stage) in cases)
        {
            PortalLook look = Destroyed(age: age);
            look.Stage.ShouldBe(expected: stage);
            look.Clip.ShouldBe(expected: stage is "Ruin" ? null : "portal_permanent_destroy");
            look.Debris.ShouldBe(expected: PortalStage.MostDebris, customMessage: "the stones stay for ever");
        }

        Destroyed(age: -500).Seconds.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The standing rocks fade over the first second of the destruction in one straight line. The rocks of a living
    /// portal belong to the camp layer, so this look never has them.
    /// </summary>
    [Fact]
    public void Destruction_Rocks_FadeInTheFirstSecond()
    {
        (long Age, double Rocks)[] cases = [(-500, 1), (0, 1), (250, 0.75), (500, 0.5), (999, 0.001), (1000, 0),
            (4000, 0), (7571, 0), (86_400_000, 0)];
        foreach ((long age, double rocks) in cases)
        {
            Destroyed(age: age).Rocks.ShouldBe(expected: rocks, tolerance: 1e-9, customMessage: age + " ms");
        }

        Enumerable.Range(start: 0, count: 200).Select(selector: step => -Destroyed(age: step * 10).Rocks)
                .ShouldBeInOrder();
        foreach (int health in new[] { 1, 1000, 2000 })
        {
            Living(health: health, maximum: 2000).Rocks.ShouldBe(expected: 0);
        }
    }

    /// <summary>The packed clip has 53 pictures, seven in a second, and is over when the ruin comes.</summary>
    [Fact]
    public void Destruction_FirstAndLastPicture_FollowTheAge()
    {
        JsonElement clip = Clip(name: "portal_permanent_destroy");
        clip.GetProperty(propertyName: "stop").GetDouble().ShouldBe(
                expected: PortalStage.DestructionMilliseconds / 1000.0, tolerance: 0.001);
        Times(clip: clip).Length.ShouldBe(expected: 53);
        new[] { 0L, 1000, 7570 }.Select(selector: Shown).ShouldBe(expected: [0, 7, 52]);
    }

    /// <summary>Twenty later worlds repeat the same time of destruction, and the clip only goes on.</summary>
    [Fact]
    public void Destruction_RepeatedUpdate_NeverStartsAgain()
    {
        int[] shown = [.. Enumerable.Range(start: 0, count: 20).Select(selector: step => Shown(age: step * 350))];
        shown.ShouldBeInOrder();
        shown[^1].ShouldBe(expected: 46);
        shown.Distinct().Count().ShouldBe(expected: 20);
    }

    /// <summary>
    /// Somebody who sees the portal for the first time after four seconds gets the picture of an observer who was there
    /// from the start.
    /// </summary>
    [Fact]
    public void Destruction_LateObserver_SeesTheLaterPicture()
    {
        PortalLook early = Destroyed(age: 0);
        for (int call = 1; call <= 40; call++)
        {
            early = Destroyed(age: call * 100);
        }

        PortalLook late = Destroyed(age: 4000);
        late.ShouldBe(expected: early);
        late.Seconds.ShouldBe(expected: 4);
        Shown(age: 4000).ShouldBe(expected: 28);
    }

    /// <summary>A portal with a time of destruction never looks alive, whatever its health says.</summary>
    [Fact]
    public void Destroyed_AnyHealth_IsNeverALivingLook()
    {
        foreach (decimal health in new[] { 0m, 1, 800, 1500, 2000 })
        {
            Destroyed(age: 100, health: health).ShouldBe(expected: Destroyed(age: 100));
            Destroyed(age: 9000, health: health).Stage.ShouldBe(expected: "Ruin");
        }
    }

    /// <summary>The pack also has clips for opening and spawning. No health and no age gives one of them.</summary>
    [Fact]
    public void AllLooks_UseOnlyTheTwoClips()
    {
        PortalStage.Clips.ShouldBe(expected: ["portal_idle", "portal_permanent_destroy"]);
        PortalStage.Clips.ShouldAllBe(elementPredicate: name => Clip(name: name).ValueKind == JsonValueKind.Object);
        var clips = new HashSet<string?>(comparer: StringComparer.Ordinal);
        for (int step = 0; step < 200; step++)
        {
            _ = clips.Add(item: Living(health: step * 10, maximum: 2000).Clip);
            _ = clips.Add(item: Destroyed(age: step * 50).Clip);
        }

        clips.ShouldBe(expected: [null, .. PortalStage.Clips], ignoreOrder: true);
    }

    /// <summary>The last picture of the clip and the ruin that follows are at the same place on the ground.</summary>
    [Fact]
    public void Clips_AtTheirPortal_StandOnTheGround()
    {
        ImmutableArray<(double X, double Y, double Width, double Height)> fall = Placed(
                name: "portal_permanent_destroy");
        fall[^1].ShouldBe(expected: (-21, -115, 42, 117));
        fall.ShouldAllBe(elementPredicate: picture => Math.Abs(value: picture.Y + picture.Height
                - PortalStage.PictureMargin) < 0.2 && picture.X < 0 && picture.X + picture.Width > 0);
    }

    /// <summary>
    /// The loop of a living portal ends on the lowest visible row of its authored rocks in each of its pictures. When
    /// it stood on the ground line and the rocks two rows higher, a purple strip showed under every portal.
    /// </summary>
    [Fact]
    public void Loop_RealPictures_EndWithTheRocks()
    {
        JsonElement world = Content(path: "packs/world.json");
        int[] rocks = [.. PortalStage.Rocks.Select(selector: rock =>
        {
            JsonElement rect = Part(pack: world, key: rock.part).GetProperty(propertyName: "atlasRect");
            return rock.y + rect[index: 3].GetInt32() - Empty(rect: rect, sheet: _terrain.Value);
        })];
        ImmutableArray<(double X, double Y, double Width, double Height)> loop = Placed(name: "portal_idle");
        string[] pictures = Pictures(name: "portal_idle");
        loop.Length.ShouldBe(expected: 16);
        for (int index = 0; index < loop.Length; index++)
        {
            (double x, double y, double width, double height) = loop[index: index];
            (y + height - Empty(key: pictures[index])).ShouldBe(expected: rocks.Max(), tolerance: 0.2,
                    customMessage: pictures[index]);
            (x < 0 && x + width > 0).ShouldBeTrue(customMessage: "over the foot");
        }

        loop[index: 0].X.ShouldBe(expected: -34, tolerance: 0.1);
    }

    /// <summary>
    /// Every packed picture of a clip has empty rows below what it shows. The destruction and the ruin go down by
    /// exactly these rows; without them they end 10 px above the ground line of the screen.
    /// </summary>
    [Fact]
    public void PictureMargin_IsTheEmptyRowsBelowTheClips()
    {
        string[] pictures = [.. PortalStage.Clips.SelectMany(selector: Pictures)];
        pictures.Length.ShouldBe(expected: 16 + 53);
        pictures.Select(selector: Empty).Distinct().ShouldBe(expected: [PortalStage.PictureMargin]);
    }

    /// <summary>
    /// The lowest visible row of every stone lies on the ground line or one row below it. Before, the stones hung down
    /// from the line, up to 100 px into the earth.
    /// </summary>
    [Fact]
    public void Debris_RealPictures_LieOnTheGround()
    {
        JsonElement[] portals = [.. Content(path: "world/portal-assemblies.json").GetProperty(propertyName: "portals")
                .EnumerateArray()];
        portals.Length.ShouldBe(expected: 6);
        foreach (JsonElement portal in portals)
        {
            string[] stones = [.. portal.GetProperty(propertyName: "debris").EnumerateArray().Select(
                    selector: stone => stone.GetString().ShouldNotBeNull())];
            stones.Length.ShouldBe(expected: PortalStage.MostDebris);
            double[] lowest = [.. stones.Select(selector: (stone, index) =>
            {
                JsonElement size = Part(key: stone).GetProperty(propertyName: "atlasRect");
                (int width, int height) = (size[index: 2].GetInt32(), size[index: 3].GetInt32());
                (double x, double y) = PortalStage.Stone(index: index, size: (width, height));
                (x + (width / 2.0)).ShouldBeInRange(from: -24, to: 24, customMessage: "over the foot");
                return y + height - Empty(key: stone);
            })];
            lowest.ShouldAllBe(elementPredicate: row => row == 0 || row == 1);
            lowest.Distinct().Count().ShouldBe(expected: 2, customMessage: "small differences in height");
        }
    }

    /// <summary>
    /// The portal page of the inspection hub asks the rule of the game for the place of each stone. With numbers of its
    /// own the ruin hung far below the grass there.
    /// </summary>
    [Fact]
    public void Debris_OnThePageOfTheHub_HasThePlaceOfTheGame()
    {
        string ruin = HubSource(from: "void ProjectRuin(", to: "void ProjectInterior(");
        ruin.ShouldContain(expected: "PortalStage.Stone(index: index, size: (sprite.Texture.GetWidth(),");
        ruin.ShouldContain(expected: "sprite.Position = new Vector2(x: x + (float)left, y: (float)top);");
    }

    /// <summary>
    /// The clips and the ruin on the portal page of the inspection hub ask <see cref="PortalStage.Foot"/> too. With the
    /// packed place alone the breaking portal hung 27 px above the grass and 247 px beside its place. The case
    /// world.effects reads the places of the real nodes.
    /// </summary>
    [Fact]
    public void Clips_OnThePageOfTheHub_HaveThePlaceOfTheGame()
    {
        const string Placed = "sprite.Position = Place(part: part, x: x, foot: Foot(state: state));";
        HubSource(from: "void ProjectPortalClip(", to: "void ProjectAnimation(").ShouldContain(expected: Placed);
        HubSource(from: "void ProjectRuin(", to: "void ProjectInterior(").ShouldContain(
                expected: "foot: Foot(state: \"destroying\")");
        HubSource(from: "y) Foot(", to: "\n    }").ShouldContain(expected: "return PortalStage.Foot(last: ");
    }

    /// <summary>The first six stones already lie over the whole foot, and the others fill the gaps.</summary>
    [Fact]
    public void Debris_BothSets_SpreadOverTheFoot()
    {
        double[] middles = [.. Enumerable.Range(start: 0, count: PortalStage.MostDebris).Select(selector: index =>
                PortalStage.Stone(index: index, size: (0, 0)).x)];
        foreach (int count in new[] { Living(health: 1500, maximum: 2000).Debris, PortalStage.MostDebris })
        {
            double[] shown = [.. middles.Take(count: count).Order()];
            shown.Length.ShouldBe(expected: count);
            (shown[0] + shown[^1]).ShouldBe(expected: 0, tolerance: 1e-9);
            shown[^1].ShouldBeGreaterThanOrEqualTo(expected: 20);
            shown.Zip(second: shown.Skip(count: 1), resultSelector: (left, right) => right - left).Distinct()
                    .ShouldHaveSingleItem();
        }
    }

    /// <summary>
    /// The ruin stands on the ground in the middle of its portal. Its packed place counts from the middle of a picture
    /// 624 px wide, which put it 31 u beside the portal and above the ground.
    /// </summary>
    [Fact]
    public void Ruin_OfAPortal_StandsOnItsFoot()
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        foreach (string id in new[] { "left.portal.1", "right.portal.3" })
        {
            CampArtSprite ruin = art.Portal(row: JsonSerializer.SerializeToElement(value: new
            {
                Id = id,
                X = 100_000,
                Health = 0,
                Maximum = 2500,
                DestroyedAt = 5000,
            })).Ruin.ShouldNotBeNull();
            (double x, double y, double _, double height) = Placed(name: "portal_permanent_destroy")[^1];
            (ruin.OffsetX, ruin.OffsetY, ruin.Flip).ShouldBe(expected: (x, y, false),
                    customMessage: "nothing moves when the ruin takes the place of the clip");
            (ruin.OffsetY + height - Empty(key: ruin.Id)).ShouldBe(expected: 0, customMessage: "on the ground line");
        }
    }

    /// <summary>
    /// A ruin and its stones stay for ever, so they lie behind every animal, carcass pile and plant, which a player can
    /// still hunt, pick up and harvest there. A pile of stones on their own layer would cover a whole deer.
    /// </summary>
    [Fact]
    public void Ruin_AmongThingsToUse_LiesBehindThem()
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        CampArtSprite ruin = art.Portal(row: JsonSerializer.SerializeToElement(value: new
        {
            Id = Portal,
            X = 100_000,
            Health = 0,
            Maximum = 2500,
            DestroyedAt = 5000,
        })).Ruin.ShouldNotBeNull();
        CampArtSprite animal = art.Animal(row: JsonSerializer.SerializeToElement(value: new
        {
            Id = "right.wildlife.1.d1.deer.1",
            Species = "deer",
            X = 100_000,
            Facing = 1,
        }), elapsed: 0);
        CampArtSprite carcass = art.Carcass(lootId: "carcass.right.wildlife.1.d1.deer.1").ShouldNotBeNull();
        int plant = art.MapNode(id: "right.berry.1.base").ShouldNotBeNull().Z;
        int stones = PortalStage.StoneLayer(look: Destroyed(age: PortalStage.DestructionMilliseconds));
        foreach (int used in new[] { animal.Z, carcass.Z, plant })
        {
            Math.Max(val1: ruin.Z, val2: stones).ShouldBeLessThan(expected: used);
        }

        int front = PortalStage.Rocks[index: 1].z;
        foreach (PortalLook look in new[] { Living(health: 1500, maximum: 2000), Living(health: 1, maximum: 2000),
            Destroyed(age: 0), Destroyed(age: PortalStage.DestructionMilliseconds - 1) })
        {
            PortalStage.StoneLayer(look: look).ShouldBeInRange(from: PortalStage.MovingLayer(look: look), to: front - 1,
                    customMessage: look.Stage);
        }
    }

    /// <summary>A loss gives a flash that fades in a straight line and is over after 150 ms.</summary>
    [Fact]
    public void Flash_LostHealth_Lasts150Milliseconds()
    {
        var flash = new PortalFlash();
        Strength(flash: flash, health: 2000, elapsed: 1000).ShouldBe(expected: 0);
        flash.LastStart(portalId: Portal).ShouldBeNull();
        Strength(flash: flash, health: 1990, elapsed: 1020).ShouldBe(expected: 1);
        flash.LastStart(portalId: Portal).ShouldBe(expected: 1020);
        Strength(flash: flash, health: 1990, elapsed: 1020).ShouldBe(expected: 1,
                customMessage: "the same world again");
        Strength(flash: flash, health: 1990, elapsed: 1095).ShouldBe(expected: 0.5, tolerance: 1e-9);
        Strength(flash: flash, health: 1990, elapsed: 1169).ShouldBeGreaterThan(expected: 0);
        Strength(flash: flash, health: 1990, elapsed: 1170).ShouldBe(expected: 0);
        flash.Strength(portalId: "left.portal.1", health: 5, living: true, elapsed: 1030).ShouldBe(expected: 0,
                customMessage: "each portal has its own memory");
        flash.LastStart(portalId: "left.portal.1").ShouldBeNull();
    }

    /// <summary>The first sight of a portal is no hit, whatever its health is, and healing is none either.</summary>
    [Fact]
    public void Flash_FirstSight_AndHealing_StayDark()
    {
        foreach (decimal health in new[] { 1m, 1500, 2000 })
        {
            var flash = new PortalFlash();
            Strength(flash: flash, health: health, elapsed: 5000).ShouldBe(expected: 0);
            Strength(flash: flash, health: health + 100, elapsed: 5100).ShouldBe(expected: 0);
            flash.Clear();
            Strength(flash: flash, health: health - 1, elapsed: 5200).ShouldBe(expected: 0,
                    customMessage: "nothing is known after Clear");
            flash.LastStart(portalId: Portal).ShouldBeNull();
        }
    }

    /// <summary>Hits that follow each other quickly start two flashes in a second.</summary>
    [Fact]
    public void Flash_FastHits_StartTwoASecond()
    {
        var flash = new PortalFlash();
        _ = Strength(flash: flash, health: 2000, elapsed: 0);
        var starts = new List<long>();
        for (int hit = 1; hit <= 60; hit++)
        {
            _ = Strength(flash: flash, health: 2000 - hit, elapsed: hit * 50);
            starts.Add(item: flash.LastStart(portalId: Portal).ShouldNotBeNull());
        }

        starts.Distinct().ShouldBe(expected: [50, 550, 1050, 1550, 2050, 2550]);
    }

    /// <summary>
    /// A badly damaged portal under steady and random hits. The starts of a flash and the drops of the flicker together
    /// are at most three in every second.
    /// </summary>
    [Fact]
    public void FlashAndFlicker_Together_StayAtThreeASecond()
    {
        var most = new List<int>();
        foreach (int hits in new[] { 50, 100, 334, 500, 600, 1000 })
        {
            foreach (int frames in new[] { 10, 16, 33, 95 })
            {
                most.Add(item: Changes(hit: () => hits, frame: () => frames));
            }
        }

        var random = new Random(Seed: 26);
        for (int run = 0; run < 500; run++)
        {
            most.Add(item: Changes(hit: () => random.Next(minValue: 1, maxValue: 1500),
                    frame: () => random.Next(minValue: 1, maxValue: 401)));
        }

        most.Max().ShouldBe(expected: 3);
    }

    /// <summary>
    /// A hit in a dark phase flashes at once and ends this phase. The flicker rests for a second and comes back with
    /// the next period that starts after it.
    /// </summary>
    [Fact]
    public void Flicker_AfterTheLastFlash_ComesBack()
    {
        var flash = new PortalFlash();
        Shine(flash: flash, health: 500, elapsed: 1810).ShouldBe(expected: (0, 0.35));
        Shine(flash: flash, health: 490, elapsed: 1850).ShouldBe(expected: (1, 0.5));
        for (long elapsed = 1860; elapsed < 3000; elapsed += 10)
        {
            Shine(flash: flash, health: 490, elapsed: elapsed).light.ShouldBe(expected: 0.5);
        }

        Shine(flash: flash, health: 490, elapsed: 3000).light.ShouldBe(expected: 0.35);
        Shine(flash: flash, health: 490, elapsed: 3099).light.ShouldBe(expected: 0.35);
        Shine(flash: flash, health: 490, elapsed: 3100).light.ShouldBe(expected: 0.5);
        PortalLook look = Living(health: 490, maximum: 2000);
        PortalStage.Brightness(look: look, elapsed: 3000, lastFlash: 2000).ShouldBe(expected: 0.35);
        PortalStage.Brightness(look: look, elapsed: 3000, lastFlash: 2001).ShouldBe(expected: 0.5);
    }

    /// <summary>A restored run is earlier than the last world. Its lower health is no hit.</summary>
    [Fact]
    public void Flash_EarlierTime_Forgets()
    {
        var flash = new PortalFlash();
        _ = Strength(flash: flash, health: 2000, elapsed: 9000);
        Strength(flash: flash, health: 1900, elapsed: 9100).ShouldBe(expected: 1);
        Strength(flash: flash, health: 1000, elapsed: 4000).ShouldBe(expected: 0);
        flash.LastStart(portalId: Portal).ShouldBeNull();
        Strength(flash: flash, health: 1500, elapsed: 4050).ShouldBe(expected: 0);
        Strength(flash: flash, health: 1499, elapsed: 4060).ShouldBe(expected: 1, customMessage: "a new hit counts");
    }

    /// <summary>The last hit destroys the portal. Its clip shows that, not a flash.</summary>
    [Fact]
    public void Flash_DestroyedPortal_StaysDark()
    {
        var flash = new PortalFlash();
        _ = Strength(flash: flash, health: 20, elapsed: 0);
        Strength(flash: flash, health: 10, elapsed: 100).ShouldBe(expected: 1);
        flash.Strength(portalId: Portal, health: 0, living: false, elapsed: 116).ShouldBe(expected: 0);
        flash.LastStart(portalId: Portal).ShouldBeNull();
    }

    /// <summary>The bright copies lie exactly over the authored rocks of all six portals.</summary>
    [Fact]
    public void Flash_Copies_LieOnTheAuthoredRocks()
    {
        JsonElement map = Content(path: "world/map.json");
        JsonElement[] portals = [.. map.GetProperty(propertyName: "portals").EnumerateArray()];
        portals.Length.ShouldBe(expected: 6);
        foreach (JsonElement portal in portals)
        {
            string id = portal.GetProperty(propertyName: "id").GetString().ShouldNotBeNull();
            int foot = portal.GetProperty(propertyName: "x").GetInt32() * 8;
            PortalStage.Rocks.Select(selector: rock => (rock.part, rock.x + foot, rock.y, rock.z)).ShouldBe(
                    expected: [Rock(map: map, id: id + ".0"), Rock(map: map, id: id + ".1")]);
        }
    }

    private const string Portal = "right.portal.1";

    private static readonly Lazy<(int Width, byte[] Rows)> _sheet = new(valueFactory: () => PlantArtTests.Atlas(
            path: "effects/effects.png"));

    private static readonly Lazy<(int Width, byte[] Rows)> _terrain = new(valueFactory: () => PlantArtTests.Atlas(
            path: "world/environment.png"));

    private static double Strength(PortalFlash flash, decimal health, long elapsed)
    {
        return flash.Strength(portalId: Portal, health: health, living: true, elapsed: elapsed);
    }

    /// <summary>Gets the flash and the loop of a badly damaged portal in the order that the view uses.</summary>
    private static (double flash, double light) Shine(PortalFlash flash, decimal health, long elapsed)
    {
        double strength = Strength(flash: flash, health: health, elapsed: elapsed);
        return (strength, PortalStage.Brightness(look: Living(health: health, maximum: 2000), elapsed: elapsed,
                lastFlash: flash.LastStart(portalId: Portal)));
    }

    /// <summary>
    /// Runs ten seconds with the given pauses between hits and between frames, and gets the most changes in a second:
    /// starts of a flash and drops from 0.5 to 0.35. A second starts with a change and ends before the same moment one
    /// second later.
    /// </summary>
    private static int Changes(Func<int> hit, Func<int> frame)
    {
        var flash = new PortalFlash();
        var changes = new List<long>();
        decimal health = 700;
        long next = hit();
        long? started = null;
        double before = 0.5;
        for (long elapsed = 0; elapsed <= 10_000; elapsed += frame())
        {
            for (; next <= elapsed; next += hit())
            {
                health--;
            }

            double light = Shine(flash: flash, health: health, elapsed: elapsed).light;
            long? start = flash.LastStart(portalId: Portal);
            if (start != started)
            {
                changes.Add(item: elapsed);
                started = start;
            }

            if (light < before)
            {
                changes.Add(item: elapsed);
            }

            before = light;
        }

        changes.Count.ShouldBeGreaterThan(expected: 0);
        return changes.Max(selector: from => changes.Count(predicate: at => at >= from && at < from + 1000));
    }

    /// <summary>Gets the picture, the place and the layer of an authored node of the map.</summary>
    private static (string part, int x, int y, int z) Rock(JsonElement map, string id)
    {
        JsonElement node = map.GetProperty(propertyName: "native").GetProperty(propertyName: "nodes").EnumerateArray()
                .Single(predicate: row => row.GetProperty(propertyName: "id").ValueEquals(text: id));
        JsonElement place = node.GetProperty(propertyName: "position");
        return (node.GetProperty(propertyName: "part").GetString().ShouldNotBeNull(), place[index: 0].GetInt32(),
                place[index: 1].GetInt32(), node.GetProperty(propertyName: "z").GetInt32());
    }

    /// <summary>Gets a part of the source of the portal page of the inspection hub.</summary>
    private static string HubSource(string from, string to)
    {
        string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/inspection/world/WorldPortalScene.cs"));
        int start = source.IndexOf(value: from, comparisonType: StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: from);
        return source[start..source.IndexOf(value: to, startIndex: start, comparisonType: StringComparison.Ordinal)];
    }

    private static PortalLook Living(decimal health, decimal maximum, long elapsed = 0)
    {
        return PortalStage.Of(health: health, maximum: maximum, destroyedAt: null, elapsed: elapsed).ShouldNotBeNull();
    }

    private static PortalLook Destroyed(long age, decimal health = 0)
    {
        return PortalStage.Of(health: health, maximum: 2000, destroyedAt: 5000, elapsed: 5000 + age).ShouldNotBeNull();
    }

    /// <summary>Gets the number of the packed picture that shows at an age.</summary>
    private static int Shown(long age)
    {
        return PortalStage.Picture(times: Times(clip: Clip(name: "portal_permanent_destroy")),
                seconds: Destroyed(age: age).Seconds);
    }

    private static int Empty(string key)
    {
        return Empty(rect: Part(key: key).GetProperty(propertyName: "atlasRect"), sheet: _sheet.Value);
    }

    /// <summary>Counts the empty rows at the bottom of a packed picture.</summary>
    private static int Empty(JsonElement rect, (int Width, byte[] Rows) sheet)
    {
        (int left, int top, int columns, int height) = (rect[index: 0].GetInt32(), rect[index: 1].GetInt32(),
                rect[index: 2].GetInt32(), rect[index: 3].GetInt32());
        (int width, byte[] rows) = sheet;
        return height - 1 - Enumerable.Range(start: 0, count: height).Last(predicate: y => Enumerable.Range(start: 0,
                count: columns).Any(predicate: x => rows[((((top + y) * width) + left + x) * 4) + 3] > 0));
    }

    /// <summary>Gets every picture of a clip from the foot of the portal, in authored pixels.</summary>
    private static ImmutableArray<(double X, double Y, double Width, double Height)> Placed(string name)
    {
        JsonElement clip = Clip(name: name);
        (double X, double Y, double Width, double Height)[] pictures = [.. clip.GetProperty(propertyName: "layers")
                [index: 0].GetProperty(propertyName: "keys").EnumerateArray().Select(selector: Packed)];
        (double x, double y) = PortalStage.Foot(last: (pictures[^1].X, pictures[^1].Y),
                size: (pictures[^1].Width, pictures[^1].Height), loop: clip.GetProperty(propertyName: "loop")
                        .GetBoolean());
        return [.. pictures.Select(selector: picture => (picture.X + x, picture.Y + y, picture.Width,
                picture.Height))];
    }

    /// <summary>Gets the packed place and the size of the picture of one step.</summary>
    private static (double x, double y, double width, double height) Packed(JsonElement step)
    {
        JsonElement part = Part(key: step.GetProperty(propertyName: "sprite").GetString().ShouldNotBeNull());
        JsonElement place = part.GetProperty(propertyName: "registration").GetProperty(
                propertyName: "offsetTopLeftExact");
        JsonElement size = part.GetProperty(propertyName: "atlasRect");
        return (place[index: 0].GetDouble(), place[index: 1].GetDouble(), size[index: 2].GetDouble(),
                size[index: 3].GetDouble());
    }

    /// <summary>Gets the names of the pictures of a clip in their order.</summary>
    private static string[] Pictures(string name)
    {
        return [.. Clip(name: name).GetProperty(propertyName: "layers")[index: 0].GetProperty(propertyName: "keys")
                .EnumerateArray().Select(selector: key => key.GetProperty(propertyName: "sprite").GetString()
                        .ShouldNotBeNull())];
    }

    private static ImmutableArray<double> Times(JsonElement clip)
    {
        return [.. clip.GetProperty(propertyName: "layers")[index: 0].GetProperty(propertyName: "keys")
                .EnumerateArray().Select(selector: key => key.GetProperty(propertyName: "time").GetDouble())];
    }

    private static JsonElement Clip(string name)
    {
        return Content(path: "packs/effects-portals.json").GetProperty(propertyName: "portalClips").EnumerateArray()
                .Single(predicate: clip => clip.GetProperty(propertyName: "name").ValueEquals(text: name));
    }

    private static JsonElement Part(string key)
    {
        return Part(pack: Content(path: "packs/effects-portals.json"), key: key);
    }

    private static JsonElement Part(JsonElement pack, string key)
    {
        return pack.GetProperty(propertyName: "parts").EnumerateArray()
                .Single(predicate: part => part.GetProperty(propertyName: "key").ValueEquals(text: key));
    }

    private static JsonElement Content(string path)
    {
        return JsonSerializer.Deserialize<JsonElement>(utf8Json: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game/content", path3: path)));
    }
}
