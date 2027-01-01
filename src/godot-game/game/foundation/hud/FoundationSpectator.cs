using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Hud;

/// <summary>Owns only presentation rights, explicit spectator choices and verified camera transitions.</summary>
internal sealed class FoundationSpectator
{
    /// <summary>Runtime logical pixels drawn per world unit.</summary>
    internal const int PixelsPerUnit = 16;

    /// <summary>
    /// Integer scale from authored map art to runtime pixels: DT-09 and world/map.json author 8 px/u, and 8 × 2 = 16.
    /// </summary>
    internal const int AuthoredArtScale = 2;

    /// <summary>Half of the 1280 px reference viewport width.</summary>
    internal const int HalfViewportPixels = 640;

    /// <summary>
    /// The Godot copy of the Core travel limit (DT-09 edges ±320 u), which Godot cannot reference because Core types
    /// are internal; the value must equal the Core constant.
    /// </summary>
    internal const long TravelLimitSubunits = 320_000;

    internal FoundationSpectator(FoundationCampCopy copy)
    {
        Copy = copy;
        _notice = new EntryNotice(copy: copy);
    }

    /// <summary>
    /// The camera centre limit in world pixels: the travel limit minus the half viewport the zoom leaves (4 864).
    /// </summary>
    internal static double CameraLimitPixels => (TravelLimitSubunits * PixelsPerUnit / 1000)
            - (HalfViewportPixels / WorldCamera.Zoom);

    /// <summary>Gets the texts of the game.</summary>
    internal FoundationCampCopy Copy { get; }

    internal bool CanDrive { get; private set; }
    internal bool Visible { get; private set; }
    internal bool CanRespawn => Visible && _deathEpoch > 0 && _deathStatus is "Ready" && _pending is null;

    /// <summary>
    /// Gets whether this player never had a survivor and gets the next free one. There is nothing to press.
    /// </summary>
    internal bool Waiting => Visible && _waiting;

    /// <summary>
    /// Gets where the focus goes when the card opens. Respawn is never the choice, so an Enter that was meant for
    /// something else takes no survivor. A player who waits has no Respawn and starts at the first button.
    /// </summary>
    internal SpectatorChoice FirstChoice => Teammates.IsEmpty ? SpectatorChoice.Card
            : Waiting ? SpectatorChoice.Previous : SpectatorChoice.Next;
    internal bool Pending => _pending.HasValue;
    internal string Status => Pending && _deathStatus is not "Waiting" ? Copy.Text(id: "spectator.requesting")
            : _deathStatus switch
            {
                "Early" => Copy.Text(id: "spectator.shortly"),
                "Waiting" or "Defeated" => Copy.Text(id: "spectator.waiting"),
                _ => "",
            };
    internal long DeathEpoch => _deathEpoch;

    /// <summary>
    /// Gets or sets how far the middle of the screen lies right of the camera position, in world pixels. It is above
    /// zero in a view wider than 16:9.
    /// </summary>
    internal double Aside { get; set; }
    internal double? Camera { get; private set; }
    internal bool Smoothing => _handover.HasValue;
    internal ImmutableArray<SpectatorTeammate> Teammates { get; private set; } = [];
    internal SpectatorTeammate? Followed { get; private set; }
    internal string FollowNotice { get; private set; } = "";

    /// <summary>Gets the sentence about the control that this player has just got, or an empty text.</summary>
    internal string TransferNotice => _notice.Text;

    /// <summary>Sets whether a page needs the place of the sentence, see <see cref="EntryNotice.Held"/>.</summary>
    internal bool NoticeHeld
    {
        set => _notice.Held = value;
    }

    /// <summary>
    /// Follows the control of this player. <paramref name="entry"/> is what the player got at the entry into the run,
    /// or null for the host of a new run.
    /// </summary>
    internal void Observe(FoundationRunReadback? readback, string binding, long now, double center, double span,
            EntryKind? entry = null)
    {
        if (readback is null)
        {
            HoldUnavailable(center: center);
            return;
        }

        if (!StringComparer.Ordinal.Equals(x: _session, y: readback.Roster.SessionId))
        {
            Clear();
            _session = readback.Roster.SessionId;
        }

        if (!readback.Views.TryGetValue(key: "status", value: out FoundationRunView? current))
        {
            HoldUnavailable(center: center);
            return;
        }

        if (current.Revision < _revision)
        {
            return;
        }

        _revision = current.Revision;
        JsonElement data = current.Header;
        if (readback.World is { } world)
        {
            _origin = world.GetProperty(propertyName: "OriginX").GetInt64();
        }

        if (current.Epoch > 0)
        {
            ObserveLive(readback: readback, view: current, binding: binding, now: now, center: center, span: span,
                    entry: entry);
        }
        else
        {
            ObserveDead(readback: readback, data: data, binding: binding, now: now, center: center);
        }
    }

    internal void Clear()
    {
        _session = "";
        _revision = -1;
        _origin = 0;
        _generation = 0;
        _deathEpoch = 0;
        _deathStatus = "";
        _waiting = false;
        _held = 0;
        _pending = null;
        _handover = null;
        _notice.Clear();
        CanDrive = false;
        Visible = false;
        Camera = null;
        Teammates = [];
        Followed = null;
        FollowNotice = "";
        _known.Clear();
    }

    internal bool BeginRequest(long epoch, long sequence)
    {
        if (!CanRespawn || sequence <= 0 || epoch != _deathEpoch)
        {
            return false;
        }

        _pending = sequence;
        return true;
    }

    internal bool Cycle(bool previous)
    {
        if (!Visible || Teammates.IsEmpty)
        {
            return false;
        }

        int old = Followed is null ? -1 : Teammates.IndexOf(item: Followed);
        int index = old < 0 ? (previous ? Teammates.Length - 1 : 0)
                : (old + (previous ? -1 : 1) + Teammates.Length) % Teammates.Length;
        return Follow(choice: Teammates[index]);
    }

    internal bool Follow(SpectatorTeammate choice)
    {
        if (!Visible || !Teammates.Contains(item: choice))
        {
            return false;
        }

        Followed = choice;
        FollowNotice = "";
        return true;
    }

    internal void RememberVisible(double center, double span)
    {
        if (!CanDrive && !Visible || span <= 0)
        {
            return;
        }

        double left = center - span / 2;
        double right = center + span / 2;
        foreach ((double a, double b) in _known.ToArray())
        {
            if (right >= a && left <= b)
            {
                left = Math.Min(val1: left, val2: a);
                right = Math.Max(val1: right, val2: b);
                _ = _known.Remove(item: (a, b));
            }
        }

        _known.Add(item: (left, right));
    }

    private readonly EntryNotice _notice;
    private readonly List<(double left, double right)> _known = [];
    private string _session = "";
    private long _revision = -1;
    private long _origin;
    private long _generation;
    private long _deathEpoch;
    private string _deathStatus = "";

    /// <summary>Whether the card belongs to a player who never had a survivor.</summary>
    private bool _waiting;
    private double _held;
    private long? _pending;
    private (double from, double to, long at)? _handover;

    private void ObserveLive(FoundationRunReadback readback, FoundationRunView view, string binding, long now,
            double center, double span, EntryKind? entry)
    {
        string survivor = Text(value: view.Header, field: "SurvivorId");
        if (survivor.Length == 0 || view.Epoch < _generation)
        {
            HoldUnavailable(center: center);
            return;
        }

        Camera = null;
        if (view.Epoch != _generation && (_deathEpoch > 0 || _waiting))
        {
            if (Pose(world: readback.World, binding: binding, survivor: survivor) is not { } target)
            {
                HoldUnavailable(center: center);
                return;
            }

            Transfer(target: target, now: now, center: center, span: span);
        }

        if (view.Epoch != _generation)
        {
            _notice.Announce(kind: _generation > 0 || _deathEpoch > 0 || entry is EntryKind.Waiting
                    ? EntryKind.Assigned : entry);
        }

        _generation = view.Epoch;
        _deathEpoch = 0;
        _waiting = false;
        _pending = null;
        CanDrive = true;
        Visible = false;
        Teammates = [];
        Followed = null;
        FollowNotice = "";
        _notice.Observe(world: readback.World, survivor: survivor, now: now);
        AdvanceHandover(now: now);
    }

    private void ObserveDead(FoundationRunReadback readback, JsonElement data, string binding, long now, double center)
    {
        long death = data.GetProperty(propertyName: "DeathGeneration").GetInt64();
        if (death == 0 ? !_waiting : death != _deathEpoch)
        {
            long? stand = death > 0 ? null : readback.Roster.Participants.FirstOrDefault(predicate: player =>
                    StringComparer.Ordinal.Equals(x: player.BindingId, y: binding))?.Actor.PositionSubunits;
            StartDeath(data: data, epoch: death, center: stand * PixelsPerUnit / 1000d ?? center);
        }

        _notice.Observe(world: readback.World, survivor: "", now: now);
        CanDrive = false;
        Visible = true;
        _deathStatus = Text(value: data, field: "Status");
        if (_deathStatus is "Ready" && (Number(data: data, field: "OpensAt") is not { } opens
                || data.GetProperty(propertyName: "RootTime").GetInt64() < opens))
        {
            _deathStatus = "Early";
        }

        Teammates = ReadTeammates(data: data, roster: readback.Roster, binding: binding);
        UpdateFollow(world: readback.World);
        if (_pending is { } requested && readback.Feedback is { } receipt && receipt.sequence == requested
                && !receipt.replayed && receipt.status is not ("Assigned" or "Waiting"))
        {
            _pending = null;
        }
    }

    private void StartDeath(JsonElement data, long epoch, double center)
    {
        _deathEpoch = epoch;
        _waiting = epoch == 0;
        _pending = null;
        _handover = null;
        _notice.Clear();
        _notice.Announce(kind: _waiting ? EntryKind.Waiting : null);
        Followed = null;
        FollowNotice = "";
        _held = Number(data: data, field: "DeathX") is { } death ? Clamp(value: Pixels(contact: death))
                : Clamp(value: center);
    }

    private void UpdateFollow(JsonElement? world)
    {
        if (Followed is { } followed)
        {
            SpectatorTeammate? current = Teammates.FirstOrDefault(predicate: choice => choice.Same(other: followed));
            if (current is null)
            {
                FollowNotice = Copy.Format(id: "spectator.gone", arguments: CampCopyArgument.Label(name: "name",
                        value: followed.Label));
                Followed = null;
            }
            else
            {
                Followed = current;
                if (Pose(world: world, binding: current.Binding, survivor: current.Survivor) is { } contact)
                {
                    _held = Clamp(value: contact);
                }
            }
        }

        Camera = _held;
    }

    private void Transfer(double target, long now, double center, double span)
    {
        double from = Clamp(value: center);
        double to = Clamp(value: target);
        double left = Math.Min(val1: from, val2: to) + Aside - span / 2;
        double right = Math.Max(val1: from, val2: to) + Aside + span / 2;
        bool nearby = Math.Abs(value: target - from) <= span / 4;
        if (nearby && _known.Any(predicate: range => range.left <= left && range.right >= right) && from != to)
        {
            _handover = (from, to, now);
        }
        else
        {
            Camera = to;
        }
    }

    private void AdvanceHandover(long now)
    {
        if (_handover is not { } motion)
        {
            return;
        }

        double t = Math.Clamp(value: (now - motion.at) / 250d, min: 0, max: 1);
        Camera = motion.from + (motion.to - motion.from) * t * t * (3 - 2 * t);
        if (t >= 1)
        {
            _handover = null;
        }
    }

    private void HoldUnavailable(double center)
    {
        CanDrive = false;
        Visible = false;
        Camera = Clamp(value: center);
        Teammates = [];
        Followed = null;
    }

    private double? Pose(JsonElement? world, string binding, string survivor)
    {
        if (world is not { } data)
        {
            return null;
        }

        foreach (JsonElement actor in data.GetProperty(propertyName: "Actors").EnumerateArray())
        {
            if (StringComparer.Ordinal.Equals(x: Text(value: actor, field: "Id"), y: survivor)
                    && StringComparer.Ordinal.Equals(x: Text(value: actor, field: "BindingId"), y: binding))
            {
                return Pixels(contact: actor.GetProperty(propertyName: "X").GetDouble());
            }
        }

        return null;
    }

    private double Pixels(double contact)
    {
        return (contact - _origin) * PixelsPerUnit / 1000;
    }

    private static ImmutableArray<SpectatorTeammate> ReadTeammates(JsonElement data, FoundationSnapshot roster,
            string binding)
    {
        ImmutableArray<SpectatorTeammate>.Builder rows = ImmutableArray.CreateBuilder<SpectatorTeammate>();
        foreach (JsonElement row in data.GetProperty(propertyName: nameof(Teammates)).EnumerateArray())
        {
            string key = Text(value: row, field: "BindingId");
            int slot = row.GetProperty(propertyName: "Slot").GetInt32();
            FoundationParticipantState? ready = roster.Participants.FirstOrDefault(predicate: player =>
                    player.Ready && player.Slot == slot && StringComparer.Ordinal.Equals(x: player.BindingId, y: key));
            if (ready is not null && !StringComparer.Ordinal.Equals(x: key, y: binding))
            {
                rows.Add(item: new SpectatorTeammate(binding: key, survivor: Text(value: row, field: "SurvivorId"),
                        slot: slot, label: ready.Label));
            }
        }

        return [.. rows.OrderBy(keySelector: row => row.Slot)];
    }

    private static double Clamp(double value)
    {
        return Math.Clamp(value: value, min: -CameraLimitPixels, max: CameraLimitPixels);
    }

    private static double? Number(JsonElement data, string field)
    {
        JsonElement property = data.GetProperty(propertyName: field);
        return property.ValueKind == JsonValueKind.Null ? null : property.GetDouble();
    }

    private static string Text(JsonElement value, string field)
    {
        return value.GetProperty(propertyName: field).GetString() ?? "";
    }
}
