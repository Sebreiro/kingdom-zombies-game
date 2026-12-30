using KingdomZombies.Foundation.Campaign;

namespace KingdomZombies.Foundation;

internal interface IInputWorkspace
{
    bool CapturesWorld { get; }

    /// <summary>
    /// Gets or sets the target that the player chose for the next Interact. Null, as almost always, leaves the choice
    /// to the panels. A workspace that has nothing to choose holds none.
    /// </summary>
    TargetRow? Aim
    {
        get => null;
        set { }
    }

    bool Handle(InputWorkspaceCommand command);
}
