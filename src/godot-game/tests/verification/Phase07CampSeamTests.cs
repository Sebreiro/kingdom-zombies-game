using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the camp root seam: publication, step tick, receipt-fenced commands and snapshot.</summary>
[Trait("Tier", "1")]
public sealed class Phase07CampSeamTests
{
    /// <summary>Every root carries a camp, and an unrelated publish keeps the same camp instance.</summary>
    [Fact]
    public void CampSeam_EveryPublication_CarriesTheCamp()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        RunCamp initial = Root(session: session).Camp.ShouldNotBeNull();
        initial.Events.ShouldBeEmpty();
        initial.NextEventSequence.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 100);
        Root(session: session).Camp.ShouldBeSameAs(expected: initial);
        session.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 50, stamina: 50).ShouldBeTrue();
        Root(session: session).Camp.ShouldBeSameAs(expected: initial);
        FoundationSession restored = Load(data: session.CaptureRunSnapshot());
        Root(session: restored).Camp.ShouldNotBeNull().NextEventSequence.ShouldBe(expected: 1);
    }

    /// <summary>One step raises the revision once and drops events older than the retention window.</summary>
    [Fact]
    public void CampSeam_Step_TicksOnceAndExpiresOldEvents()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        session.Step(elapsedMilliseconds: 500);
        Accept(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Root(session: session).Camp.Events.Single().At.ShouldBe(expected: 500);
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 9999);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Root(session: session).Camp.Events.Length.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).Camp.Events.Length.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1);
        RunCamp expired = Root(session: session).Camp;
        expired.Events.ShouldBeEmpty();
        expired.NextEventSequence.ShouldBe(expected: 2);
        Accept(session: session, sequence: 2).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Root(session: session).Camp.Events.Single().Sequence.ShouldBe(expected: 2);
    }

    /// <summary>A repeated command replays its receipt without running the handler again.</summary>
    [Fact]
    public void CampSeam_RepeatedCommand_CommitsOnceAndReplaysItsReceipt()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        int calls = 0;
        RunCamp.Prepared Prepare(FoundationSession.RunPublication current, RunPopulation.Survivor actor)
        {
            calls++;
            actor.Id.ShouldBe(expected: Phase06MeleeTests.Owner);
            return Accepted(current: current, subject: "sale");
        }

        long revision = session.Snapshot.Revision;
        Apply(session: session, sequence: 3, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        FoundationSession.RunPublication committed = Root(session: session);
        committed.Camp.Events.Single().Subject.ShouldBe(expected: "sale");
        Apply(session: session, sequence: 3, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Apply(session: session, sequence: 2, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        Apply(session: session, sequence: 3, kind: "camp-build", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        calls.ShouldBe(expected: 1);
        Root(session: session).ShouldBeSameAs(expected: committed);
    }

    /// <summary>Lost access, a non-positive sequence and an unknown kind record nothing and run nothing.</summary>
    [Fact]
    public void CampSeam_StaleOrForeignRequests_ChangeNothing()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        FoundationSession.RunPublication before = Root(session: session);
        int calls = 0;
        RunCamp.Prepared Prepare(FoundationSession.RunPublication current, RunPopulation.Survivor actor)
        {
            calls++;
            return Accepted(current: current, subject: actor.Id);
        }

        var stale = new RunItemActions.Controller(sessionId: "combat", bindingId: "local", generation: 99);
        session.ApplyCampAction(controller: guest, sequence: 1, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.AccessLost, false));
        session.ApplyCampAction(controller: stale, sequence: 1, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.AccessLost, false));
        Apply(session: session, sequence: 0, kind: "camp-sell", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.StaleRequest, false));
        Apply(session: session, sequence: 1, kind: "camp-bogus", prepare: Prepare)
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        calls.ShouldBe(expected: 0);
        Root(session: session).ShouldBeSameAs(expected: before);
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBe(expected: 0);
    }

    /// <summary>Rejected, empty, invalid and throwing candidates change nothing and record their status.</summary>
    [Fact]
    public void CampSeam_RejectedOrInvalidCandidates_ChangeNothing()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        FoundationSession.RunPublication before = Root(session: session);
        (long sequence, RunCamp.Status expected, Func<FoundationSession.RunPublication, RunCamp.Prepared> prepare)[]
                cases =
                [
                    (1, RunCamp.Status.Unavailable, current => new RunCamp.Prepared(status: RunCamp.Status.Unavailable,
                            candidate: Accepted(current: current, subject: "unused").Candidate)),
                    (2, RunCamp.Status.Rejected, _ => new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                            candidate: null)),
                    (3, RunCamp.Status.Rejected, current => new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                            candidate: new RunCamp.Candidate(camp: current.Camp, inventory: current.Inventory.WithItems(
                                    items: current.Inventory.Items, nextItemId: current.Inventory.NextItemId - 1)))),
                    (4, RunCamp.Status.InvalidAction, _ => throw new InvalidDataException(message: "BAD")),
                ];
        foreach ((long sequence, RunCamp.Status expected, Func<FoundationSession.RunPublication,
                RunCamp.Prepared> prepare) in cases)
        {
            Apply(session: session, sequence: sequence, kind: "camp-build", prepare: (current, _) =>
                    prepare(arg: current)).ShouldBe(expected: (expected, false));
            Apply(session: session, sequence: sequence, kind: "camp-build", prepare: (_, _) =>
                    throw new InvalidOperationException(message: "REPLAYED"))
                    .ShouldBe(expected: (expected, true));
            Root(session: session).ShouldBeSameAs(expected: before);
        }
    }

    /// <summary>Capture, restore and capture keep events and receipts byte for byte, and receipts replay.</summary>
    [Fact]
    public void CampSeam_SnapshotRoundTrip_KeepsCampAndReceipts()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        session.Step(elapsedMilliseconds: 250);
        Accept(session: session, sequence: 5).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Step(elapsedMilliseconds: 100);
        byte[] data = session.CaptureRunSnapshot();
        Receipts(data: data).Count.ShouldBe(expected: 1);
        FoundationSession restored = Load(data: data);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        RunCamp camp = Root(session: restored).Camp;
        camp.Events.Single().At.ShouldBe(expected: 250);
        camp.NextEventSequence.ShouldBe(expected: 2);
        Apply(session: restored, sequence: 5, kind: "camp-recruit", prepare: (_, _) =>
                throw new InvalidOperationException(message: "REPLAYED"))
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>Every removed or nulled camp member and each malformed event or receipt rejects atomically.</summary>
    [Fact]
    public void CampSeam_MalformedCampData_RejectsAtomically()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        session.Step(elapsedMilliseconds: 10);
        Accept(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Accept(session: session, sequence: 2).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        byte[] baseline = session.CaptureRunSnapshot();
        RejectEveryCampMember(session: session, baseline: baseline);
        RejectEdit(session: session, baseline: baseline, edit: root => Camp(root: root)["Extra"] = 1);
        RejectEdit(session: session, baseline: baseline, edit: root => Camp(root: root)["NextEventSequence"] = 0);
        RejectEdit(session: session, baseline: baseline, edit: root => Events(root: root).Add(
                item: Events(root: root)[0].ShouldNotBeNull().DeepClone()));
        RejectEdit(session: session, baseline: baseline, edit: root =>
        {
            JsonArray events = Events(root: root);
            JsonNode first = events[0].ShouldNotBeNull();
            events.RemoveAt(index: 0);
            events.Add(item: first);
        });
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Events(root: root)[0].ShouldNotBeNull()["At"] = 11);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Events(root: root)[0].ShouldNotBeNull()["Kind"] = 99);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Events(root: root)[0].ShouldNotBeNull()["Subject"] = " ");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Receipts(root: root)[0].ShouldNotBeNull()["Kind"] = "camp-bogus");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Receipts(root: root)[0].ShouldNotBeNull()["Status"] = 99);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Receipts(root: root)[0].ShouldNotBeNull()["BindingId"] = "absent");
        RejectEdit(session: session, baseline: baseline, edit: root => Receipts(root: root).Add(
                item: Receipts(root: root)[0].ShouldNotBeNull().DeepClone()));
        RejectEdit(session: session, baseline: baseline, edit: root => _ = root.Remove(propertyName: "Camp"));
        RejectEdit(session: session, baseline: baseline, edit: root => root["CampReceipts"] = null);
    }

    /// <summary>With an empty camp intent table only the leased survivor with a player intent moves.</summary>
    [Fact]
    public void CampSeam_UnleasedSurvivorsWithoutCampIntent_HoldStill()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        var before = session.Population.Survivors.ToDictionary(
                keySelector: survivor => survivor.Id, elementSelector: survivor => survivor.PositionSubunitsExact,
                comparer: StringComparer.Ordinal);
        session.TryAcceptMotion(controller: Phase06MeleeTests.Control(), sequence: 1,
                input: new RunLocomotion.Input(right: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        foreach (RunPopulation.Survivor survivor in session.Population.Survivors)
        {
            bool leased = StringComparer.Ordinal.Equals(x: survivor.Id, y: Phase06MeleeTests.Owner);
            (survivor.PositionSubunitsExact != before[survivor.Id]).ShouldBe(expected: leased,
                    customMessage: survivor.Id);
        }
    }

    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    internal static FoundationSession Load(byte[] data)
    {
        FoundationSession restored = Phase06InventoryTests.Start();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return restored;
    }

    internal static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        byte[] data = Encoding.UTF8.GetBytes(s: changes.ToJsonString());
        FoundationSession.RunPublication before = Root(session: session);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeFalse(
                customMessage: changes.ToJsonString());
        error.ShouldNotBeNullOrEmpty();
        Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    internal static void RejectEveryCampMember(FoundationSession session, byte[] baseline)
    {
        JsonObject parsed = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        foreach (string[] path in MemberPaths(node: Camp(root: parsed), prefix: []))
        {
            RejectEdit(session: session, baseline: baseline, edit: root =>
                    _ = Parent(root: root, path: path).Remove(propertyName: path[^1]));
            if (Parent(root: parsed, path: path)[path[^1]] is not null)
            {
                RejectEdit(session: session, baseline: baseline, edit: root =>
                        Parent(root: root, path: path)[path[^1]] = null);
            }
        }
    }

    internal static JsonObject Camp(JsonObject root)
    {
        return root["Camp"].ShouldNotBeNull().AsObject();
    }

    internal static (RunCamp.Status, bool) Apply(FoundationSession session, long sequence, string kind,
            Func<FoundationSession.RunPublication, RunPopulation.Survivor, RunCamp.Prepared> prepare)
    {
        return session.ApplyCampAction(controller: Phase06MeleeTests.Control(), sequence: sequence, kind: kind,
                prepare: prepare);
    }

    private static (RunCamp.Status, bool) Accept(FoundationSession session, long sequence)
    {
        return Apply(session: session, sequence: sequence, kind: "camp-recruit",
                prepare: (current, _) => Accepted(current: current, subject: "event-" + sequence));
    }

    private static RunCamp.Prepared Accepted(FoundationSession.RunPublication current, string subject)
    {
        return new RunCamp.Prepared(status: RunCamp.Status.Accepted, candidate: new RunCamp.Candidate(
                camp: current.Camp.WithEvent(kind: RunCamp.EventKind.Payment, at: current.ElapsedMilliseconds,
                        subject: subject)));
    }

    private static IEnumerable<string[]> MemberPaths(JsonNode node, string[] prefix)
    {
        if (node is JsonObject record)
        {
            foreach ((string key, JsonNode? value) in record)
            {
                string[] path = [.. prefix, key];
                yield return path;
                if (value is not null)
                {
                    foreach (string[] inner in MemberPaths(node: value, prefix: path))
                    {
                        yield return inner;
                    }
                }
            }
        }
        else if (node is JsonArray rows)
        {
            for (int index = 0; index < rows.Count; index++)
            {
                foreach (string[] inner in MemberPaths(node: rows[index].ShouldNotBeNull(),
                        prefix: [.. prefix, "#" + index]))
                {
                    yield return inner;
                }
            }
        }
    }

    private static JsonObject Parent(JsonObject root, string[] path)
    {
        JsonNode current = Camp(root: root);
        foreach (string segment in path[..^1])
        {
            current = segment.StartsWith(value: '#')
                    ? current.AsArray()[int.Parse(s: segment[1..],
                            provider: System.Globalization.CultureInfo.InvariantCulture)].ShouldNotBeNull()
                    : current[segment].ShouldNotBeNull();
        }

        return current.AsObject();
    }

    private static JsonArray Events(JsonObject root)
    {
        return Camp(root: root)["Events"].ShouldNotBeNull().AsArray();
    }

    private static JsonArray Receipts(JsonObject root)
    {
        return root["CampReceipts"].ShouldNotBeNull().AsArray();
    }

    private static JsonArray Receipts(byte[] data)
    {
        return Receipts(root: JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject());
    }
}
