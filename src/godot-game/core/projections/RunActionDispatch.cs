using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Projections.ItemProjections;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Decodes and dispatches one living-control action request: movement, attacks, food, camp actions, the debug
/// fixtures and the item actions. Requests are read with strict JSON options into private request rows.
/// </summary>
internal static class RunActionDispatch
{
    internal static (string status, bool replayed) Dispatch(FoundationSession session,
            FoundationSession.RunPublication root, ItemActionController controller, long sequence,
            string kind, JsonElement request)
    {
        if (sequence <= 0)
        {
            return ("StaleRequest", false);
        }

        try
        {
            return kind switch
            {
                "move" => Motion(session: session, controller: controller, sequence: sequence,
                        input: Read<MotionData>(request: request)),
                "attack" => Attack(session: session, controller: controller, sequence: sequence,
                        input: Read<AttackData>(request: request)),
                "food" => Food(session: session, root: root, controller: controller, sequence: sequence,
                        input: Read<FoodData>(request: request)),
                "camp-recruit" or "camp-role" or "camp-sell" or "camp-build" or "camp-upgrade" or "camp-repair"
                        or "camp-rebuild" or "camp-clear" => CampAction(session: session, controller: controller,
                                sequence: sequence, kind: kind, request: request),
#if DEBUG
                "proof-lethal" => HudProjections.ProofLethal(session: session, root: root, controller: controller),
                "fixture-attack" => RunCombatFixture.Trigger(session: session, root: root,
                        controller: controller, sequence: sequence, request: request),
                "fixture-structure-attack" => RunCombatFixture.TriggerStructure(session: session, root: root,
                        controller: controller, sequence: sequence, request: request),
#endif
                _ => ItemAction(session: session, controller: controller, sequence: sequence,
                        input: ReadItemAction(root: root, kind: kind, request: request)),
            };
        }
        catch (Exception failure) when (failure is JsonException or InvalidDataException)
        {
            return ("InvalidAction", false);
        }
    }

    private static readonly JsonSerializerOptions _strict = new()
    {
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static (string status, bool replayed) Motion(FoundationSession session,
            ItemActionController controller, long sequence, MotionData input)
    {
        if (input.Direction is < -1 or > 1)
        {
            return ("InvalidAction", false);
        }

        var movement = new RunLocomotion.Input(left: input.Direction < 0, right: input.Direction > 0,
                sprint: input.Sprint, jump: input.Jump);
        (bool accepted, RunLocomotion.Block reason) = session.TryAcceptMotion(controller: controller,
                sequence: sequence, input: movement);
        return (accepted ? (reason == RunLocomotion.Block.None ? "Accepted" : reason.ToString()) : "StaleRequest",
                false);
    }

    private static (string status, bool replayed) Attack(FoundationSession session,
            ItemActionController controller, long sequence, AttackData input)
    {
        if (input.AimX.HasValue != input.AimY.HasValue)
        {
            return ("InvalidAction", false);
        }

        RunCombat.Aim? aim = input.AimX is { } x && input.AimY is { } y ? new RunCombat.Aim(x: x, y: y) : null;
        RunCombat.Outcome outcome = session.Attack(controller: controller, sequence: sequence, aim: aim);
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    private static (string status, bool replayed) Food(FoundationSession session,
            FoundationSession.RunPublication root, ItemActionController controller, long sequence, FoodData input)
    {
        var request = new FoodRequest(expected: Expected(inventory: root.Inventory, item: input.Item),
                quickSlot: input.QuickSlot);
        FoodResult outcome = session.ConsumeFood(controller: controller, sequence: sequence, request: request);
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    private static (string status, bool replayed) CampAction(FoundationSession session,
            ItemActionController controller, long sequence, string kind, JsonElement request)
    {
        (CampActionStatus status, bool replayed) outcome = RunCampActions.Submit(session: session,
                controller: controller, sequence: sequence, kind: kind, request: request);
        return (outcome.status.ToString(), outcome.replayed);
    }

    private static (string status, bool replayed) ItemAction(FoundationSession session,
            ItemActionController controller, long sequence, ItemActionRequest input)
    {
        ItemActionOutcome outcome = session.ItemActions.Submit(controller: controller, sequence: sequence,
                request: input);
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    private static ItemActionRequest ReadItemAction(FoundationSession.RunPublication root, string kind,
            JsonElement request)
    {
        return kind switch
        {
            "select" => Select(input: Read<SelectData>(request: request)),
            "browse" => Browse(input: Read<BrowseData>(request: request)),
            "close" => new CloseTargetRequest(token: Read<CloseData>(request: request).Token),
            "drop" => Drop(root: root, input: Read<DropData>(request: request)),
            "quick" => Quick(root: root, input: Read<QuickData>(request: request)),
            "place" => Place(root: root, input: Read<PlaceData>(request: request)),
            "merge" => Merge(root: root, input: Read<MergeData>(request: request)),
            "assign" => Assign(root: root, input: Read<AssignData>(request: request)),
            _ => throw new InvalidDataException(message: "RUN_ACTION_KIND"),
        };
    }

    private static SelectTargetRequest Select(SelectData input)
    {
        if (input.TargetId.Length is < 1 or > 128 || !Enum.TryParse(value: input.TargetKind, ignoreCase: false,
                result: out RunWorld.Access kind) || !Enum.IsDefined(value: kind)
                || !StringComparer.Ordinal.Equals(x: kind.ToString(), y: input.TargetKind))
        {
            throw new InvalidDataException(message: "RUN_ACTION_TARGET");
        }

        return new SelectTargetRequest(target: new ExternalAccessTarget(kind: kind, id: input.TargetId));
    }

    private static BrowsePageRequest Browse(BrowseData input)
    {
        return new BrowsePageRequest(token: input.Token, pageNumber: input.Page);
    }

    private static DropItemRequest Drop(FoundationSession.RunPublication root, DropData input)
    {
        if (input.TargetId is { Length: < 1 or > 128 })
        {
            throw new InvalidDataException(message: "RUN_ACTION_TARGET");
        }

        return new DropItemRequest(expected: Expected(inventory: root.Inventory, item: input.Item),
                pileId: input.TargetId);
    }

    private static QuickTransferRequest Quick(FoundationSession.RunPublication root, QuickData input)
    {
        return new QuickTransferRequest(expected: Expected(inventory: root.Inventory, item: input.Item),
                token: input.Token, direction: input.Deposit ? QuickTransferDirection.Deposit
                        : QuickTransferDirection.Withdraw);
    }

    private static PlaceItemRequest Place(FoundationSession.RunPublication root, PlaceData input)
    {
        ItemPath expected = Expected(inventory: root.Inventory, item: input.Item);
        InventoryLocation destination = Destination(root: root, expected: expected, input: input.Destination);
        ItemPath? container = input.Container is { } other
                ? Expected(inventory: root.Inventory, item: other) : null;
        return new PlaceItemRequest(expected: expected, token: input.Token, destination: destination,
                amount: input.Amount, container: container);
    }

    private static MergeItemRequest Merge(FoundationSession.RunPublication root, MergeData input)
    {
        return new MergeItemRequest(expected: Expected(inventory: root.Inventory, item: input.Item),
                token: input.Token, target: Expected(inventory: root.Inventory, item: input.Target),
                amount: input.Amount);
    }

    private static AssignItemRequest Assign(FoundationSession.RunPublication root, AssignData input)
    {
        return new AssignItemRequest(expected: Expected(inventory: root.Inventory, item: input.Item),
                slot: input.Slot);
    }

    private static InventoryLocation Destination(FoundationSession.RunPublication root,
            ItemPath expected, DestinationData input)
    {
        if (input.Kind is "equipment" or "corpse" && input.TargetId is { Length: >= 1 and <= 128 } target
                && input.Slot is { Length: >= 1 and <= 32 } slot && input.GridId is null && input.X is null
                && input.Y is null && input.Rotated is null)
        {
            return input.Kind is "equipment" ? new Equipment(survivorId: target, slot: slot)
                    : new CorpseEquipment(corpseId: target, slot: slot);
        }

        if (input.TargetId is not null || input.Slot is not null || input.GridId is not { } id
                || input.X is not { } x || input.Y is not { } y || input.Rotated is not { } rotated)
        {
            throw new InvalidDataException(message: "RUN_ACTION_DESTINATION");
        }

        GridSize size = expected.Items.IsEmpty ? new GridSize(width: 1, height: 1)
                : RunInventoryRules.Footprint(definition: root.Definitions.Items[expected.Item.DefinitionId],
                        rotated: rotated);
        return input.Kind switch
        {
            "stash" when id is >= 0 and <= int.MaxValue => new StashCell(page: (int)id, x: x, y: y,
                    rotated: rotated, footprint: size),
            "container" when id > 0 => new ContainerCell(containerId: id, x: x, y: y,
                    rotated: rotated, footprint: size),
            _ => throw new InvalidDataException(message: "RUN_ACTION_DESTINATION"),
        };
    }

    // A deliberately stale expectation lets the ordinary resolver check the current scope first.
    private static ItemPath Expected(RunInventory inventory, ItemData item)
    {
        if (item.Id <= 0 || item.Stamp.Length != 64)
        {
            throw new InvalidDataException(message: "RUN_ACTION_ITEM");
        }

        ItemPath? current = inventory.PathTo(itemId: item.Id);
        if (current is null)
        {
            return new ItemPath(items: []);
        }

        if (StringComparer.Ordinal.Equals(x: item.Stamp, y: Stamp(path: current.Items)))
        {
            return current;
        }

        return new ItemPath(items: current.Items.SetItem(index: 0, item: current.Item with
        {
            Quantity = 0,
        }));
    }

    private static T Read<T>(JsonElement request)
            where T : class
    {
        if (request.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException(message: "RUN_ACTION_OBJECT");
        }

        return request.Deserialize<T>(options: _strict)
                ?? throw new InvalidDataException(message: "RUN_ACTION_OBJECT");
    }

    private sealed class MotionData
    {
        public required int Direction { get; init; }
        public required bool Sprint { get; init; }
        public required bool Jump { get; init; }
    }

    private sealed class AttackData
    {
        public required double? AimX { get; init; }
        public required double? AimY { get; init; }
    }

    private sealed class ItemData
    {
        public required long Id { get; init; }
        public required string Stamp { get; init; }
    }

    private sealed class FoodData
    {
        public required ItemData Item { get; init; }
        public required int? QuickSlot { get; init; }
    }

    private sealed class SelectData
    {
        public required string TargetKind { get; init; }
        public required string TargetId { get; init; }
    }

    private sealed class BrowseData
    {
        public required long Token { get; init; }
        public required int Page { get; init; }
    }

    private sealed class CloseData
    {
        public required long Token { get; init; }
    }

    private sealed class DropData
    {
        public required ItemData Item { get; init; }
        public required string? TargetId { get; init; }
    }

    private sealed class QuickData
    {
        public required ItemData Item { get; init; }
        public required long Token { get; init; }
        public required bool Deposit { get; init; }
    }

    private sealed class PlaceData
    {
        public required ItemData Item { get; init; }
        public required long? Token { get; init; }
        public required DestinationData Destination { get; init; }
        public required ItemData? Container { get; init; }
        public required decimal? Amount { get; init; }
    }

    private sealed class MergeData
    {
        public required ItemData Item { get; init; }
        public required long? Token { get; init; }
        public required ItemData Target { get; init; }
        public int? Amount { get; init; }
    }

    private sealed class AssignData
    {
        public required ItemData Item { get; init; }
        public required int Slot { get; init; }
    }

    private sealed class DestinationData
    {
        public required string Kind { get; init; }
        public required string? TargetId { get; init; }
        public required string? Slot { get; init; }
        public required long? GridId { get; init; }
        public required int? X { get; init; }
        public required int? Y { get; init; }
        public required bool? Rotated { get; init; }
    }
}
