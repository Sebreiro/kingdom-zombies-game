using System;

namespace QuickStructure;

/// <summary>A refusal of `promote`: printed as `PROMOTE FAIL code detail`; nothing is written.</summary>
internal sealed class PromoteFailure : Exception
{
    /// <summary>Creates the refusal.</summary>
    public PromoteFailure(string code, string detail)
            : base(code + " " + detail)
    {
        Code = code;
        Detail = detail;
    }

    /// <summary>Gets the refusal code without the PROMOTE_ prefix, for example NAME_TAKEN.</summary>
    public string Code { get; }

    /// <summary>Gets the detail text.</summary>
    public string Detail { get; }
}
