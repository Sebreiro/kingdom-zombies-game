using System;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Session;

/// <summary>Composes three independent service ports into the existing production coordinator.</summary>
internal sealed class FoundationServices
{
    internal const string VersionMissing = "OWN_VERSION_REQUIRED";

    internal FoundationServices(IIdentityService identity, IDiscoveryService discovery,
            Func<IConnectionService> connection)
    {
        Identity = identity;
        Discovery = discovery;
        _connection = connection;
        Browser.Replace(service: discovery);
    }

    internal IIdentityService Identity { get; }
    internal IDiscoveryService Discovery { get; private set; }
    internal FoundationBrowser Browser { get; } = new();

    /// <summary>
    /// Gets or sets which game this player runs, or null when it is not known. Without it nobody goes on the network.
    /// </summary>
    internal PeerVersion? Own { get; set; }

    internal FoundationCoordinator Create(bool connected, Func<long> nowMilliseconds)
    {
        if (Identity.FailureReason.Length > 0)
        {
            throw new InvalidOperationException(message: Identity.FailureReason);
        }

        PlayerProfile profile = Identity.Selected
                ?? throw new InvalidOperationException(message: Identity.FailureReason);
        if (connected && Own is null)
        {
            throw new InvalidOperationException(message: VersionMissing);
        }

        return new FoundationCoordinator(playerId: profile.PlayerId, label: FoundationDisplay.Label(
                value: profile.DisplayName),
                connection: connected ? _connection() : null, nowMilliseconds: nowMilliseconds, own: Own);
    }

    /// <summary>Gets what this player reads about the end of a session.</summary>
    internal string Explain(SessionRefusal refusal, FoundationCampCopy copy)
    {
        return FoundationCopy.Reason(refusal: refusal, copy: copy, own: Own ?? PeerVersion.Unknown, joinSeconds: 30);
    }

    internal void ReplaceDiscovery(IDiscoveryService discovery)
    {
        Discovery.Dispose();
        Discovery = discovery;
        Browser.Replace(service: discovery);
    }

    internal void Update(long nowMilliseconds)
    {
        Browser.Publish(generation: Discovery.Generation, rows: Discovery.Update(nowMilliseconds: nowMilliseconds),
                error: Discovery.FailureReason);
    }

    private readonly Func<IConnectionService> _connection;
}
