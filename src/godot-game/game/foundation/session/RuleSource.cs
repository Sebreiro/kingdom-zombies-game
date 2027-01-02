using System;
using System.Linq;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation.Session;

/// <summary>
/// Says which rule files count now for everything that this computer shows. While a run shows they are those of the
/// run: its own, those of its save, or those of the host. Without a run they are the files of the game. It belongs to
/// the main thread and does not touch the engine.
/// </summary>
internal sealed class RuleSource
{
    /// <summary><paramref name="packaged"/> reads a file of the game, or gives null when it cannot.</summary>
    internal RuleSource(Func<string, byte[]?> packaged)
    {
        _packaged = packaged;
    }

    /// <summary>
    /// Gets a number that rises whenever other files count, so a reader knows that its values are old.
    /// </summary>
    internal int Version { get; private set; }

    /// <summary>
    /// Reads a file. A file that is no rule of a run always comes from the game, and so does the session file.
    /// </summary>
    internal byte[]? Read(string path)
    {
        return _documents is { } documents
                && RunDocuments.RulePaths.Contains(value: path, comparer: StringComparer.Ordinal)
                ? documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes) : _packaged(arg: path);
    }

    /// <summary>Lets the files of a run count. The files that already count change nothing.</summary>
    internal void Use(RunDocuments documents)
    {
        if (!ReferenceEquals(objA: _documents, objB: documents))
        {
            _documents = documents;
            Version = checked(Version + 1);
        }
    }

    /// <summary>Lets the files of the game count again, at the end of a run.</summary>
    internal void Drop()
    {
        if (_documents is not null)
        {
            _documents = null;
            Version = checked(Version + 1);
        }
    }

    private readonly Func<string, byte[]?> _packaged;
    private RunDocuments? _documents;
}
