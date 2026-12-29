using System;
using System.IO;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Carries the parts of a refused value inside an <see cref="InvalidDataException"/>, because nothing can derive from
/// that type. A check of a reader gives the place; the reader of the file gives the fault.
/// </summary>
internal sealed class DefinitionCause : Exception
{
    /// <summary>Makes a cause without a message.</summary>
    public DefinitionCause()
    {
    }

    /// <summary>Makes a cause with a message.</summary>
    public DefinitionCause(string message) : base(message: message)
    {
    }

    /// <summary>Makes a cause with a message and the first error.</summary>
    public DefinitionCause(string message, Exception? innerException)
            : base(message: message, innerException: innerException)
    {
    }

    internal DefinitionFault? Fault { get; init; }
    internal FieldFault? Place { get; init; }

    /// <summary>Makes the error that carries a fault, with the first error at its end.</summary>
    internal static InvalidDataException Carry(string message, DefinitionFault fault, Exception? first)
    {
        return new InvalidDataException(message: message, innerException: new DefinitionCause(message: message,
                innerException: first)
        {
            Fault = fault,
        });
    }
}
