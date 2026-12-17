using System;

namespace QuickStructure;

/// <summary>An infrastructure or usage failure; the message starts with its `STRUCTURE_*` code. Exit code 2.</summary>
internal sealed class StructureException : Exception
{
    /// <summary>Creates the failure.</summary>
    public StructureException(string message)
            : base(message)
    {
    }
}
