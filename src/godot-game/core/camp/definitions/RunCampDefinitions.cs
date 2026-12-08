using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Core.Content.RunDefinitions;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Holds the validated camp configuration of one run: the DT-01 camp fields and the DT-02 day cycle. Positions and
/// distances are subunits, durations and work quantities are milliseconds, and every value has one read point.
/// </summary>
internal sealed partial class RunCampDefinitions
{
    internal RunCampDefinitions(OpeningSettings opening, TimeSettings time, JobSettings jobs, FoodSettings food,
            WildlifeSettings wildlife, SiteMap sites, StructureSettings structures, GuardSettings guards)
    {
        Opening = opening;
        Time = time;
        Jobs = jobs;
        Food = food;
        Wildlife = wildlife;
        Sites = sites;
        Structures = structures;
        Guards = guards;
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

    internal static OpeningSettings ReadOpening(JsonElement root, int survivorCount)
    {
        int day = Integer(parent: root, field: "initialDay", minimum: 1, maximum: 1);
        RequireText(parent: root, field: "initialPhase", expected: "dawn");
        int tier = Integer(parent: root, field: "initialMainTier", minimum: 1, maximum: 3);
        RequireText(parent: root, field: "initialSiteState", expected: "unbuilt");
        return new OpeningSettings(initialDay: day, initialPhase: Text(parent: root, field: "initialPhase"),
                initialMainTier: tier, initialSiteState: Text(parent: root, field: "initialSiteState"),
                populationCap: Integer(parent: root, field: "recruitedSurvivorCap", minimum: survivorCount,
                        maximum: 10000),
                livingWildlifeCap: Integer(parent: root, field: "livingWildlifeCap", minimum: 0, maximum: 10000));
    }

    internal static TimeSettings ReadTime(JsonElement root)
    {
        decimal daylight = Milliseconds(root: root, name: "daylightSeconds", minimum: 0.001m);
        decimal night = Milliseconds(root: root, name: "nightSeconds", minimum: 0.001m);
        ImmutableArray<string> events = ReadOutfit(parent: root, field: "dawnEvents");
        Require(condition: events.Length > 0 && StringComparer.Ordinal.Equals(x: events[0], y: KnownDawnEvents[0])
                && events.Order(comparer: StringComparer.Ordinal).SequenceEqual(
                        second: KnownDawnEvents.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal), field: "dawnEvents");
        RequireFlag(parent: root, field: "activeGamePauses", expected: false);
        RequireText(parent: root, field: "dailyEventPolicy", expected: "once-per-dawn-no-replay-on-load-or-join");
        RequireText(parent: root, field: "transitionTiming", expected: "at-phase-boundary");
        RequireFlag(parent: root, field: "visualTransitionChangesDuration", expected: false);
        RequireText(parent: root, field: "stageBoundary", expected: "dawn");
        return new TimeSettings(daylightMilliseconds: daylight, nightMilliseconds: night, dawnEvents: events);
    }

    private static void RequireText(JsonElement parent, string field, string expected)
    {
        Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: parent, field: field), y: expected),
                field: field);
    }

    private static void RequireFlag(JsonElement parent, string field, bool expected)
    {
        Require(condition: Flag(parent: parent, field: field) == expected, field: field);
    }

    private static void RequireSame(bool condition, string field, string authority)
    {
        Require(condition: condition, field: field + " != " + authority);
    }

    /// <summary>The DT-01 opening state and the run-wide population and wildlife caps.</summary>
    internal sealed record OpeningSettings
    {
        internal OpeningSettings(int initialDay, string initialPhase, int initialMainTier, string initialSiteState,
                int populationCap, int livingWildlifeCap)
        {
            InitialDay = initialDay;
            InitialPhase = initialPhase;
            InitialMainTier = initialMainTier;
            InitialSiteState = initialSiteState;
            PopulationCap = populationCap;
            LivingWildlifeCap = livingWildlifeCap;
        }

        internal int InitialDay { get; }
        internal string InitialPhase { get; }
        internal int InitialMainTier { get; }
        internal string InitialSiteState { get; }
        internal int PopulationCap { get; }
        internal int LivingWildlifeCap { get; }
    }

    /// <summary>The DT-02 day and night lengths and the dawn events in authored order.</summary>
    internal sealed record TimeSettings
    {
        internal TimeSettings(decimal daylightMilliseconds, decimal nightMilliseconds,
                ImmutableArray<string> dawnEvents)
        {
            DaylightMilliseconds = daylightMilliseconds;
            NightMilliseconds = nightMilliseconds;
            DawnEvents = dawnEvents;
        }

        internal decimal DaylightMilliseconds { get; }
        internal decimal NightMilliseconds { get; }
        internal ImmutableArray<string> DawnEvents { get; }
    }
}
