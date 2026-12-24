using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the job change that a player buys at the main building: the price of the new job, a free way back to no
/// job, survivors anywhere, and the live reasons.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampRoleChangeTests
{
    /// <summary>An assigned job charges the destination price once and changes only the target's role.</summary>
    [Fact]
    public void RoleChange_AssignedAtMainBuilding_ChargesDestinationPriceOnce()
    {
        FoundationSession session = CampRecruitTests.Start();
        InventoryItem money = CampRecruitTests.Fund(session: session, amount: 8);
        RunPublication before = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication after = CampRecruitTests.Root(session: session);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-03").Role.ShouldBe(expected: "gatherer");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        CampRecruitTests.NewEvents(before: before, after: after).ShouldBe(expected:
                [(CampEventKind.JobAssigned, "survivor-03"), (CampEventKind.Payment, SurvivorsMeleeTests.Owner)]);
        after.Inventory.Items.ToArray().ShouldBe(expected: [.. before.Inventory.Items.Where(predicate: item =>
                item.Id != money.Id)]);
        after.Inventory.NextItemId.ShouldBe(expected: before.Inventory.NextItemId);
        after.Population.Survivors.ToArray().ShouldBe(expected: [.. CampRecruitTests.Reaching(before: before).Select(
                selector: survivor => survivor.Id is "survivor-03" ? survivor with { Role = "gatherer" } : survivor)]);
        after.Population.Leases.ShouldBe(expected: before.Population.Leases);
        after.Camp.People.Activities.ShouldBe(expected: before.Camp.People.Activities);
    }

    /// <summary>Each of the eight jobs charges its own price, and no missing tool blocks a job.</summary>
    [Fact]
    public void RoleChange_DefaultPrices_MatchConfiguredRoles()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampRolesTests.Withdraw(session: session, definitions: ["IT-25", "IT-26"]);
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        long next = session.Inventory.NextItemId;
        long sequence = 0;
        long carried = 100;
        foreach ((string role, int price) in new[]
        {
            ("gatherer", 8), ("hunter", 15), ("melee-warrior", 15), ("warrior-archer", 15), ("worker", 8),
            ("lumberjack", 10), ("workshop-master", 12), ("unassigned", 0),
        })
        {
            Role(session: session, sequence: ++sequence, survivor: "survivor-03", role: role, price: price)
                    .ShouldBe(expected: (CampActionStatus.Accepted, false), customMessage: role);
            carried -= price;
            CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
            SurvivorsMeleeTests.Survivor(session: session, id: "survivor-03").Role.ShouldBe(expected: role);
        }

        session.Inventory.NextItemId.ShouldBe(expected: next);
        carried.ShouldBe(expected: 17);
    }

    /// <summary>
    /// A change to no job costs nothing and adds no payment. No limit refuses it, also in a camp with more people
    /// than places.
    /// </summary>
    [Fact]
    public void RoleChange_ToUnemployed_IsFreeAndNeverFull()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: "survivor-04");
        CampRecruitTests.Grow(session: session, count: 2, role: "unassigned");
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        RunPublication before = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: 1, survivor: "survivor-04", role: "unassigned", price: 5)
                .ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: before);
        Role(session: session, sequence: 2, survivor: "survivor-04", role: "unassigned", price: 0)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication after = CampRecruitTests.Root(session: session);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-04").Role.ShouldBe(expected: "unassigned");
        CampRecruitTests.NewEvents(before: before, after: after).ShouldBe(expected:
                [(CampEventKind.JobAssigned, "survivor-04")]);
        after.Inventory.ShouldBeSameAs(expected: before.Inventory);
    }

    /// <summary>The place of the survivor does not matter: only the buyer has to be at the main building.</summary>
    [Fact]
    public void RoleChange_FarSurvivor_IsAccepted()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Place(session: session, id: "survivor-03", position: Away);
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunSurvivor far = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-03");
        (far.Role, far.PositionSubunits).ShouldBe(expected: ("gatherer", Away));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// The job of a building takes as many people as its building has places: none without the building, two with a
    /// sawmill of level 1. Who leaves the job frees the place.
    /// </summary>
    [Fact]
    public void RoleChange_BuildingJob_IsFullAtTheLimitOfItsBuilding()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        Lumberjack(session: session, sequence: 1, survivor: "survivor-02").ShouldBe(expected: CampActionStatus.JobFull);
        CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        Lumberjack(session: session, sequence: 2, survivor: "survivor-02").ShouldBe(
                expected: CampActionStatus.Accepted);
        Lumberjack(session: session, sequence: 3, survivor: "survivor-03").ShouldBe(
                expected: CampActionStatus.Accepted);
        Lumberjack(session: session, sequence: 4, survivor: "survivor-04").ShouldBe(expected: CampActionStatus.JobFull);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 80);
        Role(session: session, sequence: 5, survivor: "survivor-02", role: "unassigned", price: 0)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Lumberjack(session: session, sequence: 6, survivor: "survivor-04").ShouldBe(
                expected: CampActionStatus.Accepted);
    }

    /// <summary>
    /// A change to the job that the survivor has is refused at any price. The row of that job is NotEligible and
    /// still shows the price of the job.
    /// </summary>
    [Fact]
    public void RoleChange_SameRole_ChargesNothing()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: "survivor-04");
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        RunPublication root = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: 1, survivor: "survivor-04", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.NotEligible, false));
        Role(session: session, sequence: 2, survivor: "survivor-03", role: "unassigned", price: 0)
                .ShouldBe(expected: (CampActionStatus.NotEligible, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 10);
        CampActionEligibility[] rows = Rows(session: session);
        Status(rows: rows, target: "survivor-03/unassigned").ShouldBe(expected: (0, CampActionStatus.NotEligible));
        Status(rows: rows, target: "survivor-04/gatherer").ShouldBe(expected: (8, CampActionStatus.NotEligible));
    }

    /// <summary>Controlled, gone or hostile targets, unknown jobs and an actor far away cost nothing.</summary>
    [Fact]
    public void RoleChange_ControlledOrMissingTarget_RejectsWithoutCharge()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.KillAlone(session: session, victim: "survivor-06");
        _ = SurvivorsDeathTests.Join(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        long sequence = 0;
        foreach ((string survivor, string role, CampActionStatus status) in new[]
        {
            ("survivor-02", "gatherer", CampActionStatus.Controlled),
            (SurvivorsMeleeTests.Owner, "gatherer", CampActionStatus.Controlled),
            ("survivor-06", "gatherer", CampActionStatus.SurvivorGone),
            ("survivor-77", "gatherer", CampActionStatus.SurvivorGone),
            ("enemy", "gatherer", CampActionStatus.NotEligible),
            ("survivor-05", "woodcutter", CampActionStatus.NotEligible),
        })
        {
            RunPublication root = CampRecruitTests.Root(session: session);
            Role(session: session, sequence: ++sequence, survivor: survivor, role: role, price: 8)
                    .ShouldBe(expected: (status, false), customMessage: survivor + " " + role);
            CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 50);
        }

        CampSaleTests.Away(session: session);
        RunPublication away = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: ++sequence, survivor: "survivor-05", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.OutOfReach, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: away);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 50);
    }

    /// <summary>Malformed, invalid or stale job terms change nothing.</summary>
    [Fact]
    public void RoleChange_MalformedOrStaleTerms_ChangeNothing()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        RunPublication root = CampRecruitTests.Root(session: session);
        string overlong = string.Empty.PadRight(totalWidth: 129, paddingChar: 'r');
        long sequence = 0;
        foreach (string json in new[]
        {
            """{"Survivor":"survivor-03","From":"unassigned","Role":"gatherer"}""",
            """{"Survivor":"survivor-03","From":"unassigned","Role":"gatherer","Price":8,"Extra":0}""",
            """
            {"Survivor":"survivor-03","Survivor":"survivor-04","From":"unassigned","Role":"gatherer","Price":8}
            """,
            """{"Survivor":"survivor-03","Role":"gatherer","Price":8}""",
            """{"Survivor":"survivor-03","From":"unassigned","From":"unassigned","Role":"gatherer","Price":8}""",
            """{"Survivor":"survivor-03","From":"","Role":"gatherer","Price":8}""",
            """{"Survivor":"survivor-03","From":"unassigned","Role":"gatherer","Price":8.5}""",
            """{"Survivor":"survivor-03","From":"unassigned","Role":"gatherer","Price":"8"}""",
            """{"Survivor":"","From":"unassigned","Role":"gatherer","Price":8}""",
            $$"""{"Survivor":"survivor-03","From":"unassigned","Role":"{{overlong}}","Price":8}""",
        })
        {
            Raw(session: session, sequence: ++sequence, json: json)
                    .ShouldBe(expected: (CampActionStatus.InvalidAction, false), customMessage: json);
        }

        Role(session: session, sequence: ++sequence, survivor: "survivor-03", role: "gatherer", price: 7)
                .ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        Raw(session: session, sequence: ++sequence, json:
                """{"Survivor":"survivor-03","From":"hunter","Role":"gatherer","Price":8}""")
                .ShouldBe(expected: (CampActionStatus.JobChanged, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
    }

    /// <summary>A repeated job change replays its receipt without a second charge, also after restore.</summary>
    [Fact]
    public void RoleChange_RepeatedSequence_ReplaysWithoutSecondCharge()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = CampRecruitTests.Fund(session: session, amount: 16);
        Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication root = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        session.CaptureRunSnapshot().ShouldBe(expected: data);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 8);
        CampSaleTests.Events(session: session).Count(predicate: item => item.Kind == CampEventKind.Payment)
                .ShouldBe(expected: 1);
        CampRecruitTests.Recruit(session: session, sequence: 1)
                .ShouldBe(expected: (CampActionStatus.StaleRequest, false));
    }

    /// <summary>Every survivor and job has one row whose status and price the handler reproduces.</summary>
    [Fact]
    public void RoleEligibility_EveryTarget_MirrorsHandlerStatus()
    {
        FoundationSession session = Mixed();
        RunPublication root = CampRecruitTests.Root(session: session);
        CampActionEligibility[] rows = Rows(session: session);
        string[] roles = [.. session.Definitions.Camp.Jobs.Roles.Select(selector: role => role.Id)];
        rows.Select(selector: row => row.TargetId).ShouldBe(expected: [.. root.Population.Ordinary().SelectMany(
                selector: survivor => roles.Select(selector: role => survivor.Id + "/" + role))]);
        rows.Select(selector: row => row.TargetId).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: rows.Length);
        rows.Any(predicate: row => row.TargetId is { } id && (id.StartsWith(value: "survivor-06/",
                comparisonType: StringComparison.Ordinal) || id.StartsWith(value: "enemy/",
                        comparisonType: StringComparison.Ordinal))).ShouldBeFalse();
        Status(rows: rows, target: "survivor-02/gatherer").ShouldBe(expected: (8, CampActionStatus.Controlled));
        Status(rows: rows, target: "survivor-03/hunter").ShouldBe(expected: (15, CampActionStatus.InsufficientMoney));
        Status(rows: rows, target: "survivor-04/hunter").ShouldBe(expected: (15, CampActionStatus.NotEligible));
        Status(rows: rows, target: "survivor-04/unassigned").ShouldBe(expected: (0, CampActionStatus.Accepted));
        Status(rows: rows, target: "survivor-05/lumberjack").ShouldBe(expected: (10, CampActionStatus.JobFull));
        Status(rows: rows, target: "survivor-05/gatherer").ShouldBe(expected: (8, CampActionStatus.Accepted));
        long sequence = 0;
        foreach (CampActionEligibility row in rows.Where(predicate: item =>
                item.Status != CampActionStatus.Accepted))
        {
            string[] pair = row.TargetId.ShouldNotBeNull().Split(separator: '/');
            Role(session: session, sequence: ++sequence, survivor: pair[0], role: pair[1],
                    price: row.Price.GetValueOrDefault()).ShouldBe(expected: (row.Status, false),
                            customMessage: row.TargetId);
            CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        }

        Role(session: session, sequence: ++sequence, survivor: "survivor-05", role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampSaleTests.Away(session: session);
        Rows(session: session).All(predicate: row => row.Status == CampActionStatus.OutOfReach).ShouldBeTrue();
    }

    /// <summary>Submits one job change with the given terms through the real camp command.</summary>
    internal static (CampActionStatus, bool) Role(FoundationSession session, long sequence, string survivor,
            string role, int price, ItemActionController? controller = null)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            From = Held(session: session, survivor: survivor),
            Role = role,
            Price = price,
        });
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: "camp-role", request: request);
    }

    /// <summary>Reads the job a request names as the one the client saw: the job of now.</summary>
    internal static string Held(FoundationSession session, string survivor)
    {
        return session.Population.Survivors.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: survivor))?.Role ?? "unassigned";
    }

    /// <summary>Lists the local actor's camp-role eligibility rows.</summary>
    internal static CampActionEligibility[] Rows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: CampRecruitTests.Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session))
                .Where(predicate: row => row.Kind is "camp-role")];
    }

    /// <summary>A position six units beyond the starting survivors, outside the 4 u main-building reach.</summary>
    private const long Away = RunPopulation.StartingPosition + 6000;

    /// <summary>
    /// Starts a camp with a far survivor, a hunter, a dead one, a guest and ten money: enough for a gatherer, too
    /// little for a hunter. No sawmill stands.
    /// </summary>
    private static FoundationSession Mixed()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Place(session: session, id: "survivor-03", position: Away);
        CampRecruitTests.Assign(session: session, role: "hunter", ids: "survivor-04");
        CampRecruitTests.KillAlone(session: session, victim: "survivor-06");
        _ = SurvivorsDeathTests.Join(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        return session;
    }

    private static CampActionStatus Lumberjack(FoundationSession session, long sequence, string survivor)
    {
        return Role(session: session, sequence: sequence, survivor: survivor, role: "lumberjack", price: 10).Item1;
    }

    private static (int? price, CampActionStatus status) Status(CampActionEligibility[] rows, string target)
    {
        CampActionEligibility row = rows.Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.TargetId, y: target));
        return (row.Price, row.Status);
    }

    private static (CampActionStatus, bool) Raw(FoundationSession session, long sequence, string json)
    {
        using var request = JsonDocument.Parse(json: json);
        return RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                kind: "camp-role", request: request.RootElement);
    }
}
