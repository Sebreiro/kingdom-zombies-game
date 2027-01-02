using System;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Says where a refused value stands while its file is being read: the element itself, or the element that lacks a
/// member. It is usable only as long as the document is open.
/// </summary>
internal sealed record FieldFault
{
    /// <summary>Makes the error for a wrong value. The message stays the one that the log always had.</summary>
    internal static InvalidDataException At(string message, JsonElement value, FaultCause cause)
    {
        return Refuse(message: message, place: new FieldFault(cause: cause, place: value, missing: null));
    }

    /// <summary>Makes the error for a member that the parent does not have.</summary>
    internal static InvalidDataException Missing(string message, JsonElement parent, string member, FaultCause cause)
    {
        return Refuse(message: message, place: new FieldFault(cause: cause, place: parent, missing: member));
    }

    /// <summary>Gets the first place in an error or in the errors inside it, or null when none has one.</summary>
    internal static FieldFault? Of(Exception? error)
    {
        for (Exception? next = error; next is not null; next = next.InnerException)
        {
            if (next is DefinitionCause { Place: { } place })
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>Makes the four parts from the place in the open document.</summary>
    internal DefinitionFault In(string file, JsonElement root)
    {
        string path = FieldPath.Of(root: root, element: _place) ?? "";
        string field = _missing is null ? path : path.Length == 0 ? _missing : path + "." + _missing;
        return new DefinitionFault(file: file, field: field,
                value: _missing is null ? FieldPath.Show(element: _place) : null, reason: _cause.Reason)
        {
            Minimum = _cause.Minimum,
            Maximum = _cause.Maximum,
            Step = _cause.Step,
            Other = _cause.Partner is { } partner ? FieldPath.Of(root: root, element: partner) : _cause.Other,
        };
    }

    private readonly FaultCause _cause;
    private readonly JsonElement _place;
    private readonly string? _missing;

    private FieldFault(FaultCause cause, JsonElement place, string? missing)
    {
        _cause = cause;
        _place = place;
        _missing = missing;
    }

    private static InvalidDataException Refuse(string message, FieldFault place)
    {
        return new InvalidDataException(message: message, innerException: new DefinitionCause(message: message)
        {
            Place = place,
        });
    }
}
