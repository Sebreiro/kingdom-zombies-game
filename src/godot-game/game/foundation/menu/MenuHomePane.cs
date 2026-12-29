using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Owns the buttons of the main menu that lead out of it. What they do comes from the owner of the run.
/// </summary>
internal sealed class MenuHomePane
{
    /// <summary>Each entry is the name of a button below Menu with what a press on it does.</summary>
    internal MenuHomePane(Control root, MainThreadGateway gateway, ImmutableArray<(string name, Action use)> entries)
    {
        _root = root;
        _gateway = gateway;
        _entries = entries;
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

    /// <summary>Shows the main menu with the focus on a new solo run.</summary>
    internal void Show()
    {
        _gateway.RequireThread();
        _root.GetNode<Control>(path: "Menu").Visible = true;
        _root.GetNode<Button>(path: "Menu/Start").Disabled = false;
        _root.GetNode<Button>(path: "Menu/Quit").Disabled = false;
        _root.GetNode<Button>(path: "Menu/Start").GrabFocus();
    }

    /// <summary>Shows a message below the entries.</summary>
    internal void Say(string text)
    {
        _gateway.RequireThread();
        _root.GetNode<Label>(path: "Menu/Error").Text = text;
        _root.GetNode<Control>(path: "Menu/Error").Visible = true;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly ImmutableArray<(string name, Action use)> _entries;
    private readonly List<(string name, Action use)> _attached = [];
}
