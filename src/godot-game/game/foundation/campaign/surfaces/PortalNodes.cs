using Godot;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>The nodes of one portal and what they show now.</summary>
internal sealed class PortalNodes
{
    internal PortalNodes(Node2D root, Sprite2D moving, Node2D debris, Node2D rocks, Node2D glow)
    {
        Root = root;
        Moving = moving;
        Debris = debris;
        Rocks = rocks;
        Glow = glow;
    }

    internal Node2D Root { get; }

    /// <summary>Gets the picture of the clip that plays.</summary>
    internal Sprite2D Moving { get; }

    /// <summary>Gets the parent of all pieces; the first ones are visible.</summary>
    internal Node2D Debris { get; }

    /// <summary>Gets the parent of the back and the front that fade after the destruction.</summary>
    internal Node2D Rocks { get; }

    /// <summary>Gets the parent of the two bright copies of the rocks.</summary>
    internal Node2D Glow { get; }

    /// <summary>Gets or sets what was drawn last, so that an equal frame changes no node.</summary>
    internal (string stage, int picture, double brightness, double rocks, double flash)? Drawn { get; set; }

    /// <summary>
    /// Gets or sets how many stones show and how opaque the fading rocks are, read from the nodes after they changed.
    /// </summary>
    internal (int stones, double rocks) Shown { get; set; }
}
