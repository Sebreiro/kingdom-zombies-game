using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Rig;

/// <summary>
/// The rig scenes of the eight humanoid bodies as the body packs declare them. The first use of a body reads its
/// pack, checks that the scene file still has the declared hash and loads the scene; later uses share that scene.
/// </summary>
internal sealed class RigScenes
{
    internal RigScenes(MainThreadGateway gateway, Func<string, byte[]?> read)
    {
        _gateway = gateway;
        _read = read;
    }

    internal static string[] Bodies { get; } =
            ["CH-01", "CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08"];

    internal Node2D Instantiate(string body)
    {
        _gateway.RequireThread();
        if (!_scenes.TryGetValue(key: body, value: out PackedScene? scene))
        {
            scene = Load(body: body);
            _scenes.Add(key: body, value: scene);
        }

        Node2D rig = scene.Instantiate<Node2D>();
        rig.Name = "Rig";
        return rig;
    }

    private const string Prefix = "res://";
    private const string Folder = "assets/characters/rig/";

    private readonly MainThreadGateway _gateway;
    private readonly Func<string, byte[]?> _read;
    private readonly Dictionary<string, PackedScene> _scenes = new(comparer: StringComparer.Ordinal);

    private static string Pack(string body)
    {
        return body switch
        {
            "CH-01" or "CH-02" or "CH-03" => "a",
            "CH-04" or "CH-05" or "CH-08" => "b",
            "CH-06" or "CH-07" => "c",
            _ => throw new InvalidDataException(message: "RIG_BODY " + body),
        };
    }

    private PackedScene Load(string body)
    {
        string pack = Pack(body: body);
        JsonElement definition = DefinitionReader.Read(bytes: _read(arg: "content/packs/bodies-" + pack + ".json")
                ?? throw new InvalidDataException(message: "RIG_BODIES_MISSING " + pack), expectedId: "bodies-" + pack);
        JsonElement row = definition.TryGetProperty(propertyName: "bodies", value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array
                ? rows.EnumerateArray().FirstOrDefault(predicate: value => value.ValueKind is JsonValueKind.Object
                        && value.TryGetProperty(propertyName: "id", value: out JsonElement id)
                        && StringComparer.Ordinal.Equals(x: id.GetString(), y: body))
                : default;
        if (row.ValueKind is not JsonValueKind.Object
                || !row.TryGetProperty(propertyName: "scene", value: out JsonElement scene)
                || scene.ValueKind is not JsonValueKind.Object
                || !scene.TryGetProperty(propertyName: "path", value: out JsonElement declared)
                || !scene.TryGetProperty(propertyName: "sha256", value: out JsonElement hash))
        {
            throw new InvalidDataException(message: "RIG_BODY_UNDECLARED " + body);
        }

        string reference = declared.GetString() ?? "";
        if (!reference.StartsWith(value: Prefix + Folder, comparisonType: StringComparison.Ordinal)
                || !reference.EndsWith(value: ".tscn", comparisonType: StringComparison.Ordinal)
                || reference.Contains(value: "..", comparisonType: StringComparison.Ordinal))
        {
            throw new InvalidDataException(message: "RIG_SCENE_PATH " + body);
        }

        string path = reference[Prefix.Length..];
        byte[] bytes = _read(arg: path) ?? throw new InvalidDataException(message: "RIG_SCENE_MISSING " + path);
        if (!StringComparer.Ordinal.Equals(x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes)),
                y: hash.GetString()))
        {
            throw new InvalidDataException(message: "RIG_SCENE_HASH " + path);
        }

        return HubResources.Keep(resource: ResourceLoader.Load<PackedScene>(path: Prefix + path))
                ?? throw new InvalidDataException(message: "RIG_SCENE_NATIVE " + path);
    }
}
