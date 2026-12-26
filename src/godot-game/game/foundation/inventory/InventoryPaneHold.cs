using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Reads the presses of the inventory and of every tab of the camp window, so that neither builds its controls again
/// while the player holds one of them.
/// </summary>
internal sealed class InventoryPaneHold
{
    internal InventoryPaneHold(MainThreadGateway gateway)
    {
        _gateway = gateway;
        _press = new HeldPress(down: Down);
    }

    /// <summary>Notes a press of the left mouse button, Enter or Space before the controls get the event.</summary>
    internal void Notice(InputEvent input)
    {
        _gateway.RequireThread();
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            _press.Begin(input: HeldPressInput.Mouse);
        }
        else if (input is InputEventKey { Pressed: true, Echo: false } && input.IsAction(action: Accept))
        {
            _press.Begin(input: HeldPressInput.Accept);
        }
    }

    /// <summary>Forgets the press, so the next draw does not wait for its release.</summary>
    internal void End()
    {
        _press.End();
    }

    /// <summary>Gets whether a draw has to wait for the release in this frame.</summary>
    internal bool Waits(bool dragging)
    {
        return _press.Waits(dragging: dragging);
    }

    /// <summary>The engine's action that presses the control with the focus.</summary>
    private const string Accept = "ui_accept";

    private readonly MainThreadGateway _gateway;
    private readonly HeldPress _press;

    private bool Down(HeldPressInput input)
    {
        _gateway.RequireThread();
        return input is HeldPressInput.Mouse ? Input.IsMouseButtonPressed(button: MouseButton.Left)
                : Input.IsActionPressed(action: Accept);
    }
}
