namespace KingdomZombies.Foundation.Campaign;

/// <summary>Names what a button does while the list of targets is open.</summary>
internal enum TargetKey
{
    /// <summary>It goes on to the world.</summary>
    World,

    /// <summary>It is taken without an effect.</summary>
    Taken,

    /// <summary>It moves the focus to the row above.</summary>
    Up,

    /// <summary>It moves the focus to the row below.</summary>
    Down,

    /// <summary>It chooses the row with the focus.</summary>
    Choose,

    /// <summary>It closes the list.</summary>
    Close,

    /// <summary>It chooses the row under the pointer, or closes the list beside it.</summary>
    Point,
}
