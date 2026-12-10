namespace KingdomZombies.Core.Combat;

/// <summary>
/// Who released an arrow or struck a hit. Structure means an intrinsic structural guard slot with no body,
/// inventory or population.
/// </summary>
internal enum DamageSourceKind
{
    /// <summary>A survivor, friendly or hostile, named by its survivor ID.</summary>
    Survivor,

    /// <summary>A structural guard slot, named by its slot ID.</summary>
    Structure,
}
