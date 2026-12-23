namespace KingdomZombies.Foundation.Campaign;

/// <summary>One effect picture at one moment. Its place is in subunits.</summary>
internal sealed record EffectPicture
{
    internal EffectKind Kind { get; init; }

    /// <summary>Gets the ID of the source. It is unique within one kind.</summary>
    internal string Id { get; init; } = "";

    internal double X { get; init; }
    internal double Y { get; init; }

    /// <summary>Gets the direction of the flight in radians, clockwise on the screen from the right.</summary>
    internal double Rotation { get; init; }

    /// <summary>Gets the number of the picture in its series, from 0 to 7.</summary>
    internal int Frame { get; init; }

    /// <summary>Gets how opaque the picture is, from 0 to 1.</summary>
    internal double Alpha { get; init; } = 1;

    /// <summary>Gets the share of its time that has passed, from 0 to 1. A flying spit keeps 0.</summary>
    internal double Progress { get; init; }

    /// <summary>Gets how far a stain reaches to each side, and a burst at its end, in pixels of the world.</summary>
    internal double Radius { get; init; }
}
