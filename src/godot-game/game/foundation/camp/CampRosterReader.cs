using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads the camp view of the People tab (B-12): the survivors, the camp scope, the events and the sites of the living
/// epoch, and holds the activity copy ids. It keeps no state; <see cref="CampRosterWording"/> words what it returns and
/// <see cref="FoundationCampRoster"/> builds the view from both. A malformed row, scope or target fails here with its
/// CAMP_ROSTER code.
/// </summary>
internal static class CampRosterReader
{
    internal static readonly ImmutableDictionary<string, string> Activities = new Dictionary<string, string>(
            comparer: StringComparer.Ordinal)
    {
        ["Idle"] = "camp.activity.idle",
        ["Returning"] = "camp.activity.returning",
        ["Depositing"] = "camp.activity.depositing",
        ["WaitingForEquipment"] = "camp.activity.waiting-equipment",
        ["CollectingEquipment"] = "camp.activity.collecting-equipment",
        ["RestockingFood"] = "camp.activity.restocking-food",
        ["RestockingArrows"] = "camp.activity.restocking-arrows",
        ["Eating"] = "camp.activity.eating",
        ["Gathering"] = "camp.activity.gathering",
        ["Hunting"] = "camp.activity.hunting",
        ["Delivering"] = "camp.activity.delivering",
        ["Hauling"] = "camp.activity.hauling",
        ["Building"] = "camp.activity.building",
        ["Repairing"] = "camp.activity.repairing",
        ["Clearing"] = "camp.activity.clearing",
        ["Sheltering"] = "camp.activity.sleeping",
        ["Mustering"] = "camp.activity.alarm",
        ["Sawing"] = "camp.activity.sawing",
        ["Crafting"] = "camp.activity.crafting",
        ["Foraging"] = "camp.activity.foraging",
        ["Guarding"] = "camp.activity.guarding",
        ["Fleeing"] = "camp.activity.fleeing",
        ["Defending"] = "camp.activity.defending",
        ["Retreating"] = "camp.activity.retreating",
        ["Assaulting"] = "camp.activity.assaulting",
        ["AssaultReturning"] = "camp.activity.assault-returning",
    }.ToImmutableDictionary(keyComparer: StringComparer.Ordinal);

    /// <summary>
    /// Reads the public People rows, failing closed on a wrong type, duplicate, unknown job or activity.
    /// </summary>
    internal static ImmutableArray<CampRosterPerson> People(JsonElement? world)
    {
        if (world is not { ValueKind: JsonValueKind.Object } root
                || !root.TryGetProperty(propertyName: "People", value: out JsonElement rows))
        {
            return [];
        }

        if (rows.ValueKind is not JsonValueKind.Array)
        {
            throw Fail(code: "CAMP_ROSTER_ROW", detail: "People");
        }

        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<CampRosterPerson>.Builder people = ImmutableArray.CreateBuilder<CampRosterPerson>();
        foreach (JsonElement row in rows.EnumerateArray())
        {
            CampRosterPerson person = Read(row: row);
            if (!seen.Add(item: person.Id))
            {
                throw Fail(code: "CAMP_ROSTER_ROW", detail: person.Id);
            }

            people.Add(item: person);
        }

        return people.ToImmutable();
    }

    /// <summary>Gets the highest committed camp event ID, or 0.</summary>
    internal static long LastEvent(JsonElement? world)
    {
        return Events(world: world).Select(selector: item => item.Id).DefaultIfEmpty(defaultValue: 0).Max();
    }

    /// <summary>
    /// Names the recruit a payer bought after the watermark: the Subject of the Recruited event whose ID is exactly
    /// one below the payer's Payment event (07-07 appends Recruited, then Payment, in one commit).
    /// </summary>
    internal static string? RecruitOf(JsonElement? world, string payer, long watermark)
    {
        ImmutableArray<CampRosterEvent> events = Events(world: world);
        foreach (CampRosterEvent payment in events.Where(predicate: item => item.Id > watermark
                && Same(left: item.Kind, right: "Payment") && Same(left: item.Subject, right: payer))
                .OrderBy(keySelector: item => item.Id))
        {
            CampRosterEvent? recruited = events.FirstOrDefault(predicate: item => item.Id == payment.Id - 1
                    && Same(left: item.Kind, right: "Recruited"));
            if (recruited is not null)
            {
                return recruited.Subject;
            }
        }

        return null;
    }

    internal static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static string Text(JsonElement row, string name)
    {
        return OptionalText(row: row, name: name) ?? throw Fail(code: "CAMP_ROSTER_ROW", detail: name);
    }

    internal static ImmutableArray<JsonElement> Collection(JsonElement? world, string name)
    {
        if (world is not { ValueKind: JsonValueKind.Object } root
                || !root.TryGetProperty(propertyName: name, value: out JsonElement rows))
        {
            return [];
        }

        return rows.ValueKind is JsonValueKind.Array ? [.. rows.EnumerateArray()]
                : throw Fail(code: "CAMP_ROSTER_ROW", detail: name);
    }

    internal static ImmutableArray<CampRosterEvent> Events(JsonElement? world)
    {
        return [.. Collection(world: world, name: "CampEvents").Select(selector: row => new CampRosterEvent(
                id: Whole(value: Field(row: row, name: "Id")), kind: Text(row: row, name: "Kind"),
                subject: Text(row: row, name: "Subject")))];
    }

    internal static ImmutableArray<CampRosterSite> Sites(JsonElement world)
    {
        return [.. Collection(world: world, name: "Sites").Select(selector: row => new CampRosterSite(
                id: Text(row: row, name: "Id"), kind: Text(row: row, name: "Kind"), side: Text(row: row, name: "Side"),
                x: Whole(value: Field(row: row, name: "X"))))];
    }

    /// <summary>
    /// Reads the camp scope of the epoch (people and places, the tool stock and the rows) and the status scope's
    /// carried money.
    /// </summary>
    internal static CampRosterScope ReadScope(FoundationRunReadback readback, long epoch, string survivor)
    {
        if (!readback.Views.TryGetValue(key: Interaction.CampScope, value: out FoundationRunView? view)
                || view.Epoch != epoch || view.Header.ValueKind is not JsonValueKind.Object)
        {
            throw Fail(code: "CAMP_ROSTER_SCOPE", detail: Interaction.CampScope);
        }

        long money = readback.Views.TryGetValue(key: "status", value: out FoundationRunView? status)
                && FoundationHudState.Read(view: status, survivor: survivor, generation: epoch) is { } hud
                ? hud.Money : throw Fail(code: "CAMP_ROSTER_SCOPE", detail: "Money");
        (int price, string status)? recruit = null;
        var roles = new Dictionary<(string survivor, string role), (int price, string status)>();
        foreach (JsonElement row in view.Rows)
        {
            string kind = Text(row: row, name: "Kind");
            string? target = OptionalText(row: row, name: "TargetId");
            JsonElement price = Field(row: row, name: "Price");
            (int, string) entry = (price.ValueKind is JsonValueKind.Null ? 0 : (int)Math.Clamp(
                    value: Whole(value: price), min: 0, max: int.MaxValue), Text(row: row, name: "Status"));
            if (Same(left: kind, right: Roster.RecruitKind))
            {
                recruit = recruit is null ? entry : throw Fail(code: "CAMP_ROSTER_ROW", detail: kind);
            }
            else if (Same(left: kind, right: Roster.RoleKind) && target?.Split(separator: '/') is [{ } id, { } role]
                    && !roles.TryAdd(key: (id, role), value: entry))
            {
                throw Fail(code: "CAMP_ROSTER_ROW", detail: target);
            }
        }

        return new CampRosterScope(population: Count(header: view.Header, name: "Population"),
                populationCap: Count(header: view.Header, name: "PopulationCap"), money: money,
                recruit: recruit ?? throw Fail(code: "CAMP_ROSTER_SCOPE", detail: Roster.RecruitKind), roles: roles,
                tools: Tools(header: view.Header));
    }

    private const int ToolRows = 32;

    private static CampRosterPerson Read(JsonElement row)
    {
        string id = Text(row: row, name: "Id");
        string role = Text(row: row, name: "Role");
        string activity = Text(row: row, name: "Activity");
        if (!Roster.Roles.Any(predicate: item => Same(left: item.Id, right: role))
                || !Activities.ContainsKey(key: activity))
        {
            throw Fail(code: "CAMP_ROSTER_ROW", detail: id);
        }

        JsonElement at = Field(row: row, name: "AtMainBuilding");
        JsonElement slot = Field(row: row, name: "ControllerSlot");
        long ordinal = Whole(value: Field(row: row, name: "Ordinal"));
        if (at.ValueKind is not (JsonValueKind.True or JsonValueKind.False) || ordinal < 1
                || slot.ValueKind is not JsonValueKind.Null && Whole(value: slot) is not (>= 1 and <= 4))
        {
            throw Fail(code: "CAMP_ROSTER_ROW", detail: id);
        }

        return new CampRosterPerson(id: id, ordinal: ordinal, role: role, activity: activity,
                targetId: OptionalText(row: row, name: "TargetId"), reason: OptionalText(row: row, name: "Reason"),
                atMainBuilding: at.ValueKind is JsonValueKind.True,
                controllerSlot: slot.ValueKind is JsonValueKind.Null ? null : (int)Whole(value: slot));
    }

    private static JsonElement Field(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: "CAMP_ROSTER_ROW", detail: name);
    }

    private static string? OptionalText(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.String when value.GetString() is { Length: > 0 } text => text,
            _ => throw Fail(code: "CAMP_ROSTER_ROW", detail: name),
        };
    }

    private static long Whole(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number) ? number
                : throw Fail(code: "CAMP_ROSTER_ROW", detail: value.GetRawText());
    }

    /// <summary>
    /// Reads the header member Tools: null gives no stock; else at most 32 rows, each one job with its usable stash
    /// stock. A missing member, another shape or a job named twice throws CAMP_ROSTER_SCOPE. A row of a job that the
    /// client does not know is skipped: the number is only shown and decides no rule.
    /// </summary>
    private static Dictionary<string, long> Tools(JsonElement header)
    {
        var tools = new Dictionary<string, long>(comparer: StringComparer.Ordinal);
        if (!header.TryGetProperty(propertyName: "Tools", value: out JsonElement rows)
                || rows.ValueKind is not (JsonValueKind.Null or JsonValueKind.Array)
                || rows.ValueKind is JsonValueKind.Array && rows.GetArrayLength() > ToolRows)
        {
            throw Fail(code: "CAMP_ROSTER_SCOPE", detail: "Tools");
        }

        if (rows.ValueKind is JsonValueKind.Null)
        {
            return tools;
        }

        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (row.ValueKind is not JsonValueKind.Object
                    || !row.TryGetProperty(propertyName: "Role", value: out JsonElement role)
                    || role.ValueKind is not JsonValueKind.String || role.GetString() is not { Length: > 0 } job
                    || !row.TryGetProperty(propertyName: "Stock", value: out JsonElement stock)
                    || stock.ValueKind is not JsonValueKind.Number || !stock.TryGetInt64(value: out long count)
                    || count < 0 || !seen.Add(item: job))
            {
                throw Fail(code: "CAMP_ROSTER_SCOPE", detail: "Tools");
            }

            if (Roster.Roles.Any(predicate: item => Same(left: item.Id, right: job)))
            {
                tools.Add(key: job, value: count);
            }
        }

        return tools;
    }

    private static long Count(JsonElement header, string name)
    {
        return header.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long count) && count >= 0
                ? count : throw Fail(code: "CAMP_ROSTER_SCOPE", detail: name);
    }
}
