using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Keeps the internal run operations callable on the session itself, so the callers of
/// <see cref="FoundationSession"/> stay unchanged while the work lives in the session components.
/// </summary>
internal static class SessionCalls
{
#if DEBUG
    internal static bool PlaceFixtureSuccessors(this FoundationSession session, decimal position)
    {
        return session.Authority.PlaceFixtureSuccessors(position: position);
    }
#endif

    internal static byte[] CaptureRunSnapshot(this FoundationSession session)
    {
        return session.Persistence.CaptureRunSnapshot();
    }

    internal static bool TryRestoreRunSnapshot(this FoundationSession session, ReadOnlySpan<byte> data,
            out string? error)
    {
        return session.Persistence.TryRestoreRunSnapshot(data: data, error: out error);
    }

    internal static SuccessionView? ReadSuccession(this FoundationSession session, string bindingId)
    {
        return session.Authority.ReadSuccession(bindingId: bindingId);
    }

    internal static ImmutableArray<SuccessionOutcome> RequestRespawns(this FoundationSession session,
            ImmutableArray<SuccessionRequest> requests)
    {
        return session.Authority.RequestRespawns(requests: requests);
    }

    internal static CombatOutcome Attack(this FoundationSession session, ItemActionController controller,
            long sequence, CombatAim? aim = null, CombatHand? hand = null, bool heavy = false)
    {
        return session.Commands.Attack(controller: controller, sequence: sequence, aim: aim, hand: hand,
                heavy: heavy);
    }

    internal static CombatOutcome Shove(this FoundationSession session, ItemActionController controller,
            long sequence, CombatAim aim)
    {
        return session.Commands.Shove(controller: controller, sequence: sequence, aim: aim);
    }

    internal static CombatOutcome AttackUncontrolled(this FoundationSession session, string survivorId,
            long sequence, CombatAim? aim = null)
    {
        return session.Commands.AttackUncontrolled(survivorId: survivorId, sequence: sequence, aim: aim);
    }

    internal static CombatBowView? ReadBow(this FoundationSession session, ItemActionController controller,
            CombatAim aim)
    {
        return session.Commands.ReadBow(controller: controller, aim: aim);
    }

    internal static bool TryAddHostile(this FoundationSession session, string id, decimal position, int facing,
            decimal health)
    {
        return session.Authority.TryAddHostile(id: id, position: position, facing: facing, health: health);
    }

    internal static (bool accepted, LocomotionBlock reason) TryAcceptMotion(this FoundationSession session,
            ItemActionController controller, long sequence, LocomotionInput input)
    {
        return session.Commands.TryAcceptMotion(controller: controller, sequence: sequence, input: input);
    }

    internal static T UnderInventoryAuthority<T>(this FoundationSession session, Func<RunPublication?, T> action)
    {
        return session.Authority.UnderInventoryAuthority(action: action);
    }

    internal static FoodResult ConsumeFood(this FoundationSession session, ItemActionController controller,
            long sequence, FoodRequest request)
    {
        return session.Commands.ConsumeFood(controller: controller, sequence: sequence, request: request);
    }

    internal static (CampActionStatus status, bool replayed) ApplyCampAction(this FoundationSession session,
            ItemActionController controller, long sequence, string kind,
            Func<RunPublication, RunSurvivor, PreparedCampAction> prepare)
    {
        return session.Commands.ApplyCampAction(controller: controller, sequence: sequence, kind: kind,
                prepare: prepare);
    }

    internal static bool TryUpdateVitals(this FoundationSession session, string survivorId, decimal health,
            decimal stamina)
    {
        return session.Authority.TryUpdateVitals(survivorId: survivorId, health: health, stamina: stamina);
    }

    internal static bool CanReach(this FoundationSession session, string bindingId, WorldAccess kind,
            string targetId)
    {
        return session.Authority.CanReach(bindingId: bindingId, kind: kind, targetId: targetId);
    }

    internal static (bool insideCamp, bool safeDistance)? SafetyFor(this FoundationSession session, string bindingId)
    {
        return session.Authority.SafetyFor(bindingId: bindingId);
    }

    internal static bool TryReplaceRunWorld(this FoundationSession session, RunWorld? candidate)
    {
        return session.Authority.TryReplaceRunWorld(candidate: candidate);
    }

    internal static bool TryEditInventory(this FoundationSession session,
            Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit)
    {
        return session.Commands.TryEditInventory(edit: edit);
    }

    internal static bool TryEditInventory(this FoundationSession session,
            Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit, out ItemTransferChange? change,
            LootDropSite? drop = null, string? survivorId = null)
    {
        return session.Commands.TryEditInventory(edit: edit, change: out change, drop: drop, survivorId: survivorId);
    }
}
