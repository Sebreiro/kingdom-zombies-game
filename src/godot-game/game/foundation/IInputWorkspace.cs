namespace KingdomZombies.Foundation;

internal interface IInputWorkspace
{
    bool CapturesWorld { get; }
    bool Handle(InputWorkspaceCommand command);
}
