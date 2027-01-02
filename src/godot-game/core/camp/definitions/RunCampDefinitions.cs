using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Holds the validated camp configuration of one run: the DT-01 camp fields and the DT-02 day cycle. Positions and
/// distances are subunits, durations and work quantities are milliseconds, and every value has one read point.
/// </summary>
internal sealed class RunCampDefinitions
{
    /// <summary>The longest day and the longest night. Every other duration ends at 600 s.</summary>
    internal const int MaximumPhaseSeconds = 1800;

    internal RunCampDefinitions(OpeningSettings opening, TimeSettings time, JobSettings jobs, FoodSettings food,
            WildlifeSettings wildlife, SiteMap sites, StructureSettings structures, GuardSettings guards,
            BuildingSettings buildings)
    {
        Opening = opening;
        Time = time;
        Jobs = jobs;
        Food = food;
        Wildlife = wildlife;
        Sites = sites;
        Structures = structures;
        Guards = guards;
        Buildings = buildings;
    }

    internal static ImmutableArray<string> KnownDawnEvents { get; } =
    [
        "advance-day", "update-stage", "refill-plants", "introduce-wildlife", "retreat-eligible-zombies", "autosave",
    ];
    internal OpeningSettings Opening { get; }
    internal TimeSettings Time { get; }
    internal JobSettings Jobs { get; }
    internal FoodSettings Food { get; }
    internal WildlifeSettings Wildlife { get; }
    internal SiteMap Sites { get; }
    internal StructureSettings Structures { get; }
    internal GuardSettings Guards { get; }
    internal BuildingSettings Buildings { get; }

    internal static OpeningSettings ReadOpening(JsonElement root, int survivorCount)
    {
        CampaignRules.Retired(parent: root, field: "activeZombieCap", reason: "living zombies have no limit");
        int day = Integer(parent: root, field: "initialDay", minimum: 1, maximum: 1);
        RequireText(parent: root, field: "initialPhase", expected: "dawn");
        int tier = Integer(parent: root, field: "initialMainTier", minimum: 1, maximum: 3);
        RequireText(parent: root, field: "initialSiteState", expected: "unbuilt");
        NotBelow(value: Field(parent: root, field: "recruitedSurvivorCap"), field: "recruitedSurvivorCap",
                limit: survivorCount, cause: FaultCause.Relation(other: Field(parent: root,
                        field: "startingSurvivors")));
        return new OpeningSettings(initialDay: day, initialPhase: Text(parent: root, field: "initialPhase"),
                initialMainTier: tier, initialSiteState: Text(parent: root, field: "initialSiteState"),
                populationCap: Integer(parent: root, field: "recruitedSurvivorCap", minimum: survivorCount,
                        maximum: 10000),
                livingWildlifeCap: Integer(parent: root, field: "livingWildlifeCap", minimum: 0, maximum: 10000));
    }

    internal static TimeSettings ReadTime(JsonElement root)
    {
        decimal daylight = Number(parent: root, field: "daylightSeconds", minimum: 0.001m,
                maximum: MaximumPhaseSeconds) * 1000;
        decimal night = Number(parent: root, field: "nightSeconds", minimum: 0.001m,
                maximum: MaximumPhaseSeconds) * 1000;
        decimal eveningLead = Milliseconds(root: root, name: "eveningLeadSeconds", minimum: 0.001m);
        Require(condition: eveningLead < daylight, field: "eveningLeadSeconds",
                place: Field(parent: root, field: "eveningLeadSeconds"),
                cause: FaultCause.Relation(other: Field(parent: root, field: "daylightSeconds")));
        ImmutableArray<string> events = ReadOutfit(parent: root, field: "dawnEvents");
        JsonElement list = Field(parent: root, field: "dawnEvents");
        Names(list: list, field: "dawnEvents", known: name => KnownDawnEvents.Contains(value: name,
                comparer: StringComparer.Ordinal));
        Require(condition: events.Length > 0 && StringComparer.Ordinal.Equals(x: events[0], y: KnownDawnEvents[0])
                && events.Order(comparer: StringComparer.Ordinal).SequenceEqual(
                        second: KnownDawnEvents.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal), field: "dawnEvents", place: list,
                cause: FaultCause.Entries);
        RequireFlag(parent: root, field: "activeGamePauses", expected: false);
        RequireText(parent: root, field: "dailyEventPolicy", expected: "once-per-dawn-no-replay-on-load-or-join");
        RequireText(parent: root, field: "transitionTiming", expected: "at-phase-boundary");
        RequireFlag(parent: root, field: "visualTransitionChangesDuration", expected: false);
        RequireText(parent: root, field: "stageBoundary", expected: "dawn");
        return new TimeSettings(daylightMilliseconds: daylight, nightMilliseconds: night,
                eveningLeadMilliseconds: eveningLead, dawnEvents: events);
    }
}
