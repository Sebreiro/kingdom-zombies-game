namespace KingdomZombies.Foundation.Notices;

/// <summary>Names where the notices stand for what is open on the screen.</summary>
internal enum NoticePlace
{
    /// <summary>One below the other at the upper right, in play and over the run menu.</summary>
    Stack,

    /// <summary>One below the other beside the panel of a construction site.</summary>
    SitePanel,

    /// <summary>Side by side in the free strip at the lower edge of the inventory and the camp window.</summary>
    LowerBand,

    /// <summary>Side by side below the note of the large map.</summary>
    Map,

    /// <summary>Nowhere, because the run is lost. What was open is dropped.</summary>
    Hidden,
}
