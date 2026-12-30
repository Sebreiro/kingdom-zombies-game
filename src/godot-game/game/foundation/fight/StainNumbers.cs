namespace KingdomZombies.Foundation.Fight;

/// <summary>How bodies and weapons get stained. A stain goes from 0, clean, to 1.</summary>
internal sealed record StainNumbers
{
    /// <summary>Gets what each point of lost health adds to the stain of the body.</summary>
    internal required double BodyPerDamage { get; init; }

    /// <summary>Gets what each point of lost health adds to the stain of the weapon.</summary>
    internal required double WeaponPerDamage { get; init; }

    /// <summary>Gets how long a full stain needs to fade away.</summary>
    internal required double Length { get; init; }
    internal required double Opacity { get; init; }
}
