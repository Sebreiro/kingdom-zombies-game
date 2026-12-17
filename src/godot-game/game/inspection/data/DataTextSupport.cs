using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Inspection.Data;

/// <summary>Verifies the delivery fixtures and composes the read-only source support text of DT-26 and DT-27.</summary>
internal sealed class DataTextSupport
{
    internal DataTextSupport(Func<string, byte[]?> read, string id)
    {
        _read = read;
        _id = id;
    }

    internal string Compose(JsonElement delivery, string documentation)
    {
        DataTextJson.Require(valid: delivery.GetProperty(propertyName: "schemaVersion").GetInt32() == 1
                && DataTextJson.Text(value: delivery, key: "id") is "delivery"
                && delivery.GetProperty(propertyName: "version").GetInt32() > 0,
                reason: "content/packs/delivery.json, field schemaVersion/id/version");
        DataTextJson.Require(valid: delivery.GetProperty(propertyName: "acceptedObligations").GetArrayLength() == 0
                && delivery.GetProperty(propertyName: "acceptance").GetProperty(propertyName: "completedObligations")
                        .GetArrayLength() == 0, reason: "delivery acceptedObligations: actual acceptance pending");
        JsonElement text = delivery.GetProperty(propertyName: "textPackBinding");
        DataTextJson.Require(valid: DataTextJson.Text(value: text, key: "path") is DataTextSource.PackPath
                && DataTextJson.Same(left: DataTextJson.Text(value: text, key: "sha256"),
                        right: DataTextJson.Digest(bytes: _read(DataTextSource.PackPath) ?? [])),
                reason: "delivery textPackBinding sha256");
        string catalog = DataTextJson.Documentation(value: delivery.GetProperty(propertyName: "fixtureCatalog"));
        JsonElement fixtures = DataTextJson.Parse(bytes: Encoding.UTF8.GetBytes(s: catalog),
                file: "delivery fixture catalog");
        SupportCatalog(catalog: fixtures);
        SupportClosure(catalog: fixtures, delivery: delivery);
        string guides = SupportGuides(delivery: delivery);
        var details = new StringBuilder(value: _id + " — read-only source support; actual acceptance pending.\n");
        details.Append(value: _id is "DT-26" ? catalog : guides);
        foreach (JsonElement resource in delivery.GetProperty(propertyName: "fixtureResources").EnumerateArray())
        {
            details.Append(value: "\nAuthenticated fixture: " + SupportResource(resource: resource));
        }

        details.Append(value: "\nPlatform records: " + delivery.GetProperty(propertyName: "platformRecords")
                .GetRawText() + "\nDesigner field documentation: DT-18, content/packs/text-data.json; SHA256 "
                + DataTextJson.Digest(bytes: Encoding.UTF8.GetBytes(s: documentation)));
        return details.ToString();
    }

    private readonly Func<string, byte[]?> _read;
    private readonly string _id;

    private static void SupportCatalog(JsonElement catalog)
    {
        DataTextJson.Require(valid: catalog.GetProperty(propertyName: "schemaVersion").GetInt32() == 1
                && DataTextJson.Text(value: catalog, key: "id") is "phase4-fixture-catalog",
                reason: "delivery fixture catalog schemaVersion/id");
        foreach ((string key, int count) in new (string, int)[] { ("heldout", 34), ("backstops", 70),
                ("acceptance", 24), ("decisions", 32), ("judgments", 4), ("fixtures", 9) })
        {
            JsonElement rows = catalog.GetProperty(propertyName: key);
            var identities = new HashSet<string>(comparer: StringComparer.Ordinal);
            DataTextJson.Require(valid: rows.GetArrayLength() == count,
                    reason: "delivery fixture catalog " + key + " count");
            foreach (JsonElement row in rows.EnumerateArray())
            {
                DataTextJson.Require(valid: identities.Add(item: DataTextJson.Text(value: row, key: "id")),
                        reason: "delivery fixture catalog duplicate " + key);
            }
        }

        DataTextJson.Require(valid: catalog.GetProperty(propertyName: "actualAcceptedObligations").GetInt32() == 0,
                reason: "delivery fixture catalog actualAcceptedObligations");
    }

    private string SupportResource(JsonElement resource)
    {
        string file = DataTextJson.Text(value: resource, key: "path");
        DataTextJson.Require(valid: file.StartsWith(value: "src/godot-game/", comparisonType: StringComparison.Ordinal),
                reason: "delivery fixture path " + file);
        string safe = WorldPreview.InspectorResourcePath(path: file["src/godot-game/".Length..]);
        byte[] value = _read(safe) ?? throw new InvalidDataException(message: "Missing definition " + _id
                + ": " + safe + ", field bytes; choose Recheck resources");
        DataTextJson.Require(valid: value.Length == resource.GetProperty(propertyName: "bytes").GetInt32()
                && DataTextJson.Same(left: DataTextJson.Digest(bytes: value),
                        right: DataTextJson.Text(value: resource, key: "sha256")),
                reason: safe + ", field fixture sha256/bytes");
        JsonElement actual = DataTextJson.Parse(bytes: value, file: safe);
        return safe + " — " + DataTextJson.Text(value: actual, key: "id") + " — SHA256 "
                + DataTextJson.Digest(bytes: value);
    }

    private static void SupportClosure(JsonElement catalog, JsonElement delivery)
    {
        JsonElement[] expected = [.. catalog.GetProperty(propertyName: "fixtures").EnumerateArray()
                .SelectMany(selector: fixture => fixture.GetProperty(propertyName: "resources").EnumerateArray())
                .DistinctBy(keySelector: resource => DataTextJson.Text(value: resource, key: "path"),
                        comparer: StringComparer.Ordinal)];
        JsonElement actual = delivery.GetProperty(propertyName: "fixtureResources");
        DataTextJson.Require(valid: actual.GetArrayLength() == expected.Length,
                reason: "delivery fixture resource closure");
        for (int index = 0; index < expected.Length; index++)
        {
            DataTextJson.Require(valid: DataTextJson.Same(left: DataTextJson.Text(value: actual[index], key: "path"),
                    right: DataTextJson.Text(value: expected[index], key: "path"))
                    && DataTextJson.Same(left: DataTextJson.Text(value: actual[index], key: "sha256"),
                            right: DataTextJson.Text(value: expected[index], key: "sha256"))
                    && actual[index].GetProperty(propertyName: "bytes").GetInt32()
                            == expected[index].GetProperty(propertyName: "bytes").GetInt32(),
                    reason: "delivery fixture sha256/path/bytes closure");
        }
    }

    private static string SupportGuides(JsonElement delivery)
    {
        var text = new StringBuilder(value: "DT-27 Desktop delivery source guides; final export pending.\n");
        foreach (JsonElement guide in delivery.GetProperty(propertyName: "guides").EnumerateArray())
        {
            string value = DataTextJson.Text(value: guide, key: "text");
            byte[] bytes = Encoding.UTF8.GetBytes(s: value);
            DataTextJson.Require(valid: DataTextJson.Text(value: guide, key: "encoding") is "UTF-8"
                    && bytes.Length == guide.GetProperty(propertyName: "bytes").GetInt32()
                    && DataTextJson.Same(left: DataTextJson.Digest(bytes: bytes),
                            right: DataTextJson.Text(value: guide, key: "sha256")),
                    reason: DataTextJson.Text(value: guide, key: "path") + ", field guide sha256/bytes");
            text.Append(value: "\n" + DataTextJson.Text(value: guide, key: "path") + "\n" + value);
        }

        return text.ToString();
    }
}
