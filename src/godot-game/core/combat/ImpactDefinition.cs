namespace KingdomZombies.Core.Combat;

/// <summary>
/// What the margin of a blow does to the body that it hits. The margin is the force of the blow without the weight of
/// the body. Times are milliseconds and distances subunits.
/// </summary>
internal sealed record ImpactDefinition
{
    /// <summary>Gets the weight of every body that is no zombie of a known kind.</summary>
    internal required decimal SurvivorWeight { get; init; }

    /// <summary>Gets how far each point of the margin pushes a body.</summary>
    internal required decimal PushPerPoint { get; init; }
    internal required decimal PushMaximum { get; init; }

    /// <summary>Gets how long each point of the margin makes a body stagger.</summary>
    internal required decimal StaggerPerPoint { get; init; }
    internal required decimal StaggerMaximum { get; init; }

    /// <summary>Gets the lowest margin that throws a body down.</summary>
    internal required decimal KnockdownMargin { get; init; }

    /// <summary>Gets the stamina below which every blow that takes health throws a body down.</summary>
    internal required decimal SpentStamina { get; init; }

    /// <summary>Gets how long a body lies on the ground.</summary>
    internal required decimal Down { get; init; }

    /// <summary>Gets how long a body needs to get up after that.</summary>
    internal required decimal Rise { get; init; }

    /// <summary>Gets how long nothing moves a body after it stands again.</summary>
    internal required decimal Steady { get; init; }

    /// <summary>
    /// Gets the share of the highest health at and below which everybody sees that a body is hurt. It changes the
    /// picture only.
    /// </summary>
    internal required decimal HurtHealth { get; init; }

    internal required HeavyBlowDefinition Heavy { get; init; }
    internal required ShoveDefinition Shove { get; init; }
}
