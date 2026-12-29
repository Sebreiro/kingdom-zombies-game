using Godot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Holds what the scene root lends to the owner of a run.</summary>
internal sealed record RunTools
{
    /// <summary>Gets the scene root with the menus and the world.</summary>
    internal required Control Root { get; init; }

    /// <summary>Gets the guard of the main thread.</summary>
    internal required MainThreadGateway Gateway { get; init; }

    /// <summary>Gets the held keys of the player.</summary>
    internal required FoundationInput Input { get; init; }

    /// <summary>Gets the panels and the world of the scene root.</summary>
    internal required RootScene Scene { get; init; }

    /// <summary>Gets the clock of the frame and the sessions that still close.</summary>
    internal required FoundationRuntimeState Runtime { get; init; }

    /// <summary>Gets the records of a test run.</summary>
    internal required FoundationDiagnostics Diagnostics { get; init; }
}
