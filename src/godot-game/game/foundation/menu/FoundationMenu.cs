using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Core.Snapshot;
#if DEBUG
using KingdomZombies.Foundation.Automation;
#endif
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Owns native profile and browser controls around independent production services.</summary>
internal sealed class FoundationMenu
{
    internal FoundationMenu(Control root, MainThreadGateway gateway, FoundationServices services,
            Action join, Action back, Func<FoundationCoordinator?> coordinator,
            Action<FoundationCoordinator?> replace, FoundationInput input, FoundationRuntimeState runtime)
    {
        _root = root;
        _gateway = gateway;
        _services = services;
        _join = join;
        _back = back;
        _coordinator = coordinator;
        _replace = replace;
        _input = input;
        _runtime = runtime;
        _profilePane = new MenuProfilePane(root: root, gateway: gateway, services: services);
        _browserPane = new MenuBrowserPane(root: root, gateway: gateway, services: services, input: input);
    }

    internal string? RequestedAddress { get; private set; }
    internal string RequestedSessionId { get; private set; } = "";

    /// <summary>Gets or sets the day on which the last shown run was lost, or null.</summary>
    internal int? DefeatDay { get; set; }

    internal void JoinSelected()
    {
        if (_services.Browser.Selected is SessionAdvertisement selected && selected.Availability is "Available"
                && selected.Occupied < 4)
        {
            _origin = "Browser/Footer/JoinSession";
            Submit(address: selected.Address + ":" + selected.Port.ToString(provider: CultureInfo.InvariantCulture),
                    expectedSessionId: selected.SessionId);
        }
    }

    internal void Attach()
    {
        _gateway.RequireThread();
        _root.GetNode<Button>(path: "Menu/NewProfile").Pressed += _profilePane.NewProfile;
        _root.GetNode<OptionButton>(path: "Menu/Profiles").ItemSelected += _profilePane.ProfileChosen;
        _root.GetNode<LineEdit>(path: "Menu/Name").TextSubmitted += _profilePane.NameSubmitted;
        _root.GetNode<LineEdit>(path: "Menu/Name").FocusExited += _profilePane.NameFocusLost;
        _root.GetNode<LineEdit>(path: "Browser/Address").TextSubmitted += AddressSubmitted;
        _root.GetNode<LineEdit>(path: "Browser/Address").FocusEntered += _browserPane.HideDetail;
        _root.GetNode<Button>(path: "Browser/Refresh").Pressed += Refresh;
        _root.GetNode<Button>(path: "Browser/Refresh").FocusEntered += _browserPane.HideDetail;
        _root.GetNode<Button>(path: "Browser/Footer/JoinSession").Pressed += JoinSelected;
        _root.GetNode<Button>(path: "Browser/Footer/Cancel").Pressed += Cancel;
        _root.GetNode<Button>(path: "Browser/Footer/Back").Pressed += Back;
        foreach (Control control in _root.FindChildren(pattern: "*", type: "Control", recursive: true,
                owned: false).OfType<Control>())
        {
            control.FocusEntered += FocusChanged;
            _focusControls.Add(item: control);
        }
        _services.Identity.Load();
        _profilePane.Profiles();
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        _root.GetNode<Button>(path: "Menu/NewProfile").Pressed -= _profilePane.NewProfile;
        _root.GetNode<OptionButton>(path: "Menu/Profiles").ItemSelected -= _profilePane.ProfileChosen;
        _root.GetNode<LineEdit>(path: "Menu/Name").TextSubmitted -= _profilePane.NameSubmitted;
        _root.GetNode<LineEdit>(path: "Menu/Name").FocusExited -= _profilePane.NameFocusLost;
        _root.GetNode<LineEdit>(path: "Browser/Address").TextSubmitted -= AddressSubmitted;
        _root.GetNode<LineEdit>(path: "Browser/Address").FocusEntered -= _browserPane.HideDetail;
        _root.GetNode<Button>(path: "Browser/Refresh").Pressed -= Refresh;
        _root.GetNode<Button>(path: "Browser/Refresh").FocusEntered -= _browserPane.HideDetail;
        _root.GetNode<Button>(path: "Browser/Footer/JoinSession").Pressed -= JoinSelected;
        _root.GetNode<Button>(path: "Browser/Footer/Cancel").Pressed -= Cancel;
        _root.GetNode<Button>(path: "Browser/Footer/Back").Pressed -= Back;
        foreach (Control control in _focusControls)
        {
            control.FocusEntered -= FocusChanged;
        }

        _focusControls.Clear();
        _services.Discovery.Dispose();
    }

    internal bool CommitName()
    {
        return _profilePane.CommitName();
    }

    internal void Browse()
    {
        _gateway.RequireThread();
        _attemptError = false;
        _root.GetNode<Label>(path: "Browser/Feedback").Text = "";
        _services.Discovery.Refresh();
        _root.GetNode<Label>(path: "Browser/Summary").Text = _profilePane.Summary();
        _root.GetNode<Control>(path: "Browser/Refresh").GrabFocus();
    }

    internal void Tick(long nowMilliseconds)
    {
        _gateway.RequireThread();
        Advertise();
        _services.Update(nowMilliseconds: nowMilliseconds);
        if (_coordinator()?.Ready == true)
        {
            _attemptError = false;
            _root.GetNode<Label>(path: "Browser/Feedback").Text = "";
        }

        if (!_root.GetNode<Control>(path: "Browser").Visible)
        {
            return;
        }

        bool joining = _coordinator() is FoundationCoordinator { Ready: false };
        _browserPane.Lock(joining: joining);
        if (!joining)
        {
            _browserPane.Rows();
            if (!_attemptError)
            {
                _root.GetNode<Label>(path: "Browser/Discovery").Text = _services.Browser.Feedback;
            }
        }
        else
        {
            if (_coordinator()?.InstalledRevision >= 0)
            {
                _root.GetNode<Label>(path: "Browser/Feedback").Text = "Receiving session state…";
            }
        }
    }

    internal void Attempt(string origin)
    {
        _gateway.RequireThread();
        _origin = origin;
        _browserPane.HideDetail();
        _attemptError = false;
        _browserPane.Lock(joining: true);
        _root.GetNode<Control>(path: "Browser/Footer/Cancel").GrabFocus();
    }

    internal void Recover(string message)
    {
        _gateway.RequireThread();
        _attemptError = message.Length > 0;
        _browserPane.Lock(joining: false);
        _root.GetNode<Label>(path: "Browser/Feedback").Text = FoundationCopy.Error(reason: message);
        Control focus = _root.GetNode<Control>(path: message.Contains(value: "profile",
                comparisonType: StringComparison.OrdinalIgnoreCase) ? "Browser/Footer/Back" : _origin);
        if (focus is Button button && button.Disabled)
        {
            focus = _root.GetNode<Control>(path: "Browser/Address");
        }

        focus.GrabFocus();
    }

    internal void Activate(Button button)
    {
        _gateway.RequireThread();
        if (!button.Disabled && button.IsVisibleInTree())
        {
            button.EmitSignal(signal: BaseButton.SignalName.Pressed);
        }
    }

    internal bool PopupOpen()
    {
        _gateway.RequireThread();
        return _root.GetNode<OptionButton>(path: "Menu/Profiles").GetPopup().Visible;
    }

    internal void CancelAttempt()
    {
        RequestedSessionId = "";
        _replace(obj: null);
        _input.Clear();
    }

    internal void Escape()
    {
        _gateway.RequireThread();
        if (_coordinator()?.Ready == true)
        {
            return;
        }

        if (_coordinator() is not null)
        {
            Cancel();
        }
        else if (_root.GetNode<Control>(path: "Browser").Visible)
        {
            Back();
        }
        else
        {
            _back();
        }
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationServices _services;
    private readonly Action _join;
    private readonly Action _back;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Action<FoundationCoordinator?> _replace;
    private readonly FoundationInput _input;
    private readonly FoundationRuntimeState _runtime;
    private readonly MenuProfilePane _profilePane;
    private readonly MenuBrowserPane _browserPane;
    private readonly List<Control> _focusControls = [];
    private string _origin = "Browser/JoinAddress";
    private bool _attemptError;

    private void FocusChanged()
    {
        _input.Clear();
    }

    private void AddressSubmitted(string text)
    {
        Submit(address: text);
    }

    private void Refresh()
    {
        _gateway.RequireThread();
        _attemptError = false;
        _root.GetNode<Label>(path: "Browser/Feedback").Text = "";
        _services.Browser.Refresh();
        _services.Discovery.Refresh();
        _browserPane.HideDetail();
    }

    private void Cancel()
    {
        CancelAttempt();
        Recover(message: "Join cancelled. Choose a session or enter a host address.");
    }

    private void Back()
    {
        _gateway.RequireThread();
        _back();
        _root.GetNode<Control>(path: "Menu/Join").GrabFocus();
    }

    private void Submit(string address, string expectedSessionId = "")
    {
        RequestedAddress = address;
        RequestedSessionId = expectedSessionId;
        try
        {
            _join();
        }
        finally
        {
            RequestedAddress = null;
            RequestedSessionId = "";
        }
    }

    private void Advertise()
    {
        if (_runtime.Hosting && _coordinator() is { Snapshot: FoundationSnapshot snapshot } host
                && _services.Identity.Selected is PlayerProfile profile)
        {
            int count = snapshot.Participants.Length;
            int port = 47778;
#if DEBUG
            port = FoundationAutomation.Port(fallback: port);
#endif
            _services.Discovery.Advertise(advertisement: new SessionAdvertisement(sessionId: snapshot.SessionId,
                    sessionName: FoundationDisplay.Label(value: profile.DisplayName + "'s camp"),
                    hostLabel: FoundationDisplay.Label(value: profile.DisplayName), address: "",
                    port: port, occupied: count, availability: host.Admission.Availability,
                    protocol: FoundationProtocol.Version,
                    content: FoundationProtocol.Content));
        }
    }
}
