using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// The file <c>open-run.json</c> of a profile. It says that a run is open. The game holds it without sharing while the
/// run goes on and deletes it at every end that the player chose and after a defeat. So a file that is there and that
/// nobody holds is from a game or a computer that stopped in the middle. The system must never delete it by itself,
/// because it would do that for a killed game too. A disk that refuses anything gives no record and stops no run.
/// The record waits for no disk: it must outlive a killed game, and only a power cut can take it.
/// </summary>
internal sealed class OpenRunRecord : IDisposable
{
    /// <summary>Lets go of the file and keeps it, as the end of the process does.</summary>
    public void Dispose()
    {
        _stream?.Dispose();
        _stream = null;
    }

    internal const string FileName = "open-run.json";
    internal const int Schema = 1;
    internal const int MaximumBytes = 4_096;

    /// <summary>
    /// Uses the folder of a profile, which need not be there yet. <paramref name="create"/> opens a new file for
    /// writing and shares it with nobody.
    /// </summary>
    internal OpenRunRecord(string directory, Func<string, Stream>? create = null)
    {
        _create = create ?? Create;
        _directory = Path.GetFullPath(path: directory);
        _path = Path.Combine(path1: _directory, path2: FileName);
    }

    /// <summary>Gets whether this object holds the file of an open run.</summary>
    internal bool Held => _stream is not null;

    /// <summary>
    /// Writes that the run is open and holds the file from now on. It takes the place of an older record. Another copy
    /// of the game that holds the file keeps it, and then this run has no record.
    /// </summary>
    internal void Open(OpenRun run)
    {
        Dispose();
        Stream? stream = null;
        try
        {
            _ = Directory.CreateDirectory(path: _directory);
            stream = _create(arg: _path);
            stream.Write(buffer: JsonSerializer.SerializeToUtf8Bytes(value: new
            {
                schema = Schema,
                runId = run.RunId,
                hosted = run.Hosted,
            }));
            stream.Flush();
            _stream = stream;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Release(stream: stream);
        }
    }

    /// <summary>
    /// Deletes the file of the open run, or one that nobody holds. It is emptied first, so it says nothing any more
    /// even when the computer refuses to delete it. A file that another copy of the game holds stays as it is.
    /// </summary>
    internal void Close()
    {
        try
        {
            using (Stream? stream = _stream ?? (File.Exists(path: _path) ? new FileStream(path: _path,
                    mode: FileMode.Open, access: FileAccess.Write, share: FileShare.None) : null))
            {
                _stream = null;
                if (stream is null)
                {
                    return;
                }

                stream.SetLength(value: 0);
            }

            File.Delete(path: _path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return;
        }
    }

    /// <summary>
    /// Gets the run that was open when the last game stopped, or null. A file that is held, that cannot be read or that
    /// has another form says nothing.
    /// </summary>
    internal (string runId, bool hosted)? Left()
    {
        if (Held || !File.Exists(path: _path))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(path: _path, mode: FileMode.Open, access: FileAccess.Read,
                    share: FileShare.Read);
            if (stream.Length > MaximumBytes)
            {
                return null;
            }

            using var document = JsonDocument.Parse(utf8Json: stream,
                    options: new JsonDocumentOptions { MaxDepth = 4 });
            return Read(root: document.RootElement);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
                or InvalidOperationException)
        {
            return null;
        }
    }

    private const int IdDigits = 32;
    private readonly string _directory;
    private readonly string _path;
    private readonly Func<string, Stream> _create;
    private Stream? _stream;

    /// <summary>
    /// Opens the file without a buffer, so a write that the disk refuses fails at once and leaves nothing that the end
    /// of the stream would write again.
    /// </summary>
    private static FileStream Create(string path)
    {
        return new FileStream(path: path, mode: FileMode.Create, access: FileAccess.Write, share: FileShare.None,
                bufferSize: 0);
    }

    /// <summary>Closes a stream whose write failed. On a full disk its end can fail a second time.</summary>
    private static void Release(Stream? stream)
    {
        try
        {
            stream?.Dispose();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return;
        }
    }

    private static (string runId, bool hosted)? Read(JsonElement root)
    {
        return root.ValueKind is JsonValueKind.Object
                && root.TryGetProperty(propertyName: "schema", value: out JsonElement schema)
                && schema.ValueKind is JsonValueKind.Number && schema.TryGetInt32(value: out int version)
                && version == Schema && root.TryGetProperty(propertyName: "runId", value: out JsonElement id)
                && id.ValueKind is JsonValueKind.String && id.GetString() is { Length: IdDigits } runId
                && runId.All(predicate: char.IsAsciiHexDigitLower)
                && root.TryGetProperty(propertyName: "hosted", value: out JsonElement hosted)
                && hosted.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? (runId, hosted.ValueKind is JsonValueKind.True) : null;
    }
}
