namespace KingdomZombies.Foundation.Fight;

/// <summary>What a piece of an effect is.</summary>
internal enum FightPieceKind
{
    /// <summary>A drop of blood in the air. It ends when it reaches the ground.</summary>
    Drop,

    /// <summary>A drop that lies on the ground.</summary>
    Spot,

    /// <summary>A soft cloud: mist of blood, dust, or the flash of a hit on metal.</summary>
    Puff,
    Spark,
    Fiber,
}
