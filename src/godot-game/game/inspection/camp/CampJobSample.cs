using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Reads one People sample of the camp document as a camp that a run can have: who lives there, which buildings stand,
/// what the player carries and what lies in the stash. <see cref="CampJobWire"/> makes the rows of the host from it.
/// A sample that no run can have fails with <see cref="Code"/>, the sample ID and a short reason, so a wrong document
/// never shows a wrong picture of the game. The codes of the older checks come first and stay as they were.
/// </summary>
internal sealed record CampJobSample
{
    internal const string Code = "CAMP_PEOPLE_SAMPLE";
    internal const string Unemployed = "unassigned";
    internal const string Players = "controlled";
    internal const string Pending = "Pending";
    internal const string MainId = "main";
    internal const string Night = "night";

    internal required string Id { get; init; }

    /// <summary>Gets the money that the acting player carries.</summary>
    internal required int Money { get; init; }

    internal required int MainTier { get; init; }

    /// <summary>Gets the ordered level of the main building, or 0 without an order.</summary>
    internal required int PendingTier { get; init; }

    /// <summary>Gets the places of the main building.</summary>
    internal required int MainPlaces { get; init; }

    /// <summary>Gets the time of day: day, evening or night.</summary>
    internal required string Time { get; init; }

    internal required bool Alarm { get; init; }

    /// <summary>Gets the ID of the acting player's survivor.</summary>
    internal required string Player { get; init; }

    internal required ImmutableArray<CampJobPerson> People { get; init; }

    /// <summary>Gets every building site of the definitions, also one where nothing was built yet.</summary>
    internal required ImmutableArray<CampJobBuilding> Buildings { get; init; }

    /// <summary>Gets the price of every job in the order of the definitions, and its stash stock if it needs a tool.
    /// </summary>
    internal required ImmutableArray<(string id, int price, int? stock)> Jobs { get; init; }

    internal required int RecruitPrice { get; init; }

    /// <summary>Gets the selected row of the job list.</summary>
    internal required string Row { get; init; }

    /// <summary>Gets the selected person, or null.</summary>
    internal required string? Picked { get; init; }

    /// <summary>Gets the pressed button and the answer of the host, or null.</summary>
    internal required (string row, bool plus, string status)? Answer { get; init; }

    /// <summary>
    /// Gets the row of one person at the moment of the press, when another player changed the job of that person before
    /// the host read the request; else null.
    /// </summary>
    internal required CampJobPerson? Before { get; init; }

    /// <summary>Gets the places of the camp: the main building and a barracks that stands.</summary>
    internal int Places => MainPlaces + Buildings.Where(predicate: building => building.Job is null)
            .Sum(selector: building => building.Capacity);

    /// <summary>Reads and checks a sample.</summary>
    internal static CampJobSample Read(JsonElement definitions, JsonElement state)
    {
        string id = Text(value: state, key: "id");
        int main = Number(value: state, key: "completedTier", minimum: 1, maximum: 3);
        int pending = Number(value: state, key: "pendingTier", minimum: 0, maximum: 3);
        int places = CampLayouts.Capacity(completedTier: main, pendingTier: pending);
        JsonElement people = state.GetProperty(propertyName: "people");
        Unique(rows: people);
        JsonElement answer = state.GetProperty(propertyName: "answer");
        var sample = new CampJobSample
        {
            Id = id,
            Money = Number(value: state, key: "personalCash", minimum: 0, maximum: 100000000),
            MainTier = main,
            PendingTier = pending,
            MainPlaces = places,
            Time = Text(value: state, key: "time"),
            Alarm = Flag(id: id, value: state, key: "alarm"),
            Player = Text(value: state, key: "player"),
            People = [.. people.EnumerateArray().Select(selector: row => ReadPerson(definitions: definitions,
                    row: row))],
            Buildings = ReadBuildings(id: id, definitions: definitions,
                    rows: state.GetProperty(propertyName: "buildings")),
            Jobs = ReadJobs(id: id, definitions: definitions, stock: state.GetProperty(propertyName: "stock")),
            RecruitPrice = Number(value: definitions, key: "recruitPrice", minimum: 1, maximum: 100),
            Row = Text(value: state, key: "row"),
            Picked = Optional(value: state, key: "person"),
            Answer = answer.ValueKind is JsonValueKind.Null ? null : (Text(value: answer, key: "row"),
                    Flag(id: id, value: answer, key: "plus"), Text(value: answer, key: "status")),
            Before = null,
        };
        sample.CheckPopulation(cap: Number(value: definitions, key: "totalCap", minimum: 1, maximum: 100));
        sample.Check(definitions: definitions);
        return answer.ValueKind is JsonValueKind.Null || answer.GetProperty(propertyName: "before") is not
        { ValueKind: JsonValueKind.Object } before ? sample : sample.With(definitions: definitions, before: before);
    }

    /// <summary>Makes the error of a sample.</summary>
    internal static InvalidDataException Fail(string id, string detail)
    {
        return new InvalidDataException(message: Code + " " + id + " " + detail);
    }

    /// <summary>
    /// Gets the camp at the moment of the press: <see cref="Before"/> takes the place of the row of today.
    /// </summary>
    internal CampJobSample AtPress()
    {
        return Before is not { } before ? this : this with
        {
            People = [.. People.Select(selector: person => Same(left: person.Id, right: before.Id) ? before : person)],
            Before = null,
        };
    }

    /// <summary>
    /// Gets the limit of a job as the building of the job gives it, 0 while it does not stand, or null for a job
    /// without a building.
    /// </summary>
    internal int? Limit(string job)
    {
        return Buildings.FirstOrDefault(predicate: building => building.Job is { } own && Same(left: own, right: job))
                ?.Capacity;
    }

    /// <summary>Counts everybody with the job, also a survivor that a player controls.</summary>
    internal int Holders(string job)
    {
        return People.Count(predicate: person => Same(left: person.Role, right: job));
    }

    private static readonly ImmutableArray<string> _times = ["day", "evening", Night];

    /// <summary>The records of work that ends at nightfall and at the bell.</summary>
    private static readonly ImmutableArray<string> _work =
            ["Gathering", "Hunting", "Foraging", "Sawing", "Crafting", "Building", "Repairing", "Clearing"];

    private static CampJobPerson ReadPerson(JsonElement definitions, JsonElement row)
    {
        return new CampJobPerson
        {
            Id = Text(value: row, key: "id"),
            Ordinal = Number(value: row, key: "ordinal", minimum: 1, maximum: 100000),
            Role = Text(value: Find(rows: definitions.GetProperty(propertyName: "roles"),
                    id: Text(value: row, key: "role")), key: "id"),
            Activity = Text(value: row, key: "activity"),
            Target = Optional(value: row, key: "target"),
            Slot = row.GetProperty(propertyName: "slot").ValueKind is JsonValueKind.Null ? null
                    : Number(value: row, key: "slot", minimum: 1, maximum: 4),
        };
    }

    /// <summary>
    /// Joins every site of the definitions with its row in the sample. A site without one is unbuilt, and a row of
    /// level 0 is a first building that is paid and not finished.
    /// </summary>
    private static ImmutableArray<CampJobBuilding> ReadBuildings(string id, JsonElement definitions, JsonElement rows)
    {
        JsonElement sites = definitions.GetProperty(propertyName: "buildings");
        JsonElement[] states = [.. rows.EnumerateArray()];
        Need(id: id, valid: states.All(predicate: row => sites.EnumerateArray().Count(predicate: site =>
                Is(value: site, id: Text(value: row, key: "id"))) == 1) && states.DistinctBy(keySelector: row =>
                        Text(value: row, key: "id"), comparer: StringComparer.Ordinal).Count() == states.Length,
                detail: "building");
        return [.. sites.EnumerateArray().Select(selector: site =>
        {
            string kind = Text(value: site, key: "id");
            JsonElement? state = states.Where(predicate: row => Is(value: row, id: kind))
                    .Select(selector: row => (JsonElement?)row).FirstOrDefault();
            string? job = site.TryGetProperty(propertyName: "role", value: out _) ? Text(value: site, key: "role")
                    : null;
            JsonElement sizes = site.GetProperty(propertyName: job is null ? "places" : "workers");
            int tier = state is { } built ? Number(value: built, key: "tier", minimum: 0, maximum: 3) : 0;
            Need(id: id, valid: tier <= sizes.GetArrayLength(), detail: "tier " + kind);
            return new CampJobBuilding
            {
                Kind = kind,
                Id = Text(value: site, key: "site"),
                Job = job,
                Tier = tier,
                Ordered = state is not null && tier == 0,
                Standing = state is { } row && Flag(id: id, value: row, key: "standing"),
                Waiting = state is { } stopped ? Optional(value: stopped, key: "waiting") : null,
                Size = tier == 0 ? 0 : sizes[tier - 1].GetInt32(),
                Wood = tier == 0 || job is null ? 0
                        : site.GetProperty(propertyName: "wood")[tier - 1].GetInt32(),
            };
        })];
    }

    private static ImmutableArray<(string id, int price, int? stock)> ReadJobs(string id, JsonElement definitions,
            JsonElement stock)
    {
        JsonElement[] roles = [.. definitions.GetProperty(propertyName: "roles").EnumerateArray()];
        Need(id: id, valid: stock.EnumerateArray().Select(selector: row => Text(value: row, key: "id")).SequenceEqual(
                second: roles.Where(predicate: Tool).Select(selector: role => Text(value: role, key: "id")),
                comparer: StringComparer.Ordinal), detail: "stock");
        return [.. roles.Select(selector: role => (Text(value: role, key: "id"),
                Number(value: role, key: "price", minimum: 0, maximum: 100), Tool(role: role) ? Number(
                        value: Find(rows: stock, id: Text(value: role, key: "id")), key: "quantity", minimum: 0,
                        maximum: 1000000) : (int?)null))];
    }

    private static bool Tool(JsonElement role)
    {
        return role.GetProperty(propertyName: "tool").GetBoolean();
    }

    private static bool Is(JsonElement value, string id)
    {
        return Same(left: Text(value: value, key: "id"), right: id);
    }

    private static bool Flag(string id, JsonElement value, string key)
    {
        JsonElement flag = value.GetProperty(propertyName: key);
        Need(id: id, valid: flag.ValueKind is JsonValueKind.True or JsonValueKind.False, detail: key);
        return flag.GetBoolean();
    }

    private static string? Optional(JsonElement value, string key)
    {
        return value.GetProperty(propertyName: key).ValueKind is JsonValueKind.Null ? null
                : Text(value: value, key: key);
    }

    private static void Need(string id, bool valid, string detail)
    {
        if (!valid)
        {
            throw Fail(id: id, detail: detail);
        }
    }

    /// <summary>
    /// Refuses more people than the cap, and more people than places while every barracks of the sample stands: only
    /// the fall of a barracks leaves a camp with too many people.
    /// </summary>
    private void CheckPopulation(int cap)
    {
        bool fell = Buildings.Any(predicate: building => building is { Job: null, Tier: > 0, Standing: false });
        Require(condition: People.Length <= cap && (fell || People.Length <= Places), code: "CAMP_POPULATION");
    }

    private void Check(JsonElement definitions)
    {
        Need(id: Id, valid: _times.Contains(item: Time, equalityComparer: StringComparer.Ordinal), detail: "time");
        Need(id: Id, valid: People.Any(predicate: person => person.Slot is not null
                && Same(left: person.Id, right: Player)), detail: "player");
        int[] slots = [.. People.Select(selector: person => person.Slot).OfType<int>()];
        Need(id: Id, valid: slots.Distinct().Count() == slots.Length, detail: "slot");
        foreach (CampJobPerson person in People)
        {
            CheckPerson(definitions: definitions, person: person);
        }

        foreach (CampJobBuilding building in Buildings)
        {
            CheckBuilding(building: building);
        }

        Need(id: Id, valid: Same(left: Row, right: Players) || Jobs.Any(predicate: job => Same(left: job.id,
                right: Row)), detail: "row " + Row);
        Need(id: Id, valid: Picked is null || People.Any(predicate: person => Same(left: person.Id, right: Picked)
                && Listed(person: person)), detail: "person " + Picked);
        Need(id: Id, valid: Answer is not { } answer || !Same(left: answer.row, right: Unemployed)
                && Jobs.Any(predicate: job => Same(left: job.id, right: answer.row))
                && (Same(left: answer.status, right: Pending) || FoundationCampProtocol.Statuses.Contains(
                        item: answer.status, equalityComparer: StringComparer.Ordinal)), detail: "answer");
    }

    /// <summary>Tells whether the list of the selected row shows the person.</summary>
    private bool Listed(CampJobPerson person)
    {
        return Same(left: Row, right: Players) ? person.Slot is not null
                : person.Slot is null && Same(left: person.Role, right: Row);
    }

    /// <summary>
    /// Checks one person: the ID that the host makes from the number, a record that this time of day allows, and a
    /// target that the camp has. The host keeps no record for a survivor that a player controls.
    /// </summary>
    private void CheckPerson(JsonElement definitions, CampJobPerson person)
    {
        string? target = person.Target;
        bool work = _work.Contains(item: person.Activity, equalityComparer: StringComparer.Ordinal);
        bool known = Same(left: person.Activity, right: "Gathering") ? target is not null
                && definitions.GetProperty(propertyName: "foods").EnumerateArray().Any(predicate: food =>
                        Is(value: food, id: target))
                : target is null || Same(left: target, right: FoundationCampInteraction.StashTarget.id)
                        || Same(left: target, right: MainId) || Buildings.Any(predicate: building =>
                                Same(left: building.Id, right: target) && (building.Tier > 0
                                        || building.Ordered && person.Activity is "Building"));
        bool timely = !(work && (Alarm || Same(left: Time, right: Night)))
                && (person.Activity is not "Sheltering" || !Alarm && Same(left: Time, right: Night))
                && (person.Activity is not "Mustering" || Alarm);
        Need(id: Id, valid: Same(left: person.Id, right: "survivor-" + person.Ordinal.ToString(format: "00",
                provider: CultureInfo.InvariantCulture)), detail: "name " + person.Id);
        Need(id: Id, valid: known, detail: "target " + person.Id);
        Need(id: Id, valid: timely, detail: "time " + person.Id);
        Need(id: Id, valid: person.Slot is null || person is { Activity: "Idle", Target: null },
                detail: "record " + person.Id);
    }

    /// <summary>
    /// Checks one building: no level above the main building, no holder of a job that was never open, no more holders
    /// than its limit while it stands, and a wait only when the host would say it: by day or in the evening, without
    /// an alarm, for a building that stands, and when every free holder is stopped.
    /// </summary>
    private void CheckBuilding(CampJobBuilding building)
    {
        Need(id: Id, valid: building.Tier <= MainTier && !(building.Ordered && building.Standing),
                detail: "tier " + building.Kind);
        if (building.Job is not { } job)
        {
            Need(id: Id, valid: building.Waiting is null, detail: "waiting " + building.Kind);
            return;
        }

        int holders = Holders(job: job);
        Need(id: Id, valid: building.Tier == 0 ? holders == 0 : !building.Standing || holders <= building.Size,
                detail: "holders " + job);
        if (building.Waiting is not { } waiting)
        {
            return;
        }

        CampJobPerson[] free = [.. People.Where(predicate: person => person.Slot is null
                && Same(left: person.Role, right: job))];
        Need(id: Id, valid: building.Standing && !Alarm && !Same(left: Time, right: Night) && free.Length > 0
                && free.All(predicate: person => Same(left: waiting, right: "Room") ? person.Target is { } at
                        && Same(left: at, right: building.Id) : Same(left: person.Activity, right: "Idle")),
                detail: "waiting " + building.Kind);
    }

    /// <summary>
    /// Adds the row of the moment of the press and checks that camp too: one person that is still here, that no player
    /// controls and that had another job.
    /// </summary>
    private CampJobSample With(JsonElement definitions, JsonElement before)
    {
        string id = Text(value: before, key: "id");
        CampJobPerson? now = People.FirstOrDefault(predicate: person => Same(left: person.Id, right: id));
        Need(id: Id, valid: now is { Slot: null } && Answer is { } answer && !Same(left: answer.status, right: Pending),
                detail: "before " + id);
        CampJobSample sample = this with
        {
            Before = ReadPerson(definitions: definitions, row: before),
        };
        Need(id: Id, valid: sample.Before.Slot is null && !Same(left: sample.Before.Role, right: now?.Role ?? ""),
                detail: "before " + id);
        sample.AtPress().Check(definitions: definitions);
        return sample;
    }
}
