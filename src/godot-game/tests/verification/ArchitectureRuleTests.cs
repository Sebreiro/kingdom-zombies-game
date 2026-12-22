using System;
using System.Collections.Generic;
using System.IO;
using KingdomZombies.Verification.Tests.Models;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>Proves concrete structural contracts without claiming qualitative design review.</summary>
[Trait("Group", "rules")]
public sealed class ArchitectureRuleTests
{
    /// <summary>Exercises R-63 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-63.positive")]
    public void Rule63_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-63.positive", rule: "R-63", negative: false);
    }

    /// <summary>Exercises R-63 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-63.negative")]
    public void Rule63_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-63.negative", rule: "R-63", negative: true);
    }

    /// <summary>Exercises R-64 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-64.positive")]
    public void Rule64_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-64.positive", rule: "R-64", negative: false);
    }

    /// <summary>Exercises R-64 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-64.negative")]
    public void Rule64_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-64.negative", rule: "R-64", negative: true);
    }

    /// <summary>Exercises R-65 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-65.positive")]
    public void Rule65_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-65.positive", rule: "R-65", negative: false);
    }

    /// <summary>Exercises R-65 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-65.negative")]
    public void Rule65_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-65.negative", rule: "R-65", negative: true);
    }

    /// <summary>Exercises R-66 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-66.positive")]
    public void Rule66_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-66.positive", rule: "R-66", negative: false);
    }

    /// <summary>Exercises R-66 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-66.negative")]
    public void Rule66_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-66.negative", rule: "R-66", negative: true);
    }

    /// <summary>Exercises R-74 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-74.positive")]
    public void Rule74_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-74.positive", rule: "R-74", negative: false);
    }

    /// <summary>Exercises R-74 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-74.negative")]
    public void Rule74_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-74.negative", rule: "R-74", negative: true);
    }

    /// <summary>Exercises R-75 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-75.positive")]
    public void Rule75_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-75.positive", rule: "R-75", negative: false);
    }

    /// <summary>Exercises R-75 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-75.negative")]
    public void Rule75_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-75.negative", rule: "R-75", negative: true);
    }

    /// <summary>Exercises R-77 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-77.positive")]
    public void Rule77_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-77.positive", rule: "R-77", negative: false);
    }

    /// <summary>Exercises R-77 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-77.negative")]
    public void Rule77_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-77.negative", rule: "R-77", negative: true);
    }

    /// <summary>Exercises R-81 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-81.positive")]
    public void Rule81_CompliantModel_Accepted()
    {
        VerifyModel(id: "R-81.positive", rule: "R-81", negative: false);
    }

    /// <summary>Exercises R-81 against the actual compiled declared proof model.</summary>
    [Fact, Trait("Case", "R-81.negative")]
    public void Rule81_ViolatingModel_Rejected()
    {
        VerifyModel(id: "R-81.negative", rule: "R-81", negative: true);
    }

    /// <summary>
    /// Returns a proof model source in the Core root namespace, which IDE0130 requires at the Core project root.
    /// </summary>
    internal static string InCore(string source)
    {
        return source.Replace(oldValue: "namespace KingdomZombies.Verification.Tests.Models;",
                newValue: "namespace KingdomZombies.Core;", comparisonType: StringComparison.Ordinal);
    }

    private static readonly string[] _models = ["BoundaryEntity", "BoundarySnapshotDto", "BoundaryOptions",
        "BoundaryMapper", "BoundaryKind"];
    private static void VerifyModel(string id, string rule, bool negative)
    {
        var fixture = new BuildFixture();
        foreach (string model in _models)
        {
            File.WriteAllText(path: Path.Combine(path1: fixture.DirectoryPath, path2: "src/godot-game/core/" + model
                    + ".cs"), contents: InCore(source: File.ReadAllText(path: ModelPath(model: model))));
        }

        fixture.Restore();
        (int Exit, string Output) clean = fixture.Build();
        clean.Exit.ShouldBe(expected: 0, customMessage: "INFRASTRUCTURE_CLEAN: " + clean.Output);
        string modelName = SelectedModel(rule: rule);
        string source = File.ReadAllText(path: ModelPath(model: modelName));
        if (negative)
        {
            source = Mutate(source: source, rule: rule);
            string target = Path.Combine(path1: fixture.DirectoryPath, path2: "src/godot-game/core/" + modelName +
                    ".cs");
            if (StringComparer.Ordinal.Equals(x: rule, y: "R-66"))
            {
                target = Path.Combine(path1: fixture.DirectoryPath, path2: ConfigurationTests.Projects[0]);
                source = File.ReadAllText(path: target).Replace(oldValue: "</Project>", newValue:
                        "<PropertyGroup><Version>0.2.0</Version></PropertyGroup></Project>",
                        comparisonType: StringComparison.Ordinal);
            }

            File.WriteAllText(path: target, contents: InCore(source: source));
            (int Exit, string Output) changed = fixture.Build();
            changed.Exit.ShouldBe(expected: 0, customMessage: "INFRASTRUCTURE_SUBJECT: " + changed.Output);
        }

        IReadOnlyList<string> errors = CheckModel(source: source, model: modelName, rule: rule,
                root: fixture.DirectoryPath);
        if (negative)
        {
            errors.ShouldContain(elementPredicate: error => error.StartsWith(value: rule + ":",
                    comparisonType: StringComparison.Ordinal));
        }
        else
        {
            errors.ShouldBeEmpty();
            var entity = new BoundaryEntity(value: 1, kind: BoundaryKind.Ready);
            entity.Change(value: 2);
            BoundaryMapper.Snapshot(entity: entity).Value.ShouldBe(expected: 2);
            Should.Throw<ArgumentOutOfRangeException>(actual: () => new BoundaryEntity(value: 1,
                    kind: BoundaryKind.Unknown));
        }

        VerifyProduction(rule: rule, negative: negative);
        string production = rule is "R-63" ? "src/godot-game/core/ExampleState.cs" : rule is "R-74" or "R-75" or "R-77"
                ? "src/godot-game/core/ProofKind.cs" : "";
        ProofProtocol.Record(id: id, diagnostic: negative ? rule : "STRUCTURE_ALLOWED", location: ModelPath(
                model: modelName) + "\n" + production + "\n" + string.Join(separator: "\n", values: errors));
    }

    private static void VerifyProduction(string rule, bool negative)
    {
        if (rule is not ("R-63" or "R-64" or "R-74" or "R-75" or "R-77"))
        {
            return;
        }

        string type = rule switch { "R-63" => "ExampleState", "R-64" => "SnapshotDto", _ => "ProofKind" };
        string path = "src/godot-game/core/" + type + ".cs";
        string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: path));
        if (negative)
        {
            source = rule switch
            {
                "R-63" => source.Replace(oldValue: "{ get; }", newValue: "{ get; set; }",
                        comparisonType: StringComparison.Ordinal),
                "R-64" => source.Replace(oldValue: "{ get; }", newValue: "{ get; set; }",
                        comparisonType: StringComparison.Ordinal),
                "R-74" => source.Replace(oldValue: "Unknown = 0", newValue: "Unknown = -1",
                        comparisonType: StringComparison.Ordinal),
                "R-75" => source.Replace(oldValue: "name: \"sample\"", newValue: "name: \"unknown\"",
                        comparisonType: StringComparison.Ordinal),
                _ => source.Replace(oldValue: "Sample = 1", newValue: "Sample = 2",
                        comparisonType: StringComparison.Ordinal)
            };
            var fixture = new BuildFixture();
            File.WriteAllText(path: Path.Combine(path1: fixture.DirectoryPath, path2: path), contents: source);
            fixture.Restore();
            (int Exit, string Output) built = fixture.Build();
            built.Exit.ShouldBe(expected: 0, customMessage: "INFRASTRUCTURE_PRODUCTION_MUTATION: " + built.Output);
        }

        string selector = "KingdomZombies.Core." + type;
        IReadOnlyList<string> errors = rule is "R-63" or "R-64" ? ArchitecturePolicy.Model(source: source,
                selector: selector, rule: rule) : ArchitecturePolicy.Enum(source: source,
                        selector: selector, rule: rule);
        if (negative)
        {
            errors.ShouldContain(elementPredicate: error => error.StartsWith(value: rule + ":",
                    comparisonType: StringComparison.Ordinal));
        }
        else
        {
            errors.ShouldBeEmpty();
        }
    }

    private static string ModelPath(string model)
    {
        return Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/tests/verification/Models/" + model
                + ".cs");
    }

    private static string SelectedModel(string rule)
    {
        return rule switch
        {
            "R-63" => "BoundaryEntity",
            "R-64" => "BoundarySnapshotDto",
            "R-65" => "BoundaryMapper",
            "R-66" => "BoundaryOptions",
            "R-74" or "R-75" or "R-77" => "BoundaryKind",
            "R-81" => "BoundaryOptions",
            _ => throw new ArgumentException(message: "Unknown structural rule", paramName: nameof(rule))
        };
    }

    private static string Mutate(string source, string rule)
    {
        return rule switch
        {
            "R-63" or "R-64" or "R-81" => source.Replace(oldValue: "private set;", newValue: "set;",
                    comparisonType: StringComparison.Ordinal),
            "R-74" => source.Replace(oldValue: "Unknown = 0", newValue: "Unknown = -1",
                    comparisonType: StringComparison.Ordinal),
            "R-75" => source.Replace(oldValue: "name: \"ready\"", newValue: "name: \"unknown\"",
                    comparisonType: StringComparison.Ordinal),
            "R-77" => source.Replace(oldValue: "Ready = 1", newValue: "Ready = 2",
                    comparisonType: StringComparison.Ordinal),
            "R-65" => IndirectMapper(source: source),
            "R-66" => source,
            _ => throw new ArgumentException(message: "Unknown structural mutation", paramName: nameof(rule))
        };
    }

    private static string IndirectMapper(string source)
    {
        string original = "return new BoundarySnapshotDto(value: entity.Value, kind: \"ready\");";
        string indirect = source.Replace(oldValue: original, newValue: "return Copy(entity: entity);",
                comparisonType: StringComparison.Ordinal);
        int end = indirect.LastIndexOf(value: '}', startIndex: indirect.Length - 1);
        return indirect[..end] + "    private static BoundarySnapshotDto Copy(BoundaryEntity entity)\n"
                + "    {\n        " + original + "\n    }\n}\n";
    }

    private static IReadOnlyList<string> CheckModel(string source, string model, string rule, string root)
    {
        string selector = "KingdomZombies.Verification.Tests.Models." + model;
        return rule switch
        {
            "R-65" => ArchitecturePolicy.Mapping(source: source, selector: "Snapshot"),
            "R-66" => ArchitecturePolicy.Version(root: root),
            "R-74" or "R-75" or "R-77" => ArchitecturePolicy.Enum(source: source, selector: selector, rule: rule),
            _ => ArchitecturePolicy.Model(source: source, selector: selector, rule: rule)
        };
    }
}

