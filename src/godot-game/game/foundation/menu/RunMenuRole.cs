namespace KingdomZombies.Foundation.Menu;

/// <summary>The player's part in the run, which decides what leaving it loses.</summary>
internal enum RunMenuRole
{
    Solo,
    Host,
    Guest,

    /// <summary>A guest that cannot reach the host right now, so nobody knows whether the run goes on.</summary>
    WaitingGuest,
}
