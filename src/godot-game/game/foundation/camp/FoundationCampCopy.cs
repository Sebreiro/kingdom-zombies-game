using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using Reader = KingdomZombies.Foundation.Camp.CampCopyReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Serves the TXT-01 camp copy (D-23): strict catalog parsing and typed, single-pass formatting. The catalog checks are
/// in <see cref="CampCopyReader"/>, the row rendering in <see cref="CampCopyFormat"/>, and the packaged file is read by
/// CampCopyLoader in the game project.
/// </summary>
internal sealed class FoundationCampCopy
{
    internal const int MaximumBytes = 2_097_152;
    internal const string CatalogPath = "content/text/en.json";
    internal static readonly ImmutableArray<string> RequiredIds =
    [
        // Quick task 261223-m4l: camp buildings, three jobs and the job list of the People tab.
        "camp.activity.alarm", "camp.activity.carrying-wood", "camp.activity.crafting", "camp.activity.foraging",
        "camp.activity.sawing", "camp.activity.sleeping", "camp.bell.active", "camp.bell.ended", "camp.bell.ring",
        "camp.people.job-count", "camp.people.job-count-limit", "camp.people.job-minus", "camp.people.job-note",
        "camp.people.job-note.tool", "camp.people.job-note.wait", "camp.people.job-plus", "camp.people.list-empty",
        "camp.people.person-controlled", "camp.people.players", "camp.people.players-note",
        "camp.people.plus-blocked.building", "camp.people.plus-blocked.full", "camp.people.plus-blocked.money",
        "camp.people.plus-blocked.nobody", "camp.people.requirement-item.axe", "camp.people.requirement-item.hammer",
        "camp.people.requirement.axe", "camp.people.requirement.hammer", "camp.people.unemployed",
        "camp.people.unemployed-note", "camp.role.lumberjack", "camp.role.worker", "camp.role.workshop-master",
        "camp.site.inside", "camp.site.lumberjacks", "camp.site.places", "camp.site.store", "camp.structure.barracks",
        "camp.structure.sawmill", "camp.structure.workshop", "camp.workshop.add", "camp.workshop.no-master",
        "camp.workshop.no-wood", "camp.workshop.product", "camp.workshop.queue", "camp.workshop.queue-full",
        "item.IT-28.name",
        // The panels of the three buildings, the bench of the workshop and the bell.
        "camp.barracks.about", "camp.barracks.alarm", "camp.barracks.day", "camp.barracks.gives",
        "camp.barracks.night", "camp.barracks.night-empty", "camp.bell.on", "camp.bell.state.alarm",
        "camp.bell.state.calm", "camp.explain.rebuild.building", "camp.money.need.stash", "camp.pending.bell",
        "camp.pending.craft", "camp.pending.uncraft", "camp.sawmill.about", "camp.sawmill.alarm", "camp.sawmill.away",
        "camp.sawmill.full", "camp.sawmill.gives", "camp.sawmill.lost", "camp.sawmill.night", "camp.sawmill.no-axe",
        "camp.sawmill.no-room", "camp.sawmill.none", "camp.sawmill.working", "camp.site.controlled",
        "camp.site.frame.building", "camp.site.status.building", "camp.wait.alarm", "camp.wait.busy",
        "camp.wait.hammer",
        "camp.workshop.about", "camp.workshop.add.fact", "camp.workshop.added", "camp.workshop.alarm",
        "camp.workshop.away", "camp.workshop.blocked.product",
        "camp.workshop.empty", "camp.workshop.gives", "camp.workshop.hint", "camp.workshop.label.ready",
        "camp.workshop.lost", "camp.workshop.moved", "camp.workshop.night", "camp.workshop.queue.full",
        "camp.workshop.ready-note", "camp.workshop.removed", "camp.workshop.shelf.count", "camp.workshop.slot.empty",
        "camp.workshop.slot.percent", "camp.workshop.store-full", "camp.workshop.take", "camp.workshop.tile.wood",
        "camp.workshop.working", "item.IT-02.name", "item.IT-04.name", "item.IT-07.name", "item.IT-25.name",
        "item.IT-26.name", "camp.people.job-changed", "camp.workshop.no-room", "camp.workshop.stash-wood",
        "camp.access.main", "camp.access.site", "camp.access.survivor", "camp.action.job", "camp.action.order",
        "camp.action.recruit", "camp.activity.building", "camp.activity.clearing", "camp.activity.collecting-equipment",
        "camp.activity.defending", "camp.activity.delivering", "camp.activity.depositing", "camp.activity.eating",
        "camp.activity.fleeing", "camp.activity.gathering", "camp.activity.guarding", "camp.activity.hauling",
        "camp.activity.hunting", "camp.activity.idle", "camp.activity.repairing", "camp.activity.restocking-arrows",
        "camp.activity.restocking-food", "camp.activity.retreating", "camp.activity.returning",
        "camp.activity.waiting-equipment", "camp.blocked.destroyed", "camp.blocked.full-health",
        "camp.blocked.highest-tier", "camp.blocked.main-tier", "camp.blocked.order", "camp.blocked.portal",
        "camp.blocked.trees", "camp.clock.day", "camp.clock.night", "camp.close", "camp.cue.building",
        "camp.cue.clearing", "camp.cue.danger", "camp.cue.nightfall", "camp.cue.rebuilding", "camp.cue.repair",
        "camp.cue.upgrading", "camp.cue.waiting", "camp.error.destroyed", "camp.error.not-completed",
        "camp.error.unavailable", "camp.explain.clearing", "camp.explain.rebuild", "camp.explain.repair",
        "camp.explain.upgrade", "camp.food.after", "camp.food.clamped", "camp.food.decrease",
        "camp.food.decrease-symbol", "camp.food.empty.body", "camp.food.empty.heading", "camp.food.empty.selected",
        "camp.food.heading", "camp.food.in-stash", "camp.food.increase", "camp.food.increase-symbol",
        "camp.food.invalid", "camp.food.max", "camp.food.max-tooltip", "camp.food.note", "camp.food.proceeds",
        "camp.food.quantity", "camp.food.row", "camp.food.sell", "camp.food.sell-heading", "camp.food.sold",
        "camp.food.stale", "camp.food.stash-money", "camp.food.unit-price", "camp.guard.refuge", "camp.hint.main",
        "camp.hint.site", "camp.hud.close-camp-first", "camp.hud.close-site-first", "camp.money.need",
        "camp.order.build", "camp.order.clear", "camp.order.rebuild", "camp.order.repair", "camp.order.upgrade",
        "camp.orders.heading", "camp.orders.none", "camp.pending.job", "camp.pending.opening", "camp.pending.order",
        "camp.pending.recruiting", "camp.pending.selling", "camp.people.controlled", "camp.people.empty.body",
        "camp.people.empty.heading", "camp.people.fireside", "camp.people.group-heading",
        "camp.people.group.controlled", "camp.people.group.gatherer", "camp.people.group.hunter",
        "camp.people.group.melee-warrior", "camp.people.group.warrior-archer", "camp.people.job",
        "camp.people.job-blocked.away", "camp.people.job-blocked.controlled", "camp.people.job-blocked.fireside",
        "camp.people.job-current", "camp.people.money", "camp.people.name-suffix", "camp.people.population",
        "camp.people.recruit", "camp.people.recruit-blocked.fireside", "camp.people.recruit-blocked.money",
        "camp.people.recruit-blocked.population", "camp.people.recruit-note", "camp.people.requirement-item.bow",
        "camp.people.requirement-item.melee", "camp.people.requirement.bow", "camp.people.requirement.melee",
        "camp.people.requirement.none", "camp.people.status.away", "camp.people.status.home",
        "camp.people.waiting-detail", "camp.role.gatherer", "camp.role.hunter", "camp.role.melee-warrior",
        "camp.role.unassigned", "camp.role.warrior-archer", "camp.side.left", "camp.side.right", "camp.site.archers",
        "camp.site.attached", "camp.site.close", "camp.site.fireside", "camp.site.frame", "camp.site.health",
        "camp.site.name", "camp.site.stash-pages", "camp.site.status", "camp.site.workers", "camp.structure.clearing",
        "camp.structure.main", "camp.structure.tower", "camp.structure.wall", "camp.success.job", "camp.success.order",
        "camp.success.recruit", "camp.success.repair", "camp.success.tier", "camp.survivor.name", "camp.tab.food",
        "camp.tab.main", "camp.tab.people", "camp.tab.stash", "camp.wait.danger", "camp.wait.night", "camp.wait.route",
        "camp.wait.worker", "camp.work.clearing", "camp.work.construction", "camp.work.heading", "camp.work.none",
        "camp.work.rebuild", "camp.work.repair", "camp.work.upgrade", "item.IT-08.name", "item.IT-09.name",
        "item.IT-10.name", "structure.main-1.name", "structure.main-2.name", "structure.main-3.name",
        "structure.wall-1.name", "structure.wall-2.name", "structure.wall-3.name", "structure.tower-1.name",
        "structure.tower-2.name", "structure.tower-3.name",
    ];

    internal static FoundationCampCopy Parse(ReadOnlySpan<byte> catalog, string catalogId)
    {
        if (catalog.Length is 0 or > MaximumBytes)
        {
            throw Reader.Fail(code: "CAMP_COPY_SIZE",
                    detail: catalog.Length.ToString(provider: CultureInfo.InvariantCulture));
        }

        try
        {
            _ = _utf8.GetCharCount(bytes: catalog);
            using var document = JsonDocument.Parse(utf8Json: catalog.ToArray(),
                    options: new JsonDocumentOptions { MaxDepth = 16 });
            JsonElement root = document.RootElement;
            Reader.CheckUniqueProperties(value: root);
            Reader.CheckIdentity(root: root, catalogId: catalogId);
            FrozenDictionary<string, CampCopyRow> rows = Reader.ReadRows(rows: root.GetProperty(propertyName: "rows"));
            foreach (string id in RequiredIds)
            {
                if (!rows.ContainsKey(key: id))
                {
                    throw Reader.Fail(code: "CAMP_COPY_MISSING", detail: id);
                }
            }

            return new FoundationCampCopy(rows: rows);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: "CAMP_COPY_JSON " + error.Message, innerException: error);
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException(message: "CAMP_COPY_ENCODING " + error.Message, innerException: error);
        }
    }

    internal string Text(string id)
    {
        CampCopyRow row = Find(id: id);
        if (row.Placeholders.Count > 0 || row.Plural is not null)
        {
            throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: id);
        }

        return row.Text;
    }

    internal string Format(string id, params ReadOnlySpan<CampCopyArgument> arguments)
    {
        CampCopyRow row = Find(id: id);
        Dictionary<string, string> values = CampCopyFormat.Render(id: id, row: row, arguments: arguments);
        string template = row.Plural is { } forms
                ? forms[CampCopyFormat.PluralIndex(id: id, row: row, arguments: arguments)] : row.Text;
        return CampCopyFormat.Substitute(template: template, values: values);
    }

    internal string SurvivorName(long ordinal)
    {
        if (ordinal < 1)
        {
            throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: "camp.survivor.name ordinal");
        }

        return Format(id: "camp.survivor.name", arguments: [CampCopyArgument.Integer(name: "ordinal", value: ordinal)]);
    }

    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);
    private readonly FrozenDictionary<string, CampCopyRow> _rows;

    private FoundationCampCopy(FrozenDictionary<string, CampCopyRow> rows)
    {
        _rows = rows;
    }

    private CampCopyRow Find(string id)
    {
        return _rows.TryGetValue(key: id, value: out CampCopyRow? row) ? row
                : throw Reader.Fail(code: "CAMP_COPY_MISSING", detail: id);
    }
}
