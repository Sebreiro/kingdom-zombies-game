using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Draws the rows of the two pages of the exit save inside the card of the menu. While the save runs there is no
/// button, but the focus must stay in the menu, or a key would reach what lies below. So one control without a text
/// holds it. After a failure the three choices show. It decides nothing.
/// </summary>
internal sealed class RunMenuExitPane
{
    internal RunMenuExitPane(Control parent, MainThreadGateway gateway, Action<RunMenuEntry, bool> focus,
            Action<RunMenuEntry> use, RunMenuCopy words)
    {
        gateway.RequireThread();
        _words = words;
        _gateway = gateway;
        _focus = focus;
        _use = use;
        Group = new VBoxContainer { Name = "ExitPage", Visible = false };
        Group.AddThemeConstantOverride(name: "separation", constant: 12);
        parent.AddChild(node: Group);
        _hold = Hold();
        _last = Line();
        foreach (RunMenuEntry entry in RunMenuModel.EntriesOf(page: RunMenuPage.ExitFailed))
        {
            AddButton(entry: entry);
        }
    }

    internal VBoxContainer Group { get; }

    /// <summary>Gets the control with the focus: the button of the entry, or what holds it while the save runs.
    /// </summary>
    internal Control Target(RunMenuModel model)
    {
        _gateway.RequireThread();
        return model.Page is RunMenuPage.ExitFailed ? _buttons[model.Focused] : _hold;
    }

    /// <summary>Writes the last good save and the choices, or hides them while the save runs.</summary>
    internal void Show(RunMenuModel model, RunMenuRole role, RunMenuFacts facts)
    {
        _gateway.RequireThread();
        bool failed = model.Page is RunMenuPage.ExitFailed;
        _hold.Visible = !failed;
        _last.Visible = failed;
        _last.Text = failed ? RunMenuCopy.LastSave(facts: facts) : "";
        foreach ((RunMenuEntry entry, Button button) in _buttons)
        {
            button.Visible = failed;
            button.Text = _words.Entry(entry: entry, page: RunMenuPage.ExitFailed, role: role, on: false);
        }
    }

    private const int ButtonHeight = 48;
    private readonly RunMenuCopy _words;
    private readonly MainThreadGateway _gateway;
    private readonly Action<RunMenuEntry, bool> _focus;
    private readonly Action<RunMenuEntry> _use;
    private readonly Control _hold;
    private readonly Label _last;
    private readonly Dictionary<RunMenuEntry, Button> _buttons = [];

    private Control Hold()
    {
        _gateway.RequireThread();
        var hold = new Control
        {
            Name = "Hold",
            FocusMode = Control.FocusModeEnum.All,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Group.AddChild(node: hold);
        return hold;
    }

    /// <summary>Adds the line about the last good save. It is no error, so it stands apart from the reason.</summary>
    private Label Line()
    {
        _gateway.RequireThread();
        var line = new Label
        {
            Name = "LastSave",
            ThemeTypeVariation = "Body",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
        Group.AddChild(node: line);
        return line;
    }

    private void AddButton(RunMenuEntry entry)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = entry.ToString(),
            CustomMinimumSize = new Vector2(x: 0, y: ButtonHeight),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        button.Pressed += () => _use(obj: entry);
        button.MouseEntered += () => _focus(arg1: entry, arg2: true);
        button.FocusEntered += () => _focus(arg1: entry, arg2: false);
        Group.AddChild(node: button);
        _buttons[entry] = button;
    }
}
