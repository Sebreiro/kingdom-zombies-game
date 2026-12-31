using Godot;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// The hint of the scene as one surface below it sees it. A surface begins below the hint. When both do not fit, the
/// surface matters more, and the hint gives way until the surface hides.
/// </summary>
internal sealed class HintSpace
{
    internal HintSpace(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets whether the surface needs the place of the hint.</summary>
    internal bool Taken { get; private set; }

    /// <summary>
    /// Gets the lower edge of the hint, or null while it does not show or gives way. A hint that gave way counts with
    /// its text, so it does not come back and go again in each frame.
    /// </summary>
    /// <param name="height">The height of the surface below the hint.</param>
    /// <param name="floor">The lowest place that the surface may reach.</param>
    internal double? Edge(double height, double floor)
    {
        _context.Gateway.RequireThread();
        Control hint = _context.Root.GetNode<Control>(path: "Hint");
        double? edge = hint.Visible ? hint.GetRect().End.Y
                : Taken ? hint.Position.Y + hint.GetCombinedMinimumSize().Y : null;
        Taken = ViewPlaces.HintGivesWay(hint: edge, height: height, floor: floor);
        if (Taken)
        {
            Lift(top: hint.Position.Y);
        }

        return Taken ? null : edge;
    }

    /// <summary>Gives the place back, because the surface does not show.</summary>
    internal void Free()
    {
        Taken = false;
    }

    private readonly SurfaceContext _context;

    /// <summary>
    /// Moves the message about the control into the place of the hint in the same frame. Else the surface would stand
    /// below the old place of the message for a moment. The name of the node is the link to the message.
    /// </summary>
    private void Lift(float top)
    {
        _context.Gateway.RequireThread();
        if (_context.Root.GetNodeOrNull<Control>(path: "ControlTransferred") is { } message)
        {
            message.Position = message.Position with { Y = ViewPlaces.BelowHint(top: top, bottom: top, gone: true) };
        }
    }
}
