using System;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The DT-07 money item, recruitment, roles, equipment policy, work dispatch and hauling.</summary>
internal sealed record JobSettings
{
    internal JobSettings(string moneyItemId, Recruitment recruitment, ImmutableArray<JobRole> roles,
            EquipmentPolicy equipment, WorkDispatch work, HaulingPolicy hauling)
    {
        MoneyItemId = moneyItemId;
        Recruitment = recruitment;
        Roles = roles;
        Equipment = equipment;
        Work = work;
        Hauling = hauling;
    }

    internal string MoneyItemId { get; }
    internal Recruitment Recruitment { get; }
    internal ImmutableArray<JobRole> Roles { get; }
    internal EquipmentPolicy Equipment { get; }
    internal WorkDispatch Work { get; }
    internal HaulingPolicy Hauling { get; }

    internal bool TryGetRole(string id, [NotNullWhen(returnValue: true)] out JobRole? role)
    {
        role = Roles.FirstOrDefault(predicate: candidate => StringComparer.Ordinal.Equals(x: candidate.Id,
                y: id));
        return role is not null;
    }
}
