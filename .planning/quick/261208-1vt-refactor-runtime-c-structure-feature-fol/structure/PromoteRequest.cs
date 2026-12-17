namespace QuickStructure;

/// <summary>What to promote: the nested type, its new simple name and optionally its new folder.</summary>
internal sealed record PromoteRequest
{
    /// <summary>Gets the full name of the nested type, dotted or `+` separated.</summary>
    public required string Type { get; init; }

    /// <summary>Gets the new simple name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the checkout-relative target folder, or null for the folder of the type's file.</summary>
    public string? Folder { get; init; }
}
