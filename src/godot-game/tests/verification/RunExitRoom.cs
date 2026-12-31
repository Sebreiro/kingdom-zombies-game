using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Joins a real host with its guests, the real saves and the way out, as the owner of a run does it. One call of
/// <see cref="Frame"/> keeps the order of a frame of the game.
/// </summary>
internal sealed class RunExitRoom : IDisposable
{
    /// <summary>Deletes the save folder.</summary>
    public void Dispose()
    {
        Saves.Dispose();
    }

    internal RunExitRoom()
    {
        Room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        Saves = new SaveServiceBench(session: SurvivorsPublicationTests.Session(coordinator: Room.Host));
        Run = Saves.Run with { Hosted = true };
        _current = Room.Host;
        Exit = new RunExit(save: RunExit.Through(saves: Saves.Service, session: () => _current?.Session,
                run: () => _current is null ? null : Run), close: () =>
                {
                    Closed.Add(item: Room.Time);
                    Recovery?.Ended();
                    Runtime.Retire(current: ref _current, closing: ref _closing);
                }, closed: () => RunExit.Ended(settled: Runtime.Settled(closing: _closing), target: Exit?.Target,
                        saving: Saves.Service.Saving), arrive: Arrived.Add);
        Turn = new RunTurn(runtime: Runtime, saves: Saves.Service, exit: Exit,
                lost: () => Recovery?.Ended());
    }

    internal SurvivorsPublicationTests.Room Room { get; }
    internal SaveServiceBench Saves { get; }
    internal RunExit Exit { get; }

    /// <summary>Gets what remembers the open run, as in the game, or null.</summary>
    internal RunRecovery? Recovery { get; init; }

    /// <summary>Gets the order of a frame, which the game uses too.</summary>
    internal RunTurn Turn { get; }
    internal FoundationRuntimeState Runtime { get; } = new();

    /// <summary>Gets or sets the present run.</summary>
    internal OpenRun Run { get; set; }

    /// <summary>Gets the times at which a session was asked to close.</summary>
    internal List<long> Closed { get; } = [];
    internal List<ExitTarget> Arrived { get; } = [];

    /// <summary>Gets whether both sessions, the present one and all before it, are closed.</summary>
    internal bool Settled => Runtime.Settled(closing: _closing);

    /// <summary>Starts a run of one player while the old session may still close.</summary>
    internal void StartAlone(string runId)
    {
        _current = new FoundationCoordinator(playerId: "host", label: "Host", nowMilliseconds: () => Room.Time);
        _current.Start(host: false, read: SurvivorsLoadTests.Resource);
        Run = Run with { RunId = runId, Hosted = false };
    }

    /// <summary>
    /// Goes on by one frame of the host. <paramref name="works"/> lets the worker of the saves do one job before it.
    /// With <paramref name="broken"/> the step of the world fails, because no clock can hold its time.
    /// </summary>
    internal void Frame(long elapsed, bool works = false, bool broken = false)
    {
        if (works)
        {
            Saves.Work.Dequeue()();
        }

        Room.Time += elapsed;
        Runtime.NowMilliseconds = Room.Time;
        Turn.Step(coordinator: _current, closing: _closing, run: _current is null ? null : Run,
                elapsed: broken ? long.MaxValue : elapsed);
        Turn.Raise();
    }

    private FoundationCoordinator? _current;
    private FoundationCoordinator? _closing;
}
