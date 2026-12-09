using System;
using System.Collections.Generic;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Independently enumerates the exact engine-free production sources compiled by the proof project.</summary>
internal static class FoundationLinkedSources
{
    internal static IReadOnlyList<string> Paths { get; } = Array.AsReadOnly<string>(array:
    [
        "src/godot-game/game/foundation/FoundationDisplay.cs",
        "src/godot-game/game/foundation/world/FoundationPresentation.cs",
        "src/godot-game/game/foundation/world/FoundationActorNode.cs",
        "src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs",
        "src/godot-game/game/foundation/automation/FoundationCapturePublication.cs",
        "src/godot-game/game/foundation/automation/FoundationDrawRequest.cs",
        "src/godot-game/game/foundation/automation/FoundationObservationScope.cs",
        "src/godot-game/game/foundation/menu/LocalProfileService.cs",
        "src/godot-game/game/foundation/menu/LocalProfileStorage.cs",
        "src/godot-game/game/foundation/network/LanDiscoveryService.cs",
        "src/godot-game/game/foundation/network/DiscoveryCodec.cs",
        "src/godot-game/game/foundation/menu/FoundationBrowser.cs",
        "src/godot-game/game/foundation/session/FoundationServices.cs",
        "src/godot-game/multiplayer-abstractions/IIdentityService.cs",
        "src/godot-game/multiplayer-abstractions/IDiscoveryService.cs",
        "src/godot-game/multiplayer-abstractions/PlayerProfile.cs",
        "src/godot-game/multiplayer-abstractions/SessionAdvertisement.cs",
        "src/godot-game/game/foundation/FoundationInput.cs",
        "src/godot-game/game/foundation/inventory/FoundationInventoryInteraction.cs",
        "src/godot-game/game/foundation/camp/FoundationCampInteraction.cs",
        "src/godot-game/game/foundation/camp/FoundationCampQuote.cs",
        "src/godot-game/game/foundation/camp/FoundationCampRoster.cs",
        "src/godot-game/game/foundation/camp/FoundationCampSites.cs",
        "src/godot-game/game/foundation/camp/cues/FoundationCampCueState.cs",
        "src/godot-game/game/foundation/hud/FoundationHudState.cs",
        "src/godot-game/game/foundation/camp/FoundationCampCopy.cs",
        "src/godot-game/game/foundation/camp/audio/FoundationCampAudio.cs",
        "src/godot-game/game/foundation/hud/FoundationSpectator.cs",
        "src/godot-game/game/foundation/session/FoundationCoordinator.cs",
        "src/godot-game/game/foundation/session/FoundationCoordinator.RunWire.cs",
        "src/godot-game/game/foundation/session/FoundationPeerLink.cs",
        "src/godot-game/game/foundation/session/FoundationViewInbox.cs",
        "src/godot-game/game/foundation/session/FoundationPublicWorld.cs",
        "src/godot-game/game/foundation/session/FoundationRunFrame.cs",
        "src/godot-game/game/foundation/session/FoundationRunView.cs",
        "src/godot-game/game/foundation/session/FoundationRunReadback.cs",
        "src/godot-game/game/foundation/session/FoundationCoordinator.Admission.cs",
        "src/godot-game/game/foundation/session/FoundationCoordinator.Lifetime.cs",
        "src/godot-game/game/foundation/session/FoundationCoordinator.GuestPublication.cs",
        "src/godot-game/game/foundation/network/FoundationProtocol.cs",
        "src/godot-game/game/foundation/camp/FoundationCampProtocol.cs",
        "src/godot-game/game/foundation/network/FoundationWireFrame.cs",
        "src/godot-game/game/foundation/network/FoundationEnvelope.cs",
        "src/godot-game/game/foundation/session/FoundationPeerBinding.cs",
        "src/godot-game/game/foundation/session/FoundationAdmissionHistory.cs",
        "src/godot-game/game/foundation/network/FoundationEndpoint.cs",
        "src/godot-game/multiplayer-abstractions/IConnectionService.cs",
        "src/godot-game/multiplayer-abstractions/ConnectionPacket.cs",
    ]);
}
