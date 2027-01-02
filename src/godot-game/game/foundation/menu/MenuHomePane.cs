using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Owns the entries of the main menu that lead out of it, its texts and its message line. What the entries do comes
/// from the owner of the run. The focus comes back to the entry that opened a screen.
/// </summary>
internal sealed class MenuHomePane
{
    /// <summary>
    /// Each entry is the name of a button below Menu with what a press on it does. Before each of
    /// them <paramref name="screens"/> ends what an earlier press still waits for, so nothing late takes the place of
    /// its screen. The two buttons of the line about the last run are entries too.
    /// </summary>
    internal MenuHomePane(Control root, MainThreadGateway gateway, FoundationCampCopy copy, MenuProfilePane profile,
            StartScreen screens, ImmutableArray<(string name, Action use)> entries)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _profile = profile;
        _drop = screens.Close;
        _recovery = screens.Offer;
        _entries = [.. entries.Add(item: (MenuRecoveryPane.LoadButton, _recovery.Load)).Add(
                item: (MenuRecoveryPane.DismissButton, _recovery.Dismiss)).Select(selector: entry =>
                        (entry.name, new Action(() => Use(name: entry.name, use: entry.use))))];
        foreach ((string name, string id) in _texts)
        {
            Control control = root.GetNode<Control>(path: "Menu/" + name);
            string text = copy.Text(id: "menu.main." + id);
            if (control is Button button)
            {
                button.Text = text;
            }
            else if (control is Label label)
            {
                label.Text = text;
            }
        }

        StartLook.Fill(button: root.GetNode<Button>(path: "Menu/" + First), gateway: gateway);
        MenuLongText.Arrange(menu: root.GetNode<Control>(path: "Menu"), gateway: gateway);
    }

    /// <summary>Gets the message below the entries, or an empty text while none shows.</summary>
    internal string Message
    {
        get
        {
            _gateway.RequireThread();
            Label line = _root.GetNode<Label>(path: "Menu/Error");
            return line.IsVisibleInTree() ? line.Text : "";
        }
    }

    internal void Attach()
    {
        _gateway.RequireThread();
        foreach ((string name, Action use) in _entries)
        {
            _root.GetNode<Button>(path: "Menu/" + name).Pressed += use;
            _attached.Add(item: (name, use));
        }
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        foreach ((string name, Action use) in _attached)
        {
            _root.GetNode<Button>(path: "Menu/" + name).Pressed -= use;
        }

        _attached.Clear();
    }

    /// <summary>
    /// Shows the main menu with the focus on the entry that opened the last screen, or on a new solo run after
    /// <paramref name="played"/>. The line about the last run is gone when its save was deleted in between.
    /// </summary>
    internal void Show(bool played)
    {
        _gateway.RequireThread();
        _opener = played ? First : _opener;
        _root.GetNode<Control>(path: "Menu").Visible = true;
        Refresh();
        Focus();
    }

    /// <summary>
    /// Lets the entries follow the chosen profile. Without one only Quit works, the message line asks for a profile and
    /// the list of the profiles gets the focus.
    /// </summary>
    internal void Refresh()
    {
        _gateway.RequireThread();
        if (!_root.GetNode<Control>(path: "Menu").Visible)
        {
            return;
        }

        bool chosen = _profile.Chosen;
        foreach ((string name, _) in _entries)
        {
            _root.GetNode<Button>(path: "Menu/" + name).Disabled = !chosen && name is not "Quit";
        }

        if (_recovery.Refresh())
        {
            Focus();
        }

        if (chosen)
        {
            return;
        }

        if (_root.GetNode<Label>(path: "Menu/Error").Text.Length == 0)
        {
            Say(text: _profile.Summary(), wrong: false);
        }

        if (_root.GetViewport().GuiGetFocusOwner() is null or Button { Disabled: true })
        {
            _root.GetNode<Control>(path: "Menu/Profiles").GrabFocus();
        }
    }

    /// <summary>
    /// Shows a message below the entries. It goes with the next press of an entry. A message that is not
    /// <paramref name="wrong"/> tells no error, for example that the host ended the session.
    /// </summary>
    internal void Say(string text, bool wrong)
    {
        _gateway.RequireThread();
        StartLook.Tell(line: _root.GetNode<Label>(path: "Menu/Error"), text: text, wrong: wrong, gateway: _gateway);
        _root.GetNode<Control>(path: "Menu/Error").Visible = text.Length > 0;
    }

    private const string First = "Start";
    private static readonly (string name, string id)[] _texts =
    [
        ("Title", "title"), ("ProfileLabel", "profile"), ("NameLabel", "name"), ("NewProfile", "new-profile"),
        ("Start", "new-solo"), ("Host", "new-hosted"), ("Load", "load"), ("Join", "join"), ("Settings", "settings"),
        ("Quit", "quit"),
    ];
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly MenuProfilePane _profile;
    private readonly Action _drop;
    private readonly MenuRecoveryPane _recovery;
    private readonly ImmutableArray<(string name, Action use)> _entries;
    private readonly List<(string name, Action use)> _attached = [];
    private string _opener = First;

    /// <summary>Gives the focus to the entry that was used last, or to a new solo run when that one is gone.</summary>
    private void Focus()
    {
        Button opener = _root.GetNode<Button>(path: "Menu/" + _opener);
        opener = opener.IsVisibleInTree() ? opener : _root.GetNode<Button>(path: "Menu/" + First);
        if (!opener.Disabled)
        {
            opener.GrabFocus();
        }
    }

    private void Use(string name, Action use)
    {
        _opener = name;
        Say(text: "", wrong: false);
        _drop();
        use();
    }
}
