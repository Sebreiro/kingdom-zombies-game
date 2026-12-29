namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The end of one arrow or spit. The host keeps a terrain impact for 3 s and every other one for 1 s, so a client that
/// remembers the arrow IDs it has seen plays each impact once.
/// </summary>
internal sealed record EquipmentProjectionImpact
{
    internal EquipmentProjectionImpact(long id, (double x, double y) at, (double x, double y) velocity, string kind,
            string target, double time)
    {
        Id = id;
        At = at;
        Velocity = velocity;
        Kind = kind;
        Target = target;
        Time = time;
    }

    /// <summary>Gets the ID of the arrow that ended here.</summary>
    internal long Id { get; }

    internal (double x, double y) At { get; }

    /// <summary>Gets the velocity at the contact in subunits per millisecond; it tilts an arrow stuck here.</summary>
    internal (double x, double y) Velocity { get; }

    /// <summary>
    /// Gets what the arrow met: Terrain, Defense, Survivor (zombies too), Wildlife or Portal, or Shield when the raised
    /// shield of the target stopped it and nobody was hit.
    /// </summary>
    internal string Kind { get; }

    /// <summary>
    /// Gets the ID of the target: an actor, a structure, a portal, an animal, a blocker or "ground". It is empty for a
    /// character that the host does not name, because it is hidden or has left the run.
    /// </summary>
    internal string Target { get; }

    /// <summary>Gets the run time of the contact in milliseconds.</summary>
    internal double Time { get; }

    /// <summary>Gets what ended here: Arrow or Spit.</summary>
    internal string Type { get; init; } = "Arrow";
}
