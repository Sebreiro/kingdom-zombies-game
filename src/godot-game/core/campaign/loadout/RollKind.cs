namespace KingdomZombies.Core.Campaign.Loadout;

/// <summary>
/// The rolls for the belongings of one zombie, in the order in which they are drawn. A new roll belongs at the end,
/// because every later roll of a stream moves otherwise.
/// </summary>
internal enum RollKind
{
    Money,
    Weapon,
    WeaponCondition,
    ArcherArrows,
    BowArrows,
    BodyArmor,
    BodyArmorPlated,
    BodyArmorCondition,
    Helmet,
    HelmetCondition,
    Torso,
    TorsoCoat,
    Boots,
    Cap,
    Gloves,
    Face,
    Belt,
    Backpack,
    BackpackField,
    Pouch,
    SecondWeapon,
    SecondWeaponPick,
    SecondWeaponCondition,
    ExtraArrows,
    ExtraArrowsAmount,
    Food,
    FoodPick,
    FoodAmount,
    SpareWeapon,
    SpareWeaponPick,
    SpareWeaponCondition,
    SpareArmor,
    SpareArmorPlated,
    SpareArmorCondition,
}
