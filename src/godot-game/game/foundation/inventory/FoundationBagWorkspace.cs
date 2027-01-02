using System;
using KingdomZombies.Foundation.Campaign;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Stands before the panels and lets the own inventory wait until the survivor has opened its bag. Every other
/// command reaches the panels at once: only the own bag takes time, a window opened with Interact does not. While
/// the bag opens, the world keeps its input, so the player can move away or fight instead.
/// </summary>
internal sealed class FoundationBagWorkspace : IInputWorkspace
{
    public bool CapturesWorld => _panels.CapturesWorld;

    public TargetRow? Aim
    {
        get => _panels.Aim;
        set => _panels.Aim = value;
    }

    public bool Handle(InputWorkspaceCommand command)
    {
        if (Opening)
        {
            Stop();
            return command is not InputWorkspaceCommand.Interact || _panels.Handle(command: command);
        }

        if (command is not InputWorkspaceCommand.Inventory || _epoch <= 0 || _panels.CapturesWorld)
        {
            return _panels.Handle(command: command);
        }

        if (_actor?.Fall is not null)
        {
            return true;
        }

        long deeds = _halt();
        _submit(obj: true);
        _opening.Begin(actor: _actor, deeds: deeds, now: _now);
        return true;
    }

    /// <summary>Stands before the given panels.</summary>
    /// <param name="panels">The windows behind the bag.</param>
    /// <param name="halt">Lets go of everything the player holds and tells the deeds so far.</param>
    /// <param name="submit">Asks the host to open or close the bag.</param>
    internal FoundationBagWorkspace(IInputWorkspace panels, Func<long> halt, Action<bool> submit)
    {
        _panels = panels;
        _halt = halt;
        _submit = submit;
    }

    /// <summary>Gets whether the survivor opens its bag now and the window will follow.</summary>
    internal bool Opening => _opening.Phase is BagPhase.Opening;

    /// <summary>
    /// Follows the published bag of the local survivor and closes it with its window. True when the window has just
    /// shown and took the world's input. A window that is open stays open when the host closes the bag, because the
    /// player did not ask for it: the open window already holds the survivor still. A connection that is away submits
    /// nothing here: without it nothing arrives, and a host that only fell silent was already told to close the bag,
    /// together with everything else that this player held.
    /// </summary>
    internal bool Observe((long epoch, bool connected) control, EquipmentProjectionSubject? actor, long elapsed,
            long deeds, long now)
    {
        _actor = actor;
        _now = now;
        long epoch = control.connected ? control.epoch : 0;
        if (epoch <= 0 || epoch != _epoch)
        {
            _epoch = epoch;
            _opening.Close();
            return false;
        }

        BagPhase before = _opening.Phase;
        _opening.Advance(actor: actor, elapsed: elapsed, deeds: deeds, now: now);
        bool shown = before is BagPhase.Opening && _opening.Phase is BagPhase.Open
                && _panels.Handle(command: InputWorkspaceCommand.Inventory);
        if (_opening.Phase is BagPhase.Open && !_panels.CapturesWorld)
        {
            _opening.Close();
        }

        if (before is not BagPhase.Closed && _opening.Phase is BagPhase.Closed)
        {
            _submit(obj: false);
        }

        return shown && _panels.CapturesWorld;
    }

    /// <summary>
    /// Ends a running opening and tells the host that the bag is closed, so no window follows. Without a running
    /// opening nothing happens.
    /// </summary>
    internal void Stop()
    {
        if (Opening)
        {
            _opening.Close();
            _submit(obj: false);
        }
    }

    /// <summary>Forgets a running opening when the run ends.</summary>
    internal void Reset()
    {
        _opening.Close();
        _epoch = 0;
        _actor = null;
    }

    private readonly IInputWorkspace _panels;
    private readonly Func<long> _halt;
    private readonly Action<bool> _submit;
    private readonly BagOpening _opening = new();
    private EquipmentProjectionSubject? _actor;
    private long _epoch;
    private long _now;
}
