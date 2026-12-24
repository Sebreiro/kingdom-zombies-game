using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

/// <summary>Holds the immutable camp state that joins every run publication and advances once per step.</summary>
internal sealed class RunCamp
{
    internal const long EventRetentionMilliseconds = 10_000;
    internal const int MaximumEvents = 256;

    internal static ImmutableArray<string> ActionKinds { get; } =
    [
        "camp-recruit", "camp-role", "camp-sell", "camp-build", "camp-upgrade", "camp-repair", "camp-rebuild",
        "camp-clear",
        "camp-bell",
        "camp-craft",
        "camp-uncraft",
    ];

    internal ImmutableArray<CampEvent> Events { get; }
    internal long NextEventSequence { get; }
    internal CampClockState Clock { get; }
    internal CampTerritoryState Territory { get; }
    internal CampSitesState Sites { get; }
    internal CampPeopleState People { get; }
    internal CampResourcesState Resources { get; }
    internal CampGuardsState Guards { get; }
    internal CampWorksState Works { get; }

    internal static RunCamp Initial(RunDefinitions definitions, string sessionKey)
    {
        return new RunCamp(events: [], nextEventSequence: 1, clock: RunCampClock.Initial(definitions: definitions),
                territory: RunCampTerritory.Initial(), sites: RunCampSites.Initial(),
                people: RunCampPeople.Initial(definitions: definitions),
                resources: RunCampResources.Initial(sessionKey: sessionKey), guards: RunCampGuards.Initial(),
                works: RunCampWorks.Initial(sessionKey: sessionKey));
    }

    /// <summary>
    /// Prunes events older than the retention window, then runs the camp sections once in their fixed order. The
    /// works slot runs after the site orders and before the resources, the guards and the people. The event cap
    /// is kept by <see cref="WithEvent"/> at every commit point (steps, the policy phase and commands).
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        long expired = interval.Now - EventRetentionMilliseconds;
        RunCamp camp = candidate.Camp;
        if (camp.Events.Any(predicate: item => item.At < expired))
        {
            camp = camp.Copy(events: [.. camp.Events.Where(predicate: item => item.At >= expired)]);
        }

        CampBundle result = ReferenceEquals(objA: candidate.Camp, objB: camp)
                ? candidate : candidate.WithCamp(camp: camp);
        result = RunCampClock.Advance(candidate: result, interval: interval);
        result = RunCampTerritory.Advance(candidate: result, interval: interval);
        result = CampSiteOrders.Advance(candidate: result, interval: interval);
        result = RunCampWorks.Advance(candidate: result, interval: interval);
        result = RunCampResources.Advance(candidate: result, interval: interval);
        result = RunCampGuards.Advance(candidate: result, interval: interval);
        return RunCampPeople.Advance(candidate: result, interval: interval);
    }

    internal static RunCamp Reconcile(RunCamp camp, RunPopulation population, RunInventory inventory, RunWorld world)
    {
        return camp.Copy(
                clock: RunCampClock.Reconcile(state: camp.Clock, population: population, inventory: inventory,
                        world: world),
                territory: RunCampTerritory.Reconcile(state: camp.Territory, population: population,
                        inventory: inventory, world: world),
                sites: RunCampSites.Reconcile(state: camp.Sites, population: population, inventory: inventory,
                        world: world),
                people: RunCampPeople.Reconcile(state: camp.People, population: population, inventory: inventory,
                        world: world),
                resources: RunCampResources.Reconcile(state: camp.Resources, population: population,
                        inventory: inventory, world: world),
                guards: RunCampGuards.Reconcile(state: camp.Guards, population: population, inventory: inventory,
                        world: world),
                works: RunCampWorks.Reconcile(state: camp.Works, population: population, inventory: inventory,
                        world: world));
    }

    internal static CampData Capture(RunCamp camp)
    {
        return new CampData
        {
            Events = [.. camp.Events.OrderBy(keySelector: item => item.Sequence)
                    .Select(selector: item => new CampEventData
                    {
                        Sequence = item.Sequence, Kind = item.Kind, At = item.At, Subject = item.Subject,
                    })],
            NextEventSequence = camp.NextEventSequence,
            Clock = RunCampClock.Capture(state: camp.Clock),
            Territory = CampTerritoryRecords.Capture(state: camp.Territory),
            Sites = CampSiteRecords.Capture(state: camp.Sites),
            People = RunCampPeople.Capture(state: camp.People),
            Resources = RunCampResources.Capture(state: camp.Resources),
            Guards = RunCampGuards.Capture(state: camp.Guards),
            Works = RunCampWorks.Capture(state: camp.Works),
        };
    }

    internal static RunCamp Restore(CampData data)
    {
        ImmutableArray<CampEvent> events = [.. data.Events.Select(selector: row => new CampEvent(sequence: row.Sequence,
                kind: row.Kind, at: row.At, subject: row.Subject))];
        return new RunCamp(events: events, nextEventSequence: data.NextEventSequence,
                clock: RunCampClock.Restore(data: data.Clock),
                territory: CampTerritoryRecords.Restore(data: data.Territory),
                sites: CampSiteRecords.Restore(data: data.Sites), people: RunCampPeople.Restore(data: data.People),
                resources: RunCampResources.Restore(data: data.Resources),
                guards: RunCampGuards.Restore(data: data.Guards), works: RunCampWorks.Restore(data: data.Works));
    }

    internal static void Validate(RunPublication root)
    {
        RunCamp camp = root.Camp;
        Require(valid: camp.NextEventSequence >= 1 && camp.Events.Length <= MaximumEvents, problem: "EVENTS");
        long previous = 0;
        foreach (CampEvent item in camp.Events)
        {
            Require(valid: item.Sequence > previous && item.Sequence < camp.NextEventSequence
                    && item.At >= 0 && item.At <= root.ElapsedMilliseconds && Enum.IsDefined(value: item.Kind)
                    && ValidId(id: item.Subject), problem: "EVENT");
            previous = item.Sequence;
        }

        RunCampClock.Validate(root: root, state: camp.Clock);
        RunCampTerritory.Validate(root: root, state: camp.Territory);
        CampSiteValidation.Validate(root: root, state: camp.Sites);
        CampPeopleValidation.Validate(root: root, state: camp.People);
        RunCampResources.Validate(root: root, state: camp.Resources);
        RunCampGuards.Validate(root: root, state: camp.Guards);
        RunCampWorks.Validate(root: root, state: camp.Works);
    }

    internal static void Require(bool valid, string problem)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_CAMP_" + problem);
        }
    }

    internal static bool ValidId(string id)
    {
        return !string.IsNullOrWhiteSpace(value: id) && id.Length <= 128;
    }

    internal static bool ValidX(long x)
    {
        return x is >= -1_000_000_000 and <= 1_000_000_000;
    }

    internal FoundationHeldIntent? IntentFor(string survivorId)
    {
        return RunCampPeople.IntentFor(state: People, survivorId: survivorId);
    }

    /// <summary>
    /// Appends one committed event under the single event cap (AC-43, 07-29 1A-WR-01): beyond
    /// <see cref="MaximumEvents"/> the oldest events drop, so every commit point (a step's sections, the policy phase
    /// after them and every accepted camp command) leaves a journal that the restore rule <c>EVENTS</c> accepts.
    /// </summary>
    internal RunCamp WithEvent(CampEventKind kind, long at, string subject)
    {
        var item = new CampEvent(sequence: NextEventSequence, kind: kind, at: at, subject: subject);
        ImmutableArray<CampEvent> events = Events.Length < MaximumEvents ? Events.Add(item: item)
                : [.. Events.Skip(count: Events.Length - MaximumEvents + 1), item];
        return new RunCamp(events: events, nextEventSequence: checked(NextEventSequence + 1),
                clock: Clock, territory: Territory, sites: Sites, people: People, resources: Resources, guards: Guards,
                works: Works);
    }

    internal RunCamp WithClock(CampClockState clock)
    {
        return Copy(clock: clock);
    }

    internal RunCamp WithTerritory(CampTerritoryState territory)
    {
        return Copy(territory: territory);
    }

    internal RunCamp WithSites(CampSitesState sites)
    {
        return Copy(sites: sites);
    }

    internal RunCamp WithPeople(CampPeopleState people)
    {
        return Copy(people: people);
    }

    internal RunCamp WithResources(CampResourcesState resources)
    {
        return Copy(resources: resources);
    }

    internal RunCamp WithGuards(CampGuardsState guards)
    {
        return Copy(guards: guards);
    }

    internal RunCamp WithWorks(CampWorksState works)
    {
        return Copy(works: works);
    }

    private RunCamp(ImmutableArray<CampEvent> events, long nextEventSequence, CampClockState clock,
            CampTerritoryState territory, CampSitesState sites, CampPeopleState people,
            CampResourcesState resources, CampGuardsState guards, CampWorksState works)
    {
        Events = events;
        NextEventSequence = nextEventSequence;
        Clock = clock;
        Territory = territory;
        Sites = sites;
        People = people;
        Resources = resources;
        Guards = guards;
        Works = works;
    }

    /// <summary>
    /// Copies the camp with the given parts; a part that is not given stays. Without given events the same camp
    /// comes back when every part is the same instance.
    /// </summary>
    private RunCamp Copy(CampClockState? clock = null, CampTerritoryState? territory = null,
            CampSitesState? sites = null, CampPeopleState? people = null,
            CampResourcesState? resources = null, CampGuardsState? guards = null, CampWorksState? works = null,
            ImmutableArray<CampEvent>? events = null)
    {
        clock ??= Clock;
        territory ??= Territory;
        sites ??= Sites;
        people ??= People;
        resources ??= Resources;
        guards ??= Guards;
        works ??= Works;
        bool same = events is null
                && ReferenceEquals(objA: clock, objB: Clock) && ReferenceEquals(objA: territory, objB: Territory)
                && ReferenceEquals(objA: sites, objB: Sites) && ReferenceEquals(objA: people, objB: People)
                && ReferenceEquals(objA: resources, objB: Resources) && ReferenceEquals(objA: guards, objB: Guards)
                && ReferenceEquals(objA: works, objB: Works);
        return same ? this : new RunCamp(events: events ?? Events, nextEventSequence: NextEventSequence,
                clock: clock, territory: territory, sites: sites, people: people, resources: resources,
                guards: guards, works: works);
    }
}
