using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Holds the steps that turn the content of an older save into the present form. Each step reads one format and gives
/// the next one. A step changes only what it gets, never a file, so an older save stays as it is on the disk. The page
/// docs/architecture/saves.md says when a release needs a step.
/// </summary>
public sealed class SaveConversions
{
    /// <summary>Gets the steps of this release. Format 1 is the first one, so there is no step yet.</summary>
    public static SaveConversions Shipped { get; } = new(
            steps: ImmutableDictionary.Create<int, Func<JsonObject, JsonObject>>());

    /// <summary>Makes a chain of steps. The key of a step is the format that it reads.</summary>
    internal SaveConversions(ImmutableDictionary<int, Func<JsonObject, JsonObject>> steps)
    {
        _steps = steps;
    }

    /// <summary>Is true for the present format, and for an older one when every step from it is there.</summary>
    internal bool Covers(int format)
    {
        int current = format;
        while (current < SaveContainer.Format && _steps.ContainsKey(key: current))
        {
            current++;
        }

        return current == SaveContainer.Format;
    }

    /// <summary>
    /// Runs the steps from a format to the present one, the oldest first, and gives the content back. A number that no
    /// step touches keeps its written text. The chain must cover the format.
    /// </summary>
    internal byte[] Convert(int format, byte[] body)
    {
        JsonObject content = JsonNode.Parse(utf8Json: body, documentOptions: new JsonDocumentOptions
        {
            AllowDuplicateProperties = false,
        }) as JsonObject ?? throw new InvalidDataException(message: "SAVED_RUN_BODY");
        foreach (int step in Enumerable.Range(start: format, count: SaveContainer.Format - format))
        {
            content = Run(step: step, content: content);
        }

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(utf8Json: stream))
        {
            content.WriteTo(writer: writer);
        }

        return stream.ToArray();
    }

    private readonly ImmutableDictionary<int, Func<JsonObject, JsonObject>> _steps;

    /// <summary>Runs one step. Its exception becomes the inner one of a refusal that names the step.</summary>
    private JsonObject Run(int step, JsonObject content)
    {
        try
        {
            return _steps[key: step](arg: content);
        }
        catch (Exception error) when (error is InvalidDataException || SavedRun.IsRefusal(error: error))
        {
            throw new SaveException(message: FormattableString.Invariant(formattable: $"SAVE_CONVERSION_STEP {step}"),
                    innerException: error)
            {
                Reason = SaveReason.Changed,
            };
        }
    }
}
