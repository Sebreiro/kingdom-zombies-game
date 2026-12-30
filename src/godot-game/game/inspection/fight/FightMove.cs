namespace KingdomZombies.Inspection.Fight;

/// <summary>What the striker of a situation does.</summary>
internal enum FightMove
{
    /// <summary>Nobody strikes.</summary>
    None,

    /// <summary>A normal strike of a person. It hits at once.</summary>
    Strike,

    /// <summary>A heavy blow of a person. It lands after its wind-up.</summary>
    Heavy,

    /// <summary>A kick of a person. It hits at once and takes no health.</summary>
    Shove,

    /// <summary>A blow of a zombie. It lands after the wind-up of its kind.</summary>
    Blow,
}
