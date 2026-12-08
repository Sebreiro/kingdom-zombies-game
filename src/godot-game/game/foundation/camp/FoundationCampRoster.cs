using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Argument = KingdomZombies.Foundation.Camp.FoundationCampCopy.Argument;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the People tab state and rules (B-12) and the D-09 recruit header (B-15): the People and event readers, the
/// job table, survivor labels with their suffix, grouping and ordering, activity and site labels, the header, the
/// selected survivor's detail, recruit highlights and naming, and the camp-recruit and camp-role terms. Nothing here
/// enters the host root, the protocol or the snapshot; the Godot presenter only places what <see cref="Build"/> says.
/// </summary>
internal sealed class FoundationCampRoster
{
    internal const string ControlledGroup = "controlled";
    internal const string RecruitKind = "camp-recruit";
    internal const string RoleKind = "camp-role";
    internal const long HighlightMilliseconds = 2000;
    internal const long RecruitWaitMilliseconds = 10_000;

    /// <summary>
    /// Gets the configured jobs in authored order with their copy rows (UA-10: the player word is job).
    /// </summary>
    internal static ImmutableArray<Role> Roles { get; } =
    [
        new Role(id: "unassigned", group: "camp.role.unassigned", requirement: "camp.people.requirement.none",
                item: null),
        new Role(id: "gatherer", group: "camp.people.group.gatherer", requirement: "camp.people.requirement.none",
                item: null),
        new Role(id: "hunter", group: "camp.people.group.hunter", requirement: "camp.people.requirement.bow",
                item: "camp.people.requirement-item.bow"),
        new Role(id: "melee-warrior", group: "camp.people.group.melee-warrior",
                requirement: "camp.people.requirement.melee", item: "camp.people.requirement-item.melee"),
        new Role(id: "warrior-archer", group: "camp.people.group.warrior-archer",
                requirement: "camp.people.requirement.bow", item: "camp.people.requirement-item.bow"),
    ];

    /// <summary>Gets every TXT-01 row the roster formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.people.recruit", "camp.people.fireside", "camp.people.population", "camp.people.money",
        "camp.people.recruit-note", "camp.people.recruit-blocked.fireside", "camp.people.recruit-blocked.population",
        "camp.people.recruit-blocked.money", "camp.people.job-blocked.away", "camp.people.job-blocked.controlled",
        "camp.people.job-blocked.fireside", "camp.money.need", "camp.people.job", "camp.people.job-current",
        "camp.people.requirement.none", "camp.people.requirement.bow", "camp.people.requirement.melee",
        "camp.people.requirement-item.bow", "camp.people.requirement-item.melee", "camp.people.status.home",
        "camp.people.status.away", "camp.people.controlled", "camp.people.waiting-detail",
        "camp.people.group-heading", "camp.people.group.gatherer", "camp.people.group.hunter",
        "camp.people.group.melee-warrior", "camp.people.group.warrior-archer", "camp.people.group.controlled",
        "camp.people.name-suffix", "camp.people.empty.heading", "camp.people.empty.body", "camp.role.unassigned",
        "camp.role.gatherer", "camp.role.hunter", "camp.role.melee-warrior", "camp.role.warrior-archer",
        "camp.activity.idle", "camp.activity.returning", "camp.activity.depositing",
        "camp.activity.waiting-equipment", "camp.activity.collecting-equipment", "camp.activity.restocking-food",
        "camp.activity.restocking-arrows", "camp.activity.eating", "camp.activity.gathering",
        "camp.activity.hunting", "camp.activity.delivering", "camp.activity.hauling", "camp.activity.building",
        "camp.activity.repairing", "camp.activity.clearing", "camp.activity.guarding", "camp.activity.fleeing",
        "camp.activity.defending", "camp.activity.retreating", "camp.guard.refuge", "camp.site.name",
        "camp.structure.main", "camp.structure.wall", "camp.structure.tower", "camp.structure.clearing",
        "camp.side.left", "camp.side.right", "camp.pending.recruiting", "camp.pending.job", "camp.pending.opening",
        "camp.success.recruit", "camp.success.job", "camp.error.not-completed", "camp.error.unavailable",
        "camp.action.recruit", "camp.action.job", "camp.access.survivor", "camp.survivor.name", "item.IT-08.name",
        "item.IT-09.name", "item.IT-10.name",
    ];

    /// <summary>Gets the selected survivor ID; selection is by identity, never by label (E154).</summary>
    internal string? Selected { get; private set; }

    /// <summary>Gets the remembered label of a selected survivor who left the camp (UIC-01).</summary>
    internal string? GoneLabel { get; private set; }

    /// <summary>
    /// Reads the public People rows, failing closed on a wrong type, duplicate, unknown job or activity.
    /// </summary>
    internal static ImmutableArray<Person> People(JsonElement? world)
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
        ImmutableArray<Person>.Builder people = ImmutableArray.CreateBuilder<Person>();
        foreach (JsonElement row in rows.EnumerateArray())
        {
            Person person = Read(row: row);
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
        ImmutableArray<Event> events = Events(world: world);
        foreach (Event payment in events.Where(predicate: item => item.Id > watermark
                && Same(left: item.Kind, right: "Payment") && Same(left: item.Subject, right: payer))
                .OrderBy(keySelector: item => item.Id))
        {
            Event? recruited = events.FirstOrDefault(predicate: item => item.Id == payment.Id - 1
                    && Same(left: item.Kind, right: "Recruited"));
            if (recruited is not null)
            {
                return recruited.Subject;
            }
        }

        return null;
    }

    /// <summary>
    /// Labels names in input order: only ordinally identical names get the ` · {n}` suffix, numbered 1..n in ordinal
    /// survivor-ID order. Names are never normalized (AC-46).
    /// </summary>
    internal static ImmutableArray<string> Labels(FoundationCampCopy copy,
            ImmutableArray<(string Id, string Name)> people)
    {
        string[] labels = new string[people.Length];
        foreach (IGrouping<string, int> same in Enumerable.Range(start: 0, count: people.Length).GroupBy(
                keySelector: index => people[index].Name, comparer: StringComparer.Ordinal))
        {
            int[] indexes = [.. same.OrderBy(keySelector: index => people[index].Id, comparer: StringComparer.Ordinal)];
            for (int rank = 0; rank < indexes.Length; rank++)
            {
                labels[indexes[rank]] = indexes.Length == 1 ? same.Key : copy.Format(id: "camp.people.name-suffix",
                        arguments: [Argument.Label(name: "name", value: same.Key),
                            Argument.Integer(name: "suffix", value: rank + 1)]);
            }
        }

        return [.. labels];
    }

    /// <summary>Orders rows by displayed name (invariant culture), then by ordinal survivor ID (UA-8).</summary>
    internal static int Order((string Label, string Id) left, (string Label, string Id) right)
    {
        int byName = StringComparer.InvariantCulture.Compare(x: left.Label, y: right.Label);
        return byName != 0 ? byName : StringComparer.Ordinal.Compare(x: left.Id, y: right.Id);
    }

    /// <summary>
    /// Gets a survivor's current activity text: the controller for a player-controlled survivor, otherwise the
    /// camp.activity row of its committed kind with its food, site or post. An unresolvable target fails closed
    /// (CAMP_ROSTER_TARGET). Fleeing, Defending and Retreating keep the committed interruption visible (D-17).
    /// </summary>
    internal static string Activity(FoundationCampCopy copy, Person person, JsonElement world)
    {
        if (person.ControllerSlot is { } slot)
        {
            return copy.Format(id: "camp.people.controlled", arguments: [Argument.Integer(name: "slot", value: slot)]);
        }

        return person.Activity switch
        {
            "Gathering" => copy.Format(id: "camp.activity.gathering", arguments: [Argument.Label(name: "food",
                    value: Gathered(copy: copy, world: world, target: person.TargetId))]),
            "Building" or "Repairing" => copy.Format(id: _activities[person.Activity],
                    arguments: [Argument.Label(name: "site", value: SiteLabel(copy: copy, world: world,
                            siteId: person.TargetId ?? throw Fail(code: "CAMP_ROSTER_TARGET",
                                    detail: person.Id)))]),
            "Guarding" => copy.Format(id: "camp.activity.guarding", arguments: [Argument.Label(name: "post",
                    value: Post(copy: copy, world: world, target: person.TargetId))]),
            _ => copy.Text(id: _activities[person.Activity]),
        };
    }

    /// <summary>
    /// Gets a site's title: the main building, or `{structure} {number} ({side})` with the number ranked by distance
    /// (|X| ascending, then ordinal ID) within its kind and side. 07-24 reuses it for site titles.
    /// </summary>
    internal static string SiteLabel(FoundationCampCopy copy, JsonElement world, string siteId)
    {
        ImmutableArray<Site> sites = Sites(world: world);
        Site site = sites.FirstOrDefault(predicate: item => Same(left: item.Id, right: siteId))
                ?? throw Fail(code: "CAMP_ROSTER_TARGET", detail: siteId);
        if (Same(left: site.Kind, right: "Main"))
        {
            return copy.Text(id: "camp.structure.main");
        }

        string side = site.Side switch
        {
            "Left" => "camp.side.left",
            "Right" => "camp.side.right",
            _ => throw Fail(code: "CAMP_ROSTER_TARGET", detail: siteId),
        };
        string structure = site.Kind switch
        {
            "Wall" => "camp.structure.wall",
            "Tower" => "camp.structure.tower",
            "Clearing" => "camp.structure.clearing",
            _ => throw Fail(code: "CAMP_ROSTER_TARGET", detail: siteId),
        };
        int number = 1 + sites.Where(predicate: item => Same(left: item.Kind, right: site.Kind)
                && Same(left: item.Side, right: site.Side)).OrderBy(keySelector: item => Math.Abs(value: item.X))
                .ThenBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal).ToList().IndexOf(item: site);
        return copy.Format(id: "camp.site.name", arguments: [Argument.Label(name: "structure",
                value: copy.Text(id: structure)), Argument.Integer(name: "number", value: number),
            Argument.Label(name: "side", value: copy.Text(id: side))]);
    }

    internal void Select(string id)
    {
        Selected = id;
        GoneLabel = null;
    }

    internal void Reset()
    {
        Selected = null;
        GoneLabel = null;
        _watermark = null;
        _seen.Clear();
        _labels = [];
    }

    /// <summary>
    /// Builds the People view from one readback: the D-09 header from the camp scope of the epoch and the status
    /// scope's carried money (B-10), the six groups, and the selected survivor's detail or the empty state. A missing
    /// count, money or camp-recruit row throws CAMP_ROSTER_SCOPE (UIC-09).
    /// </summary>
    internal View Build(FoundationCampCopy copy, FoundationRunReadback readback, long epoch, string survivor,
            Interaction.Outcome? result, Interaction.Submission? inFlight, long now)
    {
        JsonElement world = readback.World ?? throw Fail(code: "CAMP_ROSTER_SCOPE", detail: "World");
        Scope scope = ReadScope(readback: readback, epoch: epoch, survivor: survivor);
        ImmutableArray<Person> people = People(world: world);
        ImmutableArray<string> labels = Labels(copy: copy, people: [.. people.Select(selector: person =>
                (person.Id, copy.SurvivorName(ordinal: person.Ordinal)))]);
        Person? selected = people.FirstOrDefault(predicate: person => Same(left: person.Id, right: Selected));
        if (Selected is { } gone && selected is null)
        {
            GoneLabel = _labels.GetValueOrDefault(key: gone, defaultValue: gone);
            Selected = null;
        }

        _labels = people.Select(selector: (person, index) => (person.Id, labels[index])).ToImmutableDictionary(
                keySelector: pair => pair.Id, elementSelector: pair => pair.Item2, keyComparer: StringComparer.Ordinal);
        Highlight(world: world, now: now);
        var context = new Context(copy: copy, scope: scope, world: world, result: result, inFlight: inFlight);
        Header header = Head(context: context, survivor: survivor, now: now);
        Detail? detail = selected is null ? null : Describe(context: context, person: selected);
        return new View
        {
            Survivor = survivor,
            Header = header,
            Groups = Groups(context: context, people: people, now: now),
            Detail = detail,
            Empty = detail is not null ? null : new Empty(heading: GoneLabel is { } label
                    ? copy.Format(id: "camp.access.survivor", arguments: [Argument.Label(name: "name", value: label)])
                    : copy.Text(id: "camp.people.empty.heading"), body: copy.Text(id: "camp.people.empty.body")),
            FeedbackId = header.ResultId ?? detail?.ResultId,
        };
    }

    /// <summary>
    /// Builds the camp-recruit terms from exactly the visible price, or null while the recruit button is disabled.
    /// </summary>
    internal static Interaction.Terms? Recruit(View view)
    {
        if (!view.Header.RecruitEnabled)
        {
            return null;
        }

        return new Interaction.Terms(kind: RecruitKind, request: JsonSerializer.SerializeToElement(value: new
        {
            Price = view.Header.Price,
        }), subject: view.Survivor, quantity: 1, price: view.Header.Price);
    }

    /// <summary>
    /// Builds the camp-role terms for the selected survivor's job button from exactly its visible price, or null while
    /// that button is disabled. The survivor and job are IDs, never labels (E154).
    /// </summary>
    internal static Interaction.Terms? Job(View view, string role)
    {
        if (view.Detail is not { } detail || detail.Jobs.FirstOrDefault(predicate: job => Same(left: job.Role,
                right: role)) is not { Enabled: true } job)
        {
            return null;
        }

        return new Interaction.Terms(kind: RoleKind, request: JsonSerializer.SerializeToElement(value: new
        {
            Survivor = detail.Id,
            Role = role,
            Price = job.Price,
        }), subject: detail.Id + "/" + role, quantity: 1, price: job.Price);
    }

    private static readonly ImmutableDictionary<string, string> _activities = new Dictionary<string, string>(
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
        ["Guarding"] = "camp.activity.guarding",
        ["Fleeing"] = "camp.activity.fleeing",
        ["Defending"] = "camp.activity.defending",
        ["Retreating"] = "camp.activity.retreating",
    }.ToImmutableDictionary(keyComparer: StringComparer.Ordinal);

    private static readonly ImmutableArray<string> _foods = ["IT-08", "IT-09", "IT-10"];
    private readonly Dictionary<string, long> _seen = new(comparer: StringComparer.Ordinal);
    private ImmutableDictionary<string, string> _labels = [];
    private long? _watermark;

    private static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static Person Read(JsonElement row)
    {
        string id = Text(row: row, name: "Id");
        string role = Text(row: row, name: "Role");
        string activity = Text(row: row, name: "Activity");
        if (!Roles.Any(predicate: item => Same(left: item.Id, right: role)) || !_activities.ContainsKey(key: activity))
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

        return new Person(id: id, ordinal: ordinal, role: role, activity: activity,
                targetId: OptionalText(row: row, name: "TargetId"), reason: OptionalText(row: row, name: "Reason"),
                atMainBuilding: at.ValueKind is JsonValueKind.True,
                controllerSlot: slot.ValueKind is JsonValueKind.Null ? null : (int)Whole(value: slot));
    }

    private static JsonElement Field(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: "CAMP_ROSTER_ROW", detail: name);
    }

    private static string Text(JsonElement row, string name)
    {
        return OptionalText(row: row, name: name) ?? throw Fail(code: "CAMP_ROSTER_ROW", detail: name);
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

    private static ImmutableArray<JsonElement> Collection(JsonElement? world, string name)
    {
        if (world is not { ValueKind: JsonValueKind.Object } root
                || !root.TryGetProperty(propertyName: name, value: out JsonElement rows))
        {
            return [];
        }

        return rows.ValueKind is JsonValueKind.Array ? [.. rows.EnumerateArray()]
                : throw Fail(code: "CAMP_ROSTER_ROW", detail: name);
    }

    private static ImmutableArray<Event> Events(JsonElement? world)
    {
        return [.. Collection(world: world, name: "CampEvents").Select(selector: row => new Event(
                id: Whole(value: Field(row: row, name: "Id")), kind: Text(row: row, name: "Kind"),
                subject: Text(row: row, name: "Subject")))];
    }

    private static ImmutableArray<Site> Sites(JsonElement world)
    {
        return [.. Collection(world: world, name: "Sites").Select(selector: row => new Site(
                id: Text(row: row, name: "Id"), kind: Text(row: row, name: "Kind"), side: Text(row: row, name: "Side"),
                x: Whole(value: Field(row: row, name: "X"))))];
    }

    /// <summary>Names the food of a Gathering target: a Plants row's food, or a sale food ID itself.</summary>
    private static string Gathered(FoundationCampCopy copy, JsonElement world, string? target)
    {
        if (target is null)
        {
            throw Fail(code: "CAMP_ROSTER_TARGET", detail: "Gathering");
        }

        string? food = _foods.Contains(value: target, comparer: StringComparer.Ordinal) ? target
                : Collection(world: world, name: "Plants").Where(predicate: row => Same(left: Text(row: row,
                        name: "Id"), right: target)).Select(selector: row => Text(row: row, name: "Food"))
                        .FirstOrDefault();
        return food is not null && _foods.Contains(value: food, comparer: StringComparer.Ordinal)
                ? copy.Text(id: "item." + food + ".name") : throw Fail(code: "CAMP_ROSTER_TARGET", detail: target);
    }

    /// <summary>
    /// Names a guard post: the main refuge for no target or a Main site, otherwise the wall's site label.
    /// </summary>
    private static string Post(FoundationCampCopy copy, JsonElement world, string? target)
    {
        if (target is null || Sites(world: world).Any(predicate: site => Same(left: site.Id, right: target)
                && Same(left: site.Kind, right: "Main")))
        {
            return copy.Text(id: "camp.guard.refuge");
        }

        return SiteLabel(copy: copy, world: world, siteId: target);
    }

    /// <summary>Reads the camp scope of the epoch (counts and rows) and the status scope's carried money.</summary>
    private static Scope ReadScope(FoundationRunReadback readback, long epoch, string survivor)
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
            if (Same(left: kind, right: RecruitKind))
            {
                recruit = recruit is null ? entry : throw Fail(code: "CAMP_ROSTER_ROW", detail: kind);
            }
            else if (Same(left: kind, right: RoleKind) && target?.Split(separator: '/') is [{ } id, { } role]
                    && !roles.TryAdd(key: (id, role), value: entry))
            {
                throw Fail(code: "CAMP_ROSTER_ROW", detail: target);
            }
        }

        return new Scope(fireside: Count(header: view.Header, name: "Fireside"),
                firesideLimit: Count(header: view.Header, name: "FiresideLimit"),
                population: Count(header: view.Header, name: "Population"),
                populationCap: Count(header: view.Header, name: "PopulationCap"), money: money,
                recruit: recruit ?? throw Fail(code: "CAMP_ROSTER_SCOPE", detail: RecruitKind), roles: roles);
    }

    private static long Count(JsonElement header, string name)
    {
        return header.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long count) && count >= 0
                ? count : throw Fail(code: "CAMP_ROSTER_SCOPE", detail: name);
    }

    /// <summary>Drops one trailing ASCII full stop, so a reason inside a sentence keeps a single one (UA-12).</summary>
    private static string Clause(string reason)
    {
        return reason.EndsWith(value: '.') ? reason[..^1] : reason;
    }

    private static string RoleName(FoundationCampCopy copy, string role)
    {
        return copy.Text(id: "camp.role." + role);
    }

    /// <summary>
    /// Gives the recruit reason for a host status: a blocking rule, the eligible note or unavailable.
    /// </summary>
    private static (string text, string id) RecruitStatus(Context context, string status)
    {
        FoundationCampCopy copy = context.Copy;
        Scope scope = context.Scope;
        return status switch
        {
            "Accepted" => (copy.Text(id: "camp.people.recruit-note"), "camp.people.recruit-note"),
            "FiresideFull" => (copy.Format(id: "camp.people.recruit-blocked.fireside", arguments:
                    [Argument.Integer(name: "count", value: scope.Fireside),
                        Argument.Integer(name: "limit", value: scope.FiresideLimit)]),
                    "camp.people.recruit-blocked.fireside"),
            "PopulationLimit" => (copy.Format(id: "camp.people.recruit-blocked.population", arguments:
                    [Argument.Integer(name: "population", value: scope.Population),
                        Argument.Integer(name: "cap", value: scope.PopulationCap)]),
                    "camp.people.recruit-blocked.population"),
            "InsufficientMoney" => (copy.Format(id: "camp.people.recruit-blocked.money", arguments:
                    [Argument.Integer(name: "price", value: scope.Recruit.price),
                        Argument.Integer(name: "money", value: scope.Money)]), "camp.people.recruit-blocked.money"),
            _ => (copy.Text(id: "camp.error.unavailable"), "camp.error.unavailable"),
        };
    }

    /// <summary>
    /// Gives a job reason for a host status about one survivor, or null for Accepted and the current job.
    /// </summary>
    private static string? JobStatus(Context context, Person person, string label, string status, int price)
    {
        FoundationCampCopy copy = context.Copy;
        return status switch
        {
            "Accepted" or "NotEligible" => null,
            "NotAtMainBuilding" => copy.Format(id: "camp.people.job-blocked.away",
                    arguments: [Argument.Label(name: "name", value: label)]),
            "Controlled" => copy.Format(id: "camp.people.job-blocked.controlled",
                    arguments: [Argument.Integer(name: "slot", value: person.ControllerSlot ?? 0)]),
            "SurvivorGone" => copy.Format(id: "camp.access.survivor",
                    arguments: [Argument.Label(name: "name", value: label)]),
            "FiresideFull" => copy.Format(id: "camp.people.job-blocked.fireside", arguments:
                    [Argument.Integer(name: "count", value: context.Scope.Fireside),
                        Argument.Integer(name: "limit", value: context.Scope.FiresideLimit),
                        Argument.Label(name: "name", value: label)]),
            "InsufficientMoney" => copy.Format(id: "camp.money.need", arguments:
                    [Argument.Integer(name: "price", value: price),
                        Argument.Integer(name: "money", value: context.Scope.Money)]),
            _ => copy.Text(id: "camp.error.unavailable"),
        };
    }

    private static string NotCompleted(FoundationCampCopy copy, string action, string reason)
    {
        return copy.Format(id: "camp.error.not-completed", arguments: [Argument.Label(name: "action",
                value: copy.Text(id: action)), Argument.Label(name: "reason", value: Clause(reason: reason))]);
    }

    private static string? Join(params ReadOnlySpan<string?> lines)
    {
        var present = new List<string>();
        foreach (string? line in lines)
        {
            if (line is not null)
            {
                present.Add(item: line);
            }
        }

        return present.Count == 0 ? null : string.Join(separator: "\n", values: present);
    }

    /// <summary>
    /// Highlights each recruit committed after the first observation for 2 s from when it is first seen (UA-8);
    /// older events never highlight, and the selection never changes.
    /// </summary>
    private void Highlight(JsonElement world, long now)
    {
        ImmutableArray<Event> events = Events(world: world);
        long last = events.Select(selector: item => item.Id).DefaultIfEmpty(defaultValue: 0).Max();
        if (_watermark is { } mark)
        {
            foreach (Event recruited in events.Where(predicate: item => item.Id > mark
                    && Same(left: item.Kind, right: "Recruited")))
            {
                _ = _seen.TryAdd(key: recruited.Subject, value: now);
            }
        }

        _watermark = Math.Max(val1: _watermark ?? 0, val2: last);
    }

    /// <summary>
    /// Builds the fixed D-09 header: the recruit button with its row price (or the pending label), the counts,
    /// carried money and the reason line: the recruit result first, then the blocking rule or the eligible note.
    /// </summary>
    private Header Head(Context context, string survivor, long now)
    {
        FoundationCampCopy copy = context.Copy;
        Scope scope = context.Scope;
        (string? result, string? resultId) = RecruitResult(context: context, survivor: survivor, now: now);
        (string status, string statusId) = RecruitStatus(context: context, status: scope.Recruit.status);
        bool pending = context.InFlight is { Terms.Kind: RecruitKind };
        return new Header
        {
            Recruit = pending ? copy.Text(id: "camp.pending.recruiting") : copy.Format(id: "camp.people.recruit",
                    arguments: [Argument.Integer(name: "price", value: scope.Recruit.price)]),
            RecruitEnabled = Same(left: scope.Recruit.status, right: "Accepted") && context.InFlight is null,
            Price = scope.Recruit.price,
            Fireside = copy.Format(id: "camp.people.fireside", arguments: [Argument.Integer(name: "count",
                    value: scope.Fireside), Argument.Integer(name: "limit", value: scope.FiresideLimit)]),
            FiresideOver = scope.Fireside > scope.FiresideLimit,
            Population = copy.Format(id: "camp.people.population", arguments: [Argument.Integer(name: "population",
                    value: scope.Population), Argument.Integer(name: "cap", value: scope.PopulationCap)]),
            Money = copy.Format(id: "camp.people.money", arguments: [Argument.Integer(name: "money",
                    value: scope.Money)]),
            Reason = Join(result, status) ?? status,
            ReasonId = resultId ?? statusId,
            ResultId = resultId,
        };
    }

    /// <summary>
    /// Gives the recruit result line: the rejection with its current reason, the success naming the recruit once the
    /// public world shows the Recruited and Payment pair, or the recruiting line while it is still unnamed.
    /// </summary>
    private (string? text, string? id) RecruitResult(Context context, string survivor, long now)
    {
        if (context.Result is not { Submission.Terms.Kind: RecruitKind } outcome)
        {
            return (null, null);
        }

        FoundationCampCopy copy = context.Copy;
        if (!outcome.Accepted)
        {
            return (NotCompleted(copy: copy, action: "camp.action.recruit", reason: RecruitStatus(context: context,
                    status: outcome.Status).text), "camp.error.not-completed");
        }

        string? recruit = RecruitOf(world: context.World, payer: survivor, watermark: outcome.Submission.Watermark);
        if (recruit is not null && _labels.TryGetValue(key: recruit, value: out string? name))
        {
            return (copy.Format(id: "camp.success.recruit", arguments: [Argument.Label(name: "name", value: name)]),
                    "camp.success.recruit");
        }

        return now - outcome.At < RecruitWaitMilliseconds
                ? (copy.Text(id: "camp.pending.recruiting"), "camp.pending.recruiting") : (null, null);
    }

    /// <summary>
    /// Builds the six groups in fixed order: the five jobs, always shown, then Controlled by players.
    /// </summary>
    private ImmutableArray<Group> Groups(Context context, ImmutableArray<Person> people, long now)
    {
        FoundationCampCopy copy = context.Copy;
        ImmutableArray<Group>.Builder groups = ImmutableArray.CreateBuilder<Group>(initialCapacity: Roles.Length + 1);
        foreach ((string key, string heading) in Roles.Select(selector: role => (role.Id, role.Group))
                .Append(element: (ControlledGroup, "camp.people.group.controlled")))
        {
            bool controlled = Same(left: key, right: ControlledGroup);
            Row[] rows = [.. people.Where(predicate: person => controlled ? person.ControllerSlot is not null
                    : person.ControllerSlot is null && Same(left: person.Role, right: key)).Select(selector: person =>
                            new Row(id: person.Id, label: _labels[person.Id], activity: Activity(copy: copy,
                                    person: person, world: context.World), selected: Same(left: person.Id,
                                            right: Selected), highlighted: _seen.TryGetValue(key: person.Id,
                                                    value: out long seen) && now < seen + HighlightMilliseconds))];
            Array.Sort(array: rows, comparison: (left, right) => Order(left: (left.Label, left.Id),
                    right: (right.Label, right.Id)));
            groups.Add(item: new Group(key: key, heading: copy.Format(id: "camp.people.group-heading",
                    arguments: [Argument.Label(name: "group", value: copy.Text(id: heading)),
                        Argument.Integer(name: "count", value: rows.Length)]), rows: [.. rows]));
        }

        return groups.MoveToImmutable();
    }

    /// <summary>
    /// Builds the selected survivor's detail: name, status, activity, the reason line (job result, then a
    /// survivor-level block, the waiting detail or the opening line) and the five job rows in authored order.
    /// </summary>
    private Detail Describe(Context context, Person person)
    {
        FoundationCampCopy copy = context.Copy;
        string label = _labels[person.Id];
        (int price, string status)?[] rows = [.. Roles.Select(selector: role => context.Scope.Roles.TryGetValue(
                key: (person.Id, role.Id), value: out (int price, string status) row) ? row : ((int, string)?)null)];
        string? shared = Roles.Select(selector: (role, index) => (role, row: rows[index])).Where(predicate: entry =>
                !Same(left: entry.role.Id, right: person.Role) && entry.row is
                {
                    status: "NotAtMainBuilding"
                            or "Controlled" or "SurvivorGone"
                }).Select(selector: entry => JobStatus(context: context,
                        person: person, label: label, status: entry.row?.status ?? "",
                        price: 0)).FirstOrDefault();
        Role current = Roles.First(predicate: role => Same(left: role.Id, right: person.Role));
        string? waiting = Same(left: person.Activity, right: "WaitingForEquipment") && current.Item is { } item
                ? copy.Format(id: "camp.people.waiting-detail", arguments: [Argument.Label(name: "requirement",
                        value: copy.Text(id: item))]) : null;
        string? opening = rows.All(predicate: row => row is null) ? copy.Text(id: "camp.pending.opening") : null;
        (string? result, string? resultId) = JobResult(context: context, person: person, label: label);
        return new Detail
        {
            Id = person.Id,
            Name = label,
            Status = person.ControllerSlot is { } slot ? copy.Format(id: "camp.people.controlled",
                    arguments: [Argument.Integer(name: "slot", value: slot)]) : copy.Format(id: person.AtMainBuilding
                            ? "camp.people.status.home" : "camp.people.status.away", arguments:
                            [Argument.Label(name: "role", value: RoleName(copy: copy, role: person.Role))]),
            Activity = Activity(copy: copy, person: person, world: context.World),
            Reason = Join(result, shared ?? waiting ?? opening),
            ResultId = resultId,
            Jobs = [.. Roles.Select(selector: (role, index) => JobRow(context: context, person: person, label: label,
                    role: role, row: rows[index], shared: shared is not null))],
        };
    }

    private static (string? text, string? id) JobResult(Context context, Person person, string label)
    {
        if (context.Result is not { Submission.Terms: { Kind: RoleKind } terms } outcome
                || !terms.Subject.StartsWith(value: person.Id + "/", comparisonType: StringComparison.Ordinal))
        {
            return (null, null);
        }

        FoundationCampCopy copy = context.Copy;
        string role = terms.Subject[(person.Id.Length + 1)..];
        return outcome.Accepted
                ? (copy.Format(id: "camp.success.job", arguments: [Argument.Label(name: "name", value: label),
                    Argument.Label(name: "role", value: RoleName(copy: copy, role: role))]), "camp.success.job")
                : (NotCompleted(copy: copy, action: "camp.action.job", reason: JobStatus(context: context,
                        person: person, label: label, status: outcome.Status, price: (int)terms.Price)
                        ?? copy.Text(id: "camp.error.unavailable")), "camp.error.not-completed");
    }

    /// <summary>
    /// Builds one job row: the current job reads camp.people.job-current, disabled; other rows show their price,
    /// enable only for an Accepted host row with nothing in flight, and write their own block next to them.
    /// </summary>
    private static JobLine JobRow(Context context, Person person, string label, Role role,
            (int price, string status)? row, bool shared)
    {
        FoundationCampCopy copy = context.Copy;
        string name = RoleName(copy: copy, role: role.Id);
        bool current = Same(left: role.Id, right: person.Role);
        bool pending = context.InFlight is { Terms: { Kind: RoleKind } terms }
                && Same(left: terms.Subject, right: person.Id + "/" + role.Id);
        string text = pending ? copy.Text(id: "camp.pending.job") : current ? copy.Format(id: "camp.people.job-current",
                arguments: [Argument.Label(name: "role", value: name)]) : row is { } priced ? copy.Format(
                        id: "camp.people.job", arguments: [Argument.Label(name: "role", value: name),
                            Argument.Integer(name: "price", value: priced.price)]) : name;
        string? note = current || shared || row is not { } own ? null : JobStatus(context: context, person: person,
                label: label, status: own.status, price: own.price);
        return new JobLine(role: role.Id, text: text, enabled: !current && row is { status: "Accepted" }
                && context.InFlight is null, requirement: copy.Text(id: role.Requirement), note: note,
                price: row?.price ?? 0);
    }

    /// <summary>Holds one configured job: its ID and its group, requirement and requirement-item copy rows.</summary>
    internal sealed record Role
    {
        internal Role(string id, string group, string requirement, string? item)
        {
            Id = id;
            Group = group;
            Requirement = requirement;
            Item = item;
        }

        internal string Id { get; init; }
        internal string Group { get; init; }
        internal string Requirement { get; init; }
        internal string? Item { get; init; }
    }

    /// <summary>Holds one public People row (07-05 field names).</summary>
    internal sealed record Person
    {
        internal Person(string id, long ordinal, string role, string activity, string? targetId, string? reason,
                bool atMainBuilding, int? controllerSlot)
        {
            Id = id;
            Ordinal = ordinal;
            Role = role;
            Activity = activity;
            TargetId = targetId;
            Reason = reason;
            AtMainBuilding = atMainBuilding;
            ControllerSlot = controllerSlot;
        }

        internal string Id { get; init; }
        internal long Ordinal { get; init; }
        internal string Role { get; init; }
        internal string Activity { get; init; }
        internal string? TargetId { get; init; }
        internal string? Reason { get; init; }
        internal bool AtMainBuilding { get; init; }
        internal int? ControllerSlot { get; init; }
    }

    /// <summary>Holds the fixed D-09 header row and its reason line.</summary>
    internal sealed record Header
    {
        internal required string Recruit { get; init; }
        internal required bool RecruitEnabled { get; init; }
        internal required int Price { get; init; }
        internal required string Fireside { get; init; }
        internal required bool FiresideOver { get; init; }
        internal required string Population { get; init; }
        internal required string Money { get; init; }
        internal required string Reason { get; init; }
        internal required string ReasonId { get; init; }
        internal required string? ResultId { get; init; }
    }

    /// <summary>Holds one roster group: its key (a job ID or controlled), its heading and its ordered rows.</summary>
    internal sealed record Group
    {
        internal Group(string key, string heading, ImmutableArray<Row> rows)
        {
            Key = key;
            Heading = heading;
            Rows = rows;
        }

        internal string Key { get; init; }
        internal string Heading { get; init; }
        internal ImmutableArray<Row> Rows { get; init; }
    }

    /// <summary>Holds one roster row: identity, label, activity, selection and the 2 s recruit highlight.</summary>
    internal sealed record Row
    {
        internal Row(string id, string label, string activity, bool selected, bool highlighted)
        {
            Id = id;
            Label = label;
            Activity = activity;
            Selected = selected;
            Highlighted = highlighted;
        }

        internal string Id { get; init; }
        internal string Label { get; init; }
        internal string Activity { get; init; }
        internal bool Selected { get; init; }
        internal bool Highlighted { get; init; }
    }

    /// <summary>Holds the selected survivor's detail and its five job rows.</summary>
    internal sealed record Detail
    {
        internal required string Id { get; init; }
        internal required string Name { get; init; }
        internal required string Status { get; init; }
        internal required string Activity { get; init; }
        internal required string? Reason { get; init; }
        internal required string? ResultId { get; init; }
        internal required ImmutableArray<JobLine> Jobs { get; init; }
    }

    /// <summary>
    /// Holds one job button: its text, enabled flag and price, the requirement and its own block note.
    /// </summary>
    internal sealed record JobLine
    {
        internal JobLine(string role, string text, bool enabled, string requirement, string? note, int price)
        {
            Role = role;
            Text = text;
            Enabled = enabled;
            Requirement = requirement;
            Note = note;
            Price = price;
        }

        internal string Role { get; init; }
        internal string Text { get; init; }
        internal bool Enabled { get; init; }
        internal string Requirement { get; init; }
        internal string? Note { get; init; }
        internal int Price { get; init; }
    }

    /// <summary>Holds the detail's empty state: nothing selected, or the selected survivor left the camp.</summary>
    internal sealed record Empty
    {
        internal Empty(string heading, string body)
        {
            Heading = heading;
            Body = body;
        }

        internal string Heading { get; init; }
        internal string Body { get; init; }
    }

    /// <summary>Holds every text and enabled flag of the People tab for one readback.</summary>
    internal sealed record View
    {
        internal required string Survivor { get; init; }
        internal required Header Header { get; init; }
        internal required ImmutableArray<Group> Groups { get; init; }
        internal required Detail? Detail { get; init; }
        internal required Empty? Empty { get; init; }
        internal required string? FeedbackId { get; init; }
    }

    private sealed record Event
    {
        internal Event(long id, string kind, string subject)
        {
            Id = id;
            Kind = kind;
            Subject = subject;
        }

        internal long Id { get; init; }
        internal string Kind { get; init; }
        internal string Subject { get; init; }
    }

    private sealed record Site
    {
        internal Site(string id, string kind, string side, long x)
        {
            Id = id;
            Kind = kind;
            Side = side;
            X = x;
        }

        internal string Id { get; init; }
        internal string Kind { get; init; }
        internal string Side { get; init; }
        internal long X { get; init; }
    }

    /// <summary>Holds the camp scope's counts, carried money, recruit row and job rows of one view.</summary>
    private sealed class Scope
    {
        internal Scope(long fireside, long firesideLimit, long population, long populationCap, long money,
                (int price, string status) recruit,
                Dictionary<(string survivor, string role), (int price, string status)> roles)
        {
            Fireside = fireside;
            FiresideLimit = firesideLimit;
            Population = population;
            PopulationCap = populationCap;
            Money = money;
            Recruit = recruit;
            Roles = roles;
        }

        internal long Fireside { get; }
        internal long FiresideLimit { get; }
        internal long Population { get; }
        internal long PopulationCap { get; }
        internal long Money { get; }
        internal (int price, string status) Recruit { get; }
        internal Dictionary<(string survivor, string role), (int price, string status)> Roles { get; }
    }

    /// <summary>Holds the inputs shared by one view build.</summary>
    private sealed class Context
    {
        internal Context(FoundationCampCopy copy, Scope scope, JsonElement world, Interaction.Outcome? result,
                Interaction.Submission? inFlight)
        {
            Copy = copy;
            Scope = scope;
            World = world;
            Result = result;
            InFlight = inFlight;
        }

        internal FoundationCampCopy Copy { get; }
        internal Scope Scope { get; }
        internal JsonElement World { get; }
        internal Interaction.Outcome? Result { get; }
        internal Interaction.Submission? InFlight { get; }
    }
}
