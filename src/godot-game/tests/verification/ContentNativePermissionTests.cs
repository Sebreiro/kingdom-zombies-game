using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves actual completed content boundaries independently of historical partial-pack subjects.</summary>
public sealed class ContentNativePermissionTests
{
    /// <summary>The real canonical common shard is authenticated and parsed without raising other limits.</summary>
    [Fact, Trait("AssetPipelineCase", "content.native-permissions")]
    public void Load_ActualCommon_AuthenticatesCanonicalTwoMiBDocument()
    {
        byte[] source = Read(path: "content/packs/common.json") ?? throw new InvalidOperationException();
        source.Length.ShouldBe(expected: 1_793_375);
        ContentPack actual = Common(bytes: source, path: "content/packs/common.json", authenticate: true);
        actual.Diagnostics.Where(predicate: error => error.StartsWith(value: "common:",
                comparisonType: StringComparison.Ordinal)).ShouldBeEmpty();
        actual.Entries.ContainsKey(key: "common.bow").ShouldBeTrue();
        actual.Status.ShouldContain(expected: "pending");
    }

    /// <summary>Only an authenticated exact common path receives its measured document exception.</summary>
    [Theory, Trait("AssetPipelineCase", "content.native-permissions")]
    [InlineData("content/packs/common.json", 2_097_152, true, true)]
    [InlineData("content/packs/common.json", 2_097_153, true, false)]
    [InlineData("content/packs/Common.json", 2_097_152, true, false)]
    [InlineData("content/packs/common-copy.json", 2_097_152, true, false)]
    [InlineData("content/packs/common.json", 2_097_152, false, false)]
    public void Load_CommonSize_RequiresExactAuthenticatedPath(string path, int size, bool authenticate,
            bool accepted)
    {
        byte[] source = Read(path: "content/packs/common.json") ?? throw new InvalidOperationException();
        byte[] padded = new byte[size];
        Array.Fill(array: padded, value: (byte)' ');
        source.CopyTo(array: padded, index: 0);
        ContentPack pack = Common(bytes: padded, path: path, authenticate: authenticate);
        bool failed = pack.Diagnostics.Any(predicate: error => error.StartsWith(value: "common:",
                comparisonType: StringComparison.Ordinal));
        failed.ShouldBe(expected: !accepted);
        pack.Entries.ContainsKey(key: "common.bow").ShouldBeTrue();
    }

    /// <summary>Damage changes never prorate a paid full-health repair order's fixed tier valuation fee.</summary>
    [Theory, Trait("AssetPipelineCase", "content.native-permissions")]
    [InlineData(false, 1, 0.1, 10)]
    [InlineData(false, 1, 0.9, 10)]
    [InlineData(false, 2, 0.1, 40)]
    [InlineData(false, 2, 0.9, 40)]
    [InlineData(false, 3, 0.1, 110)]
    [InlineData(false, 3, 0.9, 110)]
    [InlineData(true, 1, 0.1, 20)]
    [InlineData(true, 1, 0.9, 20)]
    [InlineData(true, 2, 0.1, 65)]
    [InlineData(true, 2, 0.9, 65)]
    [InlineData(true, 3, 0.1, 155)]
    [InlineData(true, 3, 0.9, 155)]
    public void Repair_ActualDefensePrice_IsIndependentOfDamage(bool tower, int tier, double health, int fee)
    {
        string file = Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/.godot/mono/temp/bin/Debug/KingdomZombies.dll");
        Type type = Assembly.Load(rawAssembly: File.ReadAllBytes(path: file)).GetType(
                name: "KingdomZombies.Inspection.Building.BuildingDefense", throwOnError: true)
                ?? throw new InvalidOperationException();
        object owner = RuntimeHelpers.GetUninitializedObject(type: type);
        using var assemblies = JsonDocument.Parse(utf8Json: Read(
                path: "content/world/defense-assemblies.json") ?? []);
        Set(type: type, owner: owner, name: "_assemblies", value: assemblies.RootElement.Clone());
        Set(type: type, owner: owner, name: "_state", value: State(assembly: type.Assembly, tower: tower, tier: tier));
        using var sample = JsonDocument.Parse(json: "{\"work\":\"repair\",\"hpRatio\":"
                + health.ToString(provider: System.Globalization.CultureInfo.InvariantCulture) + "}");
        MethodInfo method = type.GetMethod(name: "DefenseWorkPrice", bindingAttr:
                BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException();
        object? observed = method.Invoke(obj: owner, parameters: [assemblies.RootElement.GetProperty(
                propertyName: "tierDefinitions")[(tower ? 3 : 0) + tier - 1], sample.RootElement]);
        string directory = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY")
                ?? Path.GetTempPath();
        using (var output = new FileStream(path: Path.Combine(path1: directory,
                path2: "repair-observation-" + Guid.NewGuid().ToString(format: "N") + ".json"),
                mode: FileMode.CreateNew, access: FileAccess.Write))
        {
            JsonSerializer.Serialize(utf8Json: output, value: new
            {
                tower,
                tier,
                health,
                observed,
                assemblySha256 = Convert.ToHexStringLower(inArray: SHA256.HashData(
                        source: File.ReadAllBytes(path: file))),
                gameMvid = type.Assembly.ManifestModule.ModuleVersionId,
                coreMvid = typeof(ContentPack).Assembly.ManifestModule.ModuleVersionId,
            });
            output.Flush(flushToDisk: true);
        }

        observed.ShouldBe(expected: fee);
    }

    private static ContentPack Common(byte[] bytes, string path, bool authenticate)
    {
        byte[] indexSource = CommonRead(path: "content/pack-index.json") ?? throw new InvalidOperationException();
        byte[] tracer = CommonRead(path: "content/packs/tracer.json") ?? throw new InvalidOperationException();
        byte[] scene = CommonRead(path: "inspection/Inspection.tscn") ?? throw new InvalidOperationException();
        JsonObject index = JsonNode.Parse(utf8Json: indexSource)?.AsObject()
                ?? throw new InvalidOperationException();
        JsonNode row = index["shards"]?.AsArray().Single(predicate: item => StringComparer.Ordinal.Equals(
                x: item?["id"]?.GetValue<string>(), y: "common")) ?? throw new InvalidOperationException();
        row["status"] = "selected";
        row["version"] = 1;
        row["path"] = "src/godot-game/" + path;
        row["bytes"] = bytes.Length;
        row["sha256"] = authenticate ? Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes))
                : new string(c: '0', count: 64);
        var actual = ContentPack.Load(index: Encoding.UTF8.GetBytes(s: index.ToJsonString()), expectations:
                CommonRead(path: ContentPack.ExpectedPath), read: name => StringComparer.Ordinal.Equals(x: name,
                        y: path) ? bytes : CommonRead(path: name));
        string directory = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY")
                ?? Path.GetTempPath();
        using var output = new FileStream(path: Path.Combine(path1: directory,
                path2: "common-load-observation-" + Guid.NewGuid().ToString(format: "N") + ".json"),
                mode: FileMode.CreateNew, access: FileAccess.Write);
        JsonSerializer.Serialize(utf8Json: output, value: new
        {
            scope = "Actual common subject Load in independent authenticated historical partial fixture",
            path,
            authenticate,
            subjectBytes = bytes.Length,
            subjectSha256 = Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes)),
            indexBytes = indexSource.Length,
            tracerBytes = tracer.Length,
            sceneBytes = scene.Length,
            entries = actual.Entries.Keys.Order(comparer: StringComparer.Ordinal).ToArray(),
            diagnostics = actual.Diagnostics,
            status = actual.Status,
            coreMvid = typeof(ContentPack).Assembly.ManifestModule.ModuleVersionId,
        });
        output.Flush(flushToDisk: true);
        return actual;
    }

    private static byte[]? CommonRead(string path)
    {
        if (path is not ("content/pack-index.json" or "content/packs/tracer.json" or "inspection/Inspection.tscn"))
        {
            return Read(path: path);
        }

        (int size, string sha256) = path switch
        {
            "content/pack-index.json" => (9906,
                    "cca59a20691e75e874f7ed4b229e838e43190b683f0885cc2aa5717f6ed92739"),
            "content/packs/tracer.json" => (2430,
                    "e21c933b36bacd5f81206b33f7a9680bedd89bd5e580b12f5004ab212895d1f4"),
            _ => (993, "66702efb9bf9390f6454316ce0ec5bc7808cb5f439addf0430d46abccb589739"),
        };
        MethodInfo reader = typeof(ContentInspectorTests).GetMethod(name: "Read", bindingAttr:
                BindingFlags.NonPublic | BindingFlags.Static) ?? throw new InvalidOperationException();
        byte[] source = reader.Invoke(obj: null, parameters: [path]) as byte[]
                ?? throw new InvalidOperationException();
        string observed = Convert.ToHexStringLower(inArray: SHA256.HashData(source: source));
        string directory = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY")
                ?? Path.GetTempPath();
        using var output = new FileStream(path: Path.Combine(path1: directory,
                path2: "common-fixture-observation-" + Guid.NewGuid().ToString(format: "N") + ".json"),
                mode: FileMode.CreateNew, access: FileAccess.Write);
        JsonSerializer.Serialize(utf8Json: output, value: new
        {
            scope = "Exact existing private historical fixture reader; observed before authentication assertions",
            path,
            bytes = source.Length,
            sha256 = observed,
            expectedBytes = size,
            expectedSha256 = sha256,
            reader = reader.ToString(),
            owner = reader.DeclaringType?.FullName,
            testsMvid = reader.Module.ModuleVersionId,
        });
        output.Flush(flushToDisk: true);
        source.Length.ShouldBe(expected: size);
        observed.ShouldBe(expected: sha256);
        return source;
    }

    private static void Set(Type type, object owner, string name, object value)
    {
        FieldInfo field = type.GetField(name: name, bindingAttr: BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException();
        field.SetValue(obj: owner, value: value);
    }

    private static object State(Assembly assembly, bool tower, int tier)
    {
        Type type = assembly.GetType(name: "KingdomZombies.Inspection.Building.BuildingState", throwOnError: true)
                ?? throw new InvalidOperationException();
        object state = Activator.CreateInstance(type: type, nonPublic: true) ?? throw new InvalidOperationException();
        SetProperty(type: type, owner: state, name: "DefenseTower", value: tower);
        SetProperty(type: type, owner: state, name: "CompletedTier", value: tier);
        return state;
    }

    private static void SetProperty(Type type, object owner, string name, object value)
    {
        PropertyInfo property = type.GetProperty(name: name,
                bindingAttr: BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException();
        property.SetValue(obj: owner, value: value);
    }

    private static byte[]? Read(string path)
    {
        string file = Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/" + path);
        return File.Exists(path: file) ? File.ReadAllBytes(path: file) : null;
    }
}
