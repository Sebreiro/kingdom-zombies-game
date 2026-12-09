using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the fireside and population limits, their count categories and the derived header counts.</summary>
[Trait("Tier", "1")]
public sealed class Phase07PopulationTests
{
    /// <summary>A fresh camp reports seven fireside survivors of eight and eight people of one hundred.</summary>
    [Fact]
    public void Capacity_FreshSession_ReportsHeaderCounts()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        var expected = new CampPeopleLimits(fireside: 7, firesideLimit: 8, population: 8, populationCap: 100);
        RunCampPeople.Capacity(root: root).ShouldBe(expected: expected);
        JsonElement header = RunProjections.CampView(root: root, actor: Phase06MeleeTests.Survivor(session: session),
                generation: 1).header;
        foreach ((string name, int value) in new[]
        {
            ("Fireside", 7), ("FiresideLimit", 8), ("Population", 8), ("PopulationCap", 100),
        })
        {
            header.GetProperty(propertyName: name).GetInt32().ShouldBe(expected: value, customMessage: name);
        }
    }

    /// <summary>Completed main tiers give inclusive fireside limits of 8, 12 and 16; the total cap is 100.</summary>
    [Fact]
    public void Phase07_E054_FiresideAndPopulationLimitsAreInclusive()
    {
        foreach ((int tier, int limit) in new[] { (1, 8), (2, 12), (3, 16) })
        {
            FoundationSession session = Phase07RecruitTests.Start();
            Phase07RecruitTests.MainTier(session: session, tier: tier);
            Phase07RecruitTests.Grow(session: session, count: limit - 8, role: "unassigned");
            Counts(session: session).Fireside.ShouldBe(expected: limit - 1);
            _ = Phase07RecruitTests.Fund(session: session, amount: 24);
            Phase07RecruitTests.Recruit(session: session, sequence: 1)
                    .ShouldBe(expected: (CampActionStatus.Accepted, false), customMessage: tier.ToString(
                            provider: System.Globalization.CultureInfo.InvariantCulture));
            (Counts(session: session).Fireside, Counts(session: session).FiresideLimit)
                    .ShouldBe(expected: (limit, limit));
            Blocked(session: session, sequence: 2, status: CampActionStatus.FiresideFull, carried: 12);
        }

        FoundationSession full = Phase07RecruitTests.Start();
        Phase07RecruitTests.Grow(session: full, count: 91, role: "gatherer");
        Counts(session: full).Population.ShouldBe(expected: 99);
        _ = Phase07RecruitTests.Fund(session: full, amount: 24);
        Phase07RecruitTests.Recruit(session: full, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Counts(session: full).Population.ShouldBe(expected: 100);
        Blocked(session: full, sequence: 2, status: CampActionStatus.PopulationLimit, carried: 12);
    }

    /// <summary>Fireside and population counts include exactly their categories.</summary>
    [Fact]
    public void Phase07_E055_CountsIncludeOnlyTheirCategories()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        session.Step(elapsedMilliseconds: 1000);
        Phase07RecruitTests.Place(session: session, id: "survivor-05", position: RunPopulation.StartingPosition + 6000);
        Phase07RecruitTests.Assign(session: session, role: "hunter", ids: "survivor-04");
        Phase07RecruitTests.Edit(session: session, edit: Seed);
        Phase07RecruitTests.KillAlone(session: session, victim: "survivor-06");
        _ = Phase06DeathTests.Join(session: session);
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        (root.Camp.Resources.Animals.Length, root.Camp.Guards.Slots.Length).ShouldBe(expected: (1, 1));
        CampPeopleLimits counts = Counts(session: session);
        (counts.Fireside, counts.Population).ShouldBe(expected: (4, 7));
        RunCampPeople.Rows(root: root).Select(selector: row => row.SurvivorId).ShouldBe(expected:
                ["survivor-01", "survivor-02", "survivor-03", "survivor-04", "survivor-05", "survivor-07",
                    "survivor-08"]);
    }

    /// <summary>No Main structure, an empty fireside and a pending upgrade all use the completed tier.</summary>
    [Fact]
    public void Phase07_E056_EmptyFiresideAndMissingMainUseCompletedTier()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        Phase07RecruitTests.Root(session: session).Camp.Sites.Structures
                .Any(predicate: structure => structure.Kind == SiteKind.Main).ShouldBeFalse();
        Counts(session: session).FiresideLimit.ShouldBe(expected: 8);
        Phase07RecruitTests.Assign(session: session, role: "gatherer", ids:
                ["survivor-02", "survivor-03", "survivor-04", "survivor-05", "survivor-06", "survivor-07",
                    "survivor-08"]);
        Counts(session: session).Fireside.ShouldBe(expected: 0);
        _ = Phase07RecruitTests.Fund(session: session, amount: 12);
        Phase07RecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Counts(session: session).Fireside.ShouldBe(expected: 1);
        FoundationSession solo = Phase07RecruitTests.Small(count: 1);
        Counts(session: solo).Fireside.ShouldBe(expected: 0);
        _ = Phase07RecruitTests.Fund(session: solo, amount: 12);
        Phase07RecruitTests.Recruit(session: solo, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Phase06MeleeTests.Survivor(session: solo, id: "survivor-02").Role
                .ShouldBe(expected: solo.Definitions.InitialRole);
        FoundationSession pending = Phase07RecruitTests.Start();
        Phase07RecruitTests.MainTier(session: pending, tier: 1, upgradeTo: 2);
        CampStructure main = Phase07RecruitTests.Root(session: pending).Camp.Sites.Structures.Single();
        (main.CompletedTier, main.Order.ShouldNotBeNull().Kind).ShouldBe(expected: (1, SiteOrderKind.Upgrade));
        Counts(session: pending).FiresideLimit.ShouldBe(expected: 8);
        Phase07RecruitTests.Grow(session: pending, count: 1, role: "unassigned");
        _ = Phase07RecruitTests.Fund(session: pending, amount: 12);
        Blocked(session: pending, sequence: 1, status: CampActionStatus.FiresideFull, carried: 12);
    }

    /// <summary>Recruit reasons follow one fixed order, the eligibility row agrees, and commit order decides.</summary>
    [Fact]
    public void Phase07_E057_RecruitReasonsAndCommitsFollowOneOrder()
    {
        Reason(session: Blockers(away: true, population: 100, fireside: true), price: 11,
                status: CampActionStatus.OutOfReach);
        Reason(session: Blockers(away: false, population: 100, fireside: true), price: 11,
                status: CampActionStatus.StaleQuote);
        Reason(session: Blockers(away: false, population: 100, fireside: true), price: 12,
                status: CampActionStatus.PopulationLimit);
        Reason(session: Blockers(away: false, population: 99, fireside: true), price: 12,
                status: CampActionStatus.FiresideFull);
        Reason(session: Blockers(away: false, population: 98, fireside: false), price: 12,
                status: CampActionStatus.InsufficientMoney);
        FoundationSession first = Phase07RecruitTests.Start();
        Phase07RecruitTests.Grow(session: first, count: 1, role: "unassigned");
        _ = Phase07RecruitTests.Fund(session: first, amount: 20);
        Phase07RoleChangeTests.Role(session: first, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Phase07RecruitTests.Recruit(session: first, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
        FoundationSession second = Phase07RecruitTests.Start();
        Phase07RecruitTests.Grow(session: second, count: 1, role: "unassigned");
        _ = Phase07RecruitTests.Fund(session: second, amount: 20);
        Phase07RecruitTests.Recruit(session: second, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.FiresideFull, false));
        Phase07RoleChangeTests.Role(session: second, sequence: 2, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
    }

    /// <summary>Lower caps block admissions and keep every existing survivor; overflow is reported unclamped.</summary>
    [Fact]
    public void Phase07_E058_LowerCapsPreserveSurvivorsExactly()
    {
        FoundationSession capped = Phase07RecruitTests.Capped(cap: 16);
        Counts(session: capped).PopulationCap.ShouldBe(expected: 16);
        Phase07RecruitTests.Grow(session: capped, count: 7, role: "gatherer");
        _ = Phase07RecruitTests.Fund(session: capped, amount: 24);
        Phase07RecruitTests.Recruit(session: capped, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Counts(session: capped).Population.ShouldBe(expected: 16);
        Blocked(session: capped, sequence: 2, status: CampActionStatus.PopulationLimit, carried: 12);
        Phase07RecruitTests.Grow(session: capped, count: 4, role: "gatherer");
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: capped);
        root.Population.Survivors.Length.ShouldBe(expected: 20);
        string[] ids = [.. root.Population.Survivors.Select(selector: survivor => survivor.Id)];
        RunInventory.Item[] items = [.. root.Inventory.Items];
        FoundationSession restored = Phase07RecruitTests.Capped(cap: 16);
        restored.TryRestoreRunSnapshot(data: capped.CaptureRunSnapshot(), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        restored.Population.Survivors.Select(selector: survivor => survivor.Id).ShouldBe(expected: ids);
        restored.Inventory.Items.ToArray().ShouldBe(expected: items);
        (Counts(session: restored).Population, Counts(session: restored).PopulationCap)
                .ShouldBe(expected: (20, 16));
        Blocked(session: restored, sequence: 3, status: CampActionStatus.PopulationLimit, carried: 12);
        FoundationSession overflow = Phase07RecruitTests.Start();
        _ = Phase06DeathTests.Join(session: overflow);
        Phase07RecruitTests.Grow(session: overflow, count: 2, role: "unassigned");
        Counts(session: overflow).Fireside.ShouldBe(expected: 8);
        overflow.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        (Counts(session: overflow).Fireside, Counts(session: overflow).FiresideLimit).ShouldBe(expected: (9, 8));
        RunCampPeople.Capacity(root: Phase07RecruitTests.Root(session: overflow)).ShouldNotBeNull().Fireside
                .ShouldBe(expected: 9);
    }

    /// <summary>A blocked purchase replays its reason; derived counts keep restore byte-identical.</summary>
    [Fact]
    public void Phase07_E059_BlockedReplaysAndDerivedCountsStayStable()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        Phase07RecruitTests.Grow(session: session, count: 1, role: "unassigned");
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 30);
        _ = Phase07RecruitTests.Fund(session: session, amount: 8, owner: "survivor-02");
        Phase07RecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Phase07RecruitTests.Recruit(session: session, sequence: 2)
                .ShouldBe(expected: (CampActionStatus.FiresideFull, false));
        Phase07RoleChangeTests.Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8,
                controller: guest).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Phase07RecruitTests.Recruit(session: session, sequence: 2)
                .ShouldBe(expected: (CampActionStatus.FiresideFull, true));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 18);
        Phase07RecruitTests.Recruit(session: session, sequence: 3)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPeopleLimits counts = Counts(session: session);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = Phase07CampSeamTests.Load(data: data);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        Counts(session: restored).ShouldBe(expected: counts);
        JsonNode camp = JsonNode.Parse(utf8Json: data).ShouldNotBeNull()["Camp"].ShouldNotBeNull();
        foreach (string name in new[] { "Fireside", "FiresideLimit", "PopulationCap" })
        {
            HasMember(node: camp, name: name).ShouldBeFalse(customMessage: name);
        }

        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeFalse();
        Phase07RecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
    }

    /// <summary>An involuntary return may overflow the fireside, deletes nobody and blocks admissions.</summary>
    [Fact]
    public async Task Phase07_E060_InvoluntaryReturnOverflowsWithoutDeletion()
    {
        FoundationSession session = LastPlace();
        RunPopulation.Survivor guest = Phase06MeleeTests.Survivor(session: session, id: "survivor-02");
        RunInventory.Item[] belongings = [.. session.Inventory.CarriedBy(survivorId: guest.Id)];
        int people = session.Population.Survivors.Length;
        Task<(CampActionStatus, bool)> purchase = Task.Run(function: () =>
                Phase07RecruitTests.Recruit(session: session, sequence: 1));
        Task<bool> release = Task.Run(function: () => session.RemoveParticipant(bindingId: "guest"));
        (CampActionStatus status, _) = await purchase;
        (await release).ShouldBeTrue();
        bool bought = status == CampActionStatus.Accepted;
        if (!bought)
        {
            status.ShouldBe(expected: CampActionStatus.FiresideFull);
        }

        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: bought ? 48 : 60);
        (Counts(session: session).Fireside, session.Population.Survivors.Length)
                .ShouldBe(expected: (bought ? 9 : 8, people + (bought ? 1 : 0)));
        Phase06MeleeTests.Survivor(session: session, id: guest.Id).ShouldBe(expected: guest);
        session.Inventory.CarriedBy(survivorId: guest.Id).ToArray().ShouldBe(expected: belongings);
        await Overflowed();
    }

    private static CampPeopleLimits Counts(FoundationSession session)
    {
        return RunCampPeople.Counts(root: Phase07RecruitTests.Root(session: session));
    }

    private static void Blocked(FoundationSession session, long sequence, CampActionStatus status, long carried)
    {
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        Phase07RecruitTests.Recruit(session: session, sequence: sequence).ShouldBe(expected: (status, false));
        Phase07RecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }

    private static void Seed(JsonObject root)
    {
        JsonObject people = Phase07CampSeamTests.Section(root: root, name: "People");
        people["Activities"] = JsonNode.Parse(json: FormattableString.Invariant(formattable: $$"""
                [{"SurvivorId":"survivor-03","Kind":{{(int)CampActivityKind.Building}},"TargetId":null,
                "Stage":0,"Reason":null,"Cargo":[],"DecidedAt":null},
                {"SurvivorId":"survivor-04","Kind":{{(int)CampActivityKind.WaitingForEquipment}},
                "TargetId":null,"Stage":0,"Reason":null,"Cargo":[],"DecidedAt":null}]
                """));
        Phase07CampSeamTests.Section(root: root, name: "Resources")["Animals"] = JsonNode.Parse(json: """
                [{"Id":"animal.1","Species":"deer","Zone":"left.forest","Day":1,"X":-45000.5,"Facing":-1,
                "Health":40}]
                """);
        Phase07CampSeamTests.Section(root: root, name: "Sites")["Structures"] = JsonNode.Parse(json: """
                [{"Id":"left.tower.1","Kind":2,"Side":0,"X":-20000,"CompletedTier":1,"LastCompletedTier":1,
                "Order":null}]
                """);
        Phase07CampSeamTests.Section(root: root, name: "Guards")["Slots"] = JsonNode.Parse(json: """
                [{"Id":"left.tower.1.guard-0","StructureId":"left.tower.1","ReadyAt":250.5,"TargetId":null}]
                """);
    }

    private static FoundationSession Blockers(bool away, int population, bool fireside)
    {
        FoundationSession session = Phase07RecruitTests.Start();
        int extra = fireside ? 1 : 0;
        Phase07RecruitTests.Grow(session: session, count: extra, role: "unassigned");
        Phase07RecruitTests.Grow(session: session, count: population - 8 - extra, role: "gatherer");
        CampPeopleLimits counts = Counts(session: session);
        (counts.Population, counts.Fireside).ShouldBe(expected: (population, fireside ? 8 : 7));
        if (away)
        {
            Phase07SaleTests.Away(session: session);
        }

        return session;
    }

    private static void Reason(FoundationSession session, int price, CampActionStatus status)
    {
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        CampActionEligibility row = RunCampActions.Eligibilities(root: root,
                actor: Phase06MeleeTests.Survivor(session: session)).Single(predicate: item =>
                        item.Kind is "camp-recruit");
        (row.TargetId, row.Price).ShouldBe(expected: ((string?)null, (int?)12));
        if (status != CampActionStatus.StaleQuote)
        {
            row.Status.ShouldBe(expected: status);
        }

        Phase07RecruitTests.Recruit(session: session, sequence: 1, price: price)
                .ShouldBe(expected: (status, false), customMessage: status.ToString());
        Phase07RecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
    }

    private static bool HasMember(JsonNode? node, string name)
    {
        return node switch
        {
            JsonObject item => item.Any(predicate: pair => StringComparer.Ordinal.Equals(x: pair.Key, y: name)
                    || HasMember(node: pair.Value, name: name)),
            JsonArray list => list.Any(predicate: entry => HasMember(node: entry, name: name)),
            _ => false,
        };
    }

    private static FoundationSession LastPlace()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        Phase07RecruitTests.Assign(session: session, role: "gatherer", ids: "survivor-08");
        _ = Phase06DeathTests.Join(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 60);
        _ = Phase07RecruitTests.Fund(session: session, amount: 20, owner: "survivor-02");
        Counts(session: session).Fireside.ShouldBe(expected: 5);
        Phase07RecruitTests.Grow(session: session, count: 2, role: "unassigned");
        (Counts(session: session).Fireside, Counts(session: session).FiresideLimit).ShouldBe(expected: (7, 8));
        return session;
    }

    private static async Task Overflowed()
    {
        FoundationSession session = LastPlace();
        Phase07RecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        Counts(session: session).Fireside.ShouldBe(expected: 9);
        Blocked(session: session, sequence: 2, status: CampActionStatus.FiresideFull, carried: 48);
        FoundationSession.RunPublication root = Phase07RecruitTests.Root(session: session);
        Phase07RoleChangeTests.Role(session: session, sequence: 3, survivor: "survivor-08", role: "unassigned",
                price: 5).ShouldBe(expected: (CampActionStatus.FiresideFull, false));
        Phase07RecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        Phase07RoleChangeTests.Role(session: session, sequence: 4, survivor: "survivor-03", role: "gatherer",
                price: 8).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Phase07RoleChangeTests.Role(session: session, sequence: 5, survivor: "survivor-04", role: "gatherer",
                price: 8).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Counts(session: session).Fireside.ShouldBe(expected: 7);
        Phase07RecruitTests.Recruit(session: session, sequence: 6)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 20);
        await CompetingUnassignments();
    }

    private static async Task CompetingUnassignments()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        Phase07RecruitTests.Assign(session: session, role: "gatherer", ids: ["survivor-07", "survivor-08"]);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 5);
        _ = Phase07RecruitTests.Fund(session: session, amount: 5, owner: "survivor-02");
        Phase07RecruitTests.Grow(session: session, count: 3, role: "unassigned");
        (Counts(session: session).Fireside, Counts(session: session).FiresideLimit).ShouldBe(expected: (7, 8));
        session.CanReach(bindingId: "guest", kind: RunWorld.Access.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        Task<(CampActionStatus, bool)> host = Task.Run(function: () => Phase07RoleChangeTests.Role(session: session,
                sequence: 1, survivor: "survivor-07", role: "unassigned", price: 5));
        Task<(CampActionStatus, bool)> other = Task.Run(function: () => Phase07RoleChangeTests.Role(session: session,
                sequence: 1, survivor: "survivor-08", role: "unassigned", price: 5, controller: guest));
        (CampActionStatus, bool)[] results = await Task.WhenAll(tasks: [host, other]);
        results.Select(selector: result => result.Item1).ShouldBe(
                expected: [CampActionStatus.Accepted, CampActionStatus.FiresideFull], ignoreOrder: true);
        Counts(session: session).Fireside.ShouldBe(expected: 8);
        (Phase07PaymentTests.Carried(session: session)
                + Phase07PaymentTests.Carried(session: session, survivorId: "survivor-02")).ShouldBe(expected: 5);
    }
}
