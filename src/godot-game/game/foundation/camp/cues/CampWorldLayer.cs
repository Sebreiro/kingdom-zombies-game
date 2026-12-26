namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The layers of the camp ground, from back to front. The main building, the walls and the towers stand on layer 0.
/// The plants keep the layers 2 and 3 of <c>content/world/map.json</c>, and a zombie walks on layer 5, a survivor on
/// layer 7. A barracks, a sawmill and a workshop stand between the plants and the characters, so the crown of a fruit
/// tree is behind them. Everything small on the ground stays in front of every building.
/// </summary>
internal static class CampWorldLayer
{
    /// <summary>The main building, the walls, the towers and the watch platforms.</summary>
    internal const int Structures = 0;

    /// <summary>
    /// The stump of a cleared tree: in front of the stain of a bloater and the ruin of a portal, behind the plants.
    /// </summary>
    internal const int Stumps = 1;

    /// <summary>The barracks, the sawmill and the workshop: in front of every plant.</summary>
    internal const int Buildings = 4;

    /// <summary>
    /// Animals, carcasses and the archers on their posts. They share the layer of the buildings and are drawn after
    /// them, because the groups of the sites are made first. The banner of a rally has this layer too. It stands
    /// between the ground and the archers, which have a node of their own.
    /// </summary>
    internal const int Ground = Buildings;

    /// <summary>
    /// Arrows that stick in something. They share the layer of the zombies and are made before them, so every
    /// character is still in front.
    /// </summary>
    internal const int StuckArrows = 5;

    /// <summary>Gets the layer a Sites row of a kind stands on.</summary>
    internal static int Of(string kind)
    {
        return kind is "Barracks" or "Sawmill" or "Workshop" ? Buildings : Structures;
    }
}
