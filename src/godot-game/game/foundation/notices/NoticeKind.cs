namespace KingdomZombies.Foundation.Notices;

/// <summary>Names what a notice tells, the most important kind first.</summary>
internal enum NoticeKind
{
    /// <summary>A player lost the connection.</summary>
    Lost,

    /// <summary>The host does not answer a guest.</summary>
    HostSilent,

    /// <summary>The world of this host stands still, because each update of its run fails.</summary>
    WorldStopped,

    /// <summary>A save failed and nobody dismissed that yet.</summary>
    SaveFailed,

    /// <summary>A save runs.</summary>
    Saving,

    /// <summary>A save is complete.</summary>
    Saved,

    /// <summary>A player came in.</summary>
    Joined,

    /// <summary>A player left.</summary>
    Left,
}
