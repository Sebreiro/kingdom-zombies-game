using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Tabs;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Shows a building sample of the inspection hub with the real parts of the game: the site panel for a barracks, a
/// sawmill and a workshop with its bench, the Main building tab for the main building, and the alarm sign of the HUD
/// while the alarm is on. Only the camp behind them is made by hand (<see cref="CampSiteWire"/>). The developer can
/// point at every tile and press every button; a press sends nothing.
/// </summary>
internal sealed class CampSiteStage
{
    internal CampSiteStage(MainThreadGateway gateway, JsonElement definitions, CampWidgets widgets,
            CampStageFrame frame)
    {
        _gateway = gateway;
        _definitions = definitions;
        _widgets = widgets;
        _frame = frame;
    }

    /// <summary>
    /// Shows one sample. When a part of the game, its model or the texts fail, the hub says so in a label, so one
    /// broken state never hides the others.
    /// </summary>
    internal void Open(JsonElement state)
    {
        _gateway.RequireThread();
        Clear();
        var sample = CampSiteSample.Read(definitions: _definitions, state: state);
        (Control panel, VBoxContainer about) = _frame.Open(state: state, about: sample.Building is not null
                ? _besidePanel : sample.Camp.Alarm ? _besideSign : CampStageFrame.BelowTab);
        try
        {
            FoundationRunReadback readback = CampJobWire.Readback(camp: sample.Camp, site: sample);
            if (sample.Building is null)
            {
                ShowTab(sample: sample, readback: readback, content: _frame.Content(panel: panel));
                ShowSign(readback: readback, panel: panel);
            }
            else
            {
                ShowPanel(sample: sample, readback: readback, panel: panel);
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            _widgets.AddLabel(parent: about, name: "BuildingError", text: "The building failed: " + error.Message);
        }
    }

    /// <summary>
    /// Lets the parts of the game go. The nodes belong to the hub widgets, which free them; the HUD goes first, because
    /// it puts its scene back.
    /// </summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        _tab?.ForgetControls();
        _tab = null;
        _site?.Dispose();
        _site = null;
        _sign?.Remove();
        _sign = null;
        _hud?.Dispose();
        _hud = null;
    }

    /// <summary>The time of the window. It stands still, so nothing fades.</summary>
    private const long Now = 1;

    /// <summary>The place of the hub labels left of the site panel, which keeps its place on the screen.</summary>
    private static readonly Rect2 _besidePanel = new(x: 0, y: 0, width: 760, height: 584);

    /// <summary>The place of the hub labels below the Main tab and left of the alarm sign.</summary>
    private static readonly Rect2 _besideSign = new(x: 0, y: 488, width: 1040, height: 96);

    /// <summary>The place of the alarm sign below the Main tab, from the corner of the hub panel.</summary>
    private static readonly Vector2 _signAt = new(x: 1064, y: 496);

    private static readonly Vector2 _gameScreen = new(x: 1280, y: 720);

    /// <summary>The place of the site panel on that screen. A wider window docks it further right.</summary>
    private static readonly Vector2 _panelAt = new(x: 808, y: 112);

    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _definitions;
    private readonly CampWidgets _widgets;
    private readonly CampStageFrame _frame;
    private CampMainTab? _tab;
    private FoundationSitePanel? _site;
    private HudRunScene? _hud;
    private HudPaneAlarm? _sign;

    private void ShowTab(CampSiteSample sample, FoundationRunReadback readback, Control content)
    {
        _gateway.RequireThread();
        _tab = new CampMainTab(gateway: _gateway, layout: new FoundationCampLayout(gateway: _gateway),
                copy: _frame.Copy, model: new FoundationCampInteraction(), feed: new CampPeopleFeed(
                        readback: () => readback, epoch: () => CampJobWire.Epoch, now: () => Now,
                        survivor: () => sample.Camp.Player, confirm: () => { }, submit: _ => { }));
        _tab.DrawMain(content: content);
    }

    /// <summary>
    /// Shows the alarm sign when the world says that the alarm is on. The HUD puts it at its place on the screen, which
    /// the hub needs for the tab, so the whole HUD scene is moved. The scene has the two nodes that the HUD dresses.
    /// </summary>
    private void ShowSign(FoundationRunReadback readback, Control panel)
    {
        _gateway.RequireThread();
        if (!HudPaneAlarm.On(world: readback.World))
        {
            return;
        }

        Control scene = Screen(name: "HudScene", panel: panel);
        scene.AddChild(node: new Label { Name = "Hint", Visible = false });
        scene.AddChild(node: new VBoxContainer { Name = "Roster", Visible = false });
        _hud ??= new HudRunScene(root: scene, gateway: _gateway, copy: _frame.Copy, names: new ControlNames(
                gateway: _gateway, settings: new ControlSettings(), copy: _frame.Copy), open: () => { });
        _sign = new HudPaneAlarm(owner: _hud, gateway: _gateway, root: scene, text: _frame.Copy.Text(
                id: "camp.bell.on"));
        _sign.Observe(world: readback.World);
        scene.Position = _signAt - scene.GetNode<Control>(path: "AlarmSign").Position;
    }

    /// <summary>
    /// Shows the site panel as the game opens it at the building, at its place on the screen. The layer behind the
    /// panel takes the whole mouse in the game; here the hub needs it. The panel also takes the keyboard, so the focus
    /// goes back to the control of the hub that had it.
    /// </summary>
    private void ShowPanel(CampSiteSample sample, FoundationRunReadback readback, Control panel)
    {
        _gateway.RequireThread();
        Control screen = Screen(name: "SiteScreen", panel: panel);
        screen.Position = -panel.Position;
        var sites = new FoundationCampSites
        {
            Facts = CampBuildingLoader.Load(gateway: _gateway),
            ItemLines = id => new InventoryTexts(copy: _frame.Copy).Lines(facts: _frame.Art.Facts.Of(definition: id)),
        };
        CampOrderView view = sites.Build(copy: _frame.Copy, readback: readback, epoch: CampJobWire.Epoch,
                survivor: sample.Camp.Player, generation: CampJobWire.Epoch, site: sample.Id, result: null,
                inFlight: null, now: Now);
        _site ??= new FoundationSitePanel(root: screen, gateway: _gateway, layout: new FoundationCampLayout(
                gateway: _gateway), copy: _frame.Copy, order: _ => { }, choose: _ => { }, toggle: () => { },
                close: () => { }, bench: _ => { }, picture: id => _frame.Art.Picture(definition: id),
                hold: new InventoryPaneHold(gateway: _gateway));
        Viewport viewport = screen.GetViewport();
        Control? focus = viewport.GuiGetFocusOwner();
        _site.Open(theme: _frame.GameTheme);
        screen.GetNode<Control>(path: "SitePanel").MouseFilter = Control.MouseFilterEnum.Ignore;
        screen.GetNode<Control>(path: "SitePanel/SitePanels").Position = _panelAt;
        _site.Apply(view: view, choices: [(sample.Id, view.Title)], list: false, pending: false);
        viewport.GuiReleaseFocus();
        focus?.GrabFocus();
    }

    /// <summary>Makes an empty control of the size of the game screen, which takes no mouse.</summary>
    private Control Screen(string name, Control panel)
    {
        _gateway.RequireThread();
        var screen = new Control
        {
            Name = name,
            Size = _gameScreen,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(node: screen);
        return screen;
    }
}
