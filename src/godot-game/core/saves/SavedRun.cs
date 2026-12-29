using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Holds the content of a save: the files of the run, the settings that the host chose, and the run itself. Its bytes
/// are one JSON object with the members documents, settings and run. The files are texts inside it.
/// </summary>
public sealed class SavedRun
{
    /// <summary>Gets the configuration files of the run.</summary>
    public RunDocuments Documents { get; }

    /// <summary>Gets the settings that the host chose for the run.</summary>
    public RunSettings Settings { get; }

    /// <summary>Writes the content as UTF-8 JSON. The same content always gives the same bytes.</summary>
    public byte[] ToBody()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(utf8Json: stream))
        {
            writer.WriteStartObject();
            writer.WriteStartObject(propertyName: DocumentsName);
            foreach (string path in RunDocuments.Paths)
            {
                writer.WriteString(propertyName: path, utf8Value: Documents.Bytes(path: path,
                        limit: RunDocuments.MaximumDocumentBytes));
            }

            writer.WriteEndObject();
            WriteSettings(writer: writer, settings: Settings);
            writer.WritePropertyName(propertyName: RunName);
            writer.WriteRawValue(utf8Json: RunSnapshotCodec.Encode(document: Run), skipInputValidation: true);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Reads the content of a save. The files pass every check of a new run, and the run is read by the one reader of
    /// the snapshot. Content that is wrong is refused with an <see cref="InvalidDataException"/>.
    /// </summary>
    public static SavedRun FromBody(ReadOnlyMemory<byte> json)
    {
        try
        {
            return Read(json: json);
        }
        catch (Exception error) when (IsRefusal(error: error))
        {
            throw new InvalidDataException(message: error.Message, innerException: error);
        }
    }

    internal SavedRun(RunDocuments documents, RunSettings settings, RunSnapshotDocument run)
    {
        ArgumentNullException.ThrowIfNull(argument: settings);
        Documents = documents;
        Settings = settings;
        Run = run;
    }

    /// <summary>Gets the rows of the run.</summary>
    internal RunSnapshotDocument Run { get; }

    /// <summary>
    /// Says whether a reader throws this exception for wrong content without a word of its own. An
    /// <see cref="InvalidDataException"/> already names the problem, so it passes as it is.
    /// </summary>
    internal static bool IsRefusal(Exception error)
    {
        return error is JsonException or ArgumentException or InvalidOperationException or KeyNotFoundException
                or OverflowException or FormatException;
    }

    private const string DocumentsName = "documents";
    private const string SettingsName = "settings";
    private const string RunName = "run";
    private const decimal MaximumSetting = 1_000_000;
    private static readonly string[] _settings =
    [
        "startNight", "daySeconds", "nightSeconds", "stageDays", "nightWavePercent", "retaliationPercent",
    ];
    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    private static SavedRun Read(ReadOnlyMemory<byte> json)
    {
        using var body = JsonDocument.Parse(utf8Json: json,
                options: new JsonDocumentOptions { AllowDuplicateProperties = false });
        JsonElement root = body.RootElement;
        Dictionary<string, JsonElement> parts = Members(parent: root, names: [DocumentsName, SettingsName, RunName],
                problem: "SAVED_RUN_BODY");
        Dictionary<string, JsonElement> files = Members(parent: parts[key: DocumentsName],
                names: [.. RunDocuments.Paths], problem: "SAVED_RUN_DOCUMENTS");
        var documents = RunDocuments.Read(read: (path, _) => files[key: path].GetString() is { } text
                ? _utf8.GetBytes(s: text) : null);
        return new SavedRun(documents: documents, settings: ReadSettings(parent: parts[key: SettingsName]),
                run: RunSnapshotCodec.Parse(root: parts[key: RunName]));
    }

    private static void WriteSettings(Utf8JsonWriter writer, RunSettings settings)
    {
        writer.WriteStartObject(propertyName: SettingsName);
        writer.WriteNumber(propertyName: "startNight", value: settings.StartNight);
        writer.WriteNumber(propertyName: "daySeconds", value: settings.DaySeconds);
        writer.WriteNumber(propertyName: "nightSeconds", value: settings.NightSeconds);
        writer.WriteNumber(propertyName: "stageDays", value: settings.StageDays);
        writer.WriteNumber(propertyName: "nightWavePercent", value: settings.NightWavePercent);
        writer.WriteNumber(propertyName: "retaliationPercent", value: settings.RetaliationPercent);
        writer.WriteEndObject();
    }

    private static RunSettings ReadSettings(JsonElement parent)
    {
        Dictionary<string, JsonElement> values = Members(parent: parent, names: _settings,
                problem: "SAVED_RUN_SETTINGS");
        return new RunSettings
        {
            StartNight = Setting(values: values, name: "startNight"),
            DaySeconds = Setting(values: values, name: "daySeconds"),
            NightSeconds = Setting(values: values, name: "nightSeconds"),
            StageDays = Setting(values: values, name: "stageDays"),
            NightWavePercent = Setting(values: values, name: "nightWavePercent"),
            RetaliationPercent = Setting(values: values, name: "retaliationPercent"),
        };
    }

    private static decimal Setting(Dictionary<string, JsonElement> values, string name)
    {
        JsonElement value = values[key: name];
        return value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number)
                && number is > 0 and <= MaximumSetting ? number
                : throw new InvalidDataException(message: "SAVED_RUN_SETTINGS " + name);
    }

    /// <summary>Gets the members of an object that must have exactly these names.</summary>
    private static Dictionary<string, JsonElement> Members(JsonElement parent, string[] names, string problem)
    {
        if (parent.ValueKind is not JsonValueKind.Object)
        {
            throw new InvalidDataException(message: problem);
        }

        var members = parent.EnumerateObject().ToDictionary(keySelector: member => member.Name,
                elementSelector: member => member.Value, comparer: StringComparer.Ordinal);
        string? wrong = names.FirstOrDefault(predicate: name => !members.ContainsKey(key: name))
                ?? members.Keys.FirstOrDefault(predicate: name => !names.Contains(value: name,
                        comparer: StringComparer.Ordinal));
        return wrong is null ? members : throw new InvalidDataException(message: problem + " " + wrong);
    }
}
