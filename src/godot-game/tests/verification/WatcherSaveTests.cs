using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a player who only watches breaks no save, and which places in the queue a save may hold.
/// </summary>
[Trait("Tier", "1")]
public sealed class WatcherSaveTests
{
    /// <summary>
    /// A manual save, the save of a dawn and the save of a leaving host are written to the disk and loaded while a
    /// player watches, also before this player has loaded the world.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Save_EachKindWithAWatcher_IsWrittenAndLoads(bool ready)
    {
        FoundationSession session = SaveServiceBench.ShortDays();
        CampDefeatTests.Slay(session: session, victims: [.. session.Population.Candidates().Skip(count: 1).Select(
                selector: survivor => survivor.Id)]);
        string guest = LateJoinBench.Come(session: session, player: "guest", kind: EntryKind.Assigned);
        Watch(session: session, ready: ready);
        using var bench = new SaveServiceBench(session: session);
        bench.Step();
        foreach (SaveKind kind in new[] { SaveKind.Manual, SaveKind.Dawn, SaveKind.Exit })
        {
            if (kind is SaveKind.Dawn)
            {
                CampSafetyTests.StepTo(session: session, elapsed: SaveServiceBench.DayLength);
                bench.Step();
            }
            else
            {
                bench.Save(kind: kind).ShouldBe(expected: SaveAnswer.Started);
            }

            byte[] moment = bench.Moment();
            bench.Settle();
            bench.Log.ShouldBeEmpty();
            SaveEntry entry = bench.Service.Report.Last.ShouldNotBeNull();
            (bench.Service.Report.Stage, entry.Kind, entry.Loadable).ShouldBe(expected:
                    (SaveStage.Done, kind, true));
            bench.LastBody().ShouldBe(expected: moment);
            FoundationSession opened = RunResume.Open(saved: bench.Store.Read(entry: entry), sessionId: "again",
                    playerId: "player", actorId: "actor", label: "Player");
            opened.LocalWorld.elapsedMilliseconds.ShouldBe(expected: session.LocalWorld.elapsedMilliseconds);
            opened.Snapshot.Participants.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "local");
            opened.Publication.Succession.Waiting.ShouldBeEmpty();
            opened.Persistence.Links.Find(player: "guest").ShouldBe(expected: guest);
            session.Publication.Succession.Waiting.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "watcher");
        }

        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-dawn.kzsave", "00000003-exit.kzsave"]);
    }

    /// <summary>
    /// A run with a player who watches is saved and restored without a change, also before this player has loaded the
    /// world. In both runs the next free survivor goes to it.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Restore_WithAWatcher_KeepsTheRunAndTheQueue(bool ready)
    {
        (FoundationSession session, string guest, _) = Watched(ready: ready);
        CampOrderTests.RoundTrip(session: session);
        FoundationSession restored = CampDefeatTests.Away();
        restored.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        foreach (FoundationSession run in new[] { session, restored })
        {
            run.Step(elapsedMilliseconds: 1000);
            run.Publication.Succession.Waiting.ShouldHaveSingleItem().Epoch.ShouldBe(
                    expected: SuccessionWait.NeverControlled);
            run.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
            run.Population.FindLease(bindingId: "watcher").ShouldNotBeNull().SurvivorId.ShouldBe(expected: guest);
        }

        restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>
    /// The body of a save with a player who watches opens like any other. The loaded run has only its host and nobody
    /// waits. The run remembers the survivor of the guest. The watcher had none, so only what it had before stays.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Save_WithAWatcher_OpensWithoutIt(bool known)
    {
        (FoundationSession session, string guest, string dead) = Watched(ready: !known, known: known);
        long position = session.Publication.Succession.DrawPosition;
        position.ShouldBeGreaterThan(expected: 0);
        FoundationSession opened = RunResumeTests.Open(session: session);
        opened.Snapshot.Participants.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "local");
        opened.Publication.Succession.Waiting.ShouldBeEmpty();
        opened.Publication.Succession.DrawPosition.ShouldBe(expected: position);
        opened.Persistence.Links.Find(player: "guest").ShouldBe(expected: guest);
        opened.Persistence.Links.Find(player: "watcher").ShouldBe(expected: known ? dead : null);
    }

    /// <summary>
    /// A place in the queue without a death belongs to a player who is there and never had a survivor, once, with its
    /// own number and a time of this run. Every other one is refused, and so is a player without any place.
    /// </summary>
    [Theory]
    [InlineData("lease", "WAITING_SUCCESSOR")]
    [InlineData("death", "WAITING_SUCCESSOR")]
    [InlineData("nobody", "WAITING_SUCCESSOR")]
    [InlineData("number", "WAITING_SUCCESSOR")]
    [InlineData("future", "WAITING_SUCCESSOR")]
    [InlineData("before the start", "WAITING_SUCCESSOR")]
    [InlineData("twice", "WAITING_SUCCESSOR")]
    [InlineData("no ticket", "PARTICIPATION")]
    public void Restore_WrongTicketOfAWatcher_IsRefused(string fault, string problem)
    {
        FoundationSession session = CampDefeatTests.Away();
        _ = LateJoinBench.Come(session: session, player: "guest", kind: EntryKind.Assigned);
        string fallen = LateJoinBench.Come(session: session, player: "fallen", kind: EntryKind.Assigned);
        CampDefeatTests.Slay(session: session, victims: [.. session.Population.Candidates().Select(
                selector: survivor => survivor.Id), fallen]);
        Watch(session: session, ready: true);
        byte[] good = session.CaptureRunSnapshot();
        JsonObject run = JsonNode.Parse(utf8Json: good).ShouldNotBeNull().AsObject();
        JsonArray tickets = run["Succession"].ShouldNotBeNull()["Waiting"].ShouldNotBeNull().AsArray();
        JsonNode ticket = tickets.ShouldHaveSingleItem().ShouldNotBeNull();
        void Add(string binding, int slot)
        {
            JsonNode copy = ticket.DeepClone();
            copy["BindingId"] = binding;
            copy["Slot"] = slot;
            tickets.Add(item: copy);
        }

        switch (fault)
        {
            case "lease":
                Add(binding: "guest", slot: 2);
                break;
            case "death":
                Add(binding: "fallen", slot: 3);
                break;
            case "nobody":
                Add(binding: "nobody", slot: 4);
                break;
            case "number":
                ticket["Slot"] = 1;
                break;
            case "future":
                ticket["At"] = session.LocalWorld.elapsedMilliseconds + 1;
                break;
            case "before the start":
                ticket["At"] = -1;
                break;
            case "twice":
                Add(binding: "watcher", slot: 4);
                break;
            default:
                tickets.Clear();
                break;
        }

        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: run.ToJsonString()), error: out string? error)
                .ShouldBeFalse();
        error.ShouldBe(expected: "RUN_SNAPSHOT_" + problem);
        session.CaptureRunSnapshot().ShouldBe(expected: good);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// The run is lost while a player watches, by the main building or by the last death. Nobody waits any more, and
    /// the run is still saved and restored without a change.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Restore_LostRunWithAWatcher_KeepsTheRun(bool building)
    {
        (FoundationSession session, string guest, _) = Watched(ready: true);
        if (building)
        {
            CampDefeatTests.Batter(session: session, health: 0);
        }
        else
        {
            CampDefeatTests.Slay(session: session, victims: [guest, SurvivorsMeleeTests.Owner]);
        }

        session.Publication.Campaign.Ended.ShouldBeTrue();
        session.Publication.Succession.Waiting.ShouldBeEmpty();
        session.Snapshot.Participants.Length.ShouldBe(expected: 3);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// Gives a run in which only the host and one guest have a survivor and a third player watches. The guest got its
    /// survivor by a draw. A watcher that the run knows had one of the dead survivors before.
    /// </summary>
    private static (FoundationSession session, string guest, string dead) Watched(bool ready, bool known = false)
    {
        FoundationSession session = CampDefeatTests.Away();
        string guest = LateJoinBench.Come(session: session, player: "guest", kind: EntryKind.Assigned);
        string[] free = [.. session.Population.Candidates().Select(selector: survivor => survivor.Id)];
        CampDefeatTests.Slay(session: session, victims: free);
        if (known)
        {
            SurvivorsDeathTests.Remember(session: session, player: "watcher", survivor: free[0]);
        }

        Watch(session: session, ready: ready);
        return (session, guest, free[0]);
    }

    /// <summary>Lets a player in when nobody is free.</summary>
    private static void Watch(FoundationSession session, bool ready)
    {
        session.AddParticipant(bindingId: "watcher", playerId: "watcher", actorId: "watcher-actor", label: "watcher")
                .ShouldBeTrue();
        if (ready)
        {
            session.MarkReady(bindingId: "watcher").ShouldBeTrue();
        }

        SessionEntry.Of(session: session, bindingId: "watcher").ShouldBe(expected: EntryKind.Waiting);
        session.Population.FindLease(bindingId: "watcher").ShouldBeNull();
    }
}
