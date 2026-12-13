using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the camp window's tab layer: the transparent full-viewport capture layer of the People, Food sales and
/// Main building tabs with its header row and content frame, and the three tabs it draws and updates. The window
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
            Model model)
    {
        _owner = owner;
        _root = root;
        _gateway = gateway;
        _layout = layout;
        _copy = copy;
        _model = model;
        _mainTab = new CampMainTab(owner: owner, gateway: gateway, coordinator: coordinator, layout: layout,
                copy: copy, model: model);
        _peopleTab = new CampPeopleTab(owner: owner, gateway: gateway, coordinator: coordinator, layout: layout,
                copy: copy, model: model);
        _foodTab = new CampFoodTab(owner: owner, gateway: gateway, layout: layout, copy: copy, model: model);
    }

    /// <summary>Gets the Food sales tab, whose quote and view the window observation reads.</summary>
    internal CampFoodTab FoodTab => _foodTab;

    /// <summary>Gets the People tab, whose selection and view the window observation reads.</summary>
    internal CampPeopleTab PeopleTab => _peopleTab;

    /// <summary>Gets the Main building tab, whose view the window observation reads.</summary>
    internal CampMainTab MainTab => _mainTab;

    /// <summary>Gets whether a non-Stash tab has built the capture layer, which the window rebuilds if not.</summary>
    internal bool HasLayer => _layer is not null;

    /// <summary>Gets or sets the active tab button of the last header, which Escape refocuses.</summary>
    internal Button? ActiveTabButton { get; set; }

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
    private readonly CampFoodTab _foodTab;
    private readonly CampPeopleTab _peopleTab;
    private readonly CampMainTab _mainTab;
    private Control? _layer;
    private Control? _panels;

    /// <summary>
    /// Builds the transparent full-viewport capture layer for the People, Food sales and Main building tabs, like the
    /// delivered InventoryWorkspace layer. It draws nothing over the HUD action row, which stays visible (D-21).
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
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        _root.AddChild(node: _layer);
        _layer.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _layer.SetMeta(name: "capturing", value: true);
    }

    /// <summary>
    /// Rebuilds a non-Stash tab: the delivered workspace frame at 0.88 (D-02), then the header row, then the content
    /// frame. Focus returns to the active tab after each rebuild.
    /// </summary>
    private void Draw()
    {
        _gateway.RequireThread();
        if (_layer is null)
        {
            return;
        }

        _layout.Retire(node: _panels);
        Rect bounds = _layout.Bounds(root: _root);
        _panels = _layout.Surface(parent: _layer, name: "CampPanels", frame: bounds, opacity: 0.88f,
                theme: _owner.Art?.Theme);
        (float _, Button active) = _owner.DrawHeader(parent: _panels);
        Rect frame = CampWindowChrome.ContentFrame(bounds: bounds);
        var content = new Control { Name = "CampContent", MouseFilter = Control.MouseFilterEnum.Pass };
        _panels.AddChild(node: content);
        _layout.Put(control: content, frame: frame);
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
