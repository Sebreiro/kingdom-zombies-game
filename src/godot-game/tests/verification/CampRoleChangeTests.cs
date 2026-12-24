using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the paid job change at the main building: presence, destination prices and live reasons.</summary>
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

    /// <summary>Each configured role charges its own price, and missing role equipment never blocks it.</summary>
    [Fact]
    public void RoleChange_DefaultPrices_MatchConfiguredRoles()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        long next = session.Inventory.NextItemId;
        long sequence = 0;
        long carried = 100;
        foreach ((string role, int price) in new[]
        {
            ("gatherer", 8), ("hunter", 15), ("melee-warrior", 15), ("warrior-archer", 15), ("unassigned", 5),
        })
        {
            Role(session: session, sequence: ++sequence, survivor: "survivor-03", role: role, price: price)
                    .ShouldBe(expected: (CampActionStatus.Accepted, false), customMessage: role);
            carried -= price;
            CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
            SurvivorsMeleeTests.Survivor(session: session, id: "survivor-03").Role.ShouldBe(expected: role);
        }

        session.Inventory.NextItemId.ShouldBe(expected: next);
        carried.ShouldBe(expected: 42);
    }

    /// <summary>Selecting the current job is free and has no effect; its row reads NotEligible at price 0.</summary>
    [Fact]
    public void RoleChange_SameRole_ChargesNothing()
    {
        FoundationSession session = CampRecruitTests.Start();
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        RunPublication root = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: 1, survivor: "survivor-03", role: "unassigned", price: 5)
                .ShouldBe(expected: (CampActionStatus.NotEligible, false));
        Role(session: session, sequence: 2, survivor: "survivor-03", role: "unassigned", price: 0)
                .ShouldBe(expected: (CampActionStatus.NotEligible, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 10);
        CampActionEligibility row = Rows(session: session).Single(predicate: item =>
                item.TargetId is "survivor-03/unassigned");
        (row.Price, row.Status).ShouldBe(expected: ((int?)0, CampActionStatus.NotEligible));
    }

    /// <summary>Remote, controlled, gone or hostile targets, unknown roles and away actors cost nothing.</summary>
    [Fact]
    public void RoleChange_RemoteControlledOrMissingTarget_RejectsWithoutCharge()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Place(session: session, id: "survivor-03", position: Away);
        CampRecruitTests.KillAlone(session: session, victim: "survivor-06");
        _ = SurvivorsDeathTests.Join(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        long sequence = 0;
        foreach ((string survivor, string role, CampActionStatus status) in new[]
        {
            ("survivor-03", "gatherer", CampOldPlace.Away),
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

    /// <summary>A voluntary unassignment needs a fireside place; assigning an unassigned survivor frees one.</summary>
    [Fact]
    public void RoleChange_VoluntaryUnassignment_ChecksFireside()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: "survivor-04");
        CampRecruitTests.Grow(session: session, count: 2, role: "unassigned");
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        CampOldFireside.Of(root: CampRecruitTests.Root(session: session)).Fireside.ShouldBe(expected: 8);
        RunPublication root = CampRecruitTests.Root(session: session);
        Role(session: session, sequence: 1, survivor: "survivor-04", role: "unassigned", price: 5)
                .ShouldBe(expected: (CampOldFireside.Full, false));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: root);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 25);
        Role(session: session, sequence: 2, survivor: "survivor-03", role: "hunter", price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampOldFireside.Of(root: CampRecruitTests.Root(session: session)).Fireside.ShouldBe(expected: 7);
        Role(session: session, sequence: 3, survivor: "survivor-04", role: "unassigned", price: 5)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampOldFireside.Of(root: CampRecruitTests.Root(session: session)).Fireside.ShouldBe(expected: 8);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 5);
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
        Status(rows: rows, target: "survivor-03/hunter").ShouldBe(expected: (15, CampOldPlace.Away));
        Status(rows: rows, target: "survivor-04/hunter").ShouldBe(expected: (0, CampActionStatus.NotEligible));
        Status(rows: rows, target: "survivor-04/unassigned").ShouldBe(expected: (5, CampOldFireside.Full));
        Status(rows: rows, target: "survivor-05/hunter").ShouldBe(expected: (15, CampActionStatus.InsufficientMoney));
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

    private static FoundationSession Mixed()
    {
        FoundationSession session = CampRecruitTests.Start();
        CampRecruitTests.Place(session: session, id: "survivor-03", position: Away);
        CampRecruitTests.Assign(session: session, role: "hunter", ids: "survivor-04");
        CampRecruitTests.KillAlone(session: session, victim: "survivor-06");
        CampRecruitTests.Grow(session: session, count: 4, role: "unassigned");
        _ = SurvivorsDeathTests.Join(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        var counts = CampOldFireside.Of(root: CampRecruitTests.Root(session: session));
        (counts.Fireside, counts.FiresideLimit).ShouldBe(expected: (8, 8));
        return session;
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
