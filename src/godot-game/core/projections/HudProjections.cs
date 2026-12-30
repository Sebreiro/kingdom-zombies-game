using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds the living HUD of the private status view from the current root: rest, load, hands, ammunition, attack
/// and food timers and the quick food slots. Also holds the debug-only lethal proof action.
/// </summary>
internal static class HudProjections
{
    internal static JsonElement LivingHud(RunPublication root, RunSurvivor owner)
    {
        RunInventory inventory = root.Inventory;
        RunDefinitions definitions = root.Definitions;
        LocomotionBurden load = RunLocomotion.Load(inventory: inventory, definitions: definitions,
                survivorId: owner.Id);
        InventoryItem? left = inventory.Equipped(survivorId: owner.Id, slot: "left-hand");
        InventoryItem? right = inventory.Equipped(survivorId: owner.Id, slot: "right-hand");
        CombatBowView? bow = RunCombat.ViewBow(inventory: inventory, survivor: owner,
                aim: new CombatAim(x: 0, y: 0));
        (bool left, bool right) hands = TimedHands(definitions: definitions.Combat, left: left, right: right,
                bow: bow);
        (bool left, bool right) shields = RunShields.Raised(population: root.Population,
                rules: definitions.Combat, survivor: owner, left: left, right: right,
                now: root.ElapsedMilliseconds);
        return JsonSerializer.SerializeToElement(value: new
        {
            Rest = RunVitals.RestState(survivor: owner, definitions: definitions, now: root.ElapsedMilliseconds)
                    .ToString(),
            load.Weight,
            Load = load.Level.ToString(),
            load.Speed,
            Cost = load.ActionCost,
            Soft = definitions.Locomotion.Load.Soft,
            Severe = definitions.Locomotion.Load.Severe,
            Money = inventory.CarriedBy(survivorId: owner.Id).Where(predicate: item => item.DefinitionId is "IT-01")
                    .Sum(selector: item => (long)item.Quantity),
            Left = HudItem(root: root, item: left),
            Right = HudItem(root: root, item: right),
            LeftAttack = hands.left,
            RightAttack = hands.right,
            LeftShieldUp = shields.left,
            RightShieldUp = shields.right,
            Ammo = bow?.ReadyArrows,
            AttackAt = owner.StrikeHand is null ? owner.StrikeAt : null,
            AttackReady = owner.StrikeHand is null ? owner.AttackAvailableAt : null,
            LeftAt = owner.LeftStrike?.At,
            LeftReady = owner.LeftStrike?.ReadyAt,
            RightAt = owner.RightStrike?.At,
            RightReady = owner.RightStrike?.ReadyAt,
            HeavyHand = owner.LandsAt.HasValue ? RunHands.Name(hand: owner.HeavyHand) : null,
            HeavyLands = owner.HeavyHand.HasValue ? owner.LandsAt : null,
            owner.ShoveAt,
            ShoveReady = RunShove.ReadyAt(definitions: definitions, survivor: owner),
            StaggerUntil = root.ElapsedMilliseconds < owner.StaggerUntil ? owner.StaggerUntil : null,
            DownAt = owner.IsDown(now: root.ElapsedMilliseconds) ? owner.DownAt : null,
            DownUntil = owner.IsDown(now: root.ElapsedMilliseconds) ? owner.ActsAt : null,
            FoodAt = owner.FoodAvailableAt - definitions.Vitals.FoodCooldown,
            FoodReady = owner.FoodAvailableAt,
            owner.FlinchAt,
            SprintBlock = owner.SprintBlock.ToString(),
            Food = Enumerable.Range(start: 1, count: 4).Select(selector: slot =>
                    HudItem(root: root, item: RunQuickReferences.Resolve(inventory: inventory,
                            definitions: definitions, survivorId: owner.Id, slot: slot)?.Item)),
        });
    }

#if DEBUG
    internal static (string status, bool replayed) ProofLethal(FoundationSession session,
            RunPublication root, ItemActionController controller)
    {
        if (controller.BindingId is not "local" || root.Population.FindLivingControl(bindingId: "local")
                is not { } lease)
        {
            return ("AccessLost", false);
        }

        const string Attacker = "spectator-proof-hostile";
        RunSurvivor owner = root.Population.ForLease(lease: lease);
        decimal position = owner.PositionSubunitsExact;
        int facing = position < 58650 ? -1 : 1;
        bool applied = session.TryAddHostile(id: Attacker, position: position - facing * 350,
                facing: facing, health: 100) && session.TryUpdateVitals(survivorId: owner.Id,
                        health: 1, stamina: owner.Stamina)
                && session.AttackUncontrolled(survivorId: Attacker, sequence: 1).Hits.Any(
                        predicate: hit => hit.Lethal);
        return (applied ? "Applied" : "Rejected", false);
    }
#endif

    private static JsonElement? HudItem(RunPublication root, InventoryItem? item)
    {
        if (item is null)
        {
            return null;
        }

        ItemDefinition definition = root.Definitions.Items[item.DefinitionId];
        return JsonSerializer.SerializeToElement(value: new
        {
            item.Id,
            item.DefinitionId,
            definition.Appearance.CanonicalIcon,
            item.Quantity,
            item.Condition,
            definition.MaximumCondition,
        });
    }

    private static (bool left, bool right) TimedHands(RunCombatDefinitions definitions, InventoryItem? left,
            InventoryItem? right, CombatBowView? bow)
    {
        if (bow is not null)
        {
            return (left?.Id == bow.BowId, right?.Id == bow.BowId);
        }

        bool leftWeapon = MeleeIcon(definitions: definitions, item: left);
        bool rightWeapon = MeleeIcon(definitions: definitions, item: right);
        return leftWeapon || rightWeapon ? (leftWeapon, rightWeapon) : (left is null, right is null);
    }

    private static bool MeleeIcon(RunCombatDefinitions definitions, InventoryItem? item)
    {
        return item is { Condition: > 0 } && definitions.Weapons.TryGetValue(key: item.DefinitionId,
                value: out AttackDefinition? rule) && rule.Reach.HasValue;
    }
}
