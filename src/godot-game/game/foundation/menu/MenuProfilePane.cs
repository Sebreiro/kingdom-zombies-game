using System;
using System.Globalization;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// The profile controls of the menu: the profile selector, the new profile button and the name box, kept in step with
/// the identity service.
/// </summary>
internal sealed class MenuProfilePane
{
    internal MenuProfilePane(Control root, MainThreadGateway gateway, FoundationServices services)
    {
        _root = root;
        _gateway = gateway;
        _services = services;
    }

    /// <summary>Gets whether a profile is chosen. Without one nothing can start.</summary>
    internal bool Chosen => _services.Identity.Selected is not null;

    internal bool CommitName()
    {
        _gateway.RequireThread();
        string value = _root.GetNode<LineEdit>(path: "Menu/Name").Text;
        bool valid = _services.Identity.Selected is not null && (StringComparer.Ordinal.Equals(
                x: value, y: _services.Identity.Selected.DisplayName) && _services.Identity.FailureReason.Length == 0
                || _services.Identity.Rename(displayName: value));
        Feedback(message: valid ? "" : _services.Identity.FailureReason);
        if (valid)
        {
            Profiles();
        }

        return valid;
    }

    internal void Profiles()
    {
        _gateway.RequireThread();
        OptionButton selector = _root.GetNode<OptionButton>(path: "Menu/Profiles");
        selector.Clear();
        int index = 0;
        foreach (PlayerProfile profile in _services.Identity.Profiles)
        {
            string text = "Profile " + profile.Ordinal.ToString(provider: CultureInfo.InvariantCulture)
                    + " · " + profile.DisplayName;
            selector.AddItem(label: text);
            selector.SetItemTooltip(idx: index, tooltip: text);
            if (StringComparer.Ordinal.Equals(x: profile.PlayerId, y: _services.Identity.Selected?.PlayerId))
            {
                selector.Select(idx: index);
            }

            index++;
        }

        _root.GetNode<LineEdit>(path: "Menu/Name").Text = _services.Identity.Selected?.DisplayName ?? "";
        Feedback(message: _services.Identity.FailureReason);
    }

    internal void NewProfile()
    {
        _services.Identity.Create();
        Profiles();
    }

    internal void ProfileChosen(long index)
    {
        if (index >= 0 && index < _services.Identity.Profiles.Count)
        {
            _services.Identity.Choose(playerId: _services.Identity.Profiles[(int)index].PlayerId);
        }

        Profiles();
    }

    internal void NameSubmitted(string text)
    {
        CommitName();
    }

    internal void NameFocusLost()
    {
        CommitName();
    }

    internal string Summary()
    {
        PlayerProfile? profile = _services.Identity.Selected;
        return profile is null ? "Choose a local profile" : "Playing as " + profile.DisplayName + " · Profile "
                + profile.Ordinal.ToString(provider: CultureInfo.InvariantCulture);
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationServices _services;

    private void Feedback(string message)
    {
        _gateway.RequireThread();
        _root.GetNode<Label>(path: "Menu/Error").Text = message;
        _root.GetNode<Label>(path: "Menu/Error").Visible = message.Length > 0;
    }
}
