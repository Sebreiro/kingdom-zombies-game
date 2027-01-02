using System;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Says that a save was not written or not read. The message is for the log, and <see cref="Reason"/> chooses the text
/// for the player. It is no file error and no content error of the runtime, so a catch for one of these never takes it.
/// </summary>
public sealed class SaveException : Exception
{
    /// <summary>Makes an error without a message.</summary>
    public SaveException()
    {
    }

    /// <summary>Makes an error with a message for the log.</summary>
    public SaveException(string message) : base(message: message)
    {
    }

    /// <summary>Makes an error with a message for the log and the error that caused it.</summary>
    public SaveException(string message, Exception? innerException)
            : base(message: message, innerException: innerException)
    {
    }

    /// <summary>Gets the reason.</summary>
    public SaveReason Reason { get; init; }
}
