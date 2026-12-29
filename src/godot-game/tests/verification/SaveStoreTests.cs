using System;
using System.IO;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a run comes back from its file, and that no save is lost whatever goes wrong.</summary>
[Trait("Tier", "1")]
public sealed class SaveStoreTests : IDisposable
{
    /// <summary>
    /// A run of five seconds is written as a manual save. The list shows one run with one save, and the opened run has
    /// the same bytes as the saved one.
    /// </summary>
    [Fact]
    public void Write_OneRun_ReadsBackEqual()
    {
        FoundationSession session = Started();
        var store = new SaveStore(directory: _folder);
        SaveEntry written = store.Write(header: Header(session: session), run: Pinned(session: session));
        string file = Directory.EnumerateFiles(path: _folder, searchPattern: "*",
                searchOption: SearchOption.AllDirectories).ShouldHaveSingleItem();
        file.ShouldBe(expected: Path.Combine(path1: _folder, path2: RunId, path3: "00000001-manual.kzsave"));
        Encoding.ASCII.GetString(bytes: File.ReadAllBytes(path: file)[..8]).ShouldBe(expected: "KZSAVE01");

        RunListing listing = store.List();
        listing.Reason.ShouldBe(expected: SaveReason.None);
        RunEntry run = listing.Runs.ShouldHaveSingleItem();
        run.RunId.ShouldBe(expected: RunId);
        run.Name.ShouldBe(expected: "Second summer");
        SaveEntry save = run.Saves.ShouldHaveSingleItem();
        save.ShouldBe(expected: written);
        save.Loadable.ShouldBeTrue();
        SaveHeader header = save.Header.ShouldNotBeNull();
        header.Release.ShouldBe(expected: "0.1.0");
        (header.Day, header.Night, header.Victory, header.SavedAt).ShouldBe(expected: (1, false, false,
                1_800_000_000));
        FoundationSession opened = Opened(saved: store.Read(entry: save), session: session.Snapshot.SessionId);
        opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>The opened run is a new session of the same run. Its next save stands beside the first one.</summary>
    [Fact]
    public void Write_ASecondSession_KeepsTheRunId()
    {
        FoundationSession session = Started();
        var store = new SaveStore(directory: _folder);
        SaveEntry first = store.Write(header: Header(session: session), run: Pinned(session: session));
        FoundationSession again = Opened(saved: store.Read(entry: first), session: "second-session");
        again.Snapshot.SessionId.ShouldBe(expected: "second-session");
        store.Write(header: Header(session: again), run: Pinned(session: again)).Sequence.ShouldBe(expected: 2);
        RunEntry run = store.List().Runs.ShouldHaveSingleItem();
        run.RunId.ShouldBe(expected: RunId);
        run.Saves.Select(selector: save => (save.Sequence, save.Loadable)).ShouldBe(
                expected: [(2, true), (1, true)]);
    }

    /// <summary>Deletes the folder of the test.</summary>
    public void Dispose()
    {
        if (Directory.Exists(path: _folder))
        {
            Directory.Delete(path: _folder, recursive: true);
        }
    }

    /// <summary>The ID of the run of these tests.</summary>
    internal const string RunId = "0123456789abcdef0123456789abcdef";

    /// <summary>Gives the path of a folder that only one test uses. It is not there yet.</summary>
    internal static string Folder()
    {
        return WorkspacePaths.Temp(purpose: "saves-" + Guid.NewGuid().ToString(format: "N"));
    }

    /// <summary>Takes the present moment of a session as the content of a save.</summary>
    internal static SavedRun Pinned(FoundationSession session)
    {
        return RunPin.Take(session: session).ShouldNotBeNull().Build(settings: RunSettings.From(
                documents: session.Documents));
    }

    /// <summary>Gives the facts of the present moment of a session.</summary>
    internal static SaveHeader Header(FoundationSession session, SaveKind kind = SaveKind.Manual)
    {
        RunPin pin = RunPin.Take(session: session).ShouldNotBeNull();
        return new SaveHeader
        {
            Release = "0.1.0",
            RunId = RunId,
            RunName = "Second summer",
            Kind = kind,
            Day = pin.Day,
            Night = pin.Night,
            Victory = pin.Victory,
            SavedAt = 1_800_000_000,
        };
    }

    /// <summary>Starts an ordinary run from the shipped files and steps it for five seconds.</summary>
    internal static FoundationSession Started()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "first-session", playerId: "player",
                actorId: "actor", secret: "save-store", read: SurvivorsLoadTests.Resource);
        session.Step(elapsedMilliseconds: 5000);
        return session;
    }

    private readonly string _folder = Folder();

    private static FoundationSession Opened(SavedRun saved, string session)
    {
        return RunResume.Open(saved: saved, sessionId: session, playerId: "player", actorId: "actor",
                label: "Player 1");
    }
}
