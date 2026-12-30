using System;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Combat;

/// <summary>Finds the held bow, draws it and reads how far it is drawn on the run clock.</summary>
internal static class RunBowDraw
{
    /// <summary>Finds a held bow and the item in the other hand; a bow in the left hand counts first.</summary>
    internal static (InventoryItem bow, InventoryItem? other)? Held(RunInventory inventory, string survivorId)
    {
        InventoryItem? left = inventory.Equipped(survivorId: survivorId, slot: "left-hand");
        InventoryItem? right = inventory.Equipped(survivorId: survivorId, slot: "right-hand");
        return left is { DefinitionId: "IT-07" } ? (left, right)
                : right is { DefinitionId: "IT-07" } ? (right, left) : null;
    }

    /// <summary>Checks that the bow is not broken and that the other hand holds arrows.</summary>
    internal static CombatStatus Readiness(InventoryItem bow, InventoryItem? other)
    {
        if (bow.Condition is not > 0)
        {
            return CombatStatus.BrokenWeapon;
        }

        return other switch
        {
            null => CombatStatus.EmptyAmmo,
            { DefinitionId: "IT-02" } => CombatStatus.Accepted,
            _ => CombatStatus.IncompatibleHands,
        };
    }

    /// <summary>Gets whether the hands of a survivor can hold a drawn bow.</summary>
    internal static bool Ready(RunInventory inventory, string survivorId)
    {
        return Held(inventory: inventory, survivorId: survivorId) is { } hands
                && Readiness(bow: hands.bow, other: hands.other) == CombatStatus.Accepted;
    }

    /// <summary>
    /// Starts a draw toward the aim, or moves the aim of a running draw without changing its start. A new draw waits
    /// until the bow arm has recovered for its share of the running attack interval. The survivor turns to the aim
    /// and closes an open bag. A survivor that is down draws nothing.
    /// </summary>
    internal static (CombatStatus status, RunSurvivor? survivor) Pull(RunPublication current, RunSurvivor survivor,
            CombatAim aim)
    {
        if (survivor.IsDown(now: current.ElapsedMilliseconds))
        {
            return (CombatStatus.Rejected, null);
        }

        if (Held(inventory: current.Inventory, survivorId: survivor.Id) is not { } hands)
        {
            return (CombatStatus.IncompatibleHands, null);
        }

        CombatStatus ready = Readiness(bow: hands.bow, other: hands.other);
        if (ready != CombatStatus.Accepted || !aim.Valid)
        {
            return (ready != CombatStatus.Accepted ? ready : CombatStatus.InvalidAim, null);
        }

        decimal started = survivor.Draw?.StartedAt ?? Start(survivor: survivor,
                rule: current.Definitions.Combat.Draw, now: current.ElapsedMilliseconds);
        RunSurvivor turned = RunPosture.WithBag(survivor: RunCombat.TurnToAim(world: current.World,
                survivor: survivor, aim: aim), open: false, now: current.ElapsedMilliseconds);
        return (CombatStatus.Accepted, turned with { Draw = new BowDraw(startedAt: started, aim: aim) });
    }

    /// <summary>Gets the share of the full launch speed that a release at this time has.</summary>
    internal static decimal SpeedShare(BowDrawDefinition rule, RunSurvivor survivor, decimal now)
    {
        return rule.SpeedShare(elapsed: survivor.Draw is { } draw ? now - draw.StartedAt : 0);
    }

    private static decimal Start(RunSurvivor survivor, BowDrawDefinition rule, decimal now)
    {
        return survivor.StrikeAt is { } strike && survivor.AttackAvailableAt is { } ready
                ? Math.Max(val1: now, val2: strike + (ready - strike) * rule.Recovery) : now;
    }
}
