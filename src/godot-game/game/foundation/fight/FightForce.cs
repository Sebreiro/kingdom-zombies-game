namespace KingdomZombies.Foundation.Fight;

/// <summary>What a blow did to the stance of the body. A greater one includes the smaller ones.</summary>
internal enum FightForce
{
    /// <summary>The body only flinched, or not even that.</summary>
    Plain,
    Stagger,
    Down,
    Kill,
}
