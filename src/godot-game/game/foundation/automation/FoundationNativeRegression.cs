using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Exercises production native handlers headlessly; supplies no rendered or physical-input credit.</summary>
internal static class FoundationNativeRegression
{
    internal static void Browser(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var discovery = new FoundationRegressionDiscovery();
        var services = new FoundationServices(identity: new LocalProfileService(directory:
                System.Environment.GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT")
                        ?? throw new InvalidDataException(message: "REGRESSION_PROFILE_ROOT")),
                discovery: discovery, connection: () => throw new InvalidOperationException())
        {
            Own = PeerVersion.Unknown,
        };
        FoundationCoordinator? coordinator = null;
        FoundationMenu menu = SelectionMenu(root: root, gateway: gateway, services: services,
                coordinator: () => coordinator, back: () => coordinator = null);
        Observe(root: root, gateway: gateway, rows: [Advertisement(id: "hidden", name: "Hidden", occupied: 1)],
                expectedSession: "");
        root.GetNode<Control>(path: "Browser").Visible = true;
        discovery.Rows = [Advertisement(id: "selected", name: "Z camp", occupied: 1)];
        menu.Tick(nowMilliseconds: 1);
        Control rows = root.GetNode<Control>(path: "Browser/Scroll/Rows");
        ((Control)rows.GetChild(idx: 0)).GrabFocus();
        discovery.Rows = [Advertisement(id: "selected", name: "Z camp", occupied: 2),
            Advertisement(id: "inserted", name: "A camp", occupied: 1)];
        menu.Tick(nowMilliseconds: 2);
        var selected = (Control)rows.GetChild(idx: 1);
        ulong instance = selected.GetInstanceId();
        Require(value: rows.GetChildCount() == 2 && selected.HasFocus()
                && services.Browser.SelectedId is "selected", message: "BROWSER_REORDER_FOCUS");
        menu.Tick(nowMilliseconds: 3);
        Require(value: rows.GetChild(idx: 1).GetInstanceId() == instance && selected.HasFocus(),
                message: "BROWSER_REBUILT_WITHOUT_CHANGE");
        menu.JoinSelected();
        Require(value: menu.RequestedSessionId.Length == 0, message: "SELECTED_REQUEST_NOT_CLEARED");
        root.GetNode<Control>(path: "Browser").Visible = false;
        Observe(root: root, gateway: gateway, rows: [], expectedSession: "selected");
        coordinator = new FoundationCoordinator(playerId: "pending", label: "Pending");
        root.GetNode<Control>(path: "Browser").Visible = true;
        discovery.Rows = [Advertisement(id: "pending-discovery", name: "New host", occupied: 1)];
        menu.Tick(nowMilliseconds: 4);
        Observe(root: root, gateway: gateway, rows: [.. discovery.Rows], expectedSession: "selected");
        foreach ((bool Visible, string? Feedback) step in FeedbackSteps(menu: menu,
                coordinator: () => coordinator, replace: value => coordinator = value))
        {
            root.GetNode<Control>(path: "Browser").Visible = step.Visible;
            Require(value: step.Feedback is null || StringComparer.Ordinal.Equals(x: step.Feedback,
                    y: root.GetNode<Label>(path: "Browser/Feedback").Text),
                    message: "READY_RETURN_BROWSER_STALE_JOIN_PROGRESS");
        }
        LineAfterAttempt(root: root, menu: menu, services: services, show: list => discovery.Rows = list);
        DetailOfLongNames(root: root, menu: menu, show: list => discovery.Rows = list);
        foreach (Node child in rows.GetChildren()) { rows.RemoveChild(node: child); child.QueueFree(); }
        root.GetNode<Control>(path: "Browser").Visible = false;
        root.GetNode<Control>(path: "Menu/Start").GrabFocus();
        CheckCancellation(root: root, gateway: gateway, services: services);
    }

    internal static void Projection(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        using PackedScene fixture = GD.Load<PackedScene>(path: "res://foundation/FoundationWorld.tscn");
        Node2D world = fixture.Instantiate<Node2D>();
        world.Name = "RegressionWorld";
        root.AddChild(node: world);
        ulong menu = root.GetNode<Control>(path: "Menu").GetInstanceId();
        int children = world.GetChildCount();
        foreach ((FoundationSnapshot Snapshot, string[] Ids) sample in OpaqueSnapshots())
        {
            FoundationView.ProjectRoster(world: world, snapshot: sample.Snapshot, bindingId: "local", copy: copy,
                    gateway: gateway);
            FoundationView.ProjectRoster(world: world, snapshot: sample.Snapshot, bindingId: "local", copy: copy,
                    gateway: gateway);
            Require(value: world.GetChildCount() == children + 3,
                    message: "OPAQUE_ACTOR_PROJECTION_COLLISION");
            foreach (string id in sample.Ids)
            {
                Require(value: world.GetNode<Node2D>(path: FoundationActorNode.Name(actorId: id)).Position.Y
                        == WorldCamera.GroundWorldPixels && !world.GetNode<Label>(
                                path: FoundationActorNode.Name(actorId: id) + "/Marker").Visible,
                        message: "OPAQUE_ACTOR_PROJECTION");
            }
        }

        Require(value: root.GetNode<Control>(path: "Menu").GetInstanceId() == menu,
                message: "OPAQUE_ACTOR_TRAVERSAL");
        world.RemoveMeta(name: "projection_tick");
        foreach (FoundationActorState actor in TimedActors())
        {
            FoundationView.Project(world: world, actor: actor, gateway: gateway);
            Require(value: world.Position.IsFinite() && world.GetNode<Node2D>(path: "Player").Position.IsFinite()
                    && world.Position.X == 600, message: "HOSTILE_TIME_FINITE_CAMERA");
        }

        world.Position = new Vector2(x: float.NaN, y: float.PositiveInfinity);
        FoundationView.Project(world: world, actor: Participant(id: "local", slot: 1).Actor, gateway: gateway);
        double camera = WorldCamera.At(worldOffsetX: world.Position.X);
        Require(value: world.Position.IsFinite() && camera >= -FoundationSpectator.CameraLimitPixels
                && camera <= FoundationSpectator.CameraLimitPixels, message: "FINITE_CAMERA_RECOVERY");
        foreach ((FoundationSnapshot snapshot, string binding) in MarkerCases())
        {
            LabelsAtTheEdge(world: world, copy: copy, gateway: gateway, snapshot: snapshot, binding: binding);
        }

        foreach (string binding in new[] { "local", "binding2" })
        {
            NamesOverFigures(world: world, copy: copy, gateway: gateway, binding: binding);
        }

        root.RemoveChild(node: world);
        world.QueueFree();
    }

    /// <summary>
    /// Four players stand on one spot at an edge of the world. Each label is whole inside the screen, a long name is
    /// cut, and each higher number stands one level above the one before.
    /// </summary>
    private static void LabelsAtTheEdge(Node2D world, FoundationCampCopy copy, MainThreadGateway gateway,
            FoundationSnapshot snapshot, string binding)
    {
        world.RemoveMeta(name: "projection_tick");
        FoundationView.ProjectRoster(world: world, snapshot: snapshot, bindingId: binding, copy: copy,
                gateway: gateway, drawn: Drawn(origin: 0, figures: [.. snapshot.Participants.Select(
                        selector: actor => (actor, actor.Actor.PositionSubunits))]));
        float above = float.NaN;
        foreach (FoundationParticipantState actor in snapshot.Participants)
        {
            bool own = StringComparer.Ordinal.Equals(x: actor.BindingId, y: binding);
            Label marker = world.GetNode<Label>(path: (own ? "Player"
                    : FoundationActorNode.Name(actorId: actor.Actor.ActorId)) + "/Marker");
            Vector2 place = marker.GetGlobalTransformWithCanvas().Origin;
            Require(value: place.X >= 0 && place.X + marker.Size.X <= world.GetViewportRect().Size.X
                    && marker.Size.X <= 240, message: "WORLD_EDGE_MARKER_CLIPPED");
            string start = "P" + actor.Slot + (own ? " · You" : " · Actor");
            bool cut = !own && actor.Label.Length > 40;
            Require(value: marker.Visible && (cut ? marker.Text.StartsWith(value: start,
                    comparisonType: StringComparison.Ordinal) && marker.Text.EndsWith(value: '…')
                    : StringComparer.Ordinal.Equals(x: marker.Text, y: start)), message: "WORLD_EDGE_MARKER_IDENTITY");
            Require(value: float.IsNaN(f: above) || Math.Abs(value: above - place.Y - 28) < 0.5f,
                    message: "WORLD_EDGE_MARKER_LEVEL");
            above = place.Y;
        }
    }

    /// <summary>
    /// A guest draws moving figures behind the newest places of their actors, and every name stays with its figure.
    /// </summary>
    private static void NamesOverFigures(Node2D world, FoundationCampCopy copy, MainThreadGateway gateway,
            string binding)
    {
        const long Origin = 3000;
        (FoundationParticipantState Actor, long At)[] figures = [
            (Participant(id: "ahead", slot: 1, position: 4000), 3250),
            (Participant(id: "behind", slot: 2, position: -2000), -1500)];
        var snapshot = new FoundationSnapshot(sessionId: "native-regression", revision: 1,
                participants: [.. figures.Select(selector: figure => figure.Actor)]);
        world.RemoveMeta(name: "projection_tick");
        FoundationView.ProjectRoster(world: world, snapshot: snapshot, bindingId: binding, copy: copy,
                gateway: gateway, drawn: Drawn(origin: Origin, figures: figures));
        foreach ((FoundationParticipantState actor, long at) in figures)
        {
            Label marker = world.GetNode<Label>(path: (StringComparer.Ordinal.Equals(x: actor.BindingId, y: binding)
                    ? "Player" : FoundationActorNode.Name(actorId: actor.Actor.ActorId)) + "/Marker");
            float name = (marker.GetGlobalTransformWithCanvas() * (marker.Size / 2)).X;
            float figure = (world.GetGlobalTransformWithCanvas() * new Vector2(x: at * 0.016f, y: 0)).X;
            Require(value: Math.Abs(value: name - figure) < 0.5f, message: "NAME_AWAY_FROM_ITS_FIGURE");
        }
    }

    /// <summary>Gets a drawn frame with a living survivor of each player.</summary>
    private static EquipmentProjectionFrame Drawn(long origin, (FoundationParticipantState Actor, long At)[] figures)
    {
        return new EquipmentProjectionFrame(revision: 1, elapsed: 1, origin: origin, ground: 0,
                actors: [.. figures.Select(selector: figure => new EquipmentProjectionSubject(
                        id: "survivor-0" + figure.Actor.Slot, body: "CH-01", at: (origin + figure.At, 0), facing: 1,
                        layers: [], crowned: true, hostile: false, movement: "walk")
                { Binding = figure.Actor.BindingId })], corpses: [], arrows: []);
    }

    private static void Observe(Control root, MainThreadGateway gateway, SessionAdvertisement[] rows,
            string expectedSession)
    {
        var observer = new FoundationDrawObserver(root: root, gateway: gateway);
        string directory = Path.Combine(path1: FoundationObservationScope.Directory()
                ?? throw new InvalidDataException(message: "REGRESSION_SCOPE"), path2: "corrupt-profile");
        System.IO.Directory.CreateDirectory(path: directory);
        File.WriteAllText(path: Path.Combine(path1: directory, path2: "profiles.json"), contents: "{");
        var identity = new LocalProfileService(directory: directory);
        Require(value: !identity.Load() && identity.Selected is null, message: "PROFILE_FAILURE_REQUIRED");
        foreach (bool pending in new[] { false, true })
        {
            string sample = JsonSerializer.Serialize(value: new
            {
                nonce = "regression",
                profile = identity.Selected,
                profileError = identity.FailureReason,
                playerId = (string?)null,
                bindingId = (string?)null,
                snapshot = (object?)null,
                discoveryRows = rows,
                ready = false,
                joining = pending
            });
            using var observation = JsonDocument.Parse(json: observer.InspectControls(sample: sample));
            JsonElement value = observation.RootElement;
            Require(value: value.GetProperty(propertyName: "profile").ValueKind is JsonValueKind.Null
                    && value.GetProperty(propertyName: "input").GetProperty(propertyName: "profileError")
                            .GetString()?.Length > 0, message: "PROFILE_ERROR_OBSERVATION");
            string[] sessions = [.. value.GetProperty(propertyName: "controls").EnumerateArray().Select(
                    selector: control => control.GetProperty(propertyName: "session").GetString() ?? "")
                    .Where(predicate: session => session.Length > 0)];
            Require(value: expectedSession.Length == 0 ? sessions.Length == 0
                    : sessions.Contains(value: expectedSession, comparer: StringComparer.Ordinal),
                    message: "EXISTING_ROW_IDENTITY");
        }

        Require(value: identity.Create() && identity.Selected is not null, message: "PROFILE_ERROR_RECOVERY");
    }

    private static FoundationParticipantState Participant(string id, int slot, long? position = null,
            string label = "Actor")
    {
        return new FoundationParticipantState(bindingId: slot == 1 ? "local" : "binding" + slot,
                label: label, slot: slot, ready: true, actor: new FoundationActorState(
                        sessionId: "native-regression", playerId: "player" + slot, actorId: id,
                        positionSubunits: position ?? slot * 100, facing: 1, elapsedMilliseconds: 0));
    }

    private static void CheckCancellation(Control root, MainThreadGateway gateway, FoundationServices services)
    {
        long now = 0;
        var port = new PendingConnection();
        var current = new FoundationCoordinator(playerId: "cancel-profile", label: "Cancel",
                connection: port, nowMilliseconds: () => now);
        current.Join(address: "127.0.0.1", port: 47778);
        current.Update(elapsedMilliseconds: 0);
        FoundationCoordinator? closing = null;
        var runtime = new FoundationRuntimeState();
        var menu = new FoundationMenu(root: root, gateway: gateway, services: services, join: () => { },
                back: () => { }, coordinator: () => current, replace: value =>
                {
                    Require(value: (current is null || current.Closed == false) && port.CloseCount == 0,
                            message: "CANCEL_CLOSED_TRANSPORT_BEFORE_ROOT_OWNER");
                    runtime.Retire(current: ref current, closing: ref closing);
                    current = value;
                }, input: new FoundationInput(), copy: CampCopyLoader.Load(gateway: gateway));
        menu.CancelAttempt();
        menu.CancelAttempt();
        Require(value: current is null && closing?.Closed == false && port.Sent.Last().Kind is "cancel",
                message: "CANCEL_MUST_RETAIN_CONNECTED_ATTEMPT");
        var nextPort = new PendingConnection();
        current = new FoundationCoordinator(playerId: "next-cancel", label: "Next", connection: nextPort,
                nowMilliseconds: () => now);
        current.Join(address: "127.0.0.1", port: 47778);
        current.Update(elapsedMilliseconds: 0);
        menu.CancelAttempt();
        now = 249;
        closing?.Update(elapsedMilliseconds: 0);
        runtime.TickRetired();
        Require(value: port.CloseCount == 0 && nextPort.CloseCount == 0, message: "CANCEL_DRAIN_CLOSED_EARLY");
        now = 250;
        closing?.Update(elapsedMilliseconds: 0);
        runtime.TickRetired();
        Require(value: port.CloseCount == 1 && nextPort.CloseCount == 1, message: "CANCEL_DRAIN_NOT_CLOSED");
        runtime.CloseRetired();
        Require(value: runtime.TakeErrors().IsEmpty, message: "CANCEL_DRAIN_ERROR");
    }

    private static FoundationMenu SelectionMenu(Control root, MainThreadGateway gateway,
            FoundationServices services, Func<FoundationCoordinator?> coordinator, Action back)
    {
        FoundationMenu? menu = null;
        menu = new FoundationMenu(root: root, gateway: gateway, services: services, join: () =>
                Require(value: menu?.RequestedSessionId is "selected" && menu.RequestedAddress is "127.0.0.1:47778",
                        message: "SELECTED_ROW_REQUEST_IDENTITY"), back: back, coordinator: coordinator,
                replace: value => { }, input: new FoundationInput(), copy: CampCopyLoader.Load(gateway: gateway));
        return menu;
    }

    private static (FoundationCoordinator Guest, Action Complete) ProgressGuest()
    {
        var port = new PendingConnection();
        var guest = new FoundationCoordinator(playerId: "feedback-guest", label: "Feedback", connection: port);
        guest.Join(address: "127.0.0.1", port: 47778);
        guest.Update(elapsedMilliseconds: 0);
        string attempt = port.Sent.Single().AttemptId;
        var session = new FoundationSession(sessionId: "feedback", playerId: "host", actorId: "host",
                secret: "feedback");
        session.AddParticipant(bindingId: "guest", playerId: "feedback-guest", actorId: "guest", label: "Guest");
        port.Enqueue(envelope: new FoundationEnvelope(kind: "baseline", sessionId: "feedback", playerId:
                "feedback-guest", actorId: "guest", bindingId: "guest", revision: session.Snapshot.Revision,
                snapshot: session.Snapshot, attemptId: attempt, sessionName: "Feedback", entry: "assigned"));
        guest.Update(elapsedMilliseconds: 0);
        Require(value: !guest.Ready && guest.InstalledRevision >= 0, message: "FEEDBACK_BASELINE_REQUIRED");
        return (guest, () =>
        {
            session.MarkReady(bindingId: "guest");
            port.Enqueue(envelope: new FoundationEnvelope(kind: "state", sessionId: "feedback",
                    revision: session.Snapshot.Revision, snapshot: session.Snapshot, attemptId: attempt));
            guest.Update(elapsedMilliseconds: 0);
            Require(value: guest.Ready, message: "FEEDBACK_READINESS_REQUIRED");
        }
        );
    }

    private static IEnumerable<(bool Visible, string? Feedback)> FeedbackSteps(FoundationMenu menu,
            Func<FoundationCoordinator?> coordinator, Action<FoundationCoordinator?> replace)
    {
        (FoundationCoordinator Guest, Action Complete) progress = ProgressGuest();
        replace(obj: progress.Guest);
        menu.Tick(nowMilliseconds: 5);
        yield return (true, "Receiving session state…");
        progress.Complete();
        yield return (false, null);
        menu.Tick(nowMilliseconds: 6);
        yield return (false, "");
        menu.Escape();
        Require(value: coordinator()?.Ready == true, message: "READY_ESCAPE_MUST_KEEP_THE_RUN");
        replace(obj: null);
        yield return (true, null);
        menu.Browse();
        menu.Tick(nowMilliseconds: 7);
        yield return (true, "");
        menu.Recover(refusal: new SessionRefusal(reason: SessionReason.Full));
        menu.Tick(nowMilliseconds: 8);
        yield return (true, "This session is full.");
        menu.Browse();
        yield return (true, "");
    }

    /// <summary>
    /// An attempt to join ended without success, and the list changes after it. The line about the search follows the
    /// list, and the reason of the attempt stays in its own line.
    /// </summary>
    private static void LineAfterAttempt(Control root, FoundationMenu menu, FoundationServices services,
            Action<SessionAdvertisement[]> show)
    {
        root.GetNode<Control>(path: "Browser").Visible = true;
        services.Browser.Select(sessionId: "");
        foreach (SessionReason reason in new[] { SessionReason.Cancelled, SessionReason.Timeout, SessionReason.Full })
        {
            show(obj: [Advertisement(id: "left", name: "Left", occupied: 1)]);
            menu.Tick(nowMilliseconds: 9);
            menu.Recover(refusal: new SessionRefusal(reason: reason));
            string told = root.GetNode<Label>(path: "Browser/Feedback").Text;
            show(obj: []);
            menu.Tick(nowMilliseconds: 10);
            Require(value: root.GetNode<Label>(path: "Browser/Discovery").Text.StartsWith(
                    value: "No LAN sessions found", comparisonType: StringComparison.Ordinal),
                    message: "BROWSER_LINE_STANDS_STILL_AFTER_" + reason);
            Require(value: StringComparer.Ordinal.Equals(x: root.GetNode<Label>(path: "Browser/Feedback").Text,
                    y: told), message: "BROWSER_REASON_LOST_AFTER_" + reason);
        }
    }

    /// <summary>
    /// Another computer can announce a name as long as a page, of many words or of one. The line about the chosen
    /// session stays above the buttons and inside the screen.
    /// </summary>
    private static void DetailOfLongNames(Control root, FoundationMenu menu, Action<SessionAdvertisement[]> show)
    {
        foreach ((string id, string name) in new[]
        {
            ("words", string.Concat(values: Enumerable.Repeat(element: "W ", count: 512))),
            ("word", new string(c: 'W', count: 1024)),
        })
        {
            show(obj: [Advertisement(id: id, name: name, occupied: 1)]);
            menu.Tick(nowMilliseconds: 11);
            root.GetNode<Control>(path: "Browser/Scroll/Rows").GetChild<Control>(idx: 0).GrabFocus();
            Label detail = root.GetNode<Label>(path: "Browser/Detail");
            float end = detail.Position.Y + Math.Max(val1: detail.Size.Y, val2: detail.GetCombinedMinimumSize().Y);
            Require(value: detail.Visible && end <= root.GetNode<Control>(path: "Browser/Footer").Position.Y,
                    message: "BROWSER_DETAIL_OVER_THE_BUTTONS_" + id);
            Require(value: detail.GetVisibleLineCount() == 4, message: "BROWSER_DETAIL_OUTSIDE_THE_SCREEN_" + id);
        }
    }

    private static IEnumerable<(FoundationSnapshot Snapshot, string Binding)> MarkerCases()
    {
        const long Edge = FoundationSpectator.TravelLimitSubunits;
        foreach (long edge in new[] { -Edge, Edge })
        {
            FoundationParticipantState[] actors = [.. Enumerable.Range(start: 1, count: 4).Select(selector: slot =>
                    Participant(id: "edge" + slot, slot: slot, position: edge,
                            label: "Actor" + new string(c: 'W', count: slot == 3 ? 60 : 0)))];
            var snapshot = new FoundationSnapshot(sessionId: "native-regression", revision: 1, participants: actors);
            foreach (FoundationParticipantState local in actors)
            {
                yield return (snapshot, local.BindingId);
            }
        }
    }

    private static IEnumerable<(FoundationSnapshot Snapshot, string[] Ids)> OpaqueSnapshots()
    {
        foreach (string[] ids in new[] { new[] { "a", "a/../../Menu", ".." }, ["a:b", "a/b", "a?b"],
            ["é", "e\u0301", ":"] })
        {
            FoundationParticipantState[] participants = [Participant(id: "local", slot: 1),
                ..ids.Select(selector: (id, index) => Participant(id: id, slot: index + 2))];
            yield return (new FoundationSnapshot(sessionId: "native-regression", revision: 1,
                    participants: participants), ids);
        }
    }

    private static IEnumerable<FoundationActorState> TimedActors()
    {
        foreach (long elapsed in new[] { long.MaxValue, 0, 0, long.MaxValue - 1, long.MaxValue })
        {
            yield return new FoundationActorState(sessionId: "native-regression", playerId: "player1",
                    actorId: "local", positionSubunits: 1000, facing: 1, elapsedMilliseconds: elapsed);
        }
    }

    private static SessionAdvertisement Advertisement(string id, string name, int occupied)
    {
        return new SessionAdvertisement(sessionId: id, sessionName: name, hostLabel: "Host", address: "127.0.0.1",
                port: 47778, occupied: occupied, availability: "Available", protocol: PeerVersion.Unknown.Protocol,
                content: PeerVersion.Unknown.Content, release: PeerVersion.Unknown.Release, limit: 4);
    }

    private static void Require(bool value, string message)
    {
        if (!value) { throw new InvalidDataException(message: message); }
    }

    private sealed class PendingConnection : IConnectionService
    {
        public string Generation => "cancel-regression";
        public bool Connected { get; private set; }
        public string PeerGeneration(int peer)
        {
            return "cancel-peer";
        }

        public int RoundTrip(int peer) { return 0; }
        public void Host(int port)
        {
            throw new InvalidOperationException(message: "Guest-only regression");
        }

        public void Join(string address, int port)
        {
            Connected = true;
        }

        public IReadOnlyList<ConnectionPacket> Poll(int maximumPackets)
        {
            return _received.Count > 0 ? [_received.Dequeue()] : [];
        }
        public void Send(int peer, ReadOnlyMemory<byte> payload, bool reliable = true)
        {
            Sent.Add(item: FoundationProtocol.Decode(bytes: payload));
        }

        public void Close()
        {
            CloseCount++;
            Connected = false;
        }

        internal int CloseCount { get; private set; }
        internal List<FoundationEnvelope> Sent { get; } = [];
        internal void Enqueue(FoundationEnvelope envelope)
        {
            _received.Enqueue(item: new ConnectionPacket(sender: 1, generation: Generation,
                    payload: FoundationProtocol.Encode(envelope: envelope), peerGeneration: PeerGeneration(peer: 1)));
        }

        private readonly Queue<ConnectionPacket> _received = new();
    }
}
