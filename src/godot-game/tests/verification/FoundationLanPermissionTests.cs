using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Pairs exact LAN permission positives with compilable adjacent misuse controls.</summary>
public sealed class FoundationLanPermissionTests
{
    /// <summary>A newly created gateway cannot impersonate the captured native-thread authority.</summary>
    [Fact]
    public void Permissions_AdjacentLanMisuse_IsRejected()
    {
        var consumer = ConsumerCompilation.Read(root: ProofProtocol.Root, project: ProjectEvaluator.Expected[2]);
        const string Path = "src/godot-game/game/foundation/FoundationRoot.cs";
        string source = File.ReadAllText(path: System.IO.Path.Combine(path1: ProofProtocol.Root, path2: Path));
        EngineAccessPolicy.Check(source: source, path: Path, consumer: consumer).ShouldBeEmpty();
        SyntaxTree tree = consumer.Parse(source: source, path: Path);
        MethodDeclarationSyntax method = tree.GetRoot(cancellationToken: TestContext.Current.CancellationToken)
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>().Single(predicate: method => StringComparer.Ordinal.Equals(
                        x: method.Identifier.ValueText, y: "_Process"));
        string forged = source.Replace(oldValue: method.ToFullString(), newValue: method.ToFullString().Replace(
                oldValue: "_gateway.RequireThread();", newValue: "new MainThreadGateway().RequireThread();",
                comparisonType: StringComparison.Ordinal), comparisonType: StringComparison.Ordinal);
        EngineAccessPolicy.Check(source: forged, path: Path, consumer: consumer).ShouldNotBeEmpty(
                customMessage: "A fresh gateway would capture a worker thread instead of the original engine thread.");
        CheckNativeTuples(consumer: consumer);
        CheckPublicTypes();
        EngineAccessPolicy.Repository().ShouldBeEmpty();
        ProofProtocol.Record(id: "core.permissions",
                diagnostic: "EXACT_LAN_PERMISSIONS:45_TUPLES_8_PUBLIC_TYPES_WITH_VALID_NEGATIVES");
    }

    /// <summary>Exact gameplay adapter signatures require their captured and preceding native guard.</summary>
    [Theory]
    [InlineData("FoundationAppearance", "ProjectArrows", "_gateway")]
    [InlineData("FoundationAppearanceAssets", "SpriteTexture", "_gateway")]
    [InlineData("FoundationActorArt", "Apply", "_gateway")]
    [InlineData("FoundationAutomation", "ClickWorld", "gateway")]
    [InlineData("FoundationWorldInput", "Refresh", "_gateway")]
    public void Permissions_GameplayAdapters_RejectMissingGuardAndAdjacentSignature(string file, string member,
            string capture)
    {
        var consumer = ConsumerCompilation.Read(root: ProofProtocol.Root, project: ProjectEvaluator.Expected[2]);
        string path = RuntimeSources.File(project: "game", fileName: file + ".cs");
        string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: path));
        SyntaxTree tree = consumer.Parse(source: source, path: path);
        MethodDeclarationSyntax method = tree.GetRoot(cancellationToken: TestContext.Current.CancellationToken)
                .DescendantNodes().OfType<MethodDeclarationSyntax>().Single(predicate: candidate =>
                        StringComparer.Ordinal.Equals(x: candidate.Identifier.ValueText, y: member));
        EngineAccessPolicy.Check(source: source, path: path, consumer: consumer).ShouldBeEmpty();
        string exact = method.ToFullString();
        string noGuard = source.Replace(oldValue: exact, newValue: exact.Replace(
                oldValue: capture + ".RequireThread();", newValue: "", comparisonType: StringComparison.Ordinal),
                comparisonType: StringComparison.Ordinal);
        EngineAccessPolicy.Check(source: noGuard, path: path, consumer: consumer).ShouldNotBeEmpty();
        string extra = method.ParameterList.Parameters.Count == 0 ? "int adjacent = 0" : ", int adjacent = 0";
        string adjacent = source.Insert(startIndex: method.ParameterList.CloseParenToken.SpanStart, value: extra);
        EngineAccessPolicy.Check(source: adjacent, path: path, consumer: consumer).ShouldNotBeEmpty();
    }

    private const string Native = " _ = Godot.Input.IsPhysicalKeyPressed(keycode: Godot.Key.D); ";
    private static readonly (string Type, string[] Methods)[] _native =
    [
        ("FoundationRoot", ["Enter", "Browse", "JoinAddress", "ShowWorld", "PollKeys", "ActivateFocused"]),
        ("FoundationView", ["ProjectRoster"]),
        ("EnetConnectionService", ["Host", "Join", "Poll", "Send", "Close", "Check"]),
        ("FoundationAutomation", ["Deliver"]),
        ("FoundationNativeRegression", ["Browser", "Projection"]),
        ("FoundationDrawObserver", ["Start", "Stop", "Draw", "ObserveActor", "ObserveControl", "ObserveControls",
            "Capture", "Write"]),
        ("FoundationMenu", ["Attach", "Detach", "Browse", "Tick", "Attempt", "Recover", "Activate", "PopupOpen",
            "Escape", "Refresh", "Back"]),
        ("MenuProfilePane", ["CommitName", "Profiles", "Feedback"]),
        ("MenuBrowserPane", ["Lock", "Rows", "AddRow", "Detail", "RowLabel", "HideDetail"]),
        ("FoundationHud", ["Project"]),
    ];
    private static readonly (string Type, int Project, string Space)[] _public =
    [
        ("FoundationSnapshot", 0, "KingdomZombies.Core.Snapshot"),
        ("FoundationParticipantState", 0, "KingdomZombies.Core.Session"),
        ("IConnectionService", 1, "KingdomZombies.Multiplayer.Abstractions"),
        ("ConnectionPacket", 1, "KingdomZombies.Multiplayer.Abstractions"),
        ("IDiscoveryService", 1, "KingdomZombies.Multiplayer.Abstractions"),
        ("IIdentityService", 1, "KingdomZombies.Multiplayer.Abstractions"),
        ("SessionAdvertisement", 1, "KingdomZombies.Multiplayer.Abstractions"),
        ("PlayerProfile", 1, "KingdomZombies.Multiplayer.Abstractions"),
    ];

    private static void CheckNativeTuples(ConsumerCompilation consumer)
    {
        CheckInventory();
        int checkedMethods = 0;
        foreach ((string type, string[] methods) in _native)
        {
            string path = RuntimeSources.File(project: "game", fileName: type + ".cs");
            string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: path));
            SyntaxTree tree = consumer.Parse(source: source, path: path);
            foreach (string name in methods)
            {
                MethodDeclarationSyntax method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                        .Single(predicate: candidate => StringComparer.Ordinal.Equals(x: candidate.Identifier.ValueText,
                                y: name));
                string guard = type is "FoundationView" or "FoundationAutomation" or "FoundationHud"
                        or "FoundationNativeRegression"
                        ? "gateway.RequireThread();"
                        : "_gateway.RequireThread();";
                CheckTuple(consumer: consumer, source: source, path: path, method: method, guard: guard);
                checkedMethods++;
            }
        }

        checkedMethods.ShouldBe(expected: 45);
    }

    private static void CheckInventory()
    {
        string[] inherited = ["FoundationRoot.FoundationRoot", "FoundationRoot._Ready", "FoundationRoot._Input",
            "FoundationRoot._Process", "FoundationRoot._ExitTree", "FoundationRoot.Start",
            "FoundationRoot.ReturnToMenu",
            "FoundationRoot.Quit", "FoundationRoot.LoseFocus", "FoundationRoot.Observe", "FoundationRoot.Capture",
            "FoundationView.Project"];
        string[] expected = [..inherited.Concat(second: _native.SelectMany(selector: tuple => tuple.Methods.Select(
                selector: method => tuple.Type + "." + method))).Order(comparer: StringComparer.Ordinal)];
        EngineAccessPolicy.ProductionTuples.Select(selector: TypeAndName).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: expected);
        EngineAccessPolicy.ProductionTuples.Count.ShouldBe(expected: expected.Length);
    }

    private static string TypeAndName(string key)
    {
        int bar = key.IndexOf(value: '|', comparisonType: StringComparison.Ordinal);
        int type = key.LastIndexOf(value: '.', startIndex: bar) + 1;
        return key[type..bar] + "." + key[(bar + 1)..key.IndexOf(value: '(', comparisonType: StringComparison.Ordinal)];
    }

    private static void CheckTuple(ConsumerCompilation consumer, string source, string path,
            MethodDeclarationSyntax method, string guard)
    {
        EngineAccessPolicy.Check(source: source, path: path, consumer: consumer).ShouldBeEmpty();
        string removedGuard = source.Replace(oldValue: method.ToFullString(), newValue: method.ToFullString().Replace(
                oldValue: guard, newValue: "", comparisonType: StringComparison.Ordinal),
                comparisonType: StringComparison.Ordinal);
        EngineAccessPolicy.Check(source: removedGuard, path: path, consumer: consumer).ShouldNotBeEmpty();
        string suffix = method.ReturnType.ToString() switch
        {
            "void" => "",
            "bool" => " return false; ",
            "long" => " return 0; ",
            _ => " return []; ",
        };
        string positive = ReplaceBody(source: source, method: method, body: guard + Native + suffix);
        EngineAccessPolicy.Check(source: positive, path: path, consumer: consumer).ShouldBeEmpty();
        foreach (string body in new[] { Native + suffix, Native + guard + suffix,
            "if (false) { " + guard + " } " + Native + suffix,
            "new KingdomZombies.Proofs.MainThreadGateway().RequireThread();" + Native + suffix,
            guard + "System.Action misuse = new Godot.Node().QueueFree;" + suffix,
            guard + "System.Threading.Tasks.Task.Run(action: () => { " + Native + " });" + suffix })
        {
            EngineAccessPolicy.Check(source: ReplaceBody(source: source, method: method, body: body), path: path,
                    consumer: consumer).ShouldNotBeEmpty(customMessage: path + ":" + method.Identifier.ValueText);
        }

        CheckMethodAndIdentity(consumer: consumer, source: positive, path: path,
                methodName: method.Identifier.ValueText);
        CheckNamespaceAndAsync(consumer: consumer, source: positive, path: path, method: method, guard: guard);
    }

    private static string ReplaceBody(string source, MethodDeclarationSyntax method, string body)
    {
        BlockSyntax block = SyntaxFactory.ParseStatement(text: "{" + body + "}") as BlockSyntax
                ?? throw new InvalidDataException(message: "PROOF_BLOCK");
        return source.Replace(oldValue: method.ToFullString(), newValue: method.WithBody(body: block).ToFullString(),
                comparisonType: StringComparison.Ordinal);
    }

    private static void CheckMethodAndIdentity(ConsumerCompilation consumer, string source, string path,
            string methodName)
    {
        CSharpCompilation compilation = consumer.Create(source: source, path: path);
        ConsumerCompilation.RequireValid(compilation: compilation);
        SyntaxTree tree = compilation.SyntaxTrees.Single(predicate: candidate => StringComparer.Ordinal.Equals(
                x: candidate.FilePath, y: path));
        SyntaxTree movedPath = tree.WithFilePath(path: "src/godot-game/game/foundation/AdjacentLan.cs");
        CSharpCompilation moved = compilation.ReplaceSyntaxTree(oldTree: tree, newTree: movedPath);
        ConsumerCompilation.RequireValid(compilation: moved);
        EngineAccessPolicy.CheckTree(tree: movedPath, compilation: moved).ShouldBeEmpty();
        MethodDeclarationSyntax method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Single(predicate: candidate => StringComparer.Ordinal.Equals(x: candidate.Identifier.ValueText,
                        y: methodName));
        TypeDeclarationSyntax type = method.Parent as TypeDeclarationSyntax
                ?? throw new InvalidDataException(message: "PROOF_TYPE");
        SyntaxNode adjacent = tree.GetRoot().ReplaceNode(oldNode: type, newNode: type.AddMembers(method.WithIdentifier(
                identifier: SyntaxFactory.Identifier(text: "AdjacentLan"))));
        EngineAccessPolicy.Check(source: adjacent.ToFullString(), path: path, consumer: consumer).ShouldNotBeEmpty();
    }

    private static void CheckPublicTypes()
    {
        foreach ((string type, int project, string space) in _public)
        {
            string path = RuntimeSources.File(project: project == 0 ? "core" : "multiplayer-abstractions",
                    fileName: type + ".cs");
            var consumer = ConsumerCompilation.Read(root: ProofProtocol.Root,
                    project: ProjectEvaluator.Expected[project]);
            string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: path));
            ConsumerCompilation.RequireValid(compilation: consumer.Create(source: source, path: path));
            ArchitecturePolicy.Visibility(root: ProofProtocol.Root, source: source, path: path,
                    options: consumer.Options)
                    .ShouldBeEmpty();
            string adjacent = source + "\npublic sealed class " + type + "Adjacent { }\n";
            ConsumerCompilation.RequireValid(compilation: consumer.Create(source: adjacent, path: path));
            ArchitecturePolicy.Visibility(root: ProofProtocol.Root, source: adjacent, path: path,
                    options: consumer.Options)
                    .Single().ShouldContain(expected: "R-34: undeclared public type");
            string movedPath = path[..(path.LastIndexOf(value: '/') + 1)] + "lan/AdjacentLan.cs";
            ArchitecturePolicy.Visibility(root: ProofProtocol.Root, source: source, path: movedPath,
                    options: consumer.Options).ShouldBeEmpty();
            string clone = source.Replace(oldValue: "namespace " + space + ";",
                    newValue: "namespace " + space + ".AdjacentLan;", comparisonType: StringComparison.Ordinal);
            StringComparer.Ordinal.Equals(x: clone, y: source).ShouldBeFalse();
            ArchitecturePolicy.Visibility(root: ProofProtocol.Root, source: clone, path: movedPath,
                    options: consumer.Options).ShouldContain(expected: "R-34: undeclared public type " + space
                            + ".AdjacentLan." + type + " in " + movedPath, comparer: StringComparer.Ordinal);
        }
    }

    private static void CheckNamespaceAndAsync(ConsumerCompilation consumer, string source, string path,
            MethodDeclarationSyntax method, string guard)
    {
        CSharpCompilation compilation = consumer.Create(source: source, path: path);
        SyntaxTree original = compilation.SyntaxTrees.Single(predicate: tree => StringComparer.Ordinal.Equals(
                x: tree.FilePath, y: path));
        TypeDeclarationSyntax type = original.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>().First();
        SyntaxTree[] clones = [Adjacent(consumer: consumer, source: source, path: path),
            ..consumer.Partials(compilation: compilation, type: type).Select(selector: tree => Adjacent(
                    consumer: consumer, source: tree.GetText().ToString(), path: tree.FilePath))];
        CSharpCompilation wrongNamespace = compilation.AddSyntaxTrees(trees: clones);
        ConsumerCompilation.RequireValid(compilation: wrongNamespace);
        EngineAccessPolicy.CheckTree(tree: clones[0], compilation: wrongNamespace).ShouldNotBeEmpty();
        string qualifiers = method.Modifiers.Any(kind: SyntaxKind.StaticKeyword) ? "private static" : "private";
        MemberDeclarationSyntax async = SyntaxFactory.ParseMemberDeclaration(text: qualifiers
                + " async System.Threading.Tasks.Task " + method.Identifier.ValueText
                + "(KingdomZombies.Proofs.MainThreadGateway gateway, string proofAsync, int proofNumber) { "
                + guard + Native + " await System.Threading.Tasks.Task.Delay(millisecondsDelay: 1); }")
                ?? throw new InvalidDataException(message: "ASYNC_CONTROL");
        string changed = original.GetRoot().ReplaceNode(oldNode: type, newNode: type.AddMembers(async)).ToFullString();
        EngineAccessPolicy.Check(source: changed, path: path, consumer: consumer).ShouldNotBeEmpty();
    }

    /// <summary>Moves one authored partial to an adjacent namespace; callers move every partial of the type.</summary>
    private static SyntaxTree Adjacent(ConsumerCompilation consumer, string source, string path)
    {
        string space = consumer.Parse(source: source, path: path).GetRoot().DescendantNodes()
                .OfType<FileScopedNamespaceDeclarationSyntax>().SingleOrDefault()?.Name.ToString() ?? "";
        string actual = "namespace " + space + ";";
        if (!(StringComparer.Ordinal.Equals(x: space, y: "KingdomZombies.Foundation")
                || space.StartsWith(value: "KingdomZombies.Foundation.", comparisonType: StringComparison.Ordinal))
                || !source.Contains(value: actual, comparisonType: StringComparison.Ordinal))
        {
            throw new InvalidDataException(message: "ADJACENT_NAMESPACE " + path);
        }

        return consumer.Parse(source: "using " + space + ";\n" + source.Replace(oldValue: actual,
                newValue: "namespace " + space + ".Adjacent;", comparisonType: StringComparison.Ordinal),
                path: path);
    }
}
