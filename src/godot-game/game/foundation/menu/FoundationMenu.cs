using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Owns native profile and browser controls around independent production services.</summary>
internal sealed class FoundationMenu
{
    internal FoundationMenu(Control root, MainThreadGateway gateway, FoundationServices services,
            Action join, Action back, Func<FoundationCoordinator?> coordinator,
            Action<FoundationCoordinator?> replace, FoundationInput input, FoundationCampCopy copy)
    {
        _root = root;
        _gateway = gateway;
        _services = services;
        _join = join;
        _back = back;
        _coordinator = coordinator;
        _replace = replace;
        _input = input;
        _copy = copy;
        _profilePane = new MenuProfilePane(root: root, gateway: gateway, services: services, copy: copy);
        _browserPane = new MenuBrowserPane(root: root, gateway: gateway, services: services, input: input,
                copy: copy);
    }

    /// <summary>Gets the profile controls of the main menu.</summary>
    internal MenuProfilePane Profile => _profilePane;

    internal string? RequestedAddress { get; private set; }
    internal string RequestedSessionId { get; private set; } = "";

    internal void JoinSelected()
    {
        if (_services.Browser.Selected is SessionAdvertisement selected && FoundationBrowser.Refusal(row: selected,
                own: _services.Own).Reason is SessionReason.None)
        {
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
        Refresh();
        _root.GetNode<Label>(path: "Browser/Summary").Text = _profilePane.Summary();
        _browserPane.Open();
    }

    /// <summary>Searches again and forgets what the lines of the list tell.</summary>
    internal void Refresh()
    {
        _gateway.RequireThread();
        _browserPane.Clear();
        _services.Browser.Refresh();
        _services.Discovery.Refresh();
    }

    internal void Tick(long nowMilliseconds)
    {
        _gateway.RequireThread();
        _services.Update(nowMilliseconds: nowMilliseconds);
        if (!_root.GetNode<Control>(path: "Browser").Visible)
        {
            return;
        }

        bool joining = _coordinator() is not null;
        _browserPane.Lock(joining: joining);
        if (!joining)
        {
            _browserPane.Rows();
            StartLook.Tell(line: _root.GetNode<Label>(path: "Browser/Discovery"), text: _services.Browser.Feedback(
                    copy: _copy), wrong: _services.Browser.Failed, gateway: _gateway);
        }
    }

    /// <summary>Describes the LAN screen for the frame record, or gives null while it does not show.</summary>
    internal BrowserObservation? Describe()
    {
        _gateway.RequireThread();
        return _root.GetNode<Control>(path: "Browser").Visible ? _browserPane.Describe() : null;
    }

    /// <summary>
    /// Begins an attempt to join. <paramref name="listed"/> says that the session was chosen in the list and not by its
    /// address.
    /// </summary>
    internal void Attempt(bool listed)
    {
        _gateway.RequireThread();
        _listed = listed;
        _root.GetNode<Label>(path: "Browser/Feedback").Text = "";
        _browserPane.HideDetail();
    }

    /// <summary>
    /// Goes back from an attempt to join. The player reads the reason and starts in the list, or in the address field
    /// when he used an address. A profile that is still connected only has to try again, so then the button he used
    /// has the focus.
    /// </summary>
    internal void Recover(SessionRefusal refusal)
    {
        _gateway.RequireThread();
        string? origin = _listed ? null : "Browser/Address";
        if (refusal.Reason is SessionReason.Connected)
        {
            origin = _listed ? "Browser/Footer/JoinSession" : "Browser/JoinAddress";
        }

        _browserPane.Return(reason: _services.Explain(refusal: refusal, copy: _copy), wrong: refusal.Reason
                is not SessionReason.Cancelled, origin: origin);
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

    /// <summary>Ends an attempt to join. Every way of the player to do this comes here.</summary>
    internal void Cancel()
    {
        CancelAttempt();
        Recover(refusal: new SessionRefusal(reason: SessionReason.Cancelled));
    }

    /// <summary>Goes one step back before a run. A player who is in a run stays there.</summary>
    internal void Escape()
    {
        _gateway.RequireThread();
        if (_coordinator() is { } session)
        {
            if (session.Stage is not JoinStage.None)
            {
                Cancel();
            }
        }
        else if (_root.GetNode<Control>(path: "Browser").Visible)
        {
            Back();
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
    private readonly FoundationCampCopy _copy;
    private readonly MenuProfilePane _profilePane;
    private readonly MenuBrowserPane _browserPane;
    private readonly List<Control> _focusControls = [];
    private bool _listed;

    private void FocusChanged()
    {
        _input.Clear();
    }

    private void AddressSubmitted(string text)
    {
        Submit(address: text);
    }

    private void Back()
    {
        _back();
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
}
