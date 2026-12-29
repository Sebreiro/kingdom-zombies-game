using System;
using System.Linq;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>Says which game a player runs. Two players can play together only when all three parts are equal.</summary>
internal sealed record PeerVersion
{
    internal const int MaximumReleaseLength = 32;
    internal const int ContentLength = 64;

    /// <summary>Gets a version for a session that never leaves this computer.</summary>
    internal static PeerVersion Unknown { get; } = new()
    {
        Protocol = FoundationProtocol.Version,
        Release = "0",
        Content = new string(c: '0', count: ContentLength),
    };

    /// <summary>Gets the number of the network format, from 1.</summary>
    internal required int Protocol { get; init; }

    /// <summary>Gets the release of the game in printable ASCII.</summary>
    internal required string Release { get; init; }

    /// <summary>Gets the identity of the game content in lower-case hex digits.</summary>
    internal required string Content { get; init; }

    /// <summary>Gets whether every part has its form.</summary>
    internal bool Valid => Protocol >= 1 && Release.Length is >= 1 and <= MaximumReleaseLength
            && Release.All(predicate: letter => letter is >= ' ' and <= '~') && Content.Length == ContentLength
            && Content.All(predicate: char.IsAsciiHexDigitLower);

    /// <summary>Gets the first part that differs from the own one: protocol, release, content.</summary>
    internal SessionReason Differs(PeerVersion own)
    {
        if (Protocol != own.Protocol)
        {
            return SessionReason.Protocol;
        }

        if (!StringComparer.Ordinal.Equals(x: Release, y: own.Release))
        {
            return SessionReason.Release;
        }

        return StringComparer.Ordinal.Equals(x: Content, y: own.Content) ? SessionReason.None
                : SessionReason.Content;
    }
}
