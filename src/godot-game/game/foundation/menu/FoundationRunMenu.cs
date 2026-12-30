using System;
using Godot;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Runs the in-run menu over the world and its panels. Escape opens it when no panel is open; the world keeps
/// running (section 3.2) but takes no input, because the menu wraps the panels as one input workspace. It uses every
/// key itself before the engine's controls see one, so the arrows, Tab, Enter and Escape always act on the model. The
/// start menu opens its settings page first, and the victory card the leave question. A field of the
/// controls page that waits for its new button gets the next key or mouse button before anything else.
/// </summary>
internal sealed class FoundationRunMenu : IInputWorkspace, IDisposable
{
    public bool CapturesWorld => _model.Open || _panels.CapturesWorld;

    public bool Handle(InputWorkspaceCommand command)
    {
        return _model.Open || _panels.Handle(command: command);
    }

    public void Dispose()
    {
        _gateway.RequireThread();
        _model.Close();
        _panel?.Dispose();
    }

    internal FoundationRunMenu(Control root, MainThreadGateway gateway, FoundationInput input,
            RootSettings settings, ControlNames names, IInputWorkspace panels, Func<FoundationCoordinator?> coordinator,
            Func<RunMenuAction, bool> act, Func<RunMenuFacts> facts)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _input = input;
        _sound = settings.Sound;
        _names = names;
        _panels = panels;
        _coordinator = coordinator;
        _act = act;
        _facts = facts;
        _model = new RunMenuModel(sound: settings.Sound, controls: input.Controls, picture: settings.Picture);
    }

    internal bool Open => _model.Open;

    /// <summary>Gets the shown page, or null while the menu is closed.</summary>
    internal RunMenuPage? Page => _model.Page;

    /// <summary>
    /// Opens the menu in a running session, also for a spectator and while a guest waits for the host. Returns false
    /// outside a run, where Escape belongs to the main menu and the browser.
    /// </summary>
    internal bool TryOpen()
    {
        _gateway.RequireThread();
        if (_coordinator()?.Ready != true)
        {
            return false;
        }

        Begin(show: () => _model.Show(saves: Role() is RunMenuRole.Solo or RunMenuRole.Host,
                seen: _facts().Seen));
        return true;
    }

    /// <summary>
    /// Opens the menu on another first page: the settings page over the start menu, or the leave question in a run, for
    /// a player who leaves from the victory card.
    /// </summary>
    internal void OpenAlone(RunMenuPage page)
    {
        _gateway.RequireThread();
        if (page is RunMenuPage.Leave ? _coordinator()?.Ready == true : _coordinator() is null)
        {
            Begin(show: page is RunMenuPage.Leave ? () => _model.ShowLeave(saves: Role() is RunMenuRole.Solo
                    or RunMenuRole.Host) : _model.ShowSettings);
        }
    }

    /// <summary>
    /// Uses a key while the menu is open. Mouse events go on to the menu's own controls, except a button that a waiting
    /// field takes.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _gateway.RequireThread();
        if (input is InputEventMouseButton mouse)
        {
            return Take(mouse: mouse);
        }

        if (_model.Open && input is InputEventMouseMotion)
        {
            _pointing = true;
        }

        if (!_model.Open || input is not InputEventKey key)
        {
            return false;
        }

        _pointing = false;

        if (!key.Echo)
        {
            _input.Set(key: (int)key.PhysicalKeycode, pressed: key.Pressed);
        }

        int code = (int)key.PhysicalKeycode;
        if (!key.Pressed || (key.Echo && code == _taken))
        {
            return true;
        }

        _taken = null;
        RunMenuKey? command = Command(key: key);
        if (_model.Controls.Listening && command is not RunMenuKey.Escape)
        {
            if (_input.FreshPress && !key.Echo)
            {
                Capture(code: code);
            }
        }
        else if (command is { } used && (key.Echo ? used is not (RunMenuKey.Accept or RunMenuKey.Escape
                or RunMenuKey.Clear) : _input.FreshPress))
        {
            Apply(action: _model.Press(key: used, now: Now()));
        }

        return true;
    }

    /// <summary>
    /// Keeps the page current each frame, also when the way out of the run opens or closes one. A panel that takes the
    /// focus under the menu, such as an inventory that draws its items again, gets it back when the menu closes.
    /// </summary>
    internal void Observe(long now)
    {
        _gateway.RequireThread();
        _role = _coordinator() is null ? _role : Role();
        (ExitState state, ExitTarget target, _) = _facts().Exit;
        bool changed = _model.Follow(state: state, target: target);
        _pointing &= !changed;
        if (_model.Open)
        {
            _sound.Tick(now: now);
        }

        if (_model.Open || changed)
        {
            Present();
        }
    }

    /// <summary>Describes the menu for the diagnostics, which ask for it only while a check records.</summary>
    internal RunMenuObservation Describe()
    {
        _gateway.RequireThread();
        return new RunMenuObservation(model: _model, sound: _sound, buses: SoundBuses.Read(gateway: _gateway),
                area: _model.Open ? _panel?.Area(model: _model) : null,
                role: _coordinator() is null && !Leaves ? null : Role())
        {
            SaveLine = _model.Page is RunMenuPage.Main ? RunMenuCopy.SaveLine(facts: _facts(), seen: _model.Seen,
                    busy: _model.Busy(now: Now())).text : null,
        };
    }

    /// <summary>
    /// Ends the waiting of a field when the player leaves the window: the click that returns to the game would become
    /// its button.
    /// </summary>
    internal void LoseFocus()
    {
        _gateway.RequireThread();
        _model.Controls.Cancel();
    }

    /// <summary>Closes the menu when the run ends; the next screen chooses its own focus.</summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        _model.Close();
        _panel?.Hide();
        _returnTo = null;
    }

    /// <summary>Gets what a key does in the menu and on the start screens that share its keys, or null.</summary>
    internal static RunMenuKey? Command(InputEventKey key)
    {
        return key.Keycode switch
        {
            Key.Up => RunMenuKey.Previous,
            Key.Backtab => RunMenuKey.Backward,
            Key.Tab => key.ShiftPressed ? RunMenuKey.Backward : RunMenuKey.Forward,
            Key.Down => RunMenuKey.Next,
            Key.Left => RunMenuKey.Lower,
            Key.Right => RunMenuKey.Raise,
            Key.Enter or Key.KpEnter or Key.Space => RunMenuKey.Accept,
            Key.Delete or Key.Backspace => RunMenuKey.Clear,
            Key.Escape => RunMenuKey.Escape,
            _ => null,
        };
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInput _input;
    private readonly SoundSettings _sound;
    private readonly ControlNames _names;
    private readonly IInputWorkspace _panels;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Func<RunMenuAction, bool> _act;
    private readonly Func<RunMenuFacts> _facts;
    private readonly RunMenuModel _model;
    private RunMenuPanel? _panel;

    /// <summary>
    /// The role in the last frame with a session. A game that ends has none any more while its page still shows.
    /// </summary>
    private RunMenuRole _role;
    private Control? _returnTo;
    private bool _pointing;

    /// <summary>The button a field has just taken: its repeats and its release do nothing else.</summary>
    private int? _taken;

    /// <summary>Gets whether a page of the way out shows.</summary>
    private bool Leaves => _model.Page is RunMenuPage.Saving or RunMenuPage.ExitFailed;

    private static long Now()
    {
        return checked((long)Time.GetTicksMsec());
    }

    /// <summary>
    /// Gives a waiting field the pressed mouse button. The press and its release are used up, so nothing under the
    /// pointer is clicked. The second press of a double click is used up without an effect: its first press chose the
    /// field, and the player did not mean the button itself.
    /// </summary>
    private bool Take(InputEventMouseButton mouse)
    {
        _gateway.RequireThread();
        int button = ControlInput.Code(mouse: mouse);
        bool taken = mouse.Pressed ? _model.Controls.Listening : button == _taken;
        _taken = button == _taken ? null : _taken;
        if (mouse.Pressed && taken)
        {
            if (mouse.DoubleClick)
            {
                _taken = button;
            }
            else
            {
                Capture(code: button);
            }
        }

        return taken;
    }

    private void Capture(int code)
    {
        _gateway.RequireThread();
        _pointing = false;
        _taken = code;
        _model.Controls.Capture(code: code);
        Present();
    }

    /// <summary>
    /// Follows a click or the moving mouse pointer. A pointer that only happens to rest where a page appears does not
    /// take the focus, so a confirmation always starts on its harmless entry.
    /// </summary>
    private void Focus(RunMenuEntry entry, bool hovered)
    {
        _gateway.RequireThread();
        if (!hovered || _pointing)
        {
            _model.Focus(entry: entry);
        }
    }

    private void Begin(Action show)
    {
        _gateway.RequireThread();
        if (!_model.Open)
        {
            _returnTo = null;
            _pointing = false;
            show();
            Present();
        }
    }

    private void Use(RunMenuEntry entry)
    {
        _gateway.RequireThread();
        _pointing = false;
        Apply(action: _model.Activate(entry: entry, now: Now()));
    }

    private void Apply(RunMenuAction action)
    {
        _gateway.RequireThread();
        Present();
        if (action is not RunMenuAction.None && !_act(arg: action))
        {
            _model.Refuse(now: Now());
        }
    }

    private void Present()
    {
        _gateway.RequireThread();
        Control? owner = _root.GetViewport().GuiGetFocusOwner();
        if (_model.Open)
        {
            _panel ??= new RunMenuPanel(root: _root, gateway: _gateway, focus: Focus, use: Use,
                    turn: (bus, percent) => _model.Turn(bus: bus, percent: percent, now: Now()), names: _names,
                    focusField: (spot, hovered) =>
                    {
                        if (!hovered || _pointing)
                        {
                            _model.Controls.Focus(spot: spot);
                        }
                    },
                    useField: spot =>
                    {
                        _model.Controls.Focus(spot: spot);
                        Use(entry: spot.Entry);
                    },
                    copy: _facts().Copy);
            if (owner is not null && !_panel.Owns(control: owner))
            {
                _returnTo = owner;
            }

            _panel.Show(model: _model, role: Role(), sound: _sound, facts: _facts(), now: Now());
            return;
        }

        _panel?.Hide();
        if (_returnTo is { } previous && GodotObject.IsInstanceValid(instance: previous)
                && previous.IsVisibleInTree())
        {
            previous.GrabFocus();
        }

        _returnTo = null;
    }

    private RunMenuRole Role()
    {
        _gateway.RequireThread();
        FoundationCoordinator? coordinator = _coordinator();
        if (coordinator is null && Leaves)
        {
            return _role;
        }

        return coordinator?.IsHost != true
                ? coordinator?.WaitingForHost == true ? RunMenuRole.WaitingGuest : RunMenuRole.Guest
                : coordinator.Link.Connection is null ? RunMenuRole.Solo : RunMenuRole.Host;
    }
}
