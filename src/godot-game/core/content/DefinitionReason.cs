namespace KingdomZombies.Core.Content;

/// <summary>
/// Says why a value of a configuration file or of the run settings is refused. Each reason has a text with the key
/// <c>config.reason.</c> and its name in small letters with hyphens.
/// </summary>
public enum DefinitionReason
{
    /// <summary>The value must be a whole number between two limits.</summary>
    WholeRange,

    /// <summary>The value must be a number between two limits.</summary>
    Range,

    /// <summary>The value must be a multiple of a step.</summary>
    Step,

    /// <summary>The value is missing.</summary>
    Empty,

    /// <summary>The value is no number.</summary>
    Number,

    /// <summary>The run has no name.</summary>
    NameEmpty,

    /// <summary>The name of the run is too long.</summary>
    NameLong,

    /// <summary>The value makes another number, and that one is too large.</summary>
    Scaled,

    /// <summary>The file does not exist.</summary>
    MissingFile,

    /// <summary>The file has no bytes.</summary>
    EmptyFile,

    /// <summary>The file cannot be read as text or as JSON.</summary>
    Format,

    /// <summary>The value does not fit the value of another field.</summary>
    Relation,

    /// <summary>The value names something that does not exist.</summary>
    Unknown,

    /// <summary>No better reason exists.</summary>
    Other,

    /// <summary>The value must be exactly one value.</summary>
    Fixed,

    /// <summary>A list or an object has the wrong shape or the wrong entries.</summary>
    Entries,

    /// <summary>The same name stands there twice.</summary>
    Twice,

    /// <summary>The value must be a text of a usual length.</summary>
    Text,

    /// <summary>The field belongs to an older version.</summary>
    Retired,

    /// <summary>The file has too many bytes.</summary>
    LargeFile,
}
