namespace KingdomZombies.Foundation.Hud;

internal sealed record HudStateItem
{
    internal HudStateItem(long id, string definition, string icon, int quantity, decimal? condition, decimal? maximum)
    {
        Id = id;
        Definition = definition;
        Icon = icon;
        Quantity = quantity;
        Condition = condition;
        Maximum = maximum;
    }

    internal long Id { get; }
    internal string Definition { get; }
    internal string Icon { get; }
    internal int Quantity { get; }
    internal decimal? Condition { get; }
    internal decimal? Maximum { get; }
}
