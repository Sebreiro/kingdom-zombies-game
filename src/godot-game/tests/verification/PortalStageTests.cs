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
            JsonElement size = Part(key: ruin.Id).GetProperty(propertyName: "atlasRect");
            (ruin.OffsetX, ruin.OffsetY, ruin.Flip).ShouldBe(expected: (-size[index: 2].GetInt32() / 2.0,
                    -size[index: 3].GetInt32(), false));
        }
    }

    private static PortalLook Living(decimal health, decimal maximum, long elapsed = 0)
    {
        return PortalStage.Of(health: health, maximum: maximum, destroyedAt: null, elapsed: elapsed).ShouldNotBeNull();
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
        return Content(path: "packs/effects-portals.json").GetProperty(propertyName: "parts").EnumerateArray()
                .Single(predicate: part => part.GetProperty(propertyName: "key").ValueEquals(text: key));
    }

    private static JsonElement Content(string path)
    {
        return JsonSerializer.Deserialize<JsonElement>(utf8Json: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game/content", path3: path)));
    }
}
