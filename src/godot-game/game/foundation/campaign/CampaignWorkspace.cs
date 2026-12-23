using System;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Owns the keys of the campaign screens. It stands between the in-run menu and the panels: an open map takes every
/// key, and an open panel keeps its own.
/// </summary>
internal sealed class CampaignWorkspace : IInputWorkspace
{
    public bool CapturesWorld => MapOpen || _panels.CapturesWorld;

    /// <summary>
    /// Gives the command to its one owner. The map command never reaches the panels, because the camp window hands a
    /// command it does not know to the inventory, which would open.
    /// </summary>
    public bool Handle(InputWorkspaceCommand command)
    {
        if (MapOpen)
        {
            if (command is InputWorkspaceCommand.Map or InputWorkspaceCommand.Escape)
            {
                CloseMap();
            }

            return true;
        }

        if (command is not InputWorkspaceCommand.Map)
        {
            return _panels.Handle(command: command);
        }

        if (!_panels.CapturesWorld)
        {
            OpenMap();
        }

        return true;
    }

    /// <summary>Stands before the given panels.</summary>
    /// <param name="panels">The bag and the windows behind it.</param>
    /// <param name="interrupt">Stops a bag that opens; its window would follow by itself later.</param>
    internal CampaignWorkspace(IInputWorkspace panels, Action interrupt)
    {
        _panels = panels;
        _interrupt = interrupt;
    }

    internal bool MapOpen { get; private set; }

    /// <summary>Gets the text ID that says why the inventory cannot open now, or null.</summary>
    internal string? CaptureId => MapOpen ? "campaign.hud.close-map-first" : null;

    /// <summary>Gets or sets what runs after each opening and closing of the map.</summary>
    internal Action? Changed { get; set; }

    /// <summary>Closes the map; a closed one stays as it is.</summary>
    internal void CloseMap()
    {
        if (MapOpen)
        {
            MapOpen = false;
            Changed?.Invoke();
        }
    }

    /// <summary>Forgets everything when the run ends.</summary>
    internal void Reset()
    {
        MapOpen = false;
    }

    private readonly IInputWorkspace _panels;
    private readonly Action _interrupt;

    private void OpenMap()
    {
        _interrupt();
        MapOpen = true;
        Changed?.Invoke();
    }
}
