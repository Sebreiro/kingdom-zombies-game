using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the frame of the camp window without the engine: the layout of its header, its two HUD reasons, the order in
/// which Tab goes through its controls, and the texts of the window itself. The rules of the window model stand in
/// <see cref="CampInteractionTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWindowChromeTests
{
    /// <summary>
    /// The measured tabs start at the left limit, Close camp ends at the right one, and a heading that is too wide
    /// ellipsizes.
    /// </summary>
    [Fact]
    public void CampHeader_MeasuredWidths_TabsLeftCloseRightAndEllipsize()
    {
        CampWindowHeader header = CampWindowChrome.Layout(left: 24, tabRight: 508, right: 1256, closeWidth: 112,
                tabWidths: [73, 85, 124, 142]);
        header.TabLefts.ShouldBe(expected: [24f, 105f, 198f, 330f]);
        header.TabWidths.ShouldBe(expected: [73f, 85f, 124f, 142f]);
        header.CloseLeft.ShouldBe(expected: 1144);
        CampWindowHeader wide = CampWindowChrome.Layout(left: 24, tabRight: 508, right: 1256, closeWidth: 138,
                tabWidths: [73, 85, 124, 142]);
        wide.CloseLeft.ShouldBe(expected: 1118);
        InventoryModelRect load = new InventoryScreenFrames(width: 1280, height: 720, external: true).Load;
        (wide.CloseLeft - load.X - load.Width).ShouldBe(expected: 16);
        Model.Fit(measured: 180, available: 245).ShouldBe(expected: (180f, false));
        Model.Fit(measured: 180, available: 150).ShouldBe(expected: (150f, true));
        Model.Fit(measured: 180, available: -40).ShouldBe(expected: (0f, true));
        foreach (ImmutableArray<float> widths in new ImmutableArray<float>[]
        {
            [79, 98, 128], [79, 98, 128, -1], [79, float.NaN, 128, 152], [79, 98, float.PositiveInfinity, 152],
            default,
        })
        {
            Should.Throw<ArgumentOutOfRangeException>(actual: () => CampWindowChrome.Layout(left: 24, tabRight: 508,
                    right: 1256, closeWidth: 138, tabWidths: widths));
        }

        foreach ((float left, float limit, float right, float close) in new[] { (24f, 508f, 1256f, -1f),
            (-1f, 508f, 1256f, 138f), (24f, float.NaN, 1256f, 138f), (24f, 508f, float.NaN, 138f) })
        {
            Should.Throw<ArgumentOutOfRangeException>(actual: () => CampWindowChrome.Layout(left: left,
                    tabRight: limit, right: right, closeWidth: close, tabWidths: [79, 98, 128, 152]));
        }

        Should.Throw<ArgumentOutOfRangeException>(actual: () => Model.Fit(measured: -1, available: 10));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => Model.Fit(measured: float.NaN, available: 10));
    }

    /// <summary>
    /// The tabs end at least one gap before the health meter. Tabs that fit exactly keep their widths. Of wider ones
    /// the widest are cut and share the space, and every gap stays 8 px.
    /// </summary>
    [Fact]
    public void CampHeader_WideTabs_EndBeforeTheHealthMeter()
    {
        float limit = new InventoryScreenFrames(width: 1280, height: 720, external: true).Health.X
                - CampWindowChrome.Gap;
        limit.ShouldBe(expected: 508);
        foreach ((float[] measured, float[] lefts, float[] widths) in new (float[], float[], float[])[]
        {
            ([78, 97, 132, 153], [24, 110, 215, 355], [78, 97, 132, 153]),
            ([78, 97, 132, 154], [24, 110, 215, 355], [78, 97, 132, 153]),
            ([100, 120, 150, 170], [24, 132, 260, 388], [100, 120, 120, 120]),
            ([170, 90, 170, 100], [24, 167, 265, 408], [135, 90, 135, 100]),
            ([200, 201, 202, 203], [24, 147, 270, 393], [115, 115, 115, 115]),
            ([80, 141, 141, 141], [24, 112, 246, 381], [80, 126, 127, 127]),
        })
        {
            CampWindowHeader header = CampWindowChrome.Layout(left: 24, tabRight: limit, right: 1256,
                    closeWidth: 113, tabWidths: [.. measured]);
            header.TabLefts.ShouldBe(expected: lefts);
            header.TabWidths.ShouldBe(expected: widths);
            (header.TabLefts[3] + header.TabWidths[3]).ShouldBe(expected: limit);
            header.CloseLeft.ShouldBe(expected: 1143);
        }
    }

    /// <summary>The HUD reason exists only while open; the reach hint only while closed at the main building.</summary>
    [Fact]
    public void CampHud_CaptureAndReach_FollowWindowState()
    {
        var model = new Model();
        (model.CaptureId, model.ReachId).ShouldBe(expected: ((string?)null, (string?)null));
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: false), epoch: 2, connected: true);
        model.ReachId.ShouldBeNull();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: true), epoch: 2, connected: true);
        (model.CaptureId, model.ReachId).ShouldBe(expected: ((string?)null, "camp.hint.main"));
        model.Show(epoch: 2);
        (model.CaptureId, model.ReachId).ShouldBe(expected: ("camp.hud.close-camp-first", (string?)null));
        model.Close();
        model.CaptureId.ShouldBeNull();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: true), epoch: 2, connected: false);
        model.ReachId.ShouldBeNull();
    }

    /// <summary>
    /// D-38 (07-31 Run 5 F55): with the camp window open on People, Tab past the last person skips the HUD's
    /// disabled Open inventory and wraps to the first camp tab, whichever side of the camp window the HUD sits on in
    /// the scene tree. Before the repair the button was a stop, so the Tab landed on it and its focus was released.
    /// </summary>
    [Fact]
    public void CampFocus_TabPastLastControl_WrapsToCampTabs()
    {
        Model model = Shown();
        bool stop = FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId);
        stop.ShouldBeFalse();
        TabStep(tree: PeopleTree(hud: stop, hudFirst: true), from: LastPerson, forward: true)
                .ShouldBe(expected: FirstTab);
        TabStep(tree: PeopleTree(hud: stop, hudFirst: false), from: LastPerson, forward: true)
                .ShouldBe(expected: FirstTab);
        TabStep(tree: PeopleTree(hud: true, hudFirst: true), from: LastPerson, forward: true)
                .ShouldBe(expected: OpenInventory, customMessage: "the Run 5 order without D-38");
    }

    /// <summary>D-38: Shift+Tab from the first camp tab skips Open inventory and wraps to the last person.</summary>
    [Fact]
    public void CampFocus_ShiftTabFromFirstTab_WrapsToLastControl()
    {
        Model model = Shown();
        bool stop = FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId);
        foreach (bool hudFirst in new[] { true, false })
        {
            TabStep(tree: PeopleTree(hud: stop, hudFirst: hudFirst), from: FirstTab, forward: false)
                    .ShouldBe(expected: LastPerson);
        }

        TabStep(tree: PeopleTree(hud: true, hudFirst: true), from: FirstTab, forward: false)
                .ShouldBe(expected: OpenInventory, customMessage: "the order without D-38");
    }

    /// <summary>
    /// D-38: once the camp window closes, Open inventory is a focus stop again, as delivered; the Phase 6
    /// own-inventory workspace (browsing without a camp capture reason) never changed it.
    /// </summary>
    [Fact]
    public void CampFocus_WindowCloses_OpenInventoryRegainsFocusStop()
    {
        Model model = Shown();
        FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId).ShouldBeFalse();
        model.Close();
        model.CaptureId.ShouldBeNull();
        bool stop = FoundationHudState.OpenFocusStop(browsing: false, capture: model.CaptureId);
        stop.ShouldBeTrue();
        ImmutableArray<(string Path, bool Stop)> world = [(OpenInventory, stop)];
        TabStep(tree: world, from: OpenInventory, forward: true).ShouldBe(expected: OpenInventory);
        FoundationHudState.OpenFocusStop(browsing: true, capture: null).ShouldBeTrue(
                customMessage: "the Phase 6 workspace keeps the delivered focus stop");
        FoundationHudState.OpenFocusStop(browsing: false, capture: Model.CaptureCopy).ShouldBeTrue(
                customMessage: "a stale reason without browsing leaves the button live");
    }

    /// <summary>Every row the window shows resolves in TXT-01 and in the longer TXT-02 replacement catalog.</summary>
    [Fact]
    public void CampCopy_WindowRows_ResolveInBothCatalogs()
    {
        var english = FoundationCampCopy.Parse(catalog: Catalog(name: "en.json"), catalogId: "TXT-01");
        var expanded = FoundationCampCopy.Parse(catalog: Catalog(name: "expanded.json"),
                catalogId: "TXT-02");
        string[] ids =
        [
            .. CampWindowChrome.Tabs.Select(selector: CampWindowChrome.TabCopy), Model.CloseCopy, Model.PendingCopy,
            Model.UnavailableCopy, Model.AccessCopy, Model.CaptureCopy, Model.HintCopy,
        ];
        ids.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 10);
        foreach (string id in ids)
        {
            string text = english.Text(id: id);
            text.ShouldNotBeNullOrWhiteSpace(customMessage: id);
            expanded.Text(id: id).Length.ShouldBeGreaterThanOrEqualTo(expected: text.Length, customMessage: id);
        }

        english.Text(id: Model.CloseCopy).ShouldBe(expected: "Close camp");
        english.Text(id: Model.HintCopy).ShouldBe(expected: "Main building in reach (E).");
    }

    internal const string OpenInventory = "RunHud/Actions/OpenInventory";

    /// <summary>
    /// A simplified test model of keyboard Tab order within one window, after Godot 4.7.2's
    /// Control.find_next_valid_focus and find_prev_valid_focus: a flat circular list of the visible controls in
    /// scene-tree pre-order, of which only those with focus mode All are stops. A disabled button keeps its focus mode,
    /// so it stays a stop. It leaves out focus_next and focus_previous overrides, top-level and sub-window boundaries
    /// and the engine's recursive search, and its lists are written by hand, so it proves the predicate and the
    /// intended order, not the engine. The rendered camp.solo.people Tab cycle gives engine evidence for the camp
    /// window only; the site panel has model evidence only. <paramref name="tree"/> lists the visible controls in tree
    /// order with whether each is a stop; the result is the next or previous stop after <paramref name="from"/>, or
    /// null when no control is a stop.
    /// </summary>
    internal static string? TabStep(ImmutableArray<(string Path, bool Stop)> tree, string from, bool forward)
    {
        int start = tree.Select(selector: entry => entry.Path).ToList().IndexOf(item: from);
        start.ShouldBeGreaterThanOrEqualTo(expected: 0);
        for (int step = 1; step <= tree.Length; step++)
        {
            int index = (((start + (forward ? step : -step)) % tree.Length) + tree.Length) % tree.Length;
            if (tree[index].Stop)
            {
                return tree[index].Path;
            }
        }

        return null;
    }

    private const string Camp = "CampWindow/CampPanels/";
    private const string FirstTab = Camp + "CampTab_Stash";
    private const string LastPerson = Camp + "CampContent/JobPeople/PeopleRows/Survivor_survivor-06";

    private static Model Shown()
    {
        var model = new Model();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: true), epoch: 2, connected: true);
        model.Show(epoch: 2);
        model.CaptureId.ShouldBe(expected: Model.CaptureCopy);
        return model;
    }

    /// <summary>
    /// The visible buttons of the People tab in tree order: the four tabs, Close camp, Recruit, the job list with the
    /// row, the minus and the plus of each job, and the people of the selected row, here the unemployed. The rows of
    /// the unemployed and of the players have no minus and no plus. A button that is off is no stop, so with little
    /// money only the plus of two jobs is one. The HUD's Open inventory stands before the camp window (it is built
    /// first in a run) or after it (rebuilt after the camp window in a later session; 07-RENDERED-EVIDENCE F55).
    /// </summary>
    private static ImmutableArray<(string Path, bool Stop)> PeopleTree(bool hud, bool hudFirst)
    {
        const string Line = Camp + "CampContent/Jobs/JobRows/JobLine_";
        string[] buttons = ["JobRow_", "JobMinus_", "JobPlus_"];
        string[] rows = [.. FoundationCampRoster.Roles.Select(selector: role => role.Id),
            FoundationCampRoster.ControlledGroup];
        ImmutableArray<(string Path, bool Stop)> camp =
        [
            .. CampWindowChrome.Tabs.Select(selector: tab => (Camp + "CampTab_" + tab.ToString(), true)),
            (Camp + "CloseCamp", true), (Camp + "CampContent/RecruitButton", true),
            .. rows.SelectMany(selector: row => buttons.Where(predicate: button => button is "JobRow_"
                    || row is not ("unassigned" or FoundationCampRoster.ControlledGroup)).Select(selector: button =>
                            (Line + row + "/" + button + row, button is "JobRow_"
                                    || (button is "JobPlus_" && row is "gatherer" or "worker")))),
            .. Enumerable.Range(start: 2, count: 5).Select(selector: index => (Camp
                    + "CampContent/JobPeople/PeopleRows/Survivor_survivor-0" + index, true)),
        ];
        return hudFirst ? camp.Insert(index: 0, item: (OpenInventory, hud)) : camp.Add(item: (OpenInventory, hud));
    }

    private static byte[] Catalog(string name)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text", path3: name));
    }
}
