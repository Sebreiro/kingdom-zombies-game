using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Foundation.Session;

/// <summary>
/// Keeps the run requests and the bound run reads callable on the coordinator itself, so its callers stay
/// unchanged while the work lives in <see cref="FoundationRunRequests"/> and <see cref="FoundationRunAccess"/>.
/// </summary>
internal static class FoundationRunCalls
{
    internal static bool Submit(this FoundationCoordinator coordinator, int direction)
    {
        return coordinator.Requests.Submit(direction: direction);
    }

    internal static bool SubmitRunMotion(this FoundationCoordinator coordinator, int direction, bool sprint, bool jump,
            int look = 0)
    {
        return coordinator.Requests.SubmitRunMotion(direction: direction, sprint: sprint, jump: jump, look: look);
    }

    internal static (long sequence, string status)? SubmitDraw(this FoundationCoordinator coordinator,
            (decimal x, decimal y)? aim)
    {
        return coordinator.Requests.SubmitDraw(aim: aim);
    }

    internal static (long sequence, string status)? SubmitBag(this FoundationCoordinator coordinator, bool open)
    {
        return coordinator.Requests.SubmitBag(open: open);
    }

    internal static (long sequence, string status)? SubmitRunAction(this FoundationCoordinator coordinator,
            string kind, JsonElement request)
    {
        return coordinator.Requests.SubmitRunAction(kind: kind, request: request);
    }

    internal static void MissingQuickFood(this FoundationCoordinator coordinator)
    {
        coordinator.Requests.MissingQuickFood();
    }

    internal static bool RequestRunWindows(this FoundationCoordinator coordinator, long? ownGrid, long? externalGrid)
    {
        return coordinator.Requests.RequestRunWindows(ownGrid: ownGrid, externalGrid: externalGrid);
    }

    internal static bool RequestRunWorkspace(this FoundationCoordinator coordinator, ImmutableArray<long> own,
            ImmutableArray<long> external)
    {
        return coordinator.Requests.RequestRunWorkspace(own: own, external: external);
    }

    internal static bool RequestNearbyPage(this FoundationCoordinator coordinator, int page)
    {
        return coordinator.Requests.RequestNearbyPage(page: page);
    }

    internal static bool RequestRunCamp(this FoundationCoordinator coordinator, bool open)
    {
        return coordinator.Requests.RequestRunCamp(open: open);
    }

    internal static bool RequestExternalItemsPage(this FoundationCoordinator coordinator, long token, int page)
    {
        return coordinator.Requests.RequestExternalItemsPage(token: token, page: page);
    }

    internal static (string survivorId, long generation, long deathGeneration)? ReadBoundRunControl(
            this FoundationCoordinator coordinator, int sender)
    {
        return coordinator.Access.ReadBoundRunControl(sender: sender);
    }

    internal static (FoundationSnapshot roster, JsonElement world)? ReadRunPublic(
            this FoundationCoordinator coordinator)
    {
        return coordinator.Access.ReadRunPublic();
    }

    internal static (long revision, ImmutableArray<(string scope, long generation, long token,
            JsonElement header, ImmutableArray<JsonElement> rows)> views)? ReadBoundRunViews(
                    this FoundationCoordinator coordinator, int sender, long? ownGrid = null,
                    long? externalGrid = null, ImmutableArray<long> ownWindows = default,
                    ImmutableArray<long> externalWindows = default, int nearbyPage = 1,
                    (long token, int page) externalPage = default)
    {
        return coordinator.Access.ReadBoundRunViews(sender: sender, ownGrid: ownGrid, externalGrid: externalGrid,
                ownWindows: ownWindows, externalWindows: externalWindows, nearbyPage: nearbyPage,
                externalPage: externalPage);
    }

    internal static (string status, bool replayed, long revision) DispatchBoundRunAction(
            this FoundationCoordinator coordinator, int sender, (string survivor, long epoch, long sequence) key,
            string kind, JsonElement request)
    {
        return coordinator.Access.DispatchBoundRunAction(sender: sender, key: key, kind: kind, request: request);
    }
}
