using System;
using System.Collections.Immutable;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign;

/// <summary>
/// Holds the immutable campaign state that joins every run publication: portals, waves, zombies, warrior sides, squad
/// orders, explored ground and the outcome. A run without an authored camp has an empty campaign. Every list stands
/// in ordinal ID order, the explored ground from left to right.
/// </summary>
internal sealed class RunCampaign
{
    /// <summary>Gets the campaign of a run without an authored camp. Its counters are 0.</summary>
    internal static RunCampaign Empty { get; } = new(numbers: new Numbers(), portals: [], waves: [], zombies: [],
            warriors: [], orders: [], explored: [], outcome: CampaignOutcome.Open);

    /// <summary>
    /// Gets the secret of the campaign, from which each zombie is drawn: 64 hexadecimal digits, or no text in an empty
    /// campaign. It is saved with the run. Nobody except the owner of the run may ever get it.
    /// </summary>
    internal string Secret => _numbers.Secret;
    internal string RuntimeContract => _numbers.RuntimeContract;
    internal long NextTrigger => _numbers.NextTrigger;
    internal long LastZombie => _numbers.LastZombie;
    internal long LastOrder => _numbers.LastOrder;
    internal int LastNightDay => _numbers.LastNightDay;
    internal int LastDawnDay => _numbers.LastDawnDay;
    internal long LastMark => _numbers.LastMark;
    internal ImmutableArray<CampaignPortal> Portals { get; }
    internal ImmutableArray<CampaignWave> Waves { get; }
    internal ImmutableArray<ZombieRecord> Zombies { get; }
    internal ImmutableArray<WarriorSide> Warriors { get; }
    internal ImmutableArray<AssaultOrder> Orders { get; }
    internal ImmutableArray<ExploredSpan> Explored { get; }
    internal CampaignOutcome Outcome { get; }

    /// <summary>Is true when the run has no campaign, so no campaign rule acts.</summary>
    internal bool IsEmpty => Portals.IsEmpty;

    /// <summary>Is true from the defeat on.</summary>
    internal bool Ended => Outcome.DefeatAt is not null;

    /// <summary>
    /// Starts the campaign of an authored camp with the six portals of the tables. A portal that the territory starts
    /// without is destroyed from the beginning and starts no wave. The campaign keeps a SHA-256 of the secret of
    /// the run. No drawn bit is lost, each secret gets the same form, and the save does not hold the original text.
    /// </summary>
    internal static RunCampaign Initial(RunDefinitions definitions, CampTerritoryState territory, string secret)
    {
        var numbers = new Numbers
        {
            Secret = Convert.ToHexString(inArray: SHA256.HashData(source: Encoding.UTF8.GetBytes(
                    s: "KingdomZombies.campaign|" + secret))),
            NextTrigger = 1,
            LastDawnDay = definitions.Camp.Opening.InitialDay,
        };
        return new RunCampaign(numbers: numbers,
                portals: [.. definitions.Campaign.Portals.Profiles.Values.OrderBy(keySelector: profile => profile.Id,
                        comparer: StringComparer.Ordinal).Select(selector: profile =>
                        {
                            bool destroyed = territory.Portals.Any(predicate: row => !row.Active
                                    && StringComparer.Ordinal.Equals(x: row.Id, y: profile.Id));
                            return new CampaignPortal
                            {
                                Id = profile.Id, Health = destroyed ? 0 : profile.Health,
                                DestroyedAt = destroyed ? 0 : null, LastDefenseAt = null, Defenses = 0,
                            };
                        })],
                waves: [], zombies: [], warriors: [], orders: [], explored: [], outcome: CampaignOutcome.Open);
    }

    /// <summary>
    /// Runs every rule once, in the fixed order, over the state of one moment. The step rules of the camp ran before;
    /// loot, players and people rows follow after it. An empty campaign runs no rule, and after a defeat nobody gets a
    /// new goal. At the end the portal hits are gone. Every instance stays the same when nothing changes.
    /// </summary>
    internal static CampaignFrame Settle(CampaignMoment moment)
    {
        var frame = new CampaignFrame(moment: moment);
        if (moment.Campaign.IsEmpty)
        {
            return DropHits(frame: frame);
        }

        frame = PortalDamage.Apply(frame: frame);
        frame = ZombieExit.Apply(frame: frame);
        frame = CampaignClock.Cross(frame: frame);
        frame = PortalDefenders.Provoke(frame: frame);
        frame = PortalRetaliation.Commit(frame: frame);
        frame = ReleaseQueue.Release(frame: frame, until: moment.Interval.Now, inclusive: true);
        frame = OutcomeRules.Judge(frame: frame);
        if (!frame.Campaign.Ended)
        {
            frame = SideAllocation.Settle(frame: frame);
            frame = AssaultProgress.Settle(frame: frame);
            frame = ExploredGround.Reveal(frame: frame);
            frame = ZombieTargets.Choose(frame: frame);
        }

        return DropHits(frame: frame);
    }

    internal static CampaignData Capture(RunCampaign campaign)
    {
        return new CampaignData
        {
            Secret = campaign.Secret,
            RuntimeContract = campaign.RuntimeContract,
            NextTrigger = campaign.NextTrigger,
            LastZombie = campaign.LastZombie,
            LastOrder = campaign.LastOrder,
            LastNightDay = campaign.LastNightDay,
            LastDawnDay = campaign.LastDawnDay,
            LastMark = campaign.LastMark,
            Portals = [.. campaign.Portals],
            Waves = [.. campaign.Waves],
            Zombies = [.. campaign.Zombies],
            Warriors = [.. campaign.Warriors],
            Orders = [.. campaign.Orders],
            Explored = [.. campaign.Explored],
            Outcome = campaign.Outcome,
        };
    }

    /// <summary>Keeps the order of every list, so <see cref="CampaignChecks"/> can refuse a wrong one.</summary>
    internal static RunCampaign Restore(CampaignData data)
    {
        var numbers = new Numbers
        {
            Secret = data.Secret,
            RuntimeContract = data.RuntimeContract,
            NextTrigger = data.NextTrigger,
            LastZombie = data.LastZombie,
            LastOrder = data.LastOrder,
            LastNightDay = data.LastNightDay,
            LastDawnDay = data.LastDawnDay,
            LastMark = data.LastMark,
        };
        return new RunCampaign(numbers: numbers, portals: [.. data.Portals], waves: [.. data.Waves],
                zombies: [.. data.Zombies], warriors: [.. data.Warriors], orders: [.. data.Orders],
                explored: [.. data.Explored], outcome: data.Outcome);
    }

    internal RunCampaign WithPortals(ImmutableArray<CampaignPortal> portals)
    {
        return Copy(portals: portals);
    }

    internal RunCampaign WithWaves(ImmutableArray<CampaignWave> waves)
    {
        return Copy(waves: waves);
    }

    internal RunCampaign WithZombies(ImmutableArray<ZombieRecord> zombies)
    {
        return Copy(zombies: zombies);
    }

    internal RunCampaign WithWarriors(ImmutableArray<WarriorSide> warriors)
    {
        return Copy(warriors: warriors);
    }

    internal RunCampaign WithOrders(ImmutableArray<AssaultOrder> orders)
    {
        return Copy(orders: orders);
    }

    internal RunCampaign WithExplored(ImmutableArray<ExploredSpan> explored)
    {
        return Copy(explored: explored);
    }

    internal RunCampaign WithOutcome(CampaignOutcome outcome)
    {
        return Copy(outcome: outcome);
    }

    /// <summary>Stores the last dusk and the last dawn that acted.</summary>
    internal RunCampaign WithBoundaries(int lastNightDay, int lastDawnDay)
    {
        return Copy(numbers: _numbers with { LastNightDay = lastNightDay, LastDawnDay = lastDawnDay });
    }

    /// <summary>Stores the next trigger number and the highest zombie and order numbers given out so far.</summary>
    internal RunCampaign WithIssued(long nextTrigger, long lastZombie, long lastOrder)
    {
        return Copy(numbers: _numbers with
        {
            NextTrigger = nextTrigger,
            LastZombie = lastZombie,
            LastOrder = lastOrder,
        });
    }

    /// <summary>Stores the number of the last mark at which the warriors were shared out again.</summary>
    internal RunCampaign WithMark(long lastMark)
    {
        return Copy(numbers: _numbers with { LastMark = lastMark });
    }

    private readonly Numbers _numbers;

    private RunCampaign(Numbers numbers, ImmutableArray<CampaignPortal> portals, ImmutableArray<CampaignWave> waves,
            ImmutableArray<ZombieRecord> zombies, ImmutableArray<WarriorSide> warriors,
            ImmutableArray<AssaultOrder> orders, ImmutableArray<ExploredSpan> explored, CampaignOutcome outcome)
    {
        _numbers = numbers;
        Portals = portals;
        Waves = waves;
        Zombies = zombies;
        Warriors = warriors;
        Orders = orders;
        Explored = explored;
        Outcome = outcome;
    }

    private static CampaignFrame DropHits(CampaignFrame frame)
    {
        CampBundle candidate = frame.Candidate;
        CombatState combat = candidate.Combat.WithoutPortalHits();
        return ReferenceEquals(objA: combat, objB: candidate.Combat) ? frame
                : frame.WithCandidate(candidate: new CampBundle(camp: candidate.Camp,
                        population: candidate.Population, inventory: candidate.Inventory, world: candidate.World,
                        combat: combat));
    }

    private RunCampaign Copy(Numbers? numbers = null, ImmutableArray<CampaignPortal>? portals = null,
            ImmutableArray<CampaignWave>? waves = null, ImmutableArray<ZombieRecord>? zombies = null,
            ImmutableArray<WarriorSide>? warriors = null, ImmutableArray<AssaultOrder>? orders = null,
            ImmutableArray<ExploredSpan>? explored = null, CampaignOutcome? outcome = null)
    {
        var next = new RunCampaign(numbers: numbers ?? _numbers, portals: portals ?? Portals, waves: waves ?? Waves,
                zombies: zombies ?? Zombies, warriors: warriors ?? Warriors, orders: orders ?? Orders,
                explored: explored ?? Explored, outcome: outcome ?? Outcome);
        bool same = next._numbers == _numbers && next.Portals == Portals && next.Waves == Waves
                && next.Zombies == Zombies && next.Warriors == Warriors && next.Orders == Orders
                && next.Explored == Explored && next.Outcome == Outcome;
        return same ? this : next;
    }

    /// <summary>The secret and the counters. They are compared by value.</summary>
    private sealed record Numbers
    {
        internal string Secret { get; init; } = string.Empty;
        internal string RuntimeContract { get; init; } = ReplayRandom.PinnedRuntimeContract;
        internal long NextTrigger { get; init; }
        internal long LastZombie { get; init; }
        internal long LastOrder { get; init; }
        internal int LastNightDay { get; init; }
        internal int LastDawnDay { get; init; }
        internal long LastMark { get; init; }
    }
}
