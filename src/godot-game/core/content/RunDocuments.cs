using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Holds the configuration files of one run as raw bytes, together with the values that the run reads from them. A set
/// of files exists only after it has passed every check of a new run, and it never changes. A save writes these bytes,
/// so a saved run keeps its rules when somebody edits the files of the game.
/// </summary>
public sealed class RunDocuments
{
    /// <summary>The largest size of one file in bytes.</summary>
    public const int MaximumDocumentBytes = RunDefinitions.MaximumDocumentBytes;

    /// <summary>The path of the file with the limits of a session.</summary>
    public const string SessionPath = "content/config/session-save.json";

    /// <summary>Gets the resource path of each file, in the order in which they are read and checked.</summary>
    public static ImmutableArray<string> Paths => RunDefinitions.DocumentPaths;

    /// <summary>Gets the paths of the files with the rules of the game: all but the session file.</summary>
    public static ImmutableArray<string> RulePaths { get; } = [.. RunDefinitions.DocumentPaths.Where(
            predicate: path => !StringComparer.Ordinal.Equals(x: path, y: SessionPath))];

    /// <summary>Gets the files that are built into the game. A session without files of its own has these.</summary>
    public static RunDocuments Embedded => _embedded.Value;

    /// <summary>Gets the values of the session file.</summary>
    public SessionSettings Session => Definitions.Session;

    /// <summary>
    /// Reads each file once with the function, which gets a path and the largest size, and checks the whole set. The
    /// function gives null for a missing file, an empty array for an empty one, and one byte more than the limit for a
    /// file that is too large. The first wrong file is refused with an <see cref="InvalidDataException"/> that names
    /// its path and carries a <see cref="DefinitionFault"/>.
    /// </summary>
    public static RunDocuments Read(Func<string, int, byte[]?> read)
    {
        ArgumentNullException.ThrowIfNull(argument: read);
        ImmutableDictionary<string, ImmutableArray<byte>>.Builder files =
                ImmutableDictionary.CreateBuilder<string, ImmutableArray<byte>>(
                        keyComparer: StringComparer.Ordinal);
        var definitions = RunDefinitions.Load(read: (path, limit) =>
        {
            byte[]? bytes = read(arg1: path, arg2: limit);
            ImmutableArray<byte> kept = bytes is null ? [] : [.. bytes];
            files[key: path] = kept;
            return bytes is null ? null : [.. kept];
        });
        return new RunDocuments(files: files.ToImmutable(), definitions: definitions);
    }

    /// <summary>
    /// Gets a copy of the bytes of one file, or null when the run has no such file or when it is larger than the
    /// limit.
    /// </summary>
    public byte[]? Bytes(string path, int limit)
    {
        return _files.TryGetValue(key: path, value: out ImmutableArray<byte> bytes) && bytes.Length <= limit
                ? [.. bytes] : null;
    }

    /// <summary>
    /// Gets a set in which one file has other bytes. The new set passes the same checks as any other one; an unknown
    /// path or a wrong file is refused with an <see cref="InvalidDataException"/> that names the path.
    /// </summary>
    public RunDocuments With(string path, byte[]? bytes)
    {
        if (!_files.ContainsKey(key: path))
        {
            throw new InvalidDataException(message: "RUN_DEFINITION_INVALID " + path + ": path");
        }

        return Read(read: (name, limit) => StringComparer.Ordinal.Equals(x: name, y: path) ? bytes
                : Bytes(path: name, limit: limit));
    }


    /// <summary>
    /// Gets a set with the rule files of somebody else and the session file of this one. There must be exactly one file
    /// for each of <see cref="RulePaths"/>. The new set passes the same checks as any other one; a wrong set is refused
    /// with an <see cref="InvalidDataException"/>.
    /// </summary>
    public RunDocuments WithRules(IReadOnlyDictionary<string, byte[]> rules)
    {
        ArgumentNullException.ThrowIfNull(argument: rules);
        if (rules.Count != RulePaths.Length || RulePaths.Any(predicate: path => !rules.ContainsKey(key: path)))
        {
            throw new InvalidDataException(message: "RUN_DEFINITION_INVALID rules: exactly the rule files");
        }

        return Read(read: (path, limit) => rules.TryGetValue(key: path, value: out byte[]? bytes) ? bytes
                : Bytes(path: path, limit: limit));
    }

    /// <summary>Gets the values that the run reads from the files.</summary>
    internal RunDefinitions Definitions { get; }

    private static readonly Lazy<RunDocuments> _embedded = new(valueFactory: () => Read(
            read: RunDefinitions.ReadEmbedded));
    private readonly ImmutableDictionary<string, ImmutableArray<byte>> _files;

    private RunDocuments(ImmutableDictionary<string, ImmutableArray<byte>> files, RunDefinitions definitions)
    {
        _files = files;
        Definitions = definitions;
    }
}
