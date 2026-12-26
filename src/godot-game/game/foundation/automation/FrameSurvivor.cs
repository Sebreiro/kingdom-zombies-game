namespace KingdomZombies.Foundation.Automation;

/// <summary>The own survivor in the brief facts of a frame record.</summary>
internal sealed record FrameSurvivor
{
    public required string Id { get; init; }

    /// <summary>Gets its place in the public world in subunits.</summary>
    public required decimal X { get; init; }
}
