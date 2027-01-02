using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Injects nonce-scoped synthetic native events, independently from read-only observations.</summary>
internal static class FoundationAutomation
{
    /// <summary>
    /// Gets the last answer to a request to close the victory card: its sequence, and whether the card was closed. Null
    /// before the first request.
    /// </summary>
    internal static object? CampaignContinue { get; private set; }

#if DEBUG
    /// <summary>
    /// Gets the time of a frame for the run. While a driver holds the clock it is 0, in every run that follows too, and
    /// only its own steps move the world. So two runs can take exactly the same steps.
    /// </summary>
    internal static long Elapsed(long milliseconds)
    {
        return _held ? 0 : milliseconds;
    }
#endif

    internal static int Port(int fallback)
    {
        string? value = System.Environment.GetEnvironmentVariable(variable: "KZ_LAN_PORT");
        return value is null ? fallback : int.Parse(s: value, provider: CultureInfo.InvariantCulture);
    }

    internal static bool FixtureOwned()
    {
#if DEBUG
        string? nonce = System.Environment.GetEnvironmentVariable(variable: "KZ_LAN_NONCE");
        string? owner = System.Environment.GetEnvironmentVariable(variable: "KZ_FIXTURE_OWNER");
        return nonce is not null && StringComparer.Ordinal.Equals(x: nonce, y: owner)
                && FoundationObservationScope.Directory() is not null;
#else
        return false;
#endif
    }

    internal static string? TakeFixture(bool host)
    {
        string? role = System.Environment.GetEnvironmentVariable(variable: "KZ_LAN_ROLE");
        if (!FixtureOwned() || role is not ("solo" or "host") || (role is "host") != host
                || FoundationObservationScope.Directory() is not { } directory)
        {
            return null;
        }

        string file = Path.Combine(path1: directory, path2: "fixture.request");
        var info = new FileInfo(fileName: file);
        if (!info.Exists)
        {
            return null;
        }

        if (info.Length is < 1 or > 16 || info.Attributes.HasFlag(flag: FileAttributes.ReparsePoint))
        {
            throw new InvalidDataException(message: "FIXTURE_SELECTION_OWNERSHIP");
        }

        string mode = File.ReadAllText(path: file);
        File.Delete(path: file);
        return mode;
    }

    /// <summary>
    /// Delivers one input.request, deletes it and writes one newline-terminated input.ack line: the request's sequence,
    /// then, for a survivors-action request only (including the camp kinds), a space and the sequence that request
    /// allocated. Every other request, including survivors-workspace, fixture-attack, fixture-structure-attack and
    /// spectator-proof-lethal requests, acks its own sequence alone.
    /// When the file system refuses the deletion or the write, for example because a scanner holds the file, the next
    /// frames try again: a delivered request is never delivered twice, and its ack is never lost.
    /// An error thrown before Deliver returns (for example DRIVER_ACTION) leaves the request in place, with no ack. So
    /// does a focus request for a control that is not there: a window draws its new controls later in the frame, and an
    /// error here would end every frame before it can.
    /// </summary>
    internal static void Tick(Control root, MainThreadGateway gateway, FoundationCoordinator? coordinator)
    {
        gateway.RequireThread();
        string? nonce = System.Environment.GetEnvironmentVariable(variable: "KZ_LAN_NONCE");
        string? directory = FoundationObservationScope.Directory();
        if (nonce is null || directory is null)
        {
            return;
        }

        string file = Path.Combine(path1: directory, path2: "input.request");
        if (!Acknowledge(directory: directory, request: file) || !File.Exists(path: file))
        {
            return;
        }

        string? json = ReadRequest(file: file);
        if (json is null)
        {
            return;
        }

        using var document = JsonDocument.Parse(json: json);
        JsonElement request = document.RootElement;
        if (!StringComparer.Ordinal.Equals(x: request.GetProperty(propertyName: "nonce").GetString(), y: nonce))
        {
            throw new InvalidOperationException(message: "DRIVER_NONCE");
        }

        if (request.GetProperty(propertyName: "action").GetString() is "focus" && root.GetNodeOrNull<Control>(
                path: request.GetProperty(propertyName: "control").GetString() ?? "") is null)
        {
            return;
        }

        long submitted = Deliver(root: root, request: request, gateway: gateway, coordinator: coordinator);
        string acknowledged = request.GetProperty(propertyName: "sequence").GetInt64().ToString(
                provider: CultureInfo.InvariantCulture);
        _ack = (submitted > 0 ? acknowledged + " " + submitted.ToString(provider: CultureInfo.InvariantCulture)
                : acknowledged) + "\n";
        _ = Acknowledge(directory: directory, request: file);
    }

    /// <summary>The ack of a delivered request that is not written yet, or null.</summary>
    private static string? _ack;

#if DEBUG
    private static bool _held;
#endif

    /// <summary>
    /// Deletes the delivered request and then writes its ack; true when no ack is open any more. The driver gives its
    /// next request only after the ack, so the order is safe, and both steps can be repeated.
    /// </summary>
    private static bool Acknowledge(string directory, string request)
    {
        if (_ack is null)
        {
            return true;
        }

        try
        {
            File.Delete(path: request);
            File.WriteAllText(path: Path.Combine(path1: directory, path2: "input.ack"), contents: _ack);
            _ack = null;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string? ReadRequest(string file)
    {
        try
        {
            return File.ReadAllText(path: file);
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Delivers one request; returns the sequence a survivors-action request allocated, else 0.</summary>
    private static long Deliver(Control root, JsonElement request, MainThreadGateway gateway,
            FoundationCoordinator? coordinator)
    {
        gateway.RequireThread();
        string action = request.GetProperty(propertyName: "action").GetString() ?? "";
        if (action is "focus")
        {
            root.GetNode<Control>(path: request.GetProperty(propertyName: "control").GetString() ?? "").GrabFocus();
        }
        else if (action is "address")
        {
            root.GetNode<LineEdit>(path: "Browser/Address").Text = request.GetProperty(propertyName: "address")
                    .GetString() ?? "";
        }
        else if (action is "regression-browser")
        {
            FoundationNativeRegression.Browser(root: root, gateway: gateway);
            FoundationNativeRegression.Projection(root: root, gateway: gateway);
            ScreenRegression.Menu(root: root, gateway: gateway);
            ScreenRegression.StartTexts(root: root, gateway: gateway);
            ScreenRegression.FailedStart(root: root, gateway: gateway);
            LookRegression.All(root: root, gateway: gateway);
            ScreenRegression.EntryPlace(root: root, gateway: gateway);
            ScreenRegression.Roster(root: root, gateway: gateway);
            ScreenRegression.OldMessage(root: root, gateway: gateway);
            ScreenRegression.HeldView(root: root, gateway: gateway);
            ConnectionRegression.SlowGuest(gateway: gateway);
        }
        else if (action is "key")
        {
            var code = (Key)request.GetProperty(propertyName: "key").GetInt64();
            using var key = new InputEventKey
            {
                PhysicalKeycode = code,
                Keycode = code,
                Pressed = request.GetProperty(propertyName: "pressed").GetBoolean()
            };
            Input.ParseInputEvent(@event: key);
        }
        else if (action is "click-world" or "point-world")
        {
            PointWorld(root: root, request: request, gateway: gateway, click: action is "click-world");
        }
#if DEBUG
        else if (DeliverFixture(action: action, request: request, coordinator: coordinator)
                || DeliverCampaign(action: action, request: request, coordinator: coordinator)
                || CloseWindow(root: root, action: action, gateway: gateway)
                || ClickControl(root: root, action: action, request: request, gateway: gateway)
                || WriteText(root: root, action: action, request: request, gateway: gateway))
        {
            return 0;
        }
        else if (DeliverSurvivors(root: root, action: action, request: request, coordinator: coordinator)
                is { } submitted)
        {
            return submitted;
        }
#endif
        else { throw new InvalidOperationException(message: "DRIVER_ACTION"); }

        return 0;
    }

#if DEBUG
    /// <summary>Delivers a lethal-attack observation or a fixture action; false when the request is neither.</summary>
    private static bool DeliverFixture(string action, JsonElement request, FoundationCoordinator? coordinator)
    {
        if (action is "fixture-hold" && FixtureOwned())
        {
            _held = request.GetProperty(propertyName: "Held").GetBoolean();
            return true;
        }

        if (action is "spectator-proof-lethal" && DisplayServer.GetName() is "headless"
                && coordinator?.ObserveLethalAttack() == true)
        {
            return true;
        }

        if (action is "fixture-attack" or "fixture-step" or "fixture-structure-attack" or "fixture-portal-attack"
                && FixtureOwned() && coordinator?.FixtureAction(action: action, request: request) == true)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Closes the victory card for the driver; false when the request is another one. It is delivered also when nothing
    /// was closed, on a guest for example, and <see cref="CampaignContinue"/> says so.
    /// </summary>
    private static bool DeliverCampaign(string action, JsonElement request, FoundationCoordinator? coordinator)
    {
        if (action is not "campaign-continue" || !FixtureOwned() || DisplayServer.GetName() is not "headless")
        {
            return false;
        }

        CampaignContinue = new
        {
            sequence = request.GetProperty(propertyName: "sequence").GetInt64(),
            closed = coordinator?.ContinueAfterVictory() == true,
        };
        return true;
    }

    /// <summary>
    /// Does what the engine does when a player presses the cross of the window; false when the request is another one.
    /// </summary>
    private static bool CloseWindow(Control root, string action, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (action is not "close-window" || !FixtureOwned())
        {
            return false;
        }

        Window window = root.GetTree().Root;
        window.PropagateNotification(what: (int)Node.NotificationWMCloseRequest);
        window.EmitSignal(signal: Window.SignalName.CloseRequested);
        return true;
    }

    /// <summary>
    /// Presses or releases the left mouse button in the middle of a named control; false when the request is another
    /// one. A game without a window writes no places, and some buttons take only the mouse. A request marks the second
    /// press of a double click itself.
    /// </summary>
    private static bool ClickControl(Control root, string action, JsonElement request, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (action is not "click-control" || !FixtureOwned() || DisplayServer.GetName() is not "headless")
        {
            return false;
        }

        string name = request.GetProperty(propertyName: "control").GetString() ?? "";
        if (root.GetNodeOrNull<Control>(path: name) is not { } target || !target.IsVisibleInTree())
        {
            throw new InvalidOperationException(message: "DRIVER_CONTROL " + name);
        }

        Vector2 point = root.GetViewport().GetFinalTransform() * target.GetGlobalTransformWithCanvas()
                * (target.Size / 2);
        Mouse(point: point, pressed: request.GetProperty(propertyName: "pressed").GetBoolean(),
                twice: request.TryGetProperty(propertyName: "double", value: out JsonElement second)
                        && second.GetBoolean());
        return true;
    }

    /// <summary>
    /// Writes a text into a named field, and the field tells its change as if a player typed; false when the request is
    /// another one. It works in every owned run, also in one with a window.
    /// </summary>
    private static bool WriteText(Control root, string action, JsonElement request, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (action is not "text" || !FixtureOwned())
        {
            return false;
        }

        string name = request.GetProperty(propertyName: "control").GetString() ?? "";
        if (root.GetNodeOrNull<LineEdit>(path: name) is not { Editable: true } field || !field.IsVisibleInTree())
        {
            throw new InvalidOperationException(message: "DRIVER_CONTROL " + name);
        }

        string text = request.GetProperty(propertyName: "text").GetString() ?? "";
        field.GrabFocus();
        field.Text = text;
        field.EmitSignal(signal: LineEdit.SignalName.TextChanged, args: text);
        return true;
    }

    /// <summary>Null when the request is not a survivors one or is refused; else 0 or the allocated sequence.</summary>
    private static long? DeliverSurvivors(Control root, string action, JsonElement request,
            FoundationCoordinator? coordinator)
    {
        if (action is "survivors-focused" && FixtureOwned() && DisplayServer.GetName() is "headless")
        {
            string target = request.GetProperty(propertyName: "control").GetString() ?? "";
            if (root.GetNodeOrNull<Control>(path: target)?.HasFocus() != true)
            {
                throw new InvalidOperationException(message: "DRIVER_FOCUS " + target);
            }

            return 0;
        }

        if (action is "survivors-action" or "survivors-workspace" && FixtureOwned()
                && DisplayServer.GetName() is "headless" && coordinator is not null)
        {
            return SubmitSurvivors(coordinator: coordinator, action: action, request: request);
        }

        return null;
    }

    /// <summary>
    /// Null when refused; else the allocated run-action sequence, or 0 for any workspace request. The kinds save, load
    /// and settings do not exist. A test sends them as a changed guest would, to see that the host refuses them.
    /// </summary>
    private static long? SubmitSurvivors(FoundationCoordinator coordinator, string action, JsonElement request)
    {
        if (action is "survivors-workspace")
        {
            return coordinator.RequestRunWorkspace(own: request.GetProperty(propertyName: "own")
                    .Deserialize<ImmutableArray<long>>(), external: request.GetProperty(propertyName: "external")
                            .Deserialize<ImmutableArray<long>>()) ? 0 : null;
        }

        string? kind = request.GetProperty(propertyName: "kind").GetString();
        return kind is "select" or "browse" or "quick" or "place" or "merge" or "drop" or "assign" or "food" or "close"
                or "respawn" or "save" or "load" or "settings"
                || kind is not null && FoundationCampProtocol.ActionKinds.Contains(item: kind,
                        equalityComparer: StringComparer.Ordinal)
                ? coordinator.SubmitRunAction(kind: kind, request: request.GetProperty(propertyName: "request"))
                        ?.sequence : null;
    }
#endif

    /// <summary>
    /// Moves the pointer to a point of the view and, for a click, presses or releases a button there: the left one, or
    /// the right one when the request says <c>"button": "right"</c>. A request marks the second press of a double
    /// click itself, as the system does for a real mouse. The events enter where the events of a real mouse enter, so a
    /// game without a window also keeps the pointer at that point between requests.
    /// </summary>
    private static void PointWorld(Control root, JsonElement request, MainThreadGateway gateway, bool click)
    {
        gateway.RequireThread();
        Vector2 point = root.GetViewport().GetFinalTransform() * new Vector2(
                x: request.GetProperty(propertyName: "x").GetSingle(),
                y: request.GetProperty(propertyName: "y").GetSingle());
        Mouse(point: point, pressed: click ? request.GetProperty(propertyName: "pressed").GetBoolean() : null,
                twice: request.TryGetProperty(propertyName: "double", value: out JsonElement second)
                        && second.GetBoolean(),
                right: request.TryGetProperty(propertyName: "button", value: out JsonElement side)
                        && side.ValueKind is JsonValueKind.String && side.ValueEquals(text: "right"));
    }

    /// <summary>
    /// Moves the pointer and, with a state, presses or releases the left or the right button there. The second press
    /// of a double click says so itself.
    /// </summary>
    private static void Mouse(Vector2 point, bool? pressed, bool twice = false, bool right = false)
    {
        using var movement = new InputEventMouseMotion { Position = point, GlobalPosition = point };
        Input.ParseInputEvent(@event: movement);
        if (pressed is not { } down)
        {
            return;
        }

        using var button = new InputEventMouseButton
        {
            Position = point,
            GlobalPosition = point,
            ButtonIndex = right ? MouseButton.Right : MouseButton.Left,
            Pressed = down,
            DoubleClick = twice
        };
        Input.ParseInputEvent(@event: button);
    }
}
