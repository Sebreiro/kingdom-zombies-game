namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>One DT-12 archetype: body, health, walk speed, unarmed attack and the factor on weapon damage.</summary>
internal sealed record ArchetypeSettings
{
    internal ArchetypeSettings(string id, string bodyId, decimal health, decimal walkSpeed, decimal unarmedDamage,
            decimal unarmedInterval, decimal weaponFactor)
    {
        Id = id;
        BodyId = bodyId;
        Health = health;
        WalkSpeed = walkSpeed;
        UnarmedDamage = unarmedDamage;
        UnarmedInterval = unarmedInterval;
        WeaponFactor = weaponFactor;
    }

    internal string Id { get; }
    internal string BodyId { get; }
    internal decimal Health { get; }

    /// <summary>Units per second.</summary>
    internal decimal WalkSpeed { get; }
    internal decimal UnarmedDamage { get; }

    /// <summary>Milliseconds.</summary>
    internal decimal UnarmedInterval { get; }
    internal decimal WeaponFactor { get; }
}
