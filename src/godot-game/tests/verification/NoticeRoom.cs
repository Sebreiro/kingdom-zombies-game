using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// A host and its named guests on the wire of the tests. Each of them has the notices that its screen would show. The
/// host is number 1.
/// </summary>
internal sealed class NoticeRoom
{
    /// <summary>Hosts a run that was saved before, or a new one.</summary>
    internal NoticeRoom(SavedRun? saved = null)
    {
        Room = saved is null ? new SurvivorsPublicationTests.Room() : new SurvivorsPublicationTests.Room(saved: saved);
    }

    internal SurvivorsPublicationTests.Room Room { get; }
    internal FoundationCoordinator Host => Room.Host;

    /// <summary>Gets or sets whether the players see the defeat screen.</summary>
    internal bool Lost { get; set; }

    /// <summary>Gets or sets whether the world of the host stands still.</summary>
    internal bool Stopped { get; set; }

    /// <summary>Opens the connection of a player with a name.</summary>
    internal FoundationCoordinator Knock(int sender, string name, string? player = null)
    {
        _ledgers[key: sender] = Ledger();
        return _guests[key: sender] = Room.Knock(sender: sender, player: player ?? name, label: name);
    }

    /// <summary>Lets a player with a name join.</summary>
    internal FoundationCoordinator Enter(int sender, string name, string? player = null)
    {
        FoundationCoordinator guest = Knock(sender: sender, name: name, player: player);
        Pulse(times: 4);
        guest.Ready.ShouldBeTrue();
        return guest;
    }

    /// <summary>Lets every present guest give a sign of life and talk to the host.</summary>
    internal void Pulse(int times = 1, long elapsed = 0)
    {
        for (int time = 0; time < times; time++)
        {
            foreach ((int sender, FoundationCoordinator guest) in _guests)
            {
                guest.Update(elapsedMilliseconds: 500);
                Room.Exchange(sender: sender, guest: guest, elapsed: elapsed);
            }
        }
    }

    /// <summary>Lets the notices of the players who are there read and end.</summary>
    internal void Pass()
    {
        foreach (int peer in _guests.Keys.Prepend(element: 1))
        {
            _ = Read(peer: peer);
        }

        for (int second = 0; second < 7; second++)
        {
            Room.Time += 1000;
            Room.Host.Update(elapsedMilliseconds: 1000);
            Pulse();
            foreach (int peer in _guests.Keys.Prepend(element: 1))
            {
                _ = Read(peer: peer);
            }
        }
    }

    /// <summary>Lets a guest say goodbye. Its own notices stay readable.</summary>
    internal void Leave(int sender)
    {
        Room.Leave(sender: sender);
        Silence(sender: sender);
        Pulse();
    }

    /// <summary>Takes a guest off the wire without a goodbye.</summary>
    internal void Silence(int sender)
    {
        _gone[key: sender] = _guests[key: sender];
        _guests.Remove(key: sender).ShouldBeTrue();
    }

    /// <summary>Gets what a player reads in this frame.</summary>
    internal string[] Read(int peer = 1)
    {
        NoticeLedger ledger = _ledgers[key: peer];
        FoundationCoordinator coordinator = peer == 1 ? Host : _guests.GetValueOrDefault(key: peer) ?? _gone[key: peer];
        SessionNotices.Step(coordinator: coordinator, ledger: ledger, copy: _copy, now: Room.Time, lost: Lost,
                stopped: Stopped);
        return [.. ledger.Show(place: NoticePlace.Stack, width: 272, now: Room.Time).Select(selector: row =>
                row.Text)];
    }

    private readonly FoundationCampCopy _copy = CampClockTests.Copy();
    private readonly SortedDictionary<int, FoundationCoordinator> _guests = [];
    private readonly Dictionary<int, FoundationCoordinator> _gone = [];
    private readonly Dictionary<int, NoticeLedger> _ledgers = new() { [key: 1] = Ledger() };

    private static NoticeLedger Ledger()
    {
        return new NoticeLedger(measure: text => text.Length * 8);
    }
}
