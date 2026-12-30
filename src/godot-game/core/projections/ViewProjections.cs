using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Projections.CampProjections;
using static KingdomZombies.Core.Projections.HudProjections;
using static KingdomZombies.Core.Projections.ItemProjections;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds the private view windows (status, nearby targets, own and external inventories, container windows and
/// the attached camp scope) and the public actor and corpse rows with their visible equipment.
/// </summary>
internal static class ViewProjections
{
    internal static JsonElement StatusView(RunPublication root, string binding,
            (string survivorId, long generation, long deathGeneration) control, RunSurvivor? owner)
    {
        SuccessionView? succession = RunSuccession.Read(current: root, binding: binding);
        return JsonSerializer.SerializeToElement(value: new
        {
            SurvivorId = control.survivorId,
            Generation = control.generation,
            DeathGeneration = control.deathGeneration,
            Status = succession?.Status.ToString(),
            OpensAt = succession?.OpensAt,
            DeathX = succession?.DeathContact?.X,
            DeathY = succession?.DeathContact?.Y,
            Health = owner?.Health,
            Stamina = owner?.Stamina,
            root.Definitions.MaximumHealth,
            root.Definitions.MaximumStamina,
            RootTime = root.ElapsedMilliseconds,
            Hud = owner is null ? (JsonElement?)null : LivingHud(root: root, owner: owner),
            Teammates = succession?.Teammates.Select(selector: teammate =>
                    new { teammate.BindingId, teammate.Slot, teammate.SurvivorId }),
        });
    }

    internal static ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> WithCamp(RunPublication root,
                    RunSurvivor? owner, long generation, bool include,
                    ImmutableArray<(string scope, long generation, long token, JsonElement header,
                            ImmutableArray<JsonElement> rows)> views)
    {
        return include && generation > 0 && owner is not null
                ? views.Add(item: CampView(root: root, actor: owner, generation: generation)) : views;
    }

    internal static ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> InventoryViews(RunPublication root,
                    ItemActionView view, long generation, JsonElement status, long? ownGrid,
                    long? externalGrid, ImmutableArray<long> ownWindows, ImmutableArray<long> externalWindows,
                    int nearbyPage, (long token, int page) externalPage, bool includeItems)
    {
        (JsonElement header, ImmutableArray<JsonElement> rows)? external = External(root: root, view: view,
                requested: externalGrid, page: externalPage);
        ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)>.Builder windows = ImmutableArray.CreateBuilder<
                        (string scope, long generation, long token, JsonElement header,
                            ImmutableArray<JsonElement> rows)>();
        windows.Add(item: ("status", generation, 0, status, []));
        windows.Add(item: NearbyView(generation: generation, targets: view.Nearby, availability: view.Availability,
                selectedToken: view.Selection?.Token ?? 0, page: nearbyPage));
        if (includeItems)
        {
            (JsonElement header, ImmutableArray<JsonElement> rows) own = Own(root: root, view: view,
                    requested: ownGrid);
            windows.Add(item: ("own", generation, 0, own.header, own.rows));
        }

        if (external is { } selected)
        {
            windows.Add(item: ("external", generation, view.Selection?.Token ?? 0, selected.header, selected.rows));
        }

        if (includeItems)
        {
            AddWindows(result: windows, root: root, view: view, generation: generation, requested: ownWindows,
                    external: false);
            AddWindows(result: windows, root: root, view: view, generation: generation, requested: externalWindows,
                    external: true);
        }

        return windows.ToImmutable();
    }

    internal static (string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows) NearbyView(long generation,
                    ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability,
                    long selectedToken, int page)
    {
        const int Size = FoundationSession.NearbyPageSize;
        int pages = targets.Length == 0 ? 1 : 1 + (targets.Length - 1) / Size;
        int current = Math.Clamp(value: page, min: 1, max: pages);
        int offset = (current - 1) * Size;
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            Availability = availability.ToString(),
            Page = current,
            Count = targets.Length,
            SelectedToken = selectedToken,
        });
        return ("nearby", generation, 0, header, [.. targets.Slice(start: offset,
                length: Math.Min(val1: Size, val2: targets.Length - offset)).Select(selector: target =>
                        JsonSerializer.SerializeToElement(value: new { Kind = target.Kind.ToString(), target.Id }))]);
    }

    internal static JsonElement Actor(RunPublication root, RunSurvivor actor,
            InventoryItem[] gear)
    {
        (decimal x, decimal y) = RunCombat.Contact(world: root.World, survivor: actor);
        string? binding = root.Population.Leases.FirstOrDefault(predicate: lease =>
                StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: actor.Id))?.BindingId;
        InventoryItem[] worn = [.. gear.Where(predicate: item => item.Location is Equipment slot
                && StringComparer.Ordinal.Equals(x: slot.SurvivorId, y: actor.Id))];
        InventoryItem? left = AtHand(items: worn, hand: "left-hand");
        InventoryItem? right = AtHand(items: worn, hand: "right-hand");
        bool striking = actor.StrikeAt.HasValue && actor.AttackAvailableAt > root.ElapsedMilliseconds;
        CombatAim? aim = actor.Draw?.Aim ?? (striking ? actor.StrikeAim : null);
        CombatHand? shown = striking ? actor.StrikeHand : null;
        (bool left, bool right) shields = RunShields.Raised(population: root.Population,
                rules: root.Definitions.Combat, survivor: actor, left: left, right: right,
                now: root.ElapsedMilliseconds);
        return JsonSerializer.SerializeToElement(value: new
        {
            actor.Id,
            X = x,
            Y = y,
            actor.Facing,
            actor.Hostile,
            BindingId = binding,
            Movement = actor.JumpStartedAt.HasValue ? "jump"
                    : actor.MovementAt == root.ElapsedMilliseconds ? actor.MovementPose : "idle",
            StrikeAt = striking ? actor.StrikeAt : null,
            StrikeUntil = striking ? actor.AttackAvailableAt : null,
            Strike = actor.Strikes,
            StrikeHand = RunHands.Name(hand: shown),
            StrikeTurn = striking ? RunHands.Turn(actor: actor) : null,
            AimX = aim?.X,
            AimY = aim?.Y,
            DrawAt = actor.Draw?.StartedAt,
            DrawUntil = actor.Draw?.StartedAt + root.Definitions.Combat.Draw.Duration,
            actor.BagAt,
            actor.BagOpen,
            EatAt = Showing(at: actor.EatAt, duration: RunPosture.EatMilliseconds, now: root.ElapsedMilliseconds),
            ReachAt = Showing(at: actor.ReachAt, duration: RunPosture.ReachMilliseconds,
                    now: root.ElapsedMilliseconds),
            Fatigue = Fatigue(stamina: actor.Stamina, maximum: root.Definitions.MaximumStamina),
            actor.FlinchAt,
            ArrowReady = left is { DefinitionId: "IT-07" } && right is { DefinitionId: "IT-02" }
                    || right is { DefinitionId: "IT-07" } && left is { DefinitionId: "IT-02" },
            LeftShieldUp = shields.left,
            RightShieldUp = shields.right,
            StrikeHeavy = shown is CombatHand.Left && actor.LeftStrike is { Heavy: true }
                    || shown is CombatHand.Right && actor.RightStrike is { Heavy: true },
            WindUp = FightProjections.WindUp(survivor: actor, now: root.ElapsedMilliseconds),
            ShoveAt = FightProjections.ShoveAt(definitions: root.Definitions, survivor: actor,
                    now: root.ElapsedMilliseconds),
            Hit = FightProjections.Hit(survivor: actor, now: root.ElapsedMilliseconds),
            Fall = FightProjections.Fall(survivor: actor, now: root.ElapsedMilliseconds),
            Hurt = FightProjections.Hurt(definitions: root.Definitions, survivor: actor),
            Equipment = VisibleEquipment(items: worn),
        });
    }

    internal static JsonElement Corpse(RunPublication root, LootDeath death,
            InventoryItem[] gear)
    {
        RunSurvivor actor = root.Population.Survivors.First(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: death.SurvivorId));
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = death.CorpseId,
            death.SurvivorId,
            death.Contact.X,
            death.Contact.Y,
            actor.Facing,
            actor.Hostile,
            death.At,
            Equipment = VisibleEquipment(items: gear.Where(predicate: item => item.Location is
                    CorpseEquipment slot && StringComparer.Ordinal.Equals(x: slot.CorpseId,
                            y: death.CorpseId))),
        });
    }

    /// <summary>Gets the start of a short gesture while it shows, else null.</summary>
    private static decimal? Showing(decimal? at, long duration, long now)
    {
        return now - at < duration ? at : null;
    }

    /// <summary>
    /// Gets how tired a survivor looks to everybody: 0 above half the stamina, then 50 to 100 in steps of 10, and 100
    /// only when it is empty. The stamina itself stays private to its controller.
    /// </summary>
    private static int Fatigue(decimal stamina, decimal maximum)
    {
        decimal share = maximum > 0 ? Math.Clamp(value: stamina / maximum, min: 0, max: 1) : 0;
        return share > 0.5m ? 0 : 100 - 10 * (int)Math.Ceiling(d: share * 10);
    }

    private static void AddWindows(ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)>.Builder result, RunPublication root,
            ItemActionView view, long generation, ImmutableArray<long> requested, bool external)
    {
        if (requested.IsDefaultOrEmpty || external && view.Selection is null)
        {
            return;
        }

        ImmutableArray<InventoryItem> available = external ? view.External : view.Personal;
        for (int index = 0; index < Math.Min(val1: requested.Length, val2: 16); index++)
        {
            InventoryItem? container = Container(items: available, requested: requested[index]);
            if (container?.StorageGrid is not { } dimensions)
            {
                continue;
            }

            string scope = (external ? "external." : "own.") + (index + 1).ToString(
                    provider: CultureInfo.InvariantCulture);
            JsonElement header = JsonSerializer.SerializeToElement(value: new
            {
                ContainerId = container.Id,
                dimensions.Width,
                dimensions.Height,
                Ground = external && container.Location is Ground,
            });
            result.Add(item: (scope, generation, external ? view.Selection?.Token ?? 0 : 0, header,
                    Rows(root: root, items: available, scope: item => item.Location is ContainerCell
                            cell && cell.ContainerId == container.Id)));
        }
    }

    private static InventoryItem? AtHand(InventoryItem[] items, string hand)
    {
        return items.FirstOrDefault(predicate: item => item.Location is Equipment slot
                && StringComparer.Ordinal.Equals(x: slot.Slot, y: hand));
    }

    private static JsonElement VisibleEquipment(IEnumerable<InventoryItem> items)
    {
        return JsonSerializer.SerializeToElement(value: items.Select(selector: item => new
        {
            Slot = item.Location switch
            {
                Equipment worn => worn.Slot,
                CorpseEquipment body => body.Slot,
                _ => throw new InvalidDataException(message: "RUN_VISIBLE_EQUIPMENT"),
            },
            item.DefinitionId,
            Broken = item.Condition == 0,
        }));
    }

    private static (JsonElement header, ImmutableArray<JsonElement> rows) Own(
            RunPublication root, ItemActionView view, long? requested)
    {
        InventoryItem? container = Container(items: view.Personal, requested: requested);
        GridSize? bounds = container?.StorageGrid;
        var info = new
        {
            view.SurvivorId,
            ContainerId = container?.Id,
            Width = bounds?.Width,
            Height = bounds?.Height,
            Quick = view.QuickReferences.Select(selector: row => new
            {
                Slot = row.slot,
                ItemId = row.itemId,
                Stamp = root.Inventory.PathTo(itemId: row.itemId) is { } path
                        && path.IsCarriedBy(survivorId: view.SurvivorId) ? Stamp(path: path.Items) : null,
            }),
        };
        return (JsonSerializer.SerializeToElement(value: info), Rows(root: root, items: view.Personal,
                scope: item => container is null ? item.Location is Equipment
                        : item.Location is ContainerCell cell && cell.ContainerId == container.Id));
    }

    private static (JsonElement header, ImmutableArray<JsonElement> rows)? External(
            RunPublication root, ItemActionView view, long? requested,
            (long token, int page) page)
    {
        if (view.Selection is not { } selection)
        {
            return null;
        }

        InventoryItem? container = Container(items: view.External, requested: requested);
        GridSize? bounds = container?.StorageGrid
                ?? (selection.Target.Kind == WorldAccess.Stash ? root.Inventory.StashGrid : null);
        InventoryItem[] direct = [.. view.External.Where(predicate: item => container is null
                ? RunExternalAccess.Contains(selection: selection, location: item.Location)
                : item.Location is ContainerCell cell && cell.ContainerId == container.Id)];
        (int current, int count, int gear)? itemsPage = null;
        if (container is null && selection.Target.Kind is WorldAccess.Pile or WorldAccess.Corpse)
        {
            (direct, itemsPage) = LooseItems(rows: direct, requested: page.token == selection.Token ? page.page : 1);
        }

        var info = new
        {
            Kind = selection.Target.Kind.ToString(),
            TargetId = selection.Target.Id,
            Page = selection.Target.Kind == WorldAccess.Stash ? selection.PageIndex + 1 : (int?)null,
            PageCount = view.StashPageCount,
            ItemPage = itemsPage?.current,
            ItemCount = itemsPage?.count,
            GearCount = itemsPage?.gear,
            Effect = container is null && view.StashEffect is { } effect
                    ? JsonSerializer.SerializeToElement(value: new
                    {
                        view.Sequence,
                        effect.PageNumber,
                        effect.MorePages,
                        Mask = StashEffectMask(effect: effect, bounds: root.Inventory.StashGrid),
                    }) : (JsonElement?)null,
            ContainerId = container?.Id,
            Width = bounds?.Width,
            Height = bounds?.Height,
        };
        return (JsonSerializer.SerializeToElement(value: info), EncodeRows(root: root, available: view.External,
                selected: direct));
    }

    private static (InventoryItem[] rows, (int current, int count, int gear) page) LooseItems(
            InventoryItem[] rows, int requested)
    {
        const int Size = FoundationSession.ExternalItemsPageSize;
        InventoryItem[] loose = [.. rows.Where(predicate: item => item.Location is Ground)];
        InventoryItem[] gear = [.. rows.Where(predicate: item => item.Location is not Ground)];
        int pages = loose.Length == 0 ? 1 : 1 + (loose.Length - 1) / Size;
        int current = Math.Clamp(value: requested, min: 1, max: pages);
        int start = (current - 1) * Size;
        return ([.. gear, .. loose.AsSpan(start: start, length: Math.Min(val1: Size, val2: loose.Length - start))],
                (current, loose.Length, gear.Length));
    }

    private static string StashEffectMask(StashPageEffect effect, GridSize bounds)
    {
        byte[] mask = new byte[(bounds.Width * bounds.Height + 7) / 8];
        foreach ((int x, int y) in effect.ChangedCells)
        {
            int index = y * bounds.Width + x;
            mask[index / 8] |= (byte)(1 << (index % 8));
        }

        return Convert.ToBase64String(inArray: mask);
    }

    private static InventoryItem? Container(ImmutableArray<InventoryItem> items, long? requested)
    {
        return requested is { } id ? items.FirstOrDefault(predicate: item => item.Id == id
                && item.StorageGrid.HasValue) : null;
    }
}
