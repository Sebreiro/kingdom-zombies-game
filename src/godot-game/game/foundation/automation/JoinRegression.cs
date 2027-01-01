using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Exercises the way of a player into the run of somebody else in the real scene: the loading screen, every way to
/// cancel, and the LAN screen after an attempt that failed.
/// </summary>
internal static class JoinRegression
{
    /// <summary>
    /// The LAN screen says nothing about a join that goes on, because the loading screen covers it. An old reason goes
    /// with the next visit.
    /// </summary>
    internal static void Feedback(Control root, MainThreadGateway gateway, FoundationMenu menu,
            Func<FoundationCoordinator?> coordinator, Action<FoundationCoordinator?> replace)
    {
        gateway.RequireThread();
        foreach ((bool Visible, string? Feedback) step in FeedbackSteps(root: root, gateway: gateway, menu: menu,
                coordinator: coordinator, replace: replace))
        {
            root.GetNode<Control>(path: "Browser").Visible = step.Visible;
            Require(value: step.Feedback is null || StringComparer.Ordinal.Equals(
                    x: step.Feedback, y: root.GetNode<Label>(path: "Browser/Feedback").Text),
                    message: "READY_RETURN_BROWSER_STALE_JOIN_PROGRESS");
        }
    }

    /// <summary>
    /// An attempt to join ended without success, and the list changes after it. The line about the search follows the
    /// list, and the reason of the attempt stays in its own line.
    /// </summary>
    internal static void LineAfterAttempt(Control root, FoundationMenu menu, FoundationServices services,
            Action<SessionAdvertisement[]> show)
    {
        root.GetNode<Control>(path: "Browser").Visible = true;
        services.Browser.Select(sessionId: "");
        foreach (SessionReason reason in new[] { SessionReason.Cancelled, SessionReason.Timeout, SessionReason.Full })
        {
            show(obj: [FoundationNativeRegression.Advertisement(id: "left", name: "Left", occupied: 1)]);
            menu.Tick(nowMilliseconds: 9);
            menu.Recover(refusal: new SessionRefusal(reason: reason));
            string told = root.GetNode<Label>(path: "Browser/Feedback").Text;
            show(obj: []);
            menu.Tick(nowMilliseconds: 10);
            Require(value: root.GetNode<Label>(path: "Browser/Discovery").Text.StartsWith(
                    value: "No LAN sessions found", comparisonType: StringComparison.Ordinal),
                    message: "BROWSER_LINE_STANDS_STILL_AFTER_" + reason);
            Require(value: StringComparer.Ordinal.Equals(x: told,
                    y: root.GetNode<Label>(path: "Browser/Feedback").Text),
                    message: "BROWSER_REASON_LOST_AFTER_" + reason);
            Require(value: ScreenRegression.Warns(line: root.GetNode<Label>(path: "Browser/Feedback"))
                    == reason is not SessionReason.Cancelled, message: "BROWSER_REASON_COLOUR_" + reason);
        }
    }

    /// <summary>
    /// A failed search for sessions has the error colour. Without a session, with one, and when it works again, the
    /// line has the usual colour (R10-08).
    /// </summary>
    internal static void SearchFails(Control root, FoundationMenu menu, Action<SessionAdvertisement[], string> show)
    {
        Label line = root.GetNode<Label>(path: "Browser/Discovery");
        root.GetNode<Control>(path: "Browser").Visible = true;
        SessionAdvertisement one = FoundationNativeRegression.Advertisement(id: "one", name: "One", occupied: 1);
        menu.Refresh();
        foreach ((SessionAdvertisement[] rows, string fault, string start) in
                new (SessionAdvertisement[], string, string)[]
        {
            ([], "", "No LAN sessions found"),
            ([], "lan.unavailable", "LAN discovery is unavailable"),
            ([one], "", "1 session"),
            ([one], "lan.unavailable", "LAN discovery is unavailable"),
            ([], "", "No LAN sessions found"),
        })
        {
            show(arg1: rows, arg2: fault);
            menu.Tick(nowMilliseconds: 19);
            Require(value: line.Text.StartsWith(value: start, comparisonType: StringComparison.Ordinal)
                    && ScreenRegression.Warns(line: line) == fault.Length > 0, message: "BROWSER_SEARCH_COLOUR");
        }
    }

    /// <summary>
    /// The keys went from a session to its button, and then the session got full. The reason stands alone in its line,
    /// comes back after Refresh, and is gone when the list opens without this session.
    /// </summary>
    internal static void ReasonOfASession(Control root, FoundationMenu menu, Action<SessionAdvertisement[]> show)
    {
        Label detail = root.GetNode<Label>(path: "Browser/Detail");
        Label feedback = root.GetNode<Label>(path: "Browser/Feedback");
        root.GetNode<Control>(path: "Browser").Visible = true;
        show(obj: [FoundationNativeRegression.Advertisement(id: "late", name: "Late", occupied: 1)]);
        menu.Tick(nowMilliseconds: 14);
        Row(root: root, session: "late").GrabFocus();
        Require(value: detail.Visible, message: "BROWSER_ADDRESS_HIDDEN");
        root.GetNode<Control>(path: "Browser/Footer/JoinSession").GrabFocus();
        show(obj: [FoundationNativeRegression.Advertisement(id: "late", name: "Late", occupied: 4)]);
        menu.Tick(nowMilliseconds: 15);
        string told = feedback.Text;
        Require(value: told.Length > 0 && !detail.Visible && ScreenRegression.Warns(line: feedback),
                message: "BROWSER_ADDRESS_OVER_REASON");
        menu.Refresh();
        menu.Tick(nowMilliseconds: 16);
        Require(value: StringComparer.Ordinal.Equals(x: feedback.Text, y: told),
                message: "BROWSER_REASON_LOST_AFTER_REFRESH");
        show(obj: []);
        menu.Tick(nowMilliseconds: 17);
        menu.Browse();
        menu.Tick(nowMilliseconds: 18);
        Require(value: root.GetNode<Label>(path: "Browser/Discovery").Text.StartsWith(
                value: "No LAN sessions found", comparisonType: StringComparison.Ordinal),
                message: "BROWSER_TELLS_OF_AN_OLD_SESSION");
    }

    /// <summary>
    /// After an attempt that failed the keys start in the list, or in the address field when an address was used. A
    /// profile that is still connected only has to press again, so its button keeps them. A session can go during the
    /// attempt, and then no control that is gone or cannot be used has them (B-08).
    /// </summary>
    internal static void FocusAfterAttempt(Control root, FoundationMenu menu, Action<SessionAdvertisement[]> show)
    {
        Button join = root.GetNode<Button>(path: "Browser/Footer/JoinSession");
        Control address = root.GetNode<Control>(path: "Browser/Address");
        SessionAdvertisement chosen = FoundationNativeRegression.Advertisement(id: "chosen", name: "Chosen",
                occupied: 1);
        SessionAdvertisement other = FoundationNativeRegression.Advertisement(id: "other", name: "Other",
                occupied: 1);
        (bool Listed, SessionReason Reason, SessionAdvertisement[] After, Func<Control> Focus)[] cases =
        [
            (true, SessionReason.Full, [chosen], () => Row(root: root, session: "chosen")),
            (true, SessionReason.Timeout, [other], () => Row(root: root, session: "other")),
            (true, SessionReason.Timeout, [], () => address),
            (true, SessionReason.Connected, [chosen], () => join),
            (true, SessionReason.Connected, [], () => address),
            (false, SessionReason.Full, [chosen], () => address),
            (false, SessionReason.Connected, [], () => root.GetNode<Control>(path: "Browser/JoinAddress")),
        ];
        int number = 0;
        foreach ((bool listed, SessionReason reason, SessionAdvertisement[] after, Func<Control> focus) in cases)
        {
            number++;
            root.GetNode<Control>(path: "Browser").Visible = true;
            show(obj: [chosen]);
            menu.Tick(nowMilliseconds: 11);
            Row(root: root, session: "chosen").GrabFocus();
            join.GrabFocus();
            menu.Attempt(listed: listed);
            root.GetNode<Control>(path: "Browser").Visible = false;
            show(obj: after);
            menu.Tick(nowMilliseconds: 12);
            menu.Recover(refusal: new SessionRefusal(reason: reason));
            string told = root.GetNode<Label>(path: "Browser/Feedback").Text;
            Require(value: focus().HasFocus() && focus().IsVisibleInTree(),
                    message: "BROWSER_FOCUS_AFTER_ATTEMPT_" + number);
            menu.Tick(nowMilliseconds: 13);
            Require(value: told.Length > 0 && StringComparer.Ordinal.Equals(x: told,
                    y: root.GetNode<Label>(path: "Browser/Feedback").Text)
                    && !root.GetNode<Label>(path: "Browser/Detail").Visible,
                    message: "BROWSER_REASON_AFTER_ATTEMPT_" + number);
        }

        show(obj: [chosen]);
        menu.Tick(nowMilliseconds: 14);
        foreach (SessionReason reason in Enum.GetValues<SessionReason>().Where(predicate: reason =>
                !new SessionRefusal(reason: reason).LeadsHome && reason is not SessionReason.Connected))
        {
            foreach (bool listed in new[] { true, false })
            {
                menu.Attempt(listed: listed);
                root.GetNode<Control>(path: "Browser").Visible = false;
                menu.Recover(refusal: new SessionRefusal(reason: reason));
                Require(value: (listed ? Row(root: root, session: "chosen") : address).HasFocus()
                        && root.GetNode<Label>(path: "Browser/Feedback").Text.Length > 0,
                        message: "BROWSER_FOCUS_AFTER_" + reason);
            }
        }
    }

    /// <summary>
    /// Escape, Enter and a click end an attempt at every step, also when the guest is ready and only the world is
    /// missing (B-05). A player who is in a run stays there.
    /// </summary>
    internal static void WaysToCancel(Control root, MainThreadGateway gateway, FoundationServices services)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        FoundationCoordinator? current = null;
        var menu = new FoundationMenu(root: root, gateway: gateway, services: services, join: () => { },
                back: () => { }, coordinator: () => current, replace: value => current = value,
                input: new FoundationInput(), copy: copy);
        foreach (bool ready in new[] { false, true })
        {
            foreach (Key? key in new Key?[] { Key.Escape, Key.Enter, null })
            {
                var screen = new LoadingScreen(root: root, gateway: gateway, input: new FoundationInput(), copy: copy,
                        coordinator: () => current, cancel: menu.Cancel);
                Control cover = root.GetChild<Control>(idx: -1);
                (FoundationCoordinator guest, Action complete) = ProgressGuest();
                current = guest;
                if (ready)
                {
                    complete();
                }

                root.GetNode<Control>(path: "Browser").Visible = false;
                screen.Open(name: "192.168.1.20");
                Require(value: cover.Visible && cover.GetNode<Button>(path: "Cancel")
                        .HasFocus(), message: "JOIN_CANCEL_HAS_NO_FOCUS");
                Require(value: key is not { } used ? Click(cover: cover)
                        : screen.Route(input: Press(key: used)), message: "JOIN_KEY_WENT_THROUGH");
                screen.Show();
                Require(value: current is null && !cover.Visible
                        && root.GetNode<Control>(path: "Browser").Visible && root.GetNode<Label>(
                                path: "Browser/Feedback").Text.StartsWith(value: "Join cancelled",
                                        comparisonType: StringComparison.Ordinal),
                        message: "JOIN_NOT_CANCELLED_" + (key?.ToString() ?? "Click") + (ready ? "_READY" : ""));
                root.RemoveChild(node: cover);
                cover.QueueFree();
            }
        }

        var solo = new FoundationCoordinator(playerId: "solo", label: "Solo");
        solo.Start(host: false);
        current = solo;
        menu.Escape();
        Require(value: ReferenceEquals(objA: current, objB: solo) && solo.Ready,
                message: "READY_ESCAPE_MUST_KEEP_THE_RUN");
        solo.Close();
    }

    internal static void CheckCancellation(Control root, MainThreadGateway gateway, FoundationServices services)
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

    private static Control Row(Control root, string session)
    {
        return root.GetNode<Control>(path: "Browser/Scroll/Rows").GetChildren().OfType<Control>().First(
                predicate: row => StringComparer.Ordinal.Equals(x: row.GetMeta(name: "session").AsString(),
                        y: session));
    }

    private static bool Click(Control cover)
    {
        _ = cover.GetNode<Button>(path: "Cancel").EmitSignal(signal: BaseButton.SignalName.Pressed);
        return true;
    }

    private static InputEventKey Press(Key key)
    {
        return new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true };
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

    private static IEnumerable<(bool Visible, string? Feedback)> FeedbackSteps(Control root,
            MainThreadGateway gateway, FoundationMenu menu, Func<FoundationCoordinator?> coordinator,
            Action<FoundationCoordinator?> replace)
    {
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        var screen = new LoadingScreen(root: root, gateway: gateway, input: new FoundationInput(), copy: copy,
                coordinator: coordinator, cancel: menu.Cancel);
        Control cover = root.GetChild<Control>(idx: -1);
        (FoundationCoordinator Guest, Action Complete) progress = ProgressGuest();
        replace(obj: progress.Guest);
        menu.Tick(nowMilliseconds: 5);
        Reads(screen: screen, cover: cover, status: copy.Text(id: "join.receiving"));
        yield return (true, "");
        progress.Complete();
        Reads(screen: screen, cover: cover, status: copy.Text(id: "join.ready"));
        yield return (false, null);
        menu.Tick(nowMilliseconds: 6);
        yield return (false, "");
        replace(obj: null);
        screen.Show();
        Require(value: !cover.Visible, message: "JOIN_SCREEN_STAYS_WITHOUT_A_JOIN");
        root.RemoveChild(node: cover);
        cover.QueueFree();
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

    /// <summary>The guest stands before the run, and the screen shows its name and its step.</summary>
    private static void Reads(LoadingScreen screen, Control cover, string status)
    {
        screen.Show();
        Require(value: cover.Visible && StringComparer.Ordinal.Equals(x: status,
                y: cover.GetNode<Label>(path: "Status").Text), message: "JOIN_SCREEN_WRONG_STEP");
        Require(value: cover.GetNode<Label>(path: "Name").Text is "Feedback",
                message: "JOIN_SCREEN_WRONG_NAME");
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
