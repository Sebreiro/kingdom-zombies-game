namespace KingdomZombies.Foundation.Cloth;

/// <summary>How a kind of cloth behaves. Lengths are in units and times in seconds.</summary>
internal sealed record ClothSettings
{
    /// <summary>Gets the pull to the ground in units per second squared.</summary>
    internal float Gravity { get; init; } = 9.8f;

    /// <summary>Gets how strongly the air takes the cloth along: a light flag more than a heavy cloak.</summary>
    internal float Drag { get; init; } = 6;

    /// <summary>Gets the share of the wind that beats across it and makes the cloth flutter.</summary>
    internal float Flutter { get; init; } = 1;

    /// <summary>Gets how often the threads pull their points together in one step.</summary>
    internal int Rounds { get; init; } = 4;

    /// <summary>
    /// Gets how much a thread resists being pushed together, 0 to 1. A thread always resists being pulled apart.
    /// </summary>
    internal float Crush { get; init; } = 0.15f;

    /// <summary>Gets the stretch at which a sound thread breaks, as a multiple of its length.</summary>
    internal float Break { get; init; } = 2.5f;

    /// <summary>Gets the stretch at which a thread beside a hole breaks.</summary>
    internal float WeakBreak { get; init; } = 1.3f;

    /// <summary>Gets how long a scrap that is torn off stays in the air or on the ground before it is gone.</summary>
    internal float LooseSeconds { get; init; } = 5;
}
