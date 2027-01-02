using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

/// <summary>The local player's run requests, their sequence numbers and the feedback their results leave.</summary>
internal sealed class FoundationRunRequests
{
    internal FoundationRunRequests(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    /// <summary>Gets or sets the newest result; each one also joins <see cref="RecentReceipts"/>.</summary>
    internal (long sequence, string kind, string status, bool replayed)? RunActionFeedback
    {
        get;
        set
        {
            field = value;
            RecentReceipts = value is { } receipt ? [.. RecentReceipts.TakeLast(count: 7), receipt] : [];
        }
    }

    /// <summary>
    /// Gets the last eight results, oldest first, for the diagnostics: several requests can finish between two frames,
    /// and the newest result alone would hide the others.
    /// </summary>
    internal ImmutableArray<(long sequence, string kind, string status, bool replayed)> RecentReceipts
    {
        get;
        private set;
    } = [];

    /// <summary>
    /// Gets the newest result of a priced camp command (FoundationCampProtocol.ActionKinds): the camp window resolves
    /// its request in flight from this slot, so a newer non-camp result in the same frame (a Stash-tab select) never
    /// hides the camp command's own outcome (07-29 1C2-IN-01).
    /// </summary>
    internal (long sequence, string kind, string status, bool replayed)? CampActionFeedback { get; set; }

    /// <summary>
    /// Gets or sets the notice of the last refused attack, shove or food use. The hand is "left" or "right" when the
    /// host refused the attack of that hand; it is null for an attack of the whole body, a draw of the bow, a shove and
    /// food. The text is empty for a request that the host rejected without a reason; the HUD then finds the reason in
    /// the state of the survivor or shows nothing.
    /// </summary>
    internal (long epoch, long at, string kind, string status, string? hand)? ActionHudFeedback { get; set; }
    internal (long epoch, long at, string kind, string status)? VitalsHudFeedback { get; set; }
    internal (long sequence, string status, bool replayed)? RunReceipt => RunActionFeedback is { } receipt
            ? (receipt.sequence, receipt.status, receipt.replayed) : null;
    internal long Sequence
    {
        get => _sequence;
        set
        {
            _sequence = value;
            _released = default;
        }
    }

    internal bool Submit(int direction)
    {
        return SubmitRunMotion(direction: direction, sprint: false, jump: false);
    }

    /// <summary>
    /// Holds a movement. The look is the side the survivor faces, -1 or 1; 0 faces the direction of travel.
    /// </summary>
    internal bool SubmitRunMotion(int direction, bool sprint, bool jump, int look = 0)
    {
        return direction is >= -1 and <= 1 && look is >= -1 and <= 1 && SubmitRunAction(kind: "move",
                request: JsonSerializer.SerializeToElement(value: new
                {
                    Direction = direction,
                    Sprint = sprint,
                    Jump = jump,
                    Look = look,
                })) is
        {
            status: "Pending" or "Accepted" or "Overloaded" or "InsufficientStamina"
                    or "Airborne"
        };
    }

    /// <summary>
    /// Draws the bow toward the aim or moves the aim of the running draw; without an aim it lets the string down.
    /// </summary>
    internal (long sequence, string status)? SubmitDraw((decimal x, decimal y)? aim)
    {
        return SubmitRunAction(kind: "draw", request: JsonSerializer.SerializeToElement(value: new
        {
            Drawn = aim.HasValue,
            AimX = aim?.x,
            AimY = aim?.y,
        }));
    }

    /// <summary>Shows everybody that the survivor opens or closes its bag; it changes no item.</summary>
    internal (long sequence, string status)? SubmitBag(bool open)
    {
        return SubmitRunAction(kind: "bag", request: JsonSerializer.SerializeToElement(value: new { Open = open }));
    }

    internal (long sequence, string status)? SubmitRunAction(string kind, JsonElement request)
    {
        if (!Ready || LocalActor is not { } actor || LocalRunControl is not { } control)
        {
            return null;
        }

        long epoch = kind is "respawn" ? control.deathGeneration : control.generation;
        if (epoch <= 0)
        {
            return null;
        }

        long sequence = checked(++_sequence);
        if (kind is "attack")
        {
            RememberHand(sequence: sequence, request: request);
        }

        string survivor = kind is "respawn" ? "" : control.survivorId;
        FoundationEnvelope envelope = RunActionEnvelope(actor: actor, kind: kind, sequence: sequence,
                survivor: survivor, epoch: epoch, request: request);
        if (Session is not null)
        {
            if (kind is "respawn")
            {
                Router.RespawnPoll.Add(item: (0, envelope));
                return (sequence, "Pending");
            }

            (string status, bool replayed, long revision) outcome = Access.DispatchBoundRunAction(sender: 0,
                    key: (survivor, epoch, sequence), kind: kind, request: request);
            if (kind is "move")
            {
                Router.ObserveRunMovement(binding: BindingId, player: PlayerId, actor: actor.ActorId,
                        sequence: sequence, request: request, status: outcome.status);
            }

            RunActionFeedback = (sequence, kind, outcome.status, outcome.replayed);
            RememberCampFeedback(sequence: sequence, kind: kind, status: outcome.status, replayed: outcome.replayed);
            RememberHudFeedback(epoch: epoch, kind: kind, status: outcome.status, replayed: outcome.replayed,
                    sequence: sequence);
            return (sequence, outcome.status);
        }

        Link.Send(peer: 1, envelope: envelope);
        return (sequence, "Pending");
    }

    internal void MissingQuickFood()
    {
        if (LocalRunControl is { generation: > 0 } control)
        {
            RememberHudFeedback(epoch: control.generation, kind: "food", status: "StaleFood", replayed: false,
                    sequence: 0);
        }
    }

    internal bool RequestRunWindows(long? ownGrid, long? externalGrid)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } || ownGrid is <= 0 || externalGrid is <= 0)
        {
            return false;
        }

        if (IsHost)
        {
            if (Access.ReadBoundRunViews(sender: 0, ownGrid: ownGrid, externalGrid: externalGrid) is not { } capture
                    || !FoundationRunRouter.MatchesWindow(views: capture.views, scope: "own", requested: ownGrid)
                    || !FoundationRunRouter.MatchesWindow(views: capture.views, scope: "external",
                            requested: externalGrid))
            {
                return false;
            }

            _localOwnGrid = ownGrid;
            _localExternalGrid = externalGrid;
            return true;
        }

        return SubmitRunAction(kind: "window", request: JsonSerializer.SerializeToElement(
                value: new { OwnGrid = ownGrid, ExternalGrid = externalGrid })).HasValue;
    }

    internal bool RequestRunWorkspace(ImmutableArray<long> own, ImmutableArray<long> external)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } || !FoundationRunRouter.ValidIds(ids: own)
                || !FoundationRunRouter.ValidIds(ids: external))
        {
            return false;
        }

        if (IsHost)
        {
            _localOwnWindows = own;
            _localExternalWindows = external;
            return true;
        }

        return SubmitRunAction(kind: "workspace", request: JsonSerializer.SerializeToElement(value: new
        {
            Own = own,
            External = external,
        })).HasValue;
    }

    internal bool RequestNearbyPage(int page)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } control || page < 1)
        {
            return false;
        }

        if (IsHost)
        {
            _localNearby = (control.generation, page);
            return true;
        }

        return SubmitRunAction(kind: "nearby-page", request: JsonSerializer.SerializeToElement(
                value: new { Page = page })).HasValue;
    }

    /// <summary>
    /// Lets go of everything that the host still holds for this player: movement, bow, bag, target, bag windows and the
    /// page of the things nearby. The screen of a guest forgets all of it when its host falls silent, and the
    /// connection may still stand, so the host would hold it on. The messages keep their order, so the host takes them
    /// before everything that the player presses after the silence. Without a connection the host has ended it by
    /// itself. Nobody pressed these releases, so no answer to one takes the place of the answer to a real press.
    /// </summary>
    internal void LetGo()
    {
        if (IsHost || Link.Connection?.Connected != true || LocalRunControl is not { generation: > 0 })
        {
            return;
        }

        long before = _sequence;
        _ = SubmitRunMotion(direction: 0, sprint: false, jump: false);
        _ = SubmitDraw(aim: null);
        _ = SubmitBag(open: false);
        if (_owner.ReadRunRender()?.Views.GetValueOrDefault(key: "nearby") is { } nearby
                && nearby.Header.GetProperty(propertyName: "SelectedToken").GetInt64() is > 0 and long token)
        {
            _ = SubmitRunAction(kind: "close", request: JsonSerializer.SerializeToElement(value:
                    new { Token = token }));
        }

        _ = RequestRunWorkspace(own: [], external: []);
        _ = RequestNearbyPage(page: 1);
        _released = (before + 1, _sequence);
    }

    /// <summary>Gets whether a request was one of the releases of the last silence.</summary>
    internal bool Released(long sequence)
    {
        return sequence >= _released.first && sequence <= _released.last;
    }

    /// <summary>
    /// Opens or closes the private camp scope for the local living controller. FoundationCampWindow is the only
    /// production caller: it opens the scope once per living control epoch (and retries while it is absent) and
    /// keeps it open for that epoch, because the site panel's reach list and the reach hint read the same scope even
    /// with no surface open. A death or a new control drops the scope with the epoch. The close request (open false)
    /// is kept for the camp-view protocol's revoke contract (camp-view Open false revokes a guest's scope); no
    /// production surface sends it (07-29 1C2-IN-02). A host keeps the request locally; a guest sends a camp-view
    /// action.
    /// </summary>
    internal bool RequestRunCamp(bool open)
    {
        if (!Ready || LocalRunControl is not { } control || open && control.generation <= 0)
        {
            return false;
        }

        if (IsHost)
        {
            _localCamp = open ? control.generation : 0;
            return true;
        }

        return SubmitRunAction(kind: "camp-view", request: JsonSerializer.SerializeToElement(
                value: new { Open = open })).HasValue;
    }

    internal bool RequestExternalItemsPage(long token, int page)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } || token <= 0 || page < 1)
        {
            return false;
        }

        if (IsHost)
        {
            if (!Access.CurrentExternalToken(sender: 0, token: token))
            {
                return false;
            }

            _localExternalPage = (token, page);
            return true;
        }

        return SubmitRunAction(kind: "external-items-page", request: JsonSerializer.SerializeToElement(
                value: new { Token = token, Page = page })).HasValue;
    }

    internal (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> views)? ReadLocalRunViews()
    {
        long? generation = LocalRunControl?.generation;
        return Access.RunIdentity(sender: 0) is { } identity ? Session?.ReadRunViews(identity: identity,
                ownGrid: _localOwnGrid, externalGrid: _localExternalGrid, ownWindows: _localOwnWindows,
                externalWindows: _localExternalWindows,
                nearbyPage: _localNearby.epoch == generation ? _localNearby.page : 1,
                externalPage: _localExternalPage, includeCamp: _localCamp > 0 && _localCamp == generation) : null;
    }

    internal void ResetViews()
    {
        _localOwnGrid = null;
        _localExternalGrid = null;
        _localOwnWindows = [];
        _localExternalWindows = [];
        _localNearby = default;
        _localExternalPage = default;
    }

    /// <summary>Keeps the newest result of a priced camp command in <see cref="CampActionFeedback"/>.</summary>
    internal void RememberCampFeedback(long sequence, string kind, string status, bool replayed)
    {
        if (FoundationCampProtocol.ActionKinds.Contains(item: kind, equalityComparer: StringComparer.Ordinal)
                && sequence >= (CampActionFeedback?.sequence ?? 0))
        {
            CampActionFeedback = (sequence, kind, status, replayed);
        }
    }

    /// <summary>
    /// Keeps the answer to a refused request for the HUD, which knows its words. The number of the request finds the
    /// hand of a refused attack, which the answer of the host does not repeat.
    /// </summary>
    internal void RememberHudFeedback(long epoch, string kind, string status, bool replayed, long sequence)
    {
        if (replayed || epoch <= 0 || LocalRunControl?.generation != epoch)
        {
            return;
        }

        string purpose = kind switch { "move" => "jump", "draw" => "attack", _ => kind };
        if (HudNotices.For(kind: purpose, status: status) is not null
                || (status is "Rejected" && purpose is "attack" or "shove" or "food"))
        {
            if (purpose is "jump")
            {
                VitalsHudFeedback = (epoch, Link.Now(), purpose, status);
            }
            else
            {
                ActionHudFeedback = (epoch, Link.Now(), purpose, status, kind is "attack"
                        ? _hands.FirstOrDefault(predicate: asked => asked.sequence == sequence).hand : null);
            }
        }
        else if (purpose is "attack" && status is "EmptyAmmo" && ActionHudFeedback is { kind: "attack" })
        {
            ActionHudFeedback = null;
        }
    }

    /// <summary>How many attacks of a hand are remembered until the host has answered them.</summary>
    private const int RememberedHands = 16;

    private readonly FoundationCoordinator _owner;
    private long _sequence;
    private (long first, long last) _released;

    /// <summary>The hands of the last attacks that named one, by the number of the request, oldest first.</summary>
    private ImmutableArray<(long sequence, string hand)> _hands = [];
    private long? _localOwnGrid;
    private long? _localExternalGrid;
    private ImmutableArray<long> _localOwnWindows = [];
    private ImmutableArray<long> _localExternalWindows = [];
    private (long epoch, int page) _localNearby;
    private (long token, int page) _localExternalPage;
    private long _localCamp;
    private FoundationSession? Session => _owner.Session;
    private bool Ready => _owner.Ready;
    private bool IsHost => _owner.IsHost;
    private string PlayerId => _owner.PlayerId;
    private string BindingId => _owner.BindingId;
    private FoundationActorState? LocalActor => _owner.LocalActor;
    private (string survivorId, long generation, long deathGeneration)? LocalRunControl =>
            _owner.LocalRunControl;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunRouter Router => _owner.Router;
    private FoundationRunAccess Access => _owner.Access;

    /// <summary>
    /// Notes the hand that an attack request names. A number that was used before belongs to an earlier connection; the
    /// requests from it on are forgotten.
    /// </summary>
    private void RememberHand(long sequence, JsonElement request)
    {
        _hands = [.. _hands.Where(predicate: asked => asked.sequence < sequence)];
        if (request.ValueKind == JsonValueKind.Object
                && request.TryGetProperty(propertyName: "Hand", value: out JsonElement named)
                && named.ValueKind == JsonValueKind.String && named.GetString() is ("left" or "right") and var hand)
        {
            _hands = [.. _hands.TakeLast(count: RememberedHands - 1), (sequence, hand)];
        }
    }

    private FoundationEnvelope RunActionEnvelope(FoundationActorState actor, string kind, long sequence,
            string survivor, long epoch, JsonElement request)
    {
        return new FoundationEnvelope(kind: "action", sessionId: actor.SessionId,
                playerId: PlayerId, actorId: actor.ActorId, bindingId: BindingId, sequence: sequence,
                attemptId: Link.Attempt, game: new FoundationRunFrame
                {
                    Action = kind,
                    Survivor = survivor,
                    Epoch = epoch,
                    Body = request,
                });
    }
}
