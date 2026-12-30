namespace KingdomZombies.Foundation.Fight;

/// <summary>The drops that lie on the ground.</summary>
internal sealed record SpotNumbers
{
    /// <summary>Gets how many spots lie at once. The oldest one goes first.</summary>
    internal required int Limit { get; init; }

    /// <summary>Gets how long a spot lies there, and how long it fades at the end of that time.</summary>
    internal required double Length { get; init; }
    internal required double Fade { get; init; }
    internal required double Opacity { get; init; }
}
