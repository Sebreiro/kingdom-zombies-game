using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Content;

internal sealed record SurvivorSettings
{
    internal SurvivorSettings(decimal maximumHealth, decimal maximumStamina, int refugeUnits, int dangerUnits,
            RunLocomotion.Settings? locomotion = null, RunVitals.Settings? vitals = null)
    {
        MaximumHealth = maximumHealth;
        MaximumStamina = maximumStamina;
        RefugeUnits = refugeUnits;
        DangerUnits = dangerUnits;
        Locomotion = locomotion ?? RunLocomotion.Settings.Default;
        Vitals = vitals ?? RunVitals.Settings.Default;
    }

    internal decimal MaximumHealth { get; }
    internal decimal MaximumStamina { get; }
    internal int RefugeUnits { get; }
    internal int DangerUnits { get; }
    internal RunLocomotion.Settings Locomotion { get; }
    internal RunVitals.Settings Vitals { get; }
}
