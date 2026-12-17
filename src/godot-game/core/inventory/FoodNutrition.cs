namespace KingdomZombies.Core.Inventory;

internal sealed record FoodNutrition
{
    internal FoodNutrition(decimal health, decimal stamina)
    {
        Health = health;
        Stamina = stamina;
    }

    internal decimal Health { get; }
    internal decimal Stamina { get; }
}
