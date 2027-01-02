using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Captures and restores the run snapshot document of one <see cref="FoundationSession"/> under its lock:
/// the publication, the held intents and every request receipt.
/// </summary>
internal sealed class SessionPersistence
{
    internal SessionPersistence(FoundationSession owner)
    {
        _owner = owner;
    }

    /// <summary>Gets or sets which survivor each player of the run had last. It is written under the lock.</summary>
    internal SessionLinks Links { get; set; } = SessionLinks.Empty;

    internal byte[] CaptureRunSnapshot()
    {
        return RunSnapshotCodec.Encode(document: Pin()());
    }

    /// <summary>
    /// Keeps this moment of the run: the publication, which never changes, and copies of the held movements and the
    /// receipts. The result builds the document later and on any thread, while the run goes on.
    /// </summary>
    internal Func<RunSnapshotDocument> Pin()
    {
        lock (Gate)
        {
            _owner.Roster.RequireActive();
            return PinRunDocument();
        }
    }

    internal bool TryRestoreRunSnapshot(ReadOnlySpan<byte> data, out string? error)
    {
        lock (Gate)
        {
            if (!Active)
            {
                error = "FOUNDATION_CLOSED";
                return false;
            }

            try
            {
                (RunSnapshotDocument document, RunPublication candidate) =
                        RunSnapshotCodec.Decode(data: data, definitions: Publication.Definitions);
                InstallRunDocument(document: document, candidate: candidate);
                error = null;
                return true;
            }
            catch (Exception failure) when (failure is InvalidDataException or JsonException or ArgumentException
                    or OverflowException)
            {
                error = failure is InvalidDataException ? failure.Message : "RUN_SNAPSHOT_DOCUMENT " + failure.Message;
                return false;
            }
        }
    }

    private readonly FoundationSession _owner;
    private Lock Gate => _owner.Gate;
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents
    {
        get => _owner.Intents;
        set => _owner.Intents = value;
    }
    private Dictionary<string, (long generation, long sequence, FoodStatus status)> FoodRequests
    {
        get => _owner.FoodRequests;
        set => _owner.FoodRequests = value;
    }
    private Dictionary<(string id, long generation), (long sequence, CombatStatus status)> AttackRequests
    {
        get => _owner.AttackRequests;
        set => _owner.AttackRequests = value;
    }
    private Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> CampRequests
    {
        get => _owner.CampRequests;
        set => _owner.CampRequests = value;
    }
    private ref ImmutableDictionary<(string binding, long epoch), SuccessionAck> RespawnReceipts =>
            ref _owner.RespawnReceipts;
    private RunPublication Publication { get => _owner.Publication; set => _owner.Publication = value; }
    private bool Active => _owner.Active;

    private Func<RunSnapshotDocument> PinRunDocument()
    {
        SnapshotIntentData[] intents = [.. Intents.OrderBy(keySelector: entry => entry.Key,
                comparer: StringComparer.Ordinal).Select(selector: entry => new SnapshotIntentData
                {
                    BindingId = entry.Key, Generation = entry.Value.generation, Sequence = entry.Value.intent.Sequence,
                    Direction = entry.Value.intent.Direction, Sprint = entry.Value.intent.Sprint,
                    Look = entry.Value.intent.Look,
                })];
        SnapshotFoodReceiptData[] food = [.. FoodRequests.OrderBy(keySelector: entry => entry.Key,
                comparer: StringComparer.Ordinal).Select(selector: entry => new SnapshotFoodReceiptData
                {
                    BindingId = entry.Key, Generation = entry.Value.generation, Sequence = entry.Value.sequence,
                    Status = entry.Value.status,
                })];
        SnapshotAttackReceiptData[] attacks = [.. AttackRequests.OrderBy(keySelector: entry => entry.Key.id,
                comparer: StringComparer.Ordinal).ThenBy(keySelector: entry => entry.Key.generation)
                .Select(selector: entry => new SnapshotAttackReceiptData
                {
                    Id = entry.Key.id, Generation = entry.Key.generation, Sequence = entry.Value.sequence,
                    Status = entry.Value.status,
                })];
        SnapshotRespawnReceiptData[] respawns = [.. RespawnReceipts.OrderBy(keySelector: entry => entry.Key.binding,
                comparer: StringComparer.Ordinal).ThenBy(keySelector: entry => entry.Key.epoch)
                .Select(selector: entry => new SnapshotRespawnReceiptData
                {
                    BindingId = entry.Key.binding, Epoch = entry.Key.epoch, Sequence = entry.Value.Sequence,
                    Status = entry.Value.Status,
                })];
        SnapshotCampReceiptData[] camp = [.. CampRequests.OrderBy(keySelector: entry => entry.Key,
                comparer: StringComparer.Ordinal).Select(selector: entry => new SnapshotCampReceiptData
                {
                    BindingId = entry.Key, Generation = entry.Value.generation, Sequence = entry.Value.sequence,
                    Kind = entry.Value.kind, Status = entry.Value.status,
                })];
        SnapshotItemReceiptData[] items = _owner.ItemActions.CaptureReceipts();
        SnapshotLinkData[] links = Links.Capture();
        RunPublication root = Publication;
        return () => RunSnapshotCodec.Capture(root: root, intents: intents, foodReceipts: food,
                attackReceipts: attacks, respawnReceipts: respawns, itemReceipts: items, campReceipts: camp,
                links: links);
    }

    private void InstallRunDocument(RunSnapshotDocument document, RunPublication candidate)
    {
        Dictionary<string, (long generation, FoundationHeldIntent intent)> intents = document.Intents.ToDictionary(
                keySelector: row => row.BindingId,
                elementSelector: row => (row.Generation, new FoundationHeldIntent(sequence: row.Sequence,
                        direction: row.Direction, sprint: row.Sprint, look: row.Look)),
                comparer: StringComparer.Ordinal);
        Dictionary<string, (long generation, long sequence, FoodStatus status)> food =
                document.FoodReceipts.ToDictionary(keySelector: row => row.BindingId,
                        elementSelector: row => (row.Generation, row.Sequence, row.Status),
                        comparer: StringComparer.Ordinal);
        Dictionary<(string id, long generation), (long sequence, CombatStatus status)> attacks =
                document.AttackReceipts.ToDictionary(keySelector: row => (row.Id, row.Generation),
                        elementSelector: row => (row.Sequence, row.Status));
        ImmutableDictionary<(string binding, long epoch), SuccessionAck> respawns =
                document.RespawnReceipts.ToImmutableDictionary(keySelector: row => (row.BindingId, row.Epoch),
                        elementSelector: row => new SuccessionAck(sequence: row.Sequence, status: row.Status));
        Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> camp =
                document.CampReceipts.ToDictionary(keySelector: row => row.BindingId,
                        elementSelector: row => (row.Generation, row.Sequence, row.Kind, row.Status),
                        comparer: StringComparer.Ordinal);
        _owner.ItemActions.RestoreReceipts(receipts: document.ItemReceipts);
        Intents = intents;
        FoodRequests = food;
        CampRequests = camp;
        AttackRequests = attacks;
        RespawnReceipts = respawns;
        Links = SessionLinks.Restore(rows: document.Links);
        _owner.Revisions.ForgetTrials();
        Publication = candidate;
    }
}
