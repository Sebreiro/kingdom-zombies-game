namespace KingdomZombies.Foundation.Session;

/// <summary>How far the join of a guest is. It only goes forward.</summary>
internal enum JoinStage
{
    /// <summary>No join is under way: there is no session, it is an own run, or the guest is in the run.</summary>
    None,

    /// <summary>The host has not answered yet.</summary>
    Connecting,

    /// <summary>The host has let the guest in and sends the files of its run.</summary>
    Receiving,

    /// <summary>The guest has all files and waits for its survivor, or for its view as a spectator.</summary>
    Ready,
}
