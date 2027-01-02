namespace KingdomZombies.Core.Saves;

/// <summary>Says why a save could not be written, read or deleted. Each value but the first has a text.</summary>
public enum SaveReason
{
    /// <summary>All is well.</summary>
    None,

    /// <summary>The disk is full.</summary>
    Space,

    /// <summary>The game may not write there.</summary>
    Access,

    /// <summary>The write failed for another reason.</summary>
    Write,

    /// <summary>The file or the folder cannot be opened.</summary>
    Read,

    /// <summary>The file is shorter than its own parts say.</summary>
    Cut,

    /// <summary>The file has no byte.</summary>
    Empty,

    /// <summary>The content of the file is wrong.</summary>
    Changed,

    /// <summary>The save names an item, a building or a place that this game does not have.</summary>
    UnknownContent,

    /// <summary>The save belongs to a release that this game cannot read.</summary>
    Release,

    /// <summary>The file is no longer there.</summary>
    Gone,

    /// <summary>The file cannot be deleted.</summary>
    Delete,
}
