using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Holds one run, one save folder and a service whose worker is a list that the test empties by hand. Nothing here
/// waits for time.
/// </summary>
internal sealed class SaveServiceBench : IDisposable
{
    /// <summary>Deletes the folder.</summary>
    public void Dispose()
    {
        SaveListTests.Clear(folder: Folder);
    }

    /// <summary>The length of a day of <see cref="ShortDays"/> with its night.</summary>
    internal const long DayLength = 120_000;

    internal SaveServiceBench(FoundationSession? session = null)
    {
        Session = session ?? SaveStoreTests.Started();
        Store = new SaveStore(directory: Folder, publish: (temporary, target) =>
        {
            Publish(arg1: temporary, arg2: target);
            Published(obj: target);
        });
        Service = new SaveService(store: Store, release: "0.1.0", unixSeconds: () => Clock++, run: Work.Enqueue,
                log: Log.Add);
        Run = Named(name: "Second summer");
    }

    internal string Folder { get; } = SaveStoreTests.Folder();
    internal SaveStore Store { get; }
    internal SaveService Service { get; }
    internal FoundationSession Session { get; }
    internal OpenRun Run { get; set; }

    /// <summary>Gets the jobs that were given to the worker and did not run yet.</summary>
    internal Queue<Action> Work { get; } = [];

    /// <summary>Gets the texts that the service logged.</summary>
    internal List<string> Log { get; } = [];

    internal long Clock { get; set; } = 1_800_000_000;

    /// <summary>Gets or sets how a finished file gets its name, so a test can let a save fail.</summary>
    internal Action<string, string> Publish { get; set; } = File.Move;

    /// <summary>Gets or sets what happens right after a file got its name.</summary>
    internal Action<string> Published { get; set; } = _ => { };

    /// <summary>
    /// Starts a run with a day of 90 s, a night of 30 s and no attack before night 9. Without
    /// <paramref name="saves"/> a dawn writes nothing.
    /// </summary>
    internal static FoundationSession ShortDays(bool saves = true)
    {
        return FoundationSession.CreateFromResources(sessionId: "short-days", playerId: "player", actorId: "actor",
                secret: "short-days", read: (path, limit) =>
                {
                    byte[] bytes = SurvivorsLoadTests.Resource(path: path, limit: limit);
                    JsonNode root = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull();
                    if (path is "content/config/time.json")
                    {
                        root["daylightSeconds"] = 90;
                        root["nightSeconds"] = 30;
                        root["openingWaveFreeDays"] = 8;
                        root["firstScheduledNight"] = 9;
                    }
                    else if (path is "content/config/session-save.json" && !saves)
                    {
                        root["saves"].ShouldNotBeNull()["autosaveTriggers"] = new JsonArray();
                    }
                    else
                    {
                        return bytes;
                    }

                    return Encoding.UTF8.GetBytes(s: root.ToJsonString());
                });
    }

    /// <summary>Gives a run of this bench under another name.</summary>
    internal OpenRun Named(string name)
    {
        return new OpenRun
        {
            RunId = SaveStoreTests.RunId,
            Name = OpenRun.Fit(name: name),
            Hosted = false,
            Settings = RunSettings.From(documents: Session.Documents),
        };
    }

    internal SaveAnswer Save(SaveKind kind = SaveKind.Manual, Action<SaveReason?>? ended = null)
    {
        return Service.Save(session: Session, run: Run, kind: kind, ended: ended);
    }

    internal void Step()
    {
        Service.Step(session: Session, run: Run);
    }

    /// <summary>Lets the worker do one job and gives the result to the main thread.</summary>
    internal void Settle()
    {
        Work.Dequeue()();
        Step();
    }

    /// <summary>Lets the next saves fail, or lets them work again.</summary>
    internal void Fail(Exception? error)
    {
        Publish = error is null ? File.Move : (_, _) => throw error;
    }

    /// <summary>Gives the names of the files of the run.</summary>
    internal string[] Names()
    {
        string folder = Path.Combine(path1: Folder, path2: SaveStoreTests.RunId);
        return Directory.Exists(path: folder) ? [.. Directory.EnumerateFiles(path: folder).Select(
                selector: path => Path.GetFileName(path: path)).Order(comparer: StringComparer.Ordinal)] : [];
    }

    /// <summary>Gives a line with name and check sum for each file.</summary>
    internal string[] Bytes()
    {
        return SaveStoreTests.Bytes(folder: Folder);
    }

    /// <summary>Gives the content of the last good save.</summary>
    internal byte[] LastBody()
    {
        return Store.Read(entry: Service.Report.Last.ShouldNotBeNull()).ToBody();
    }

    /// <summary>Gives the content that a save of this moment would have.</summary>
    internal byte[] Moment()
    {
        return SaveStoreTests.Pinned(session: Session).ToBody();
    }
}
