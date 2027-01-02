using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;
using static KingdomZombies.Core.Campaign.Definitions.CampaignRules;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads the DT-14 stage table and the DT-02 wave schedule. The stage rows follow each other without a gap, only the
/// last one is open, and a table may hold more stages than the packaged one.
/// </summary>
internal static class ProgressionReader
{
    internal const int MaximumStages = 100;

    /// <summary>The most zombies that one wave of a table and of a restored run can have.</summary>
    internal const int MaximumWaveCount = 1000;

    /// <summary>The archetypes in the order of every weight list.</summary>
    internal static ImmutableArray<string> ArchetypeIds { get; } =
            ["shambler", "runner", "brute", "armored", "spitter", "archer", "bloater"];

    internal static (int originDay, int intervalDays, int firstNight, int waves) ReadSchedule(JsonElement root)
    {
        Retired(parent: root, field: "regularWavesPerLivingPortalPerNight",
                reason: "only the nearest surviving portal of each side sends regular waves");
        int graceDays = Whole(parent: root, field: "openingWaveFreeDays", minimum: 0, maximum: 1000);
        int firstNight = Whole(parent: root, field: "firstScheduledNight", minimum: 1, maximum: 1001);
        if (firstNight != graceDays + 1)
        {
            throw Refuse(parent: root, field: "firstScheduledNight",
                    reason: "must be the night after the openingWaveFreeDays",
                    cause: FaultCause.Relation(other: root.GetProperty(propertyName: "openingWaveFreeDays")));
        }

        _ = Whole(parent: root, field: "stageOriginIndex", minimum: 0, maximum: 0);
        Flags(parent: root, expected: false, fields: ["graceSuppressesProvocation", "graceSuppressesRetaliation"]);
        return (originDay: Whole(parent: root, field: "stageOriginDay", minimum: 1, maximum: 1),
                intervalDays: Whole(parent: root, field: "escalationIntervalDays", minimum: 1, maximum: 1000),
                firstNight, waves: Whole(parent: root, field: "regularWavesPerSelectedPortalPerNight", minimum: 1,
                        maximum: 1));
    }

    internal static ProgressionSettings ReadProgression(JsonElement root,
            (int originDay, int intervalDays, int firstNight, int waves) schedule,
            ImmutableDictionary<string, QualitySettings> qualities)
    {
        Same(parent: root, field: "originDay", other: schedule.originDay,
                authority: "content/config/time.json stageOriginDay");
        Same(parent: root, field: "intervalDays", other: schedule.intervalDays,
                authority: "content/config/time.json escalationIntervalDays");
        Words(parent: root, rules: [("stageRule", "floor((day-originDay)/intervalDays)-clamp-to-last-row")]);
        Flags(parent: root, expected: true, fields: ["extendStages"]);
        Flags(parent: root, expected: false, fields: ["mutateLivingStats", "playerCountScaling"]);
        FixedList(parent: root, field: "affects", expected: ["future-counts", "future-quality",
            "future-variant-mix"]);
        FixedList(parent: root, field: "variantOrder", expected: ArchetypeIds);
        ImmutableArray<StageSettings> stages = ReadStages(root: root, originDay: schedule.originDay,
                intervalDays: schedule.intervalDays, qualities: qualities);
        decimal release = Section(parent: root, field: "regular", read: ReadRegular);
        _ = Section(parent: root, field: "retreat", read: CheckRetreat);
        _ = Section(parent: root, field: "queues", read: CheckQueues);
        return new ProgressionSettings(originDay: schedule.originDay, intervalDays: schedule.intervalDays,
                firstScheduledNight: schedule.firstNight, wavesPerSource: schedule.waves, regularRelease: release,
                stages: stages);
    }

    /// <summary>
    /// Accepts only the nearest surviving portal of each side as the source of a wave. An old word gives the one to use
    /// as the cause, because the text for a retired field tells a host to remove the field.
    /// </summary>
    internal static void CheckSource(JsonElement parent, string field)
    {
        var word = FaultCause.Fixed(expected: Source);
        if (Word(parent: parent, field: field, cause: word) is "each-surviving-portal" or "every-surviving-portal")
        {
            throw Refuse(parent: parent, field: field, reason: "the rule is retired: only the nearest surviving "
                    + "portal of each side sends a wave, use \"" + Source + "\"", cause: word);
        }

        Words(parent: parent, rules: [(field, Source)]);
    }

    /// <summary>Reads the number of zombies in one wave. A number that is too high is told why.</summary>
    internal static int ReadCount(JsonElement parent, string field)
    {
        return parent.ValueKind is JsonValueKind.Object
                && parent.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(value: out int count)
                && count > MaximumWaveCount
                ? throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                        formattable: $"must be at most {MaximumWaveCount}, ")
                        + "the largest wave that a saved run can hold",
                        cause: FaultCause.Whole(minimum: 1, maximum: MaximumWaveCount))
                : Whole(parent: parent, field: field, minimum: 1, maximum: MaximumWaveCount);
    }

    private const string Source = "nearest-surviving-portal-of-each-side";
    private const string NoLivingLimit = "living zombies have no limit";

    private static ImmutableArray<StageSettings> ReadStages(JsonElement root, int originDay, int intervalDays,
            ImmutableDictionary<string, QualitySettings> qualities)
    {
        ImmutableArray<JsonElement> rows = Rows(parent: root, field: "stages");
        if (rows.Length > MaximumStages)
        {
            throw Refuse(parent: root, field: "stages", reason: FormattableString.Invariant(
                    formattable: $"must hold 1 to {MaximumStages} rows"), cause: FaultCause.Entries);
        }

        return [.. rows.Select(selector: (row, index) => Within(prefix: "stages." + index.ToString(
                provider: CultureInfo.InvariantCulture), read: () => ReadStage(row: row, index: index,
                        firstDay: originDay + index * intervalDays, intervalDays: intervalDays,
                        last: index == rows.Length - 1, qualities: qualities)))];
    }

    private static StageSettings ReadStage(JsonElement row, int index, int firstDay, int intervalDays, bool last,
            ImmutableDictionary<string, QualitySettings> qualities)
    {
        if (Whole(parent: row, field: "stageId", minimum: 0, maximum: MaximumStages) != index)
        {
            throw Refuse(parent: row, field: "stageId", reason: FormattableString.Invariant(
                    formattable: $"must be {index}: the stages run from 0 in order, without a gap or a repeat"),
                    cause: FaultCause.Fixed(expected: index.ToString(provider: CultureInfo.InvariantCulture)));
        }

        string quality = Word(parent: row, field: "qualityRef");
        if (!qualities.ContainsKey(key: quality))
        {
            throw Refuse(parent: row, field: "qualityRef",
                    reason: "must be a quality of content/config/zombie-loot.json", cause: FaultCause.Unknown);
        }

        CheckDays(row: row, firstDay: firstDay, lastDay: firstDay + intervalDays - 1, last: last);
        return new StageSettings(index: index,
                regular: ReadCount(parent: row, field: "regularPerPortal"),
                retaliation: ReadCount(parent: row, field: "retaliationPerPortal"),
                quality: quality,
                weights: WeightTable.Read(parent: row, field: "variantWeights", count: ArchetypeIds.Length));
    }

    private static void CheckDays(JsonElement row, int firstDay, int lastDay, bool last)
    {
        ImmutableArray<JsonElement> days = Rows(parent: row, field: "days");
        string start = FormattableString.Invariant(formattable: $"must start on day {firstDay} and name the last day");
        if (days.Length != 2)
        {
            throw Refuse(parent: row, field: "days", reason: start, cause: FaultCause.Entries);
        }

        if (days[0].ValueKind is not JsonValueKind.Number || !days[0].TryGetInt32(value: out int first)
                || first != firstDay)
        {
            throw Refuse(parent: row, field: "days", reason: start, place: days[0],
                    cause: FaultCause.Fixed(expected: firstDay.ToString(provider: CultureInfo.InvariantCulture)));
        }

        bool open = Text(value: days[1]) is "onward";
        if (last && !open)
        {
            throw Refuse(parent: row, field: "days", reason: "must end with \"onward\": the last stage stays open",
                    place: days[1], cause: FaultCause.Fixed(expected: "onward"));
        }

        if (!last && (days[1].ValueKind is not JsonValueKind.Number || !days[1].TryGetInt32(value: out int end)
                || end != lastDay))
        {
            throw Refuse(parent: row, field: "days", reason: FormattableString.Invariant(
                    formattable: $"must end on day {lastDay}: only the last stage stays open"), place: days[1],
                    cause: FaultCause.Fixed(expected: lastDay.ToString(provider: CultureInfo.InvariantCulture)));
        }
    }

    private static decimal ReadRegular(JsonElement regular)
    {
        CheckSource(parent: regular, field: "source");
        Words(parent: regular, rules: [("frequency", "once-per-eligible-night"), ("start", "nightfall"),
            ("composition", "randomized-stage-weights"), ("inventory", "actual-per-generated-zombie"),
            ("openingGraceRef", "content/config/time.json")]);
        return Time(parent: regular, field: "releaseSeconds");
    }

    private static bool CheckRetreat(JsonElement retreat)
    {
        Words(parent: retreat, rules: [("start", "dawn"),
            ("arrival", "leave-map-with-belongings-no-corpse-or-loot"),
            ("allPortalsDestroyed", "stop-retreat-living-enemies-remain-dangerous"),
            ("futureWaves", "new-zombies-not-returning-survivors"),
            ("daytimeSpawns", "retreat-at-next-applicable-dawn-unless-all-portals-destroyed")]);
        FixedList(parent: retreat, field: "destinationPriority",
                expected: ["nearest-surviving-same-side", "nearest-surviving-any-side"]);
        Flags(parent: retreat, expected: true, fields: ["selfDefense", "attackBlockingDefense"]);
        Flags(parent: retreat, expected: false, fields: ["teleport", "clearCorpses"]);
        return true;
    }

    private static bool CheckQueues(JsonElement queues)
    {
        Retired(parent: queues, field: "activeLivingCap", reason: NoLivingLimit);
        Retired(parent: queues, field: "includes", reason: NoLivingLimit);
        Retired(parent: queues, field: "full", reason: NoLivingLimit);
        Flags(parent: queues, expected: false, fields: ["corpseCap"]);
        FixedList(parent: queues, field: "priority", expected: ["defense", "retaliation", "regular"]);
        _ = Whole(parent: queues, field: "concurrentPerPortal", minimum: 1, maximum: 1);
        Words(parent: queues, rules: [("regularExpires", "dawn"),
            ("defenseRetaliationExpires", "source-destruction"),
            ("destroyedSource", "cancel-unspawned-keep-living"),
            ("dawn", "cancel-regular-unspawned-keep-living-and-order-retreat"),
            ("load", "no-repeat-wave-no-reroll")]);
        if (List(parent: queues, field: "saved").Contains(value: "warnings", comparer: StringComparer.Ordinal))
        {
            throw Refuse(parent: queues, field: "saved",
                    reason: "the entry \"warnings\" is retired: no wave announces itself",
                    place: Rows(parent: queues, field: "saved").First(predicate: entry => Text(value: entry)
                            is "warnings"), cause: FaultCause.Retired);
        }

        FixedList(parent: queues, field: "saved", expected: ["spawning", "queues", "ready-times",
            "event-identities", "created-inventories", "random-progression"]);
        return true;
    }
}
