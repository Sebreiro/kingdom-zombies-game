using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Puts the card of the in-run menu clear of the clock.</summary>
internal static class MenuCardPane
{
    /// <summary>
    /// Moves the room of the card below a clock with several lines, and gets how high the card may be. The name of the
    /// node is the link to the clock. In a full screen the clock stands at the bottom and changes nothing.
    /// </summary>
    internal static double Put(Control overlay, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Control? clock = overlay.GetParent().GetNodeOrNull<Control>(path: "RunHud/ClockBackplate");
        double edge = clock?.IsVisibleInTree() == true && clock.GlobalPosition.Y < RunMenuRoom.CardEdge
                ? clock.GetGlobalRect().End.Y : 0;
        (double top, double below, double tallest) = RunMenuRoom.Of(clock: edge,
                view: overlay.GetViewportRect().Size.Y);
        Control room = overlay.GetNode<Control>(path: "Center");
        (room.OffsetTop, room.OffsetBottom) = ((float)top, (float)-below);
        return tallest;
    }
}
