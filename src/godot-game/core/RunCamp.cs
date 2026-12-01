using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace KingdomZombies.Core;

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

    internal static RunCamp Initial(RunDefinitions definitions, string sessionKey)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: sessionKey);
        return new RunCamp(events: [], nextEventSequence: 1);
    }

    internal static Bundle Advance(Bundle candidate, Interval interval)
    {
        long expired = interval.Now - EventRetentionMilliseconds;
        RunCamp camp = candidate.Camp;
        if (camp.Events.Any(predicate: item => item.At < expired))
        {
            camp = camp.WithEvents(events: [.. camp.Events.Where(predicate: item => item.At >= expired)]);
        }

        Bundle result = ReferenceEquals(objA: candidate.Camp, objB: camp) ? candidate : candidate.WithCamp(camp: camp);
        if (result.Camp.Events.Length > MaximumEvents)
        {
            RunCamp kept = result.Camp.WithEvents(events: [.. result.Camp.Events.Skip(
                    count: result.Camp.Events.Length - MaximumEvents)]);
            result = result.WithCamp(camp: kept);
        }

        return result;
    }

    internal static RunCamp Reconcile(RunCamp camp, RunPopulation population, RunInventory inventory, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return camp;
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
        };
    }

    internal static RunCamp Restore(Data data)
    {
        ImmutableArray<Event> events = [.. data.Events.Select(selector: row => new Event(sequence: row.Sequence,
                kind: row.Kind, at: row.At, subject: row.Subject))];
        return new RunCamp(events: events, nextEventSequence: data.NextEventSequence);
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

    internal FoundationHeldIntent? IntentFor(string survivorId)
    {
        ArgumentNullException.ThrowIfNull(argument: survivorId);
        _ = this;
        return null;
    }

    internal RunCamp WithEvent(EventKind kind, long at, string subject)
    {
        var item = new Event(sequence: NextEventSequence, kind: kind, at: at, subject: subject);
        return new RunCamp(events: Events.Add(item: item), nextEventSequence: checked(NextEventSequence + 1));
    }

    private RunCamp(ImmutableArray<Event> events, long nextEventSequence)
    {
        Events = events;
        NextEventSequence = nextEventSequence;
    }

    private RunCamp WithEvents(ImmutableArray<Event> events)
    {
        return new RunCamp(events: events, nextEventSequence: NextEventSequence);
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
    }

    internal sealed class EventData
    {
        public required long Sequence { get; init; }
        public required EventKind Kind { get; init; }
        public required long At { get; init; }
        public required string Subject { get; init; }
    }
}
