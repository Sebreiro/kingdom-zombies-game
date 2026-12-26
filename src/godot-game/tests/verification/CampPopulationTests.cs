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

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that the places of the camp are its only limit, what they count, and the header counts.</summary>
[Trait("Tier", "1")]
public sealed class CampPopulationTests
{
    /// <summary>A fresh camp is full: six people on the six places of the first main building level.</summary>
    [Fact]
    public void Capacity_FreshSession_ReportsHeaderCounts()
    {
        FoundationSession session = CampRecruitTests.Start();
        RunPublication root = CampRecruitTests.Root(session: session);
        RunCampPeople.Capacity(root: root).ShouldBe(expected: new CampPeopleLimits(population: 6, populationCap: 6));
        JsonElement header = CampProjections.CampView(root: root, actor: SurvivorsMeleeTests.Survivor(session: session),
                generation: 1).header;
        header.GetProperty(propertyName: "Population").GetInt32().ShouldBe(expected: 6);
        header.GetProperty(propertyName: "PopulationCap").GetInt32().ShouldBe(expected: 6);
    }

    /// <summary>
    /// The main building gives 6, 8 and 10 places and the last one can be filled; a barracks adds its places, and the
    /// total cap still holds below them.
    /// </summary>
    [Fact]
    public void Phase07_E054_PlacesAreInclusive()
    {
        foreach ((int tier, int places) in new[] { (1, 6), (2, 8), (3, 10) })
        {
            FoundationSession session = CampRecruitTests.Small(count: places - 1);
            CampRecruitTests.MainTier(session: session, tier: tier);
            FillsLastPlace(session: session, places: places);
        }

        FoundationSession housed = CampRecruitTests.Start();
        CampCrew.Building(session: housed, kind: SiteKind.Barracks);
        CampRecruitTests.Grow(session: housed, count: 9, role: "unassigned");
        FillsLastPlace(session: housed, places: 16);
        FoundationSession capped = CampRecruitTests.Capped(cap: 10);
        CampCrew.Building(session: capped, kind: SiteKind.Barracks);
        CampRecruitTests.Grow(session: capped, count: 3, role: "gatherer");
        FillsLastPlace(session: capped, places: 10);
    }

    /// <summary>
    /// The people are all living survivors of the camp: of every job, far away, and with a player. The dead, a hostile,
    /// an animal and a guard slot are not people.
    /// </summary>
    [Fact]
    public void Phase07_E055_PeopleAreAllLivingSurvivors()
    {
        FoundationSession session = CampRecruitTests.Start();
        session.Step(elapsedMilliseconds: 1000);
        CampRecruitTests.Place(session: session, id: "survivor-05", position: RunPopulation.StartingPosition + 6000);
        CampRecruitTests.Assign(session: session, role: "hunter", ids: "survivor-04");
        CampRecruitTests.Edit(session: session, edit: Seed);
        CampRecruitTests.KillAlone(session: session, victim: "survivor-06");
        _ = SurvivorsDeathTests.Join(session: session);
        RunPublication root = CampRecruitTests.Root(session: session);
        (root.Camp.Resources.Animals.Length, root.Camp.Guards.Slots.Length).ShouldBe(expected: (1, 1));
        Counts(session: session).ShouldBe(expected: (5, 6));
        RunCampPeople.Rows(root: root).Select(selector: row => row.SurvivorId).ShouldBe(expected:
                ["survivor-01", "survivor-02", "survivor-03", "survivor-04", "survivor-05"]);
    }

    /// <summary>A camp without a main record has the places of level 1, and a paid upgrade adds none yet.</summary>
    [Fact]
    public void Phase07_E056_OnlyCompletedLevelsGivePlaces()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Root(session: session).Camp.Sites.Structures
                .Any(predicate: structure => structure.Kind == SiteKind.Main).ShouldBeFalse();
        Counts(session: session).ShouldBe(expected: (6, 6));
        FoundationSession solo = CampRecruitTests.Small(count: 1);
        _ = CampRecruitTests.Fund(session: solo, amount: 12);
        CampRecruitTests.Recruit(session: solo, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Counts(session: solo).ShouldBe(expected: (2, 6));
        SurvivorsMeleeTests.Survivor(session: solo, id: "survivor-02").Role
                .ShouldBe(expected: solo.Definitions.InitialRole);
        FoundationSession pending = CampRecruitTests.Start();
        CampRecruitTests.MainTier(session: pending, tier: 1, upgradeTo: 2);
        CampStructure main = CampRecruitTests.Root(session: pending).Camp.Sites.Structures.Single();
        (main.CompletedTier, main.Order.ShouldNotBeNull().Kind).ShouldBe(expected: (1, SiteOrderKind.Upgrade));
        _ = CampRecruitTests.Fund(session: pending, amount: 12);
        Blocked(session: pending, sequence: 1, status: CampActionStatus.PopulationLimit, carried: 12);
        Counts(session: pending).ShouldBe(expected: (6, 6));
    }

    /// <summary>
    /// Recruit reasons follow one fixed order and the eligibility row agrees. A job for somebody frees no place.
    /// </summary>
    [Fact]
    public void Phase07_E057_RecruitReasonsFollowOneOrder()
    {
        Reason(session: Blockers(away: true, full: true), price: 11, status: CampActionStatus.OutOfReach);
        Reason(session: Blockers(away: false, full: true), price: 11, status: CampActionStatus.StaleQuote);
        Reason(session: Blockers(away: false, full: true), price: 12, status: CampActionStatus.PopulationLimit);
        Reason(session: Blockers(away: false, full: false), price: 12, status: CampActionStatus.InsufficientMoney);
        FoundationSession session = CampRecruitTests.Start();
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Blocked(session: session, sequence: 2, status: CampActionStatus.PopulationLimit, carried: 12);
    }

    /// <summary>A lower total cap blocks admissions and keeps every survivor; the counts are not cut.</summary>
    [Fact]
    public void Phase07_E058_LowerCapsPreserveSurvivorsExactly()
    {
        FoundationSession capped = CampRecruitTests.Capped(cap: 10);
        CampCrew.Building(session: capped, kind: SiteKind.Barracks);
        CampRecruitTests.Grow(session: capped, count: 6, role: "gatherer");
        _ = CampRecruitTests.Fund(session: capped, amount: 12);
        RunPublication root = CampRecruitTests.Root(session: capped);
        string[] ids = [.. root.Population.Survivors.Select(selector: survivor => survivor.Id)];
        ids.Length.ShouldBe(expected: 12);
        InventoryItem[] items = [.. root.Inventory.Items];
        FoundationSession restored = CampRecruitTests.Capped(cap: 10);
        restored.TryRestoreRunSnapshot(data: capped.CaptureRunSnapshot(), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        restored.Population.Survivors.Select(selector: survivor => survivor.Id).ShouldBe(expected: ids);
        restored.Inventory.Items.ToArray().ShouldBe(expected: items);
        Counts(session: restored).ShouldBe(expected: (12, 10));
        Blocked(session: restored, sequence: 1, status: CampActionStatus.PopulationLimit, carried: 12);
    }

    /// <summary>A blocked purchase replays its reason after places came too; a save holds no derived count.</summary>
    [Fact]
    public void Phase07_E059_BlockedReplaysAndDerivedCountsStayStable()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = SurvivorsDeathTests.Join(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 30);
        CampRecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.PopulationLimit, false));
        CampRecruitTests.MainTier(session: session, tier: 2);
        CampRecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.PopulationLimit, true));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 30);
        CampRecruitTests.Recruit(session: session, sequence: 2)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 18);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = CampSeamTests.Load(data: data);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        Counts(session: restored).ShouldBe(expected: (7, 8));
        JsonNode camp = JsonNode.Parse(utf8Json: data).ShouldNotBeNull()["Camp"].ShouldNotBeNull();
        foreach (string name in new[] { "Population", "PopulationCap", "Places" })
        {
            HasMember(node: camp, name: name).ShouldBeFalse(customMessage: name);
        }

        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        Counts(session: session).ShouldBe(expected: (7, 8), customMessage: "a survivor with a player counts too");
        RunPublication root = CampRecruitTests.Root(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeFalse();
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
    }

    /// <summary>When the barracks falls, nobody leaves the camp. Only the next purchase is refused.</summary>
    [Fact]
    public void Phase07_E060_MorePeopleThanPlacesKeepsEverybody()
    {
        FoundationSession session = CampRecruitTests.Start();
        string barracks = CampCrew.Building(session: session, kind: SiteKind.Barracks);
        CampRecruitTests.Grow(session: session, count: 9, role: "unassigned");
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        Counts(session: session).ShouldBe(expected: (15, 16));
        RunWorld world = CampRecruitTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: barracks) ? row with { Living = false, Health = 0 }
                        : row)])).ShouldBeTrue();
        Counts(session: session).ShouldBe(expected: (15, 6));
        Blocked(session: session, sequence: 1, status: CampActionStatus.PopulationLimit, carried: 12);
        string[] people = [.. session.Population.Ordinary().Select(selector: survivor => survivor.Id)];
        session.Step(elapsedMilliseconds: 1000);
        session.Population.Ordinary().Select(selector: survivor => survivor.Id).ShouldBe(expected: people);
    }

    /// <summary>
    /// A guest leaves at the moment in which the host buys a survivor. Both happen: the survivor of the guest stays in
    /// the camp, the new one joins, and the money is taken once.
    /// </summary>
    [Fact]
    public async Task Recruit_WhileAGuestLeaves_LosesNobody()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = CampCrew.Building(session: session, kind: SiteKind.Barracks);
        _ = CampRecruitTests.Fund(session: session, amount: 24);
        _ = SurvivorsDeathTests.Join(session: session);
        string taken = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        string[] before = [.. session.Population.Ordinary().Select(selector: survivor => survivor.Id)];
        Task<(CampActionStatus, bool)> bought = Task.Run(function: () => CampRecruitTests.Recruit(session: session,
                sequence: 1));
        Task<bool> left = Task.Run(function: () => session.RemoveParticipant(bindingId: "guest"));
        (await bought).ShouldBe(expected: (CampActionStatus.Accepted, false));
        (await left).ShouldBeTrue();
        session.Population.Leased(survivorId: taken).ShouldBeFalse();
        session.Population.Ordinary().Select(selector: survivor => survivor.Id).ShouldBe(expected: [.. before,
            RunPopulation.SurvivorId(ordinal: before.Length + 1)], ignoreOrder: true);
        Counts(session: session).ShouldBe(expected: (before.Length + 1, 16));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 12);
    }

    /// <summary>
    /// No limit counts the unemployed: in a camp with more people than places two players make two survivors
    /// unemployed at the same time, and both changes are accepted.
    /// </summary>
    [Fact]
    public async Task Capacity_TwoUnemployedAtOnce_AreBothAccepted()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: ["survivor-05", "survivor-06"]);
        CampRecruitTests.Grow(session: session, count: 3, role: "unassigned");
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.CanReach(bindingId: "guest", kind: WorldAccess.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        Task<(CampActionStatus, bool)> host = Task.Run(function: () => CampRoleChangeTests.Role(session: session,
                sequence: 1, survivor: "survivor-05", role: "unassigned", price: 0));
        Task<(CampActionStatus, bool)> other = Task.Run(function: () => CampRoleChangeTests.Role(session: session,
                sequence: 1, survivor: "survivor-06", role: "unassigned", price: 0, controller: guest));
        (await Task.WhenAll(tasks: [host, other])).ShouldAllBe(elementPredicate: result =>
                result.Item1 == CampActionStatus.Accepted);
        session.Population.Ordinary().ShouldAllBe(elementPredicate: survivor => survivor.Role == "unassigned");
    }

    private static (int population, int places) Counts(FoundationSession session)
    {
        CampPeopleLimits counts = RunCampPeople.Counts(root: CampRecruitTests.Root(session: session));
        return (counts.Population, counts.PopulationCap);
    }

    /// <summary>Buys the last free place, and then one purchase more, which the camp refuses.</summary>
    private static void FillsLastPlace(FoundationSession session, int places)
    {
        Counts(session: session).ShouldBe(expected: (places - 1, places));
        _ = CampRecruitTests.Fund(session: session, amount: 24);
        CampRecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Counts(session: session).ShouldBe(expected: (places, places));
        Blocked(session: session, sequence: 2, status: CampActionStatus.PopulationLimit, carried: 12);
    }

    private static void Blocked(FoundationSession session, long sequence, CampActionStatus status, long carried)
    {
        RunPublication root = CampRecruitTests.Root(session: session);
        CampRecruitTests.Recruit(session: session, sequence: sequence).ShouldBe(expected: (status, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }

    private static void Seed(JsonObject root)
    {
        JsonObject people = CampSeamTests.Section(root: root, name: "People");
        people["Activities"] = JsonNode.Parse(json: FormattableString.Invariant(formattable: $$"""
                [{"SurvivorId":"survivor-03","Kind":{{(int)CampActivityKind.Building}},"TargetId":null,
                "Stage":0,"Reason":null,"Cargo":[],"DecidedAt":null},
                {"SurvivorId":"survivor-04","Kind":{{(int)CampActivityKind.WaitingForEquipment}},
                "TargetId":null,"Stage":0,"Reason":null,"Cargo":[],"DecidedAt":null}]
                """));
        CampSeamTests.Section(root: root, name: "Resources")["Animals"] = JsonNode.Parse(json: """
                [{"Id":"animal.1","Species":"deer","Zone":"left.forest","Day":1,"X":-45000.5,"Facing":-1,
                "Health":40}]
                """);
        CampSeamTests.Section(root: root, name: "Sites")["Structures"] = JsonNode.Parse(json: """
                [{"Id":"left.tower.1","Kind":2,"Side":0,"X":-20000,"CompletedTier":1,"LastCompletedTier":1,
                "Order":null}]
                """);
        CampSeamTests.Section(root: root, name: "Guards")["Slots"] = JsonNode.Parse(json: """
                [{"Id":"left.tower.1.guard-0","StructureId":"left.tower.1","ReadyAt":250.5,"TargetId":null}]
                """);
    }

    private static FoundationSession Blockers(bool away, bool full)
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.MainTier(session: session, tier: full ? 1 : 2);
        Counts(session: session).ShouldBe(expected: (6, full ? 6 : 8));
        if (away)
        {
            CampSaleTests.Away(session: session);
        }

        return session;
    }

    private static void Reason(FoundationSession session, int price, CampActionStatus status)
    {
        RunPublication root = CampRecruitTests.Root(session: session);
        CampActionEligibility row = RunCampActions.Eligibilities(root: root,
                actor: SurvivorsMeleeTests.Survivor(session: session)).Single(predicate: item =>
                        item.Kind is "camp-recruit");
        (row.TargetId, row.Price).ShouldBe(expected: ((string?)null, (int?)12));
        if (status != CampActionStatus.StaleQuote)
        {
            row.Status.ShouldBe(expected: status);
        }

        CampRecruitTests.Recruit(session: session, sequence: 1, price: price)
                .ShouldBe(expected: (status, false), customMessage: status.ToString());
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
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
}
