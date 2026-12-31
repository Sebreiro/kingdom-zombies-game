using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the camp window's tab layer: the full-screen capture layer of the People, Food sales and Main building
/// tabs with its backdrop, header row, steel panel and content, and the three tabs it draws and updates. The window
/// keeps the header builder, the single submit and every closing rule, and this class builds, projects, updates and
/// removes the layer.
/// </summary>
internal sealed class CampTabLayer : IDisposable
{
    /// <summary>Removes the capture layer; after the window's release it finds nothing left to remove.</summary>
    public void Dispose()
    {
        RemoveLayer();
    }

    internal CampTabLayer(FoundationCampWindow owner, Control root, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator, FoundationCampLayout layout, FoundationCampCopy copy,
            Model model, InventoryPaneHold hold, ControlNames names)
    {
        _owner = owner;
        _root = root;
        _gateway = gateway;
        _layout = layout;
        _copy = copy;
        _model = model;
        _hold = hold;
        _mainTab = new CampMainTab(owner: owner, gateway: gateway, coordinator: coordinator, layout: layout,
                copy: copy, model: model, names: names);
        _peopleTab = new CampPeopleTab(owner: owner, gateway: gateway, coordinator: coordinator, layout: layout,
                copy: copy, model: model, names: names);
        _foodTab = new CampFoodTab(owner: owner, gateway: gateway, layout: layout, copy: copy, model: model);
    }

    /// <summary>Gets the Food sales tab, whose quote and view the window observation reads.</summary>
    internal CampFoodTab FoodTab => _foodTab;

    /// <summary>Gets the People tab, whose selection and view the window observation reads.</summary>
    internal CampPeopleTab PeopleTab => _peopleTab;

    /// <summary>Gets the Main building tab, whose view the window observation reads.</summary>
    internal CampMainTab MainTab => _mainTab;

    /// <summary>Gets whether the layer stands for another window size, so the window has to build it again.</summary>
    internal bool Resized => _frames is not null && _frames != Measure();

    /// <summary>Gets or sets the active tab button of the last header, which Escape refocuses.</summary>
    internal Button? ActiveTabButton { get; set; }

    /// <summary>
    /// Gets whether the window has to build the open tab in this frame: without a layer at once, and after the camp
    /// scope came or went as soon as the player holds no control. Until then the tab only shows its opening line.
    /// </summary>
    internal bool NeedsDraw()
    {
        return _layer is null || _drawnPending != _model.Pending && !_hold.Waits(dragging: false);
    }

    internal void Project()
    {
        try
        {
            EnsureLayer();
            Draw();
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            _owner.Close(notice: _copy.Text(id: Model.UnavailableCopy));
        }
    }

    internal void UpdateTab()
    {
        if (_model.Active is CampWindowTab.Food)
        {
            _foodTab.UpdateFood();
        }
        else if (_model.Active is CampWindowTab.People)
        {
            _peopleTab.UpdatePeople();
        }
        else if (_model.Active is CampWindowTab.Main)
        {
            _mainTab.UpdateMain();
        }
    }

    internal void RemoveLayer()
    {
        _layout.Retire(node: _layer);
        _layer = null;
        _panels = null;
        _decor = null;
        _frames = null;
        ActiveTabButton = null;
        _foodTab.ForgetControls();
        _peopleTab.ForgetControls();
        _mainTab.ForgetControls();
    }

    /// <summary>
    /// Resolves a guest request from the readback feedback, then updates the active tab in place. A malformed scope
    /// closes the window with the recoverable-failure line (UIC-09).
    /// </summary>
    internal void Refresh()
    {
        try
        {
            _owner.Settle(outcome: _model.Requests.Resolve(feedback: _owner.CampFeedback(), now: _owner.Now));
            if (!_model.Pending)
            {
                UpdateTab();
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            _owner.Close(notice: _copy.Text(id: Model.UnavailableCopy));
        }
    }

    private readonly FoundationCampWindow _owner;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Model _model;
    private readonly InventoryPaneHold _hold;
    private readonly CampFoodTab _foodTab;
    private readonly CampPeopleTab _peopleTab;
    private readonly CampMainTab _mainTab;
    private Control? _layer;
    private Control? _panels;
    private StyleDecor? _decor;
    private InventoryScreenFrames? _frames;
    private bool _drawnPending;

    private InventoryScreenFrames Measure()
    {
        _gateway.RequireThread();
        Vector2 size = _root.GetViewportRect().Size;
        return new InventoryScreenFrames(width: (int)size.X, height: (int)size.Y, external: false);
    }

    /// <summary>
    /// Builds the full-screen capture layer for the People, Food sales and Main building tabs, like the
    /// InventoryWorkspace layer: the backdrop, the hazard line and one steel panel. They stay while the tabs change.
    /// </summary>
    private void EnsureLayer()
    {
        _gateway.RequireThread();
        if (_layer is not null)
        {
            return;
        }

        FoundationInventoryArt art = _owner.LoadedArt;
        _layer = new Control
        {
            Name = "CampWindow",
            ZIndex = 50,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Theme = art.Theme,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
        _root.AddChild(node: _layer);
        _layer.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _layer.SetMeta(name: "capturing", value: true);
        _frames = Measure();
        _decor = new StyleDecor(painter: new StylePainter(gateway: _gateway, theme: art.Theme), gateway: _gateway);
        _decor.AddBackdrop(parent: _layer);
        Rect line = _frames.HazardLine;
        _decor.AddHazard(parent: _layer, rect: new Rect2(x: line.X, y: line.Y, width: line.Width,
                height: line.Height));
        Rect panel = _frames.CampPanel;
        _decor.AddSteel(parent: _layer, name: "CampSteel", rect: new Rect2(x: panel.X, y: panel.Y, width: panel.Width,
                height: panel.Height), blood: false);
    }

    /// <summary>
    /// Rebuilds the controls of a non-Stash tab: the header row, the tab title on tape and the content. Focus returns
    /// to the active tab after each rebuild.
    /// </summary>
    private void Draw()
    {
        _gateway.RequireThread();
        if (_layer is null || _decor is null || _frames is null)
        {
            return;
        }

        _hold.End();
        _drawnPending = _model.Pending;
        _layout.Retire(node: _panels);
        _panels = _decor.AddScreen(parent: _layer, name: "CampPanels");
        Button active = _owner.DrawHeader(parent: _panels, frames: _frames);
        Rect heading = InventoryScreenFrames.Heading(panel: _frames.CampPanel);
        _decor.AddTape(parent: _panels, text: _copy.Text(id: CampWindowChrome.TabCopy(tab: _model.Active)),
                left: heading.X, top: heading.Y, limit: heading.X + heading.Width).Name = "TabTitle";
        var content = new Control { Name = "CampContent", MouseFilter = Control.MouseFilterEnum.Pass };
        _panels.AddChild(node: content);
        _layout.Put(control: content, frame: _frames.CampContent);
        DrawContent(content: content);
        active.GrabFocus();
    }

    /// <summary>
    /// Draws the active non-Stash tab's content. Before the current epoch's camp scope arrives it shows only the
    /// opening line and reuses no earlier content (UIC-04). The Food sales arm draws through
    /// <see cref="CampFoodTab"/>, the People arm through <see cref="CampPeopleTab"/> and the Main building arm
    /// through <see cref="CampMainTab"/>.
    /// </summary>
    private void DrawContent(Control content)
    {
        _gateway.RequireThread();
        _foodTab.ForgetControls();
        _peopleTab.ForgetControls();
        _mainTab.ForgetControls();
        if (_model.Pending)
        {
            Label opening = _layout.LabelAt(parent: content, text: _copy.Text(id: Model.PendingCopy),
                    at: new Rect(x: 16, y: 0, width: 1200, height: 48));
            opening.Name = "CampPending";
        }
        else if (_model.Active is CampWindowTab.Food)
        {
            _foodTab.DrawFood(content: content);
        }
        else if (_model.Active is CampWindowTab.People)
        {
            _peopleTab.DrawPeople(content: content);
        }
        else if (_model.Active is CampWindowTab.Main)
        {
            _mainTab.DrawMain(content: content);
        }
    }
}
