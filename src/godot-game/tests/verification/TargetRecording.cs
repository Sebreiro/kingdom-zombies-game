using System;
using System.Collections.Generic;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>Notes every command with the aim that came with it.</summary>
internal sealed class TargetRecording : IInputWorkspace
{
    public bool CapturesWorld { get; init; }

    public TargetRow? Aim
    {
        get => _aim;
        set
        {
            _aim = value;
            Seer?.Invoke(obj: value);
        }
    }

    public bool Handle(InputWorkspaceCommand command)
    {
        Seen.Add(item: (command, Aim));
        return Site?.DecideSite(command: command, workspaceOpen: false) is CampWindowSiteRoute.Open
                && Site.SiteState.ShowSite(epoch: TargetWorld.Epoch);
    }

    internal List<(Command command, TargetRow? aim)> Seen { get; } = [];
    internal Action<TargetRow?>? Seer { get; init; }
    internal Model? Site { get; init; }

    private TargetRow? _aim;
}
