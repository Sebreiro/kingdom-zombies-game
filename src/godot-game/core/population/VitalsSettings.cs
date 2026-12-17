namespace KingdomZombies.Core.Population;

internal sealed record VitalsSettings
{
    internal VitalsSettings(decimal staminaPerSecond, decimal staminaDelay, decimal healthPerSecond,
            decimal restDelay, decimal foodCooldown)
    {
        StaminaPerSecond = staminaPerSecond;
        StaminaDelay = staminaDelay;
        HealthPerSecond = healthPerSecond;
        RestDelay = restDelay;
        FoodCooldown = foodCooldown;
    }

    internal static VitalsSettings Default { get; } = new(staminaPerSecond: 14, staminaDelay: 500,
            healthPerSecond: 2, restDelay: 5000, foodCooldown: 2000);
    internal decimal StaminaPerSecond { get; }
    internal decimal StaminaDelay { get; }
    internal decimal HealthPerSecond { get; }
    internal decimal RestDelay { get; }
    internal decimal FoodCooldown { get; }
}
