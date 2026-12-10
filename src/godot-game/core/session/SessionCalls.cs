using System;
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
    internal static byte[] CaptureRunSnapshot(this FoundationSession session)
    {
        return session.Persistence.CaptureRunSnapshot();
    }

    internal static bool TryRestoreRunSnapshot(this FoundationSession session, ReadOnlySpan<byte> data,
            out string? error)
    {
        return session.Persistence.TryRestoreRunSnapshot(data: data, error: out error);
    }

    internal static RunCombat.Outcome Attack(this FoundationSession session, ItemActionController controller,
            long sequence, RunCombat.Aim? aim = null)
    {
        return session.Commands.Attack(controller: controller, sequence: sequence, aim: aim);
    }

    internal static RunCombat.Outcome AttackUncontrolled(this FoundationSession session, string survivorId,
            long sequence, RunCombat.Aim? aim = null)
    {
        return session.Commands.AttackUncontrolled(survivorId: survivorId, sequence: sequence, aim: aim);
    }

    internal static RunCombat.BowView? ReadBow(this FoundationSession session, ItemActionController controller,
            RunCombat.Aim aim)
    {
        return session.Commands.ReadBow(controller: controller, aim: aim);
    }

    internal static (bool accepted, RunLocomotion.Block reason) TryAcceptMotion(this FoundationSession session,
            ItemActionController controller, long sequence, RunLocomotion.Input input)
    {
        return session.Commands.TryAcceptMotion(controller: controller, sequence: sequence, input: input);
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

    internal static bool TryEditInventory(this FoundationSession session,
            Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit)
    {
        return session.Commands.TryEditInventory(edit: edit);
    }

    internal static bool TryEditInventory(this FoundationSession session,
            Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit, out ItemTransferChange? change,
            RunDeathAndLoot.DropSite? drop = null)
    {
        return session.Commands.TryEditInventory(edit: edit, change: out change, drop: drop);
    }
}
