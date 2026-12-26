namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>One DT-13 quality row: money, weapon weights in pool order, and chances in percent.</summary>
internal sealed record QualitySettings
{
    internal QualitySettings(string id, (int lowest, int highest) money, WeightTable weaponWeights,
            int bodyArmorPercent, int platedSharePercent, int helmetPercent, int backpackPercent,
            int minimumConditionPercent, int coatSharePercent, int fieldBackpackSharePercent, int secondMeleePercent)
    {
        Id = id;
        Money = money;
        WeaponWeights = weaponWeights;
        BodyArmorPercent = bodyArmorPercent;
        PlatedSharePercent = platedSharePercent;
        HelmetPercent = helmetPercent;
        BackpackPercent = backpackPercent;
        MinimumConditionPercent = minimumConditionPercent;
        CoatSharePercent = coatSharePercent;
        FieldBackpackSharePercent = fieldBackpackSharePercent;
        SecondMeleePercent = secondMeleePercent;
    }

    internal string Id { get; }
    internal (int lowest, int highest) Money { get; }
    internal WeightTable WeaponWeights { get; }
    internal int BodyArmorPercent { get; }
    internal int PlatedSharePercent { get; }
    internal int HelmetPercent { get; }
    internal int BackpackPercent { get; }
    internal int MinimumConditionPercent { get; }
    internal int CoatSharePercent { get; }
    internal int FieldBackpackSharePercent { get; }
    internal int SecondMeleePercent { get; }
}
