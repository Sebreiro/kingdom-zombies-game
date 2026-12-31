using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Automation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Pins which controls and screens the draw observer names. The two lists of screens are only compared with the lists
/// that are written here, so a change of them is seen. A new screen of the client that nobody adds to them is not seen
/// here. The driver test persistence-window.test.cjs asks that each screen of a window check is in them.
/// </summary>
[Trait("Tier", "1")]
public sealed class DrawObserverTests
{
    /// <summary>Without a run the observer names each screen that the main menu can open.</summary>
    [Fact]
    public void Start_EveryScreenWithoutARun_IsNamed()
    {
        DrawLayers.Start.ShouldBe(expected: ["Load", "Setup", "Joining", "RunMenu", "Notices", "Menu/Recovery"]);
    }

    /// <summary>In a run it names the screens of the campaign, the loading screen, the notices and the list of
    /// targets.</summary>
    [Fact]
    public void Run_EveryScreenOfARun_IsNamed()
    {
        DrawLayers.Run.ShouldBe(expected: ["RunHud", "AlarmSign", "InventoryWorkspace", "SpectatorCard", "DamageTint",
            "ControlTransferred", "CampWindow", "SitePanel", "CampCues", "RunMenu", "CampaignMap", "MapStrip",
            "RallyPanel", "RallyNotice", "OutcomeCard", "TargetSelector", "DefeatScreen", "Joining", "Notices"]);
    }

    /// <summary>Each fixed control is a node of the scene file, because the observer reads it without asking whether it
    /// is there.</summary>
    [Fact]
    public void Controls_EachOne_StandsInTheScene()
    {
        string scene = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation/Foundation.tscn"));
        DrawLayers.Controls.Where(predicate: path => !Stands(scene: scene, path: path)).ShouldBeEmpty();
        DrawLayers.Controls.Count.ShouldBe(expected: 32);
        Stands(scene: scene, path: "Browser/Footer/Cancel").ShouldBeFalse();
        Stands(scene: scene, path: "Roster/Waiting").ShouldBeFalse();
    }

    /// <summary>No list names one node twice, so no control stands twice in a record.</summary>
    [Fact]
    public void Lists_NoName_StandsTwice()
    {
        foreach (IReadOnlyList<string> names in new[] { DrawLayers.Controls, DrawLayers.Start, DrawLayers.Run })
        {
            names.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: names.Count);
        }
    }

    /// <summary>A picture has one of the two sizes of the interface contract.</summary>
    [Theory]
    [InlineData(1280, 720, true)]
    [InlineData(1920, 1080, true)]
    [InlineData(1280, 1080, false)]
    [InlineData(1920, 720, false)]
    [InlineData(1279, 720, false)]
    [InlineData(3840, 2160, false)]
    public void Accepts_OnlyTheTwoSizes(int width, int height, bool accepted)
    {
        DrawLayers.Accepts(width: width, height: height).ShouldBe(expected: accepted);
    }

    private static bool Stands(string scene, string path)
    {
        int cut = path.LastIndexOf(value: '/');
        string name = "[node name=\"" + path[(cut + 1)..] + "\" ";
        string parent = " parent=\"" + (cut < 0 ? "." : path[..cut]) + "\"";
        return scene.Split(separator: '\n').Any(predicate: line =>
                line.StartsWith(value: name, comparisonType: StringComparison.Ordinal)
                        && line.Contains(value: parent, comparisonType: StringComparison.Ordinal));
    }
}
