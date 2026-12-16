using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Session.SessionJson;

namespace KingdomZombies.Inspection.Session;

/// <summary>Builds the native session panels of the inspection hub and removes the nodes it owns.</summary>
internal sealed class SessionPanels
{
    internal SessionPanels(MainThreadGateway gateway, Control root, List<Node> owned, Func<long> generation,
            Func<bool> accepting)
    {
        _gateway = gateway;
        _root = root;
        _owned = owned;
        _generation = generation;
        _accepting = accepting;
    }

    internal VBoxContainer Attach(JsonElement state)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "Session",
            Size = new Vector2(x: 1168, y: 640),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres")),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"));
        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        panel.AddChild(node: scroll);
        var content = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(node: content);
        Label(parent: content, name: "Title", text: Text(value: state, key: "title"));
        Label(parent: content, name: "Identity", text: Text(value: state, key: "id"));
        Label(parent: content, name: "Scope", text: "Layout example — gameplay actions are not active.");
        Label(parent: content, name: "Status", text: Text(value: state, key: "status"));
        return content;
    }

    internal void Main(VBoxContainer content)
    {
        _gateway.RequireThread();
        var menu = new VBoxContainer { Name = "MainMenu" };
        content.AddChild(node: menu);
        Label(parent: menu, name: "GameTitle", text: "KingdomZombies");
        foreach (string action in new[] { "New solo run", "Host run", "LAN sessions", "Manual address",
                "Saved runs", "Settings", "Controls", "Exit" })
        {
            Action(parent: menu, name: "Choice" + menu.GetChildCount(), text: action);
        }
    }

    internal void Setup(JsonElement state, VBoxContainer content, bool host)
    {
        _gateway.RequireThread();
        var form = new GridContainer { Name = host ? "HostSetup" : "SoloSetup", Columns = 2 };
        content.AddChild(node: form);
        Label(parent: form, name: "NameCaption", text: "Run name");
        var name = new LineEdit
        {
            Name = "RunName",
            Text = Text(value: state, key: "runName"),
            Editable = false,
            CustomMinimumSize = new Vector2(x: 400, y: 48)
        };
        form.AddChild(node: name);
        RunFacts(parent: content, state: state);
        Label(parent: content, name: "Authority",
                text: "Host balance applies at new-run start or load; no live reload.");
        Action(parent: content, name: "Start", text: host ? "Create LAN session" : "Start solo run");
    }

    internal void Browser(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        Action(parent: content, name: "Refresh", text: "Refresh LAN sessions");
        var servers = new VBoxContainer { Name = "Servers" };
        content.AddChild(node: servers);
        foreach (JsonElement server in state.GetProperty(propertyName: "servers").EnumerateArray())
        {
            var row = new PanelContainer { Name = "Server" + servers.GetChildCount() };
            servers.AddChild(node: row);
            row.SetMeta(name: "resource_id", value: Text(value: server, key: "serverId"));
            var facts = new VBoxContainer { Name = "Facts" };
            row.AddChild(node: facts);
            Label(parent: facts, name: "ServerId", text: Text(value: server, key: "serverId"));
            RunFacts(parent: facts, state: server);
            string status = Text(value: server, key: "joinStatus");
            Action(parent: facts, name: "Join", text: "Join session", available: Same(left: status, right: "ready"));
            Label(parent: facts, name: "JoinStatus", text: status);
        }
        int count = servers.GetChildCount();
        Label(parent: content, name: "Count", text: count + (count == 1 ? " session" : " sessions"));
        if (count == 0)
        {
            Label(parent: content, name: "Empty", text:
                    Same(left: Text(value: state, key: "status"), right: "discovering")
                            ? "Discovering LAN sessions…" : "No LAN sessions found. Refresh or enter an address.");
        }
    }

    internal void Manual(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        var address = new LineEdit
        {
            Name = "Address",
            Text = state.GetProperty(propertyName: "address").GetString(),
            Editable = false,
            PlaceholderText = "Host address",
            CustomMinimumSize = new Vector2(x: 400, y: 48)
        };
        content.AddChild(node: address);
        Label(parent: content, name: "Validation", text: Text(value: state, key: "validation"));
        Action(parent: content, name: "Connect", text: "Join address",
                available: Same(left: Text(value: state, key: "status"), right: "valid"));
    }

    internal void Lobby(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        RunFacts(parent: content, state: state);
        var roster = new GridContainer { Name = "Roster", Columns = 2 };
        content.AddChild(node: roster);
        foreach (JsonElement player in state.GetProperty(propertyName: "players").EnumerateArray())
        {
            Label(parent: roster, name: "Player" + roster.GetChildCount(), text: Text(value: player, key: "id"));
            Label(parent: roster, name: "Name" + roster.GetChildCount(), text: Text(value: player, key: "name"));
        }
        Action(parent: content, name: "Begin", text: state.GetProperty(propertyName: "inProgress").GetBoolean()
                ? "Resume run" : "Start run");
        Label(parent: content, name: "LateJoin",
                text: "The host can start alone. Guests may join later without new supplies.");
    }

    internal void Join(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        foreach (string key in new[] { "serverId", "runId", "address", "message", "detail" })
        {
            Label(parent: content, name: key, text: Text(value: state, key: key));
        }
        var progress = new ProgressBar
        {
            Name = "Transfer",
            MaxValue = 100,
            Value = state.GetProperty(propertyName: "progress").GetInt32()
        };
        content.AddChild(node: progress);
        Label(parent: content, name: "World",
                text: "Existing participants continue playing. Joining actions wait for ready state.");
        Label(parent: content, name: "Timeouts", text: "Join timeout "
                + state.GetProperty(propertyName: "timeoutSeconds")
                + " seconds · Host loss " + state.GetProperty(propertyName: "lossSeconds") + " seconds");
        Action(parent: content, name: "Return", text: "Return to main menu");
    }

    internal void Saves(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        Label(parent: content, name: "SelectedRun", text: Text(value: state, key: "selectedRun"));
        var saves = new VBoxContainer { Name = "SavedRuns" };
        content.AddChild(node: saves);
        foreach (JsonElement save in state.GetProperty(propertyName: "saves").EnumerateArray())
        {
            var row = new VBoxContainer { Name = "Save" + saves.GetChildCount() };
            saves.AddChild(node: row);
            row.SetMeta(name: "resource_id", value: Text(value: save, key: "saveId"));
            foreach (string key in new[] { "saveId", "runId", "runName", "result", "time", "kind", "compatibility",
                    "detail" })
            {
                Label(parent: row, name: key, text: Text(value: save, key: key));
            }
            Label(parent: row, name: "Day", text: "Day " + save.GetProperty(propertyName: "day"));
            Label(parent: row, name: "Retained", text: save.GetProperty(propertyName: "older").GetBoolean()
                    ? "Retained older save" : "Latest successful save");
            Action(parent: row, name: "Load", text: "Load selected save",
                    available: Text(value: save, key: "compatibility") is "Compatible" or "Legacy layout");
        }
        Label(parent: content, name: "Count", text: saves.GetChildCount() + " saves");
        Label(parent: content, name: "Integrity",
                text: "Failed saves preserve the last valid save. Originals remain intact.");
    }

    internal void Exit(JsonElement state, VBoxContainer content, bool host)
    {
        _gateway.RequireThread();
        Label(parent: content, name: "Departure", text: SessionLayouts.Departure(host: host));
        Label(parent: content, name: "Reason", text: Text(value: state, key: "reason"));
        if (!host)
        {
            Label(parent: content, name: "Survivor",
                    text: "Your survivor and belongings remain in the world under NPC control, vulnerable.");
            Action(parent: content, name: "Leave", text: "Leave session");
            Action(parent: content, name: "Stay", text: "Stay in session");
            return;
        }
        Label(parent: content, name: "HostScope",
                text: "Host departure ends the session for everyone. There is no host migration.");
        bool failed = Same(left: Text(value: state, key: "status"), right: "save-failed");
        Action(parent: content, name: "Retry", text: failed ? "Retry save" : "Save and end session");
        Action(parent: content, name: "Return", text: "Return to play");
        if (failed)
        {
            Action(parent: content, name: "EndWithoutSave", text: "End without latest save");
            long generation = _generation();
            content.GetNode<Button>(path: "EndWithoutSave").Pressed += () =>
                    RequestConfirmation(generation: generation);
        }
    }

    internal void RequestConfirmation(long generation)
    {
        _gateway.RequireThread();
        if (!_accepting() || generation != _generation())
        {
            return;
        }
        if (_root.HasNode(path: "SessionConfirmation"))
        {
            return;
        }
        var panel = new PanelContainer
        {
            Name = "SessionConfirmation",
            ZIndex = 50,
            Position = new Vector2(x: 100, y: 100),
            Size = new Vector2(x: 960, y: 340),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        var content = new VBoxContainer { Name = "Content" };
        panel.AddChild(node: content);
        Label(parent: content, name: "Message", text: "End the session without the latest save? "
                + "Progress since the last successful save will be lost.");
        Action(parent: content, name: "Confirm", text: "End without latest save");
        Action(parent: content, name: "Return", text: "Return to play");
        content.GetNode<Button>(path: "Return").GrabFocus();
        content.GetNode<Button>(path: "Confirm").Pressed += () =>
                FinishConfirmation(generation: generation, confirmed: true);
        content.GetNode<Button>(path: "Return").Pressed += () =>
                FinishConfirmation(generation: generation, confirmed: false);
    }

    internal void Outcome(JsonElement state, VBoxContainer content, bool victory)
    {
        _gateway.RequireThread();
        Label(parent: content, name: "Run", text: Text(value: state, key: "runId") + " · Day "
                + state.GetProperty(propertyName: "day"));
        Label(parent: content, name: "Result",
                text: victory ? "Victory recorded. Living zombies can still threaten the camp."
                        : "Defeat recorded for this continuation.");
        int earlier = state.GetProperty(propertyName: "earlierVictoryDay").GetInt32();
        Label(parent: content, name: "EarlierVictory", text: earlier > 0 ? "Earlier victory retained · Day " + earlier
                : "No earlier victory recorded");
        if (victory)
        {
            Action(parent: content, name: "Continue", text: "Continue");
        }
        else
        {
            Action(parent: content, name: "Load", text: "Load retained save");
            Action(parent: content, name: "New", text: "New run");
        }
        Action(parent: content, name: "Main", text: "Main menu");
    }

    internal void Diagnostics(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        var diagnostics = new VBoxContainer { Name = "Diagnostics" };
        content.AddChild(node: diagnostics);
        foreach (JsonElement row in state.GetProperty(propertyName: "diagnostics").EnumerateArray())
        {
            Label(parent: diagnostics, name: "Diagnostic" + diagnostics.GetChildCount(), text:
                    Text(value: row, key: "id") + ": " + Text(value: row, key: "file") + ", field "
                            + Text(value: row, key: "field") + ", value " + Text(value: row, key: "value")
                            + " — " + Text(value: row, key: "reason") + " · Unavailable · Pack incomplete");
        }
    }

    internal void Label(Node parent, string name, string text)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(x: 0, y: 32),
            FocusMode = Control.FocusModeEnum.All
        };
        parent.AddChild(node: label);
    }

    internal void Action(Node parent, string name, string text, bool available = true)
    {
        _gateway.RequireThread();
        var action = new Button
        {
            Name = name,
            Text = text,
            Disabled = !available,
            FocusMode = available ? Control.FocusModeEnum.All : Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(x: 0, y: 48),
            TooltipText = "Inspection example only"
        };
        parent.AddChild(node: action);
    }

    internal void Clear()
    {
        _gateway.RequireThread();
        foreach (Node node in _owned)
        {
            _root.RemoveChild(node: node);
            node.Free();
        }
        _owned.Clear();
    }

    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly List<Node> _owned;
    private readonly Func<long> _generation;
    private readonly Func<bool> _accepting;

    private void RunFacts(Node parent, JsonElement state)
    {
        _gateway.RequireThread();
        foreach (string key in new[] { "runId", "runName", "host", "address", "compatibility" })
        {
            Label(parent: parent, name: key, text: key + ": " + Text(value: state, key: key));
        }
        Label(parent: parent, name: "Capacity", text: "Participants " + state.GetProperty(propertyName: "participants")
                + " / " + state.GetProperty(propertyName: "capacity"));
        Label(parent: parent, name: "Progress", text: state.GetProperty(propertyName: "inProgress").GetBoolean()
                ? "Run in progress" : "Not started");
    }

    private void FinishConfirmation(long generation, bool confirmed)
    {
        _gateway.RequireThread();
        if (!_accepting() || generation != _generation() || !_root.HasNode(path: "SessionConfirmation"))
        {
            return;
        }
        Control panel = _root.GetNode<Control>(path: "SessionConfirmation");
        panel.Visible = false;
        panel.ProcessMode = Node.ProcessModeEnum.Disabled;
        foreach (Button button in panel.GetNode(path: "Content").GetChildren().OfType<Button>())
        {
            button.FocusMode = Control.FocusModeEnum.None;
            button.Disabled = true;
        }
        panel.QueueFree();
        _owned.Remove(item: panel);
        Label(parent: _root.GetNode(path: "Session/Scroll/Content"), name: "ConfirmationResult",
                text: confirmed ? "Confirmed inspection example; no save or session operation executed."
                        : "Returned to play example; progress retained.");
    }
}
