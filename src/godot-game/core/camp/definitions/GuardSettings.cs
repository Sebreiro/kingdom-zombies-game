using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>DT-11 guard profiles, tower sockets and the main-building attachments.</summary>
internal sealed record GuardSettings
{
    internal GuardSettings(ImmutableArray<GuardProfile> profiles,
            ImmutableDictionary<string, ImmutableArray<GuardSocket>> sockets, MainAttachments mainAttachments)
    {
        Profiles = profiles;
        Sockets = sockets;
        MainAttachments = mainAttachments;
    }

    internal ImmutableArray<GuardProfile> Profiles { get; }
    internal ImmutableDictionary<string, ImmutableArray<GuardSocket>> Sockets { get; }
    internal MainAttachments MainAttachments { get; }

    internal GuardProfile Profile(int tier)
    {
        return Profiles.FirstOrDefault(predicate: candidate => candidate.Tier == tier)
                ?? throw new InvalidOperationException(message: "guard profile tier " + tier);
    }
}
