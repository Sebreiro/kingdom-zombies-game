using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// The profile controls of the menu: the profile selector, the new profile button and the name box, kept in step with
/// the identity service.
/// </summary>
internal sealed class MenuProfilePane
{
    internal MenuProfilePane(Control root, MainThreadGateway gateway, FoundationServices services,
            FoundationCampCopy copy)
    {
        _root = root;
        _gateway = gateway;
        _services = services;
        _copy = copy;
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
        Feedback(failure: valid ? "" : _services.Identity.FailureReason);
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
            string text = Named(id: "menu.profile.row", profile: profile);
            selector.AddItem(label: text);
            selector.SetItemTooltip(idx: index, tooltip: text);
            if (StringComparer.Ordinal.Equals(x: profile.PlayerId, y: _services.Identity.Selected?.PlayerId))
            {
                selector.Select(idx: index);
            }

            index++;
        }

        Place(selector: selector);
        _root.GetNode<LineEdit>(path: "Menu/Name").Text = _services.Identity.Selected?.DisplayName ?? "";
        Feedback(failure: _services.Identity.FailureReason);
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
        return _services.Identity.Selected is { } profile ? Named(id: "menu.profile.playing", profile: profile)
                : _copy.Text(id: "menu.profile.choose");
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationServices _services;
    private readonly FoundationCampCopy _copy;

    private string Named(string id, PlayerProfile profile)
    {
        return _copy.Format(id: id, arguments:
        [
            CampCopyArgument.Integer(name: "number", value: profile.Ordinal),
            CampCopyArgument.Label(name: "name", value: profile.DisplayName),
        ]);
    }

    /// <summary>
    /// Gives a long name of the chosen profile the room that it needs. The label above begins where the list begins.
    /// </summary>
    private void Place(OptionButton selector)
    {
        _gateway.RequireThread();
        float text = selector.GetThemeFont(name: "font").GetStringSize(text: selector.Text,
                fontSize: selector.GetThemeFontSize(name: "font_size")).X;
        float frame = selector.GetThemeStylebox(name: "normal").GetMinimumSize().X
                + selector.GetThemeIcon(name: "arrow").GetWidth()
                + selector.GetThemeConstant(name: "arrow_margin");
        selector.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        (selector.OffsetLeft, selector.OffsetRight) = ProfileRowPlace.Edges(text: text, frame: frame);
        _root.GetNode<Label>(path: "Menu/ProfileLabel").OffsetLeft = selector.OffsetLeft;
    }

    /// <summary>Shows the text of a fault of the profiles. <paramref name="failure"/> is its key.</summary>
    private void Feedback(string failure)
    {
        _gateway.RequireThread();
        string message = FoundationServices.Explain(failure: failure, copy: _copy);
        StartLook.Tell(line: _root.GetNode<Label>(path: "Menu/Error"), text: message, wrong: true, gateway: _gateway);
        _root.GetNode<Label>(path: "Menu/Error").Visible = message.Length > 0;
    }
}
