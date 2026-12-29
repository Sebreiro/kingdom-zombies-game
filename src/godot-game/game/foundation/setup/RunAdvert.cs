using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Says what other players in the network read about a hosted run.</summary>
internal static class RunAdvert
{
    /// <summary>Gets the row of a hosted run in the session list. The address is left to the discovery.</summary>
    internal static SessionAdvertisement Of(FoundationSnapshot snapshot, string sessionName, PlayerProfile profile,
            string availability, int port)
    {
        return new SessionAdvertisement(sessionId: snapshot.SessionId,
                sessionName: FoundationDisplay.Label(value: sessionName),
                hostLabel: FoundationDisplay.Label(value: profile.DisplayName), address: "", port: port,
                occupied: snapshot.Participants.Length, availability: availability,
                protocol: FoundationProtocol.Version, content: FoundationProtocol.Content);
    }
}
