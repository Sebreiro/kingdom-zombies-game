namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>One DT-12 archetype: body, health, walk speed, unarmed attack, the factor on weapon damage and force,
/// and weight.</summary>
internal sealed record ArchetypeSettings
{
    internal ArchetypeSettings(string id, string bodyId, decimal health, decimal walkSpeed, decimal unarmedDamage,
            decimal unarmedInterval, decimal unarmedForce, decimal weaponFactor, decimal weight, decimal windUp)
    {
        Id = id;
        BodyId = bodyId;
        Health = health;
        WalkSpeed = walkSpeed;
        UnarmedDamage = unarmedDamage;
        UnarmedInterval = unarmedInterval;
        UnarmedForce = unarmedForce;
        WeaponFactor = weaponFactor;
        Weight = weight;
        WindUp = windUp;
    }

    internal string Id { get; }
    internal string BodyId { get; }
    internal decimal Health { get; }

    /// <summary>Units per second.</summary>
    internal decimal WalkSpeed { get; }
    internal decimal UnarmedDamage { get; }

    /// <summary>Milliseconds.</summary>
    internal decimal UnarmedInterval { get; }
    internal decimal UnarmedForce { get; }
    internal decimal WeaponFactor { get; }

    /// <summary>What a blow needs more force than, to move the body.</summary>
    internal decimal Weight { get; }

    /// <summary>Milliseconds from the start of a melee blow until it lands.</summary>
    internal decimal WindUp { get; }
}
