using System;
using Godot;
using KingdomZombies.Proofs;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the bell on the Main building tab: one button and the line under it. The engine-free
/// <see cref="CampBellLines"/> decides every text and the enabled flag. The two controls are made once per content
/// build and updated in place, so a key that is held down is not lost.
/// </summary>
internal sealed class CampBellBlock
{
    internal CampBellBlock(MainThreadGateway gateway, FoundationCampLayout layout)
    {
        _gateway = gateway;
        _layout = layout;
    }

    /// <summary>Makes the button and its line at two content-local frames.</summary>
    internal void Draw(Control content, Rect button, Rect state, Action press)
    {
        _gateway.RequireThread();
        _button = _layout.ButtonAt(parent: content, name: "MainBell", text: "", at: button, action: press);
        _state = _layout.TextAt(content: content, name: "MainBellState", at: state, heading: false);
    }

    internal void Apply(CampBellView view)
    {
        _gateway.RequireThread();
        if (_button is not { } button || _state is not { } state)
        {
            return;
        }

        button.Text = view.Text;
        button.AccessibilityDescription = view.State;
        button.Disabled = !view.Enabled;
        state.Text = view.State;
        state.ThemeTypeVariation = view.Quiet ? "QuietLabel" : "";
    }

    /// <summary>Forgets the controls of the last content build when the content is rebuilt or removed.</summary>
    internal void Forget()
    {
        _button = null;
        _state = null;
    }

    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private Button? _button;
    private Label? _state;
}
