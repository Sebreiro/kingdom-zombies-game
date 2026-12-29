using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Draws the main page inside the card of the menu: one button for each entry that the page can have. A button shows
/// only while the model lists its entry. It decides nothing.
/// </summary>
internal sealed class RunMenuMainPane
{
    internal RunMenuMainPane(Control parent, MainThreadGateway gateway, Action<RunMenuEntry, bool> focus,
            Action<RunMenuEntry> use)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _focus = focus;
        _use = use;
        Group = new VBoxContainer { Name = "MainPage", Visible = false };
        Group.AddThemeConstantOverride(name: "separation", constant: 12);
        parent.AddChild(node: Group);
        foreach (RunMenuEntry entry in RunMenuModel.EntriesOf(page: RunMenuPage.Main))
        {
            AddButton(parent: Group, entry: entry);
        }
    }

    internal VBoxContainer Group { get; }

    /// <summary>Gets whether the page has a control for this entry.</summary>
    internal bool Owns(RunMenuEntry entry)
    {
        return _controls.ContainsKey(key: entry);
    }

    /// <summary>Gets the control of an entry.</summary>
    internal Control Target(RunMenuEntry entry)
    {
        _gateway.RequireThread();
        return _controls[entry];
    }

    /// <summary>Writes the entries of the shown page.</summary>
    internal void Show(RunMenuModel model, RunMenuRole role, RunMenuFacts facts)
    {
        _gateway.RequireThread();
        if (model.Page is not { } page)
        {
            return;
        }

        foreach ((RunMenuEntry entry, Button button) in _controls)
        {
            button.Visible = model.Entries.Contains(item: entry);
            button.Text = RunMenuCopy.Entry(entry: entry, page: page, role: role, muted: false,
                    copy: facts.Copy);
        }
    }

    private const int ButtonHeight = 48;
    private readonly MainThreadGateway _gateway;
    private readonly Action<RunMenuEntry, bool> _focus;
    private readonly Action<RunMenuEntry> _use;
    private readonly Dictionary<RunMenuEntry, Button> _controls = [];

    private void AddButton(Control parent, RunMenuEntry entry)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = entry.ToString(),
            CustomMinimumSize = new Vector2(x: 0, y: ButtonHeight),
        };
        button.Pressed += () => _use(obj: entry);
        button.MouseEntered += () => _focus(arg1: entry, arg2: true);
        button.FocusEntered += () => _focus(arg1: entry, arg2: false);
        parent.AddChild(node: button);
        _controls[entry] = button;
    }
}
