using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Content;

internal sealed record SurvivorSettings
{
    internal SurvivorSettings(decimal maximumHealth, decimal maximumStamina, int refugeUnits, int dangerUnits,
            LocomotionSettings? locomotion = null, VitalsSettings? vitals = null)
    {
        MaximumHealth = maximumHealth;
        MaximumStamina = maximumStamina;
        RefugeUnits = refugeUnits;
        DangerUnits = dangerUnits;
        Locomotion = locomotion ?? LocomotionSettings.Default;
        Vitals = vitals ?? VitalsSettings.Default;
    }

    internal decimal MaximumHealth { get; }
    internal decimal MaximumStamina { get; }
    internal int RefugeUnits { get; }
    internal int DangerUnits { get; }
    internal LocomotionSettings Locomotion { get; }
    internal VitalsSettings Vitals { get; }
}
