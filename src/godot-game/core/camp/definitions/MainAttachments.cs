using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The guards attached to the completed main building and the profile tier they attack with.</summary>
internal sealed record MainAttachments
{
    internal MainAttachments(int completedMainTier, int profileTier, ImmutableArray<GuardAttachment> attachments)
    {
        CompletedMainTier = completedMainTier;
        ProfileTier = profileTier;
        Attachments = attachments;
    }

    internal int CompletedMainTier { get; }
    internal int ProfileTier { get; }
    internal ImmutableArray<GuardAttachment> Attachments { get; }
}
