using System;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Runs the in-run menu over the world and its panels. Escape opens it when no panel is open; the world keeps
/// running (section 3.2) but takes no input, because the menu wraps the panels as one input workspace. It uses every
/// key itself before the engine's controls see one, so the arrows, Tab, Enter and Escape always act on the model. The
/// start menu opens its sound page alone.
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

    internal FoundationRunMenu(Control root, MainThreadGateway gateway, FoundationInput input, SoundSettings sound,
            IInputWorkspace panels, Func<FoundationCoordinator?> coordinator, Action leave, Action quit)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _input = input;
        _sound = sound;
        _panels = panels;
        _coordinator = coordinator;
        _leave = leave;
        _quit = quit;
        _model = new RunMenuModel(sound: sound);
    }

    internal bool Open => _model.Open;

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

        Begin(show: _model.Show);
        return true;
    }

    /// <summary>Opens the leave question alone, for a player who leaves from the victory card.</summary>
    internal void OpenLeave()
    {
        _gateway.RequireThread();
        if (_coordinator()?.Ready == true)
        {
            Begin(show: _model.ShowLeave);
        }
    }

    /// <summary>Opens the sound page over the start menu, whose music it changes at once.</summary>
    internal void OpenSound()
    {
        _gateway.RequireThread();
        if (_coordinator() is null)
        {
            Begin(show: _model.ShowSound);
        }
    }

    /// <summary>Uses a key while the menu is open. Mouse events go on to the menu's own controls.</summary>
    internal bool Route(InputEvent input)
    {
        _gateway.RequireThread();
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

        if (key.Pressed && Command(key: key) is { } command
                && (key.Echo ? command is not (RunMenuKey.Accept or RunMenuKey.Escape) : _input.FreshPress))
        {
            Apply(action: _model.Press(key: command, now: Now()));
        }

        return true;
    }

    /// <summary>
    /// Keeps the page current each frame. A panel that takes the focus under the menu, such as the card of a player
    /// who has just died, gets it back when the menu closes.
    /// </summary>
    internal void Observe(long now)
    {
        _gateway.RequireThread();
        if (_model.Open)
        {
            _sound.Tick(now: now);
            Present();
        }
    }

    /// <summary>Describes the menu for the diagnostics, which ask for it only while a check records.</summary>
    internal RunMenuObservation Describe()
    {
        _gateway.RequireThread();
        return new RunMenuObservation(model: _model, sound: _sound, buses: SoundBuses.Read(gateway: _gateway),
                area: _model.Open ? _panel?.Area(entry: _model.Focused) : null,
                role: _coordinator() is null ? null : Role());
    }

    /// <summary>Closes the menu when the run ends; the next screen chooses its own focus.</summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        _model.Close();
        _panel?.Hide();
        _returnTo = null;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInput _input;
    private readonly SoundSettings _sound;
    private readonly IInputWorkspace _panels;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Action _leave;
    private readonly Action _quit;
    private readonly RunMenuModel _model;
    private RunMenuPanel? _panel;
    private Control? _returnTo;
    private bool _pointing;

    private static long Now()
    {
        return checked((long)Time.GetTicksMsec());
    }

    private static RunMenuKey? Command(InputEventKey key)
    {
        return key.Keycode switch
        {
            Key.Up => RunMenuKey.Previous,
            Key.Backtab => RunMenuKey.Previous,
            Key.Tab => key.ShiftPressed ? RunMenuKey.Previous : RunMenuKey.Next,
            Key.Down => RunMenuKey.Next,
            Key.Left => RunMenuKey.Lower,
            Key.Right => RunMenuKey.Raise,
            Key.Enter or Key.KpEnter or Key.Space => RunMenuKey.Accept,
            Key.Escape => RunMenuKey.Escape,
            _ => null,
        };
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
        switch (action)
        {
            case RunMenuAction.LeaveRun:
                _leave();
                break;
            case RunMenuAction.QuitGame:
                _quit();
                break;
            default:
                break;
        }
    }

    private void Present()
    {
        _gateway.RequireThread();
        Control? owner = _root.GetViewport().GuiGetFocusOwner();
        if (_model.Open)
        {
            _panel ??= new RunMenuPanel(root: _root, gateway: _gateway, focus: Focus, use: Use,
                    turn: (bus, percent) => _model.Turn(bus: bus, percent: percent, now: Now()));
            if (owner is not null && !_panel.Owns(control: owner))
            {
                _returnTo = owner;
            }

            _panel.Show(model: _model, role: Role(), sound: _sound);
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
        return coordinator?.IsHost != true
                ? coordinator?.WaitingForHost == true ? RunMenuRole.WaitingGuest : RunMenuRole.Guest
                : coordinator.Link.Connection is null ? RunMenuRole.Solo : RunMenuRole.Host;
    }
}
