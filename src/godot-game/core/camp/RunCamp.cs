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
using KingdomZombies.Core.Combat;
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
    ];

    internal ImmutableArray<Event> Events { get; }
    internal long NextEventSequence { get; }
    internal RunCampClock.State Clock { get; }
    internal RunCampTerritory.State Territory { get; }
    internal RunCampSites.State Sites { get; }
    internal RunCampPeople.State People { get; }
    internal RunCampResources.State Resources { get; }
    internal RunCampGuards.State Guards { get; }

    internal static RunCamp Initial(RunDefinitions definitions, string sessionKey)
    {
        return new RunCamp(events: [], nextEventSequence: 1, clock: RunCampClock.Initial(definitions: definitions),
                territory: RunCampTerritory.Initial(), sites: RunCampSites.Initial(),
                people: RunCampPeople.Initial(definitions: definitions),
                resources: RunCampResources.Initial(sessionKey: sessionKey), guards: RunCampGuards.Initial());
    }

    /// <summary>
    /// Prunes events older than the retention window, then runs the camp sections once in their fixed order. The
    /// event cap is kept by <see cref="WithEvent"/> at every commit point (steps, the policy phase and commands).
    /// </summary>
    internal static Bundle Advance(Bundle candidate, Interval interval)
    {
        long expired = interval.Now - EventRetentionMilliseconds;
        RunCamp camp = candidate.Camp;
        if (camp.Events.Any(predicate: item => item.At < expired))
        {
            camp = camp.WithEvents(events: [.. camp.Events.Where(predicate: item => item.At >= expired)]);
        }

        Bundle result = ReferenceEquals(objA: candidate.Camp, objB: camp) ? candidate : candidate.WithCamp(camp: camp);
        result = RunCampClock.Advance(candidate: result, interval: interval);
        result = RunCampTerritory.Advance(candidate: result, interval: interval);
        result = RunCampSites.Advance(candidate: result, interval: interval);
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
                        world: world));
    }

    internal static Data Capture(RunCamp camp)
    {
        return new Data
        {
            Events = [.. camp.Events.OrderBy(keySelector: item => item.Sequence).Select(selector: item => new EventData
            {
                Sequence = item.Sequence, Kind = item.Kind, At = item.At, Subject = item.Subject,
            })],
            NextEventSequence = camp.NextEventSequence,
            Clock = RunCampClock.Capture(state: camp.Clock),
            Territory = RunCampTerritory.Capture(state: camp.Territory),
            Sites = RunCampSites.Capture(state: camp.Sites),
            People = RunCampPeople.Capture(state: camp.People),
            Resources = RunCampResources.Capture(state: camp.Resources),
            Guards = RunCampGuards.Capture(state: camp.Guards),
        };
    }

    internal static RunCamp Restore(Data data)
    {
        ImmutableArray<Event> events = [.. data.Events.Select(selector: row => new Event(sequence: row.Sequence,
                kind: row.Kind, at: row.At, subject: row.Subject))];
        return new RunCamp(events: events, nextEventSequence: data.NextEventSequence,
                clock: RunCampClock.Restore(data: data.Clock),
                territory: RunCampTerritory.Restore(data: data.Territory),
                sites: RunCampSites.Restore(data: data.Sites), people: RunCampPeople.Restore(data: data.People),
                resources: RunCampResources.Restore(data: data.Resources),
                guards: RunCampGuards.Restore(data: data.Guards));
    }

    internal static void Validate(FoundationSession.RunPublication root)
    {
        RunCamp camp = root.Camp;
        Require(valid: camp.NextEventSequence >= 1 && camp.Events.Length <= MaximumEvents, problem: "EVENTS");
        long previous = 0;
        foreach (Event item in camp.Events)
        {
            Require(valid: item.Sequence > previous && item.Sequence < camp.NextEventSequence
                    && item.At >= 0 && item.At <= root.ElapsedMilliseconds && Enum.IsDefined(value: item.Kind)
                    && ValidId(id: item.Subject), problem: "EVENT");
            previous = item.Sequence;
        }

        RunCampClock.Validate(root: root, state: camp.Clock);
        RunCampTerritory.Validate(root: root, state: camp.Territory);
        RunCampSites.Validate(root: root, state: camp.Sites);
        RunCampPeople.Validate(root: root, state: camp.People);
        RunCampResources.Validate(root: root, state: camp.Resources);
        RunCampGuards.Validate(root: root, state: camp.Guards);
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
    internal RunCamp WithEvent(EventKind kind, long at, string subject)
    {
        var item = new Event(sequence: NextEventSequence, kind: kind, at: at, subject: subject);
        ImmutableArray<Event> events = Events.Length < MaximumEvents ? Events.Add(item: item)
                : [.. Events.Skip(count: Events.Length - MaximumEvents + 1), item];
        return new RunCamp(events: events, nextEventSequence: checked(NextEventSequence + 1),
                clock: Clock, territory: Territory, sites: Sites, people: People, resources: Resources, guards: Guards);
    }

    internal RunCamp WithClock(RunCampClock.State clock)
    {
        return Copy(clock: clock);
    }

    internal RunCamp WithTerritory(RunCampTerritory.State territory)
    {
        return Copy(territory: territory);
    }

    internal RunCamp WithSites(RunCampSites.State sites)
    {
        return Copy(sites: sites);
    }

    internal RunCamp WithPeople(RunCampPeople.State people)
    {
        return Copy(people: people);
    }

    internal RunCamp WithResources(RunCampResources.State resources)
    {
        return Copy(resources: resources);
    }

    internal RunCamp WithGuards(RunCampGuards.State guards)
    {
        return Copy(guards: guards);
    }

    private RunCamp(ImmutableArray<Event> events, long nextEventSequence, RunCampClock.State clock,
            RunCampTerritory.State territory, RunCampSites.State sites, RunCampPeople.State people,
            RunCampResources.State resources, RunCampGuards.State guards)
    {
        Events = events;
        NextEventSequence = nextEventSequence;
        Clock = clock;
        Territory = territory;
        Sites = sites;
        People = people;
        Resources = resources;
        Guards = guards;
    }

    private RunCamp WithEvents(ImmutableArray<Event> events)
    {
        return new RunCamp(events: events, nextEventSequence: NextEventSequence, clock: Clock, territory: Territory,
                sites: Sites, people: People, resources: Resources, guards: Guards);
    }

    private RunCamp Copy(RunCampClock.State? clock = null, RunCampTerritory.State? territory = null,
            RunCampSites.State? sites = null, RunCampPeople.State? people = null,
            RunCampResources.State? resources = null, RunCampGuards.State? guards = null)
    {
        clock ??= Clock;
        territory ??= Territory;
        sites ??= Sites;
        people ??= People;
        resources ??= Resources;
        guards ??= Guards;
        bool same = ReferenceEquals(objA: clock, objB: Clock) && ReferenceEquals(objA: territory, objB: Territory)
                && ReferenceEquals(objA: sites, objB: Sites) && ReferenceEquals(objA: people, objB: People)
                && ReferenceEquals(objA: resources, objB: Resources) && ReferenceEquals(objA: guards, objB: Guards);
        return same ? this : new RunCamp(events: Events, nextEventSequence: NextEventSequence, clock: clock,
                territory: territory, sites: sites, people: people, resources: resources, guards: guards);
    }


    internal enum EventKind
    {
        Dawn, Nightfall, Payment, SaleProceeds, Recruited, JobAssigned, OrderAccepted, OrderCompleted, OrderEnded,
        InterruptedDanger, InterruptedNightfall,
    }

    internal enum Status
    {
        Accepted, AccessLost, StaleRequest, InvalidAction, Unavailable, Rejected, OutOfReach, SurvivorGone,
        InsufficientMoney, FiresideFull, PopulationLimit, NotAtMainBuilding, Controlled, StaleQuote, InvalidQuantity,
        TierRequired, TreesBlock, PortalBlocks, OrderInProgress, FullHealth, HighestTier, Destroyed, NotEligible,
    }

    internal sealed record Event
    {
        internal Event(long sequence, EventKind kind, long at, string subject)
        {
            Sequence = sequence;
            Kind = kind;
            At = at;
            Subject = subject;
        }

        internal long Sequence { get; }
        internal EventKind Kind { get; }
        internal long At { get; }
        internal string Subject { get; }
    }

    internal sealed record Candidate
    {
        internal Candidate(RunCamp camp, RunPopulation? population = null, RunInventory? inventory = null,
                RunWorld? world = null)
        {
            Camp = camp;
            Population = population;
            Inventory = inventory;
            World = world;
        }

        internal RunCamp Camp { get; }
        internal RunPopulation? Population { get; }
        internal RunInventory? Inventory { get; }
        internal RunWorld? World { get; }
    }

    internal sealed record Prepared
    {
        internal Prepared(Status status, Candidate? candidate)
        {
            Status = status;
            Candidate = candidate;
        }

        internal Status Status { get; }
        internal Candidate? Candidate { get; }
    }

    internal sealed record Interval
    {
        internal Interval(long previous, long now, RunDefinitions definitions)
        {
            Previous = previous;
            Now = now;
            Definitions = definitions;
        }

        internal long Previous { get; }
        internal long Now { get; }
        internal RunDefinitions Definitions { get; }
    }

    internal sealed record Bundle
    {
        internal Bundle(RunCamp camp, RunPopulation population, RunInventory inventory, RunWorld world,
                RunCombat.State combat)
        {
            Camp = camp;
            Population = population;
            Inventory = inventory;
            World = world;
            Combat = combat;
        }

        internal RunCamp Camp { get; }
        internal RunPopulation Population { get; }
        internal RunInventory Inventory { get; }
        internal RunWorld World { get; }
        internal RunCombat.State Combat { get; }

        internal Bundle WithCamp(RunCamp camp)
        {
            return new Bundle(camp: camp, population: Population, inventory: Inventory, world: World, combat: Combat);
        }

        internal Bundle WithInventory(RunInventory inventory)
        {
            return new Bundle(camp: Camp, population: Population, inventory: inventory, world: World, combat: Combat);
        }
    }

    internal sealed class Data
    {
        public required EventData[] Events { get; init; }
        public required long NextEventSequence { get; init; }
        public required RunCampClock.Data Clock { get; init; }
        public required RunCampTerritory.Data Territory { get; init; }
        public required RunCampSites.Data Sites { get; init; }
        public required RunCampPeople.Data People { get; init; }
        public required RunCampResources.Data Resources { get; init; }
        public required RunCampGuards.Data Guards { get; init; }
    }

    internal sealed class EventData
    {
        public required long Sequence { get; init; }
        public required EventKind Kind { get; init; }
        public required long At { get; init; }
        public required string Subject { get; init; }
    }
}
