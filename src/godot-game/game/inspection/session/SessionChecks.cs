using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json;
using static KingdomZombies.Inspection.Session.SessionJson;

namespace KingdomZombies.Inspection.Session;

/// <summary>Validates the authored session and settings samples and the bindings of the settings pack.</summary>
internal static class SessionChecks
{
    internal static void ValidateRun(JsonElement state)
    {
        foreach (string key in new[] { "runId", "runName", "host", "address", "compatibility" })
        {
            _ = Text(value: state, key: key);
        }
        _ = Number(value: state, key: "participants", minimum: 1, maximum: 4);
        Require(condition: Number(value: state, key: "capacity", minimum: 4, maximum: 4) == 4,
                code: "SESSION_CAPACITY");
        _ = state.GetProperty(propertyName: "inProgress").GetBoolean();
    }

    internal static void ValidateBrowser(JsonElement state)
    {
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement server in state.GetProperty(propertyName: "servers").EnumerateArray())
        {
            Require(condition: ids.Add(item: Text(value: server, key: "serverId")), code: "SESSION_SERVER_DUPLICATE");
            ValidateRun(state: server);
            Require(condition: Text(value: server, key: "joinStatus") is "ready" or "full" or "incompatible"
                    or "unreachable", code: "SESSION_JOIN_STATUS");
        }
    }

    internal static void ValidateJoin(JsonElement state)
    {
        foreach (string key in new[] { "serverId", "runId", "address", "message", "detail" })
        {
            _ = Text(value: state, key: key);
        }
        _ = Number(value: state, key: "progress", minimum: 0, maximum: 100);
        _ = Number(value: state, key: "timeoutSeconds", minimum: 1, maximum: 300);
        _ = Number(value: state, key: "lossSeconds", minimum: 1, maximum: 300);
    }

    internal static void ValidateSaves(JsonElement state)
    {
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement save in state.GetProperty(propertyName: "saves").EnumerateArray())
        {
            Require(condition: ids.Add(item: Text(value: save, key: "saveId")), code: "SESSION_SAVE_DUPLICATE");
            foreach (string key in new[] { "runId", "runName", "result", "time", "compatibility", "detail" })
            {
                _ = Text(value: save, key: key);
            }
            _ = Number(value: save, key: "day", minimum: 1, maximum: 1000000);
            Require(condition: Text(value: save, key: "kind") is "Manual" or "Autosave", code: "SESSION_SAVE_KIND");
            _ = save.GetProperty(propertyName: "older").GetBoolean();
        }
    }

    internal static void ValidateOutcome(JsonElement state)
    {
        _ = Text(value: state, key: "runId");
        _ = Number(value: state, key: "day", minimum: 1, maximum: 1000000);
        int victoryDay = Number(value: state, key: "earlierVictoryDay", minimum: 0, maximum: 1000000);
        Require(condition: victoryDay <= state.GetProperty(propertyName: "day").GetInt32(),
                code: "SESSION_OUTCOME_CHRONOLOGY");
    }

    internal static void ValidateDiagnostics(JsonElement state)
    {
        foreach (JsonElement diagnostic in state.GetProperty(propertyName: "diagnostics").EnumerateArray())
        {
            foreach (string key in new[] { "id", "file", "field", "value", "reason", "kind" })
            {
                _ = Text(value: diagnostic, key: key);
            }
            Require(condition: Text(value: diagnostic, key: "kind") is "text" or "audio" or "data"
                    or "item" or "asset" or "compatibility" or "legacy", code: "SESSION_DIAGNOSTIC_KIND");
            Require(condition: !diagnostic.GetProperty(propertyName: "resourcePass").GetBoolean(),
                    code: "SESSION_DIAGNOSTIC_FALSE_PASS");
        }
    }

    internal static void BindSettings(JsonElement pack, byte[][] inputs)
    {
        Require(condition: Same(left: Text(value: pack, key: "id"), right: "ui-settings")
                && pack.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && !pack.GetProperty(propertyName: "gameplayTransactions").GetBoolean(), code: "SETTINGS_PACK_SCOPE");
        JsonElement bindings = pack.GetProperty(propertyName: "bindings");
        Require(condition: bindings.GetArrayLength() == _settingsPaths.Length && inputs.Length == _settingsPaths.Length,
                code: "SETTINGS_BINDING_COUNT");
        for (int index = 0; index < _settingsPaths.Length; index++)
        {
            string path = _settingsPaths[index];
            Require(condition: Same(left: Text(value: bindings[index], key: "path"), right: path),
                    code: "SETTINGS_BINDING_PATH " + path);
            int maximum = Same(left: path, right: "assets/ui/InspectionTheme.tres") ? 2097152 : 1048576;
            Require(condition: inputs[index].Length > 0 && inputs[index].Length <= maximum,
                    code: "SETTINGS_BINDING_SIZE " + path);
            string digest = Convert.ToHexStringLower(inArray: SHA256.HashData(source: inputs[index]));
            Require(condition: Same(left: digest, right: Text(value: bindings[index], key: "sha256")),
                    code: "SETTINGS_BINDING_HASH " + path);
        }
    }

    internal static void ValidateSettings(JsonElement state)
    {
        Require(condition: Same(left: Text(value: state, key: "world"), right: "World continues"),
                code: "SETTINGS_WORLD_CONTINUES");
        _ = Text(value: state, key: "placeholder");
        _ = Text(value: state, key: "expanded");
        Require(condition: Text(value: state, key: "backstop") is "none" or "empty" or "loading" or "error"
                or "partial" or "overflow" or "long-text", code: "SETTINGS_BACKSTOP");
        JsonElement preferences = state.GetProperty(propertyName: "preferences");
        Require(condition: Text(value: preferences, key: "resolution") is "1280x720" or "1920x1080",
                code: "SETTINGS_RESOLUTION");
        Require(condition: Number(value: preferences, key: "scale", minimum: 80, maximum: 150) is 80 or 100 or 150,
                code: "SETTINGS_SCALE");
        _ = preferences.GetProperty(propertyName: "fullscreen").GetBoolean();
        foreach (string key in new[] { "master", "effects", "ambience" })
        {
            _ = Number(value: preferences, key: key, minimum: 0, maximum: 100);
        }
        var actions = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement binding in state.GetProperty(propertyName: "bindings").EnumerateArray())
        {
            Require(condition: actions.Add(item: Text(value: binding, key: "action")),
                    code: "SETTINGS_DUPLICATE_ACTION");
            _ = Text(value: binding, key: "current");
            _ = Text(value: binding, key: "default");
            Require(condition: Text(value: binding, key: "state") is "bound" or "conflict" or "unbound",
                    code: "SETTINGS_BINDING_STATE");
        }
    }

    private static readonly string[] _settingsPaths = ["content/ui/settings-errors.json",
        "assets/ui/InspectionTheme.tres", "assets/ui/LiberationSans.ttf", "assets/ui/PerfectDOSVGA437.ttf",
        "assets/ui/Fallback.ttf", "assets/common/donor-kit.png"];
}
