using System;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Owns the keys of the campaign screens. It stands between the in-run menu, which takes every key itself while it is
/// open, and the panels. A lost run takes every key, then an open map, then an open panel, and the world comes last.
/// The victory card owns no key: play goes on beside it.
/// </summary>
internal sealed class CampaignWorkspace : IInputWorkspace
{
    public bool CapturesWorld => Covers || _panels.CapturesWorld;

    /// <summary>
    /// Gives the command to its one owner. The map command never reaches the panels, because the camp window hands a
    /// command it does not know to the inventory, which would open. An unused Escape opens the in-run menu.
    /// </summary>
    public bool Handle(InputWorkspaceCommand command)
    {
        if (Defeated)
        {
            return true;
        }

        if (MapOpen)
        {
            if (command is InputWorkspaceCommand.Map or InputWorkspaceCommand.Escape)
            {
                CloseMap();
            }

            return true;
        }

        if (command is InputWorkspaceCommand.Map)
        {
            return _panels.CapturesWorld || OpenMap();
        }

        if (command is InputWorkspaceCommand.Interact && !_panels.CapturesWorld && Interact?.Invoke() == true)
        {
            _interrupt();
            return true;
        }

        return _panels.Handle(command: command);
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

    /// <summary>Gets whether the run was lost in the last observed world.</summary>
    internal bool Defeated { get; private set; }

    /// <summary>Gets whether the last observed world shows the victory card.</summary>
    internal bool CardShown { get; private set; }

    /// <summary>Gets or sets whether a file is written now, so the buttons of the defeat screen must wait.</summary>
    internal bool Held { get; set; }

    /// <summary>Gets whether a screen lies over the whole view, so the spectator card hides.</summary>
    internal bool Covers => MapOpen || Defeated;

    /// <summary>Gets the text ID that says why the inventory cannot open now, or null.</summary>
    internal string? CaptureId => MapOpen ? "campaign.hud.close-map-first" : null;

    /// <summary>Gets or sets what runs after each opening and closing of the map.</summary>
    internal Action? Changed { get; set; }

    /// <summary>
    /// Gets or sets who is asked first for a fresh press of Interact while nothing is open. True means that the key is
    /// used; then a bag that opens stops. False leaves the key to the panels.
    /// </summary>
    internal Func<bool>? Interact { get; set; }

    /// <summary>
    /// Gets the world that the campaign views may use. A guest loses the world together with its connection, up to ten
    /// seconds before the game gives up the host. A defeat is final, so it stays known until the next world, and the
    /// defeat screen does not open the empty game below it. Nothing else of the old world is kept.
    /// </summary>
    internal CampaignWorld Known(CampaignWorld world)
    {
        if (world.Exists)
        {
            _lost = world.Defeated ? new CampaignWorld { Defeated = true, Outcome = world.Outcome } : null;
        }

        return world.Exists ? world : _lost ?? world;
    }

    /// <summary>
    /// Follows the state of one frame. The map closes without a message when the player dies, gets another survivor,
    /// loses the host or loses the run. Losing the window focus is none of these.
    /// </summary>
    internal void Observe(CampaignViewFrame frame)
    {
        (string? survivor, long generation) control = (frame.Survivor, frame.Generation);
        bool kept = frame.Connected && !frame.World.Defeated && control == _control;
        _control = control;
        _connected = frame.Connected;
        Defeated = frame.World.Defeated;
        CardShown = frame.World.VictoryShown;
        if (!kept)
        {
            CloseMap();
        }
    }

    /// <summary>
    /// Gets what the panels get as their connection. In a lost run they lose it, so each of them closes silently and
    /// sends nothing, exactly as after a death.
    /// </summary>
    internal bool PanelsConnected(bool canDrive, bool waitingForHost)
    {
        return canDrive && !waitingForHost && !Defeated;
    }

    /// <summary>Closes the map; a closed one stays as it is.</summary>
    internal void CloseMap()
    {
        if (MapOpen)
        {
            MapOpen = false;
            Changed?.Invoke();
        }
    }

    /// <summary>Asks the scene root for something. The first request stays until it is taken.</summary>
    internal void Ask(CampaignRequest request)
    {
        if (_request is CampaignRequest.None)
        {
            _request = request;
        }
    }

    /// <summary>Takes the waiting request and empties the box.</summary>
    internal CampaignRequest TakeRequest()
    {
        CampaignRequest request = _request;
        _request = CampaignRequest.None;
        return request;
    }

    /// <summary>Forgets everything when the run ends.</summary>
    internal void Reset()
    {
        MapOpen = false;
        Defeated = false;
        CardShown = false;
        Held = false;
        _connected = false;
        _control = default;
        _request = CampaignRequest.None;
        _lost = null;
    }

    private readonly IInputWorkspace _panels;
    private readonly Action _interrupt;
    private (string? survivor, long generation) _control;
    private bool _connected;
    private CampaignWorld? _lost;
    private CampaignRequest _request;

    private bool OpenMap()
    {
        if (!_connected)
        {
            return false;
        }

        _interrupt();
        MapOpen = true;
        Changed?.Invoke();
        return true;
    }
}
