#if DEBUG
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Writes the hidden facts of a run for a test driver, one line per change. Only the process that owns the run writes
/// the file, so a guest never has it.
/// </summary>
internal sealed class CampaignAuditFile
{
    internal const string Name = "campaign-audit.ndjson";

    /// <summary>Writes into the checked folder of this test run.</summary>
    internal CampaignAuditFile(string directory)
    {
        _file = Path.Combine(path1: directory, path2: Name);
    }

    /// <summary>Gets whether 100 ms passed since it last said so. A time that went back is due too.</summary>
    internal bool Due(long nowMilliseconds)
    {
        if (_readAt is { } last && nowMilliseconds >= last && nowMilliseconds - last < ReadMilliseconds)
        {
            return false;
        }

        _readAt = nowMilliseconds;
        return true;
    }

    /// <summary>
    /// Adds a row when something changed since the last row. The time alone is no change, and zombies that only walked
    /// give at most one row per second of the run. A run that is younger than the last row is another one and gives a
    /// row.
    /// </summary>
    /// <param name="audit">The audit, or null when no run lives here.</param>
    /// <param name="ownsRun">Whether the run lives in this process.</param>
    internal void Write(JsonElement? audit, bool ownsRun)
    {
        if (!ownsRun || audit is not { } next || (_written is { } last && !Changed(last: last, next: next)))
        {
            return;
        }

        File.AppendAllText(path: _file, contents: next.GetRawText() + "\n");
        _written = next.Clone();
    }

    private const long ReadMilliseconds = 100;
    private const long WalkMilliseconds = 1_000;

    private readonly string _file;
    private long? _readAt;
    private JsonElement? _written;

    private static bool Changed(JsonElement last, JsonElement next)
    {
        long passed = Elapsed(audit: next) - Elapsed(audit: last);
        return passed < 0 || next.EnumerateObject().Any(predicate: member => member.Name is not "Elapsed"
                && !JsonElement.DeepEquals(element1: last.GetProperty(propertyName: member.Name),
                        element2: member.Value)
                && (passed >= WalkMilliseconds || member.Name is not "Zombies"
                        || !Walked(last: last.GetProperty(propertyName: member.Name), next: member.Value)));
    }

    /// <summary>Gets whether both lists have the same zombies and only their places differ.</summary>
    private static bool Walked(JsonElement last, JsonElement next)
    {
        return last.GetArrayLength() == next.GetArrayLength() && last.EnumerateArray().Zip(second:
                next.EnumerateArray()).All(predicate: pair => pair.Second.EnumerateObject().All(predicate: member =>
                        member.Name is "X" || JsonElement.DeepEquals(element1: pair.First.GetProperty(
                                propertyName: member.Name), element2: member.Value)));
    }

    private static long Elapsed(JsonElement audit)
    {
        return audit.GetProperty(propertyName: "Elapsed").GetInt64();
    }
}
#endif
