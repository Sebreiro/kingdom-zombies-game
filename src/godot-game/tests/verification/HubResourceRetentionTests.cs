using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the inspection hub's workaround for the item preview managed handle failure (docs/workflow/engine-defects.md,
/// recurred as F60 in Phase 7 Run 10 at WorldPreview.Attach): every resource the hub loads is retained by the compiled
/// HubResources holder for the whole hub session, so no wrapper of a cached native resource is finalized while a later
/// selection loads that resource again.
/// </summary>
[Trait("Tier", "1")]
public sealed class HubResourceRetentionTests
{
    /// <summary>A kept wrapper stays reachable while any hub session is open; the last close releases it.</summary>
    [Fact]
    public void Keep_OpenHubSession_RetainsWrapperUntilLastClose()
    {
        Type subject = Subject();
        Call(subject: subject, name: "Open");
        Call(subject: subject, name: "Open");
        WeakReference kept = Kept(subject: subject);
        Collect();
        kept.IsAlive.ShouldBeTrue();
        Call(subject: subject, name: "Close");
        Collect();
        kept.IsAlive.ShouldBeTrue();
        Call(subject: subject, name: "Close");
        Collect();
        kept.IsAlive.ShouldBeFalse();
    }

    /// <summary>
    /// The last close disposes each kept wrapper itself, so its native resource is freed on the main thread and not
    /// later by the finalizer thread. An earlier close leaves the wrapper usable.
    /// </summary>
    [Fact]
    public void Close_LastHubSession_DisposesKeptWrappers()
    {
        Type subject = Subject();
        Call(subject: subject, name: "Open");
        Call(subject: subject, name: "Open");
        MethodInfo keep = subject.GetMethod(name: "Keep", bindingAttr: BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException(message: "Keep");
        using var wrapper = new MemoryStream();
        keep.MakeGenericMethod(typeArguments: typeof(MemoryStream)).Invoke(obj: null, parameters: [wrapper])
                .ShouldBeSameAs(expected: wrapper);
        Call(subject: subject, name: "Close");
        wrapper.CanRead.ShouldBeTrue();
        Call(subject: subject, name: "Close");
        wrapper.CanRead.ShouldBeFalse();
    }

    /// <summary>A wrapper kept outside a hub session is not disposed when a later session closes.</summary>
    [Fact]
    public void Close_WrapperKeptOutsideASession_IsNotDisposed()
    {
        Type subject = Subject();
        MethodInfo keep = subject.GetMethod(name: "Keep", bindingAttr: BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException(message: "Keep");
        using var wrapper = new MemoryStream();
        _ = keep.MakeGenericMethod(typeArguments: typeof(MemoryStream)).Invoke(obj: null, parameters: [wrapper]);
        Call(subject: subject, name: "Open");
        Call(subject: subject, name: "Close");
        wrapper.CanRead.ShouldBeTrue();
    }

    /// <summary>
    /// The last close runs a blocking collection and waits for the finalizers, so what the hub left to the garbage
    /// collector is released at that point and not while the engine shuts down.
    /// </summary>
    [Fact]
    public void Close_LastHubSession_CollectsAndWaitsForFinalizers()
    {
        Type subject = Subject();
        Call(subject: subject, name: "Open");
        Call(subject: subject, name: "Open");
        WeakReference dropped = Dropped();
        Call(subject: subject, name: "Close");
        Call(subject: subject, name: "Close");
        dropped.IsAlive.ShouldBeFalse();
        MethodDeclarationSyntax close = Parse(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/inspection/HubResources.cs")).DescendantNodes()
                .OfType<MethodDeclarationSyntax>().Single(predicate: method => method.Identifier.ValueText is "Close");
        IfStatementSyntax last = close.DescendantNodes().OfType<IfStatementSyntax>().Last();
        last.Condition.ToString().ShouldBe(expected: "_sessions == 0");
        last.Statement.DescendantNodes().OfType<InvocationExpressionSyntax>().Select(
                selector: call => call.Expression.ToString()).TakeLast(count: 3).ShouldBe(
                        expected: ["_held.Clear", "GC.Collect", "GC.WaitForPendingFinalizers"]);
        close.DescendantNodes().OfType<InvocationExpressionSyntax>().Count(
                predicate: call => call.Expression.ToString() is "GC.Collect").ShouldBe(expected: 1);
    }

    /// <summary>
    /// Every region texture the building preview creates goes through its texture record, which disposes it when
    /// it is replaced or when the preview detaches.
    /// </summary>
    [Fact]
    public void Building_RegionTextures_AreDisposedByTheirRecord()
    {
        string hub = Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/inspection");
        string[] created = [.. Directory.EnumerateFiles(path: Path.Combine(path1: hub, path2: "building"),
                searchPattern: "*.cs").SelectMany(selector: file => Parse(path: file)
                        .DescendantNodes().OfType<ObjectCreationExpressionSyntax>()).Where(
                                predicate: creation => creation.Type.ToString() is "AtlasTexture").Select(
                                        selector: creation => creation.Parent is ArgumentSyntax
                                        {
                                            Parent.Parent: InvocationExpressionSyntax show
                                        } ? show.Expression.ToString() : "untracked")];
        created.ShouldBe(expected: ["_state.Textures.Show", "_state.Textures.Show"]);
        Parse(path: Path.Combine(path1: hub, path2: "BuildingPreview.cs")).DescendantNodes()
                .OfType<InvocationExpressionSyntax>().Any(
                        predicate: call => call.Expression.ToString() is "_state.Textures.Retire").ShouldBeTrue();
    }

    /// <summary>
    /// The holder says whether a hub is open, up to the end of the last session. The fonts of the run screens ask for
    /// it, so a hub shows the packaged fonts only.
    /// </summary>
    [Fact]
    public void IsOpen_FollowsTheSessions()
    {
        Type subject = Subject();
        IsOpen(subject: subject).ShouldBeFalse();
        foreach ((string call, bool open) in new[] { ("Open", true), ("Open", true), ("Close", true),
            ("Close", false), ("Close", false) })
        {
            Call(subject: subject, name: call);
            IsOpen(subject: subject).ShouldBe(expected: open);
        }
    }

    /// <summary>
    /// The switch for the fonts of the computer is set at the two places of the game that load the packaged theme, and
    /// it asks first whether a hub is open. The theme file itself never allows them. Only the files with this text are
    /// parsed, because no other file can have the call.
    /// </summary>
    [Fact]
    public void Fonts_OfTheComputer_AreAllowedByTheRunScreensOnly()
    {
        const string Call = "StyleFonts.Allow";
        string[] named = [.. RuntimeSources.Files(project: "game", folder: "").Where(predicate: file =>
                File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: file)).Contains(value: Call,
                        comparisonType: StringComparison.Ordinal))];
        string[] files = [.. named.Where(predicate: file => Parse(
                path: Path.Combine(path1: ProofProtocol.Root, path2: file)).DescendantNodes()
                .OfType<InvocationExpressionSyntax>().Any(predicate: call => call.Expression.ToString() is Call))
                .Select(selector: file => Path.GetFileName(path: file)).Order(comparer: StringComparer.Ordinal)];
        files.ShouldBe(expected: ["FoundationInventoryArt.cs", "RunMenuPanel.cs"]);
        MethodDeclarationSyntax allow = Parse(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation/style/StyleFonts.cs")).DescendantNodes()
                .OfType<MethodDeclarationSyntax>().First();
        IfStatementSyntax closed = allow.Body.ShouldNotBeNull().Statements.OfType<IfStatementSyntax>().First();
        closed.Condition.ToString().ShouldBe(expected: "HubResources.IsOpen");
        closed.Statement.DescendantNodes().OfType<ReturnStatementSyntax>().Count().ShouldBe(expected: 1);
        string theme = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/assets/ui/InspectionTheme.tres"));
        theme.Split(separator: "allow_system_fallback = false").Length.ShouldBe(expected: 4);
        theme.Contains(value: "allow_system_fallback = true", comparisonType: StringComparison.Ordinal)
                .ShouldBeFalse();
    }

    /// <summary>Outside a hub session, such as gameplay, keeping a resource leaves its lifetime unchanged.</summary>
    [Fact]
    public void Keep_NoHubSession_RetainsNothing()
    {
        Type subject = Subject();
        Call(subject: subject, name: "Close");
        WeakReference kept = Kept(subject: subject);
        Collect();
        kept.IsAlive.ShouldBeFalse();
    }

    /// <summary>
    /// Every ResourceLoader.Load in the hub passes its result straight to HubResources.Keep, including the two Run 10
    /// atlases in WorldPreview.Attach and the item preview scene the ItemScenes owner also retains.
    /// </summary>
    [Fact]
    public void Load_EveryHubLoadSite_IsRetainedForTheSession()
    {
        InvocationExpressionSyntax[] loads = [.. RuntimeSources.Files(project: "game", folder: "inspection")
                .SelectMany(selector: file => Loads(source: Parse(path: Path.Combine(path1: ProofProtocol.Root,
                        path2: file))))];
        loads.Length.ShouldBe(expected: 26);
        loads.Where(predicate: call => !Retained(load: call)).Select(selector: Site).ShouldBeEmpty();
        loads.Where(predicate: call => Site(load: call) is "WorldPreview.Attach ResourceLoader.Load<Texture2D>").Select(
                selector: call => call.ArgumentList.Arguments.Single().Expression.ToString()).ShouldBe(
                        expected: ["\"res://assets/world/environment.png\"", "\"res://assets/effects/effects.png\""]);
    }

    /// <summary>
    /// The hub builds the real camp window of the game, so it also uses classes outside its own folder. Every load in
    /// each class that the hub can reach, directly or through other classes, is retained in the same way. A new load
    /// there, or a new class with a load that the hub begins to use, fails here until it is retained too.
    /// </summary>
    [Fact]
    public void Load_GameClassesThatTheHubUses_AreRetainedForTheSession()
    {
        var sources = RuntimeSources.Files(project: "game", folder: "").ToDictionary(keySelector: file => file,
                elementSelector: file => Parse(path: Path.Combine(path1: ProofProtocol.Root, path2: file)),
                comparer: StringComparer.Ordinal);
        ILookup<string, string> declared = sources.SelectMany(selector: source => source.Value.DescendantNodes()
                .OfType<BaseTypeDeclarationSyntax>().Where(predicate: type => type.Parent
                        is BaseNamespaceDeclarationSyntax).Select(selector: type => (type.Identifier.ValueText,
                                source.Key))).ToLookup(keySelector: type => type.ValueText,
                                        elementSelector: type => type.Key, comparer: StringComparer.Ordinal);
        string[] hub = [.. RuntimeSources.Files(project: "game", folder: "inspection")];
        HashSet<string> reached = hub.ToHashSet(comparer: StringComparer.Ordinal);
        var open = new Queue<string>(collection: hub);
        while (open.TryDequeue(result: out string? file))
        {
            foreach (string used in sources[file].DescendantTokens().Where(predicate: token => token.IsKind(
                    kind: SyntaxKind.IdentifierToken)).Select(selector: token => token.ValueText).Distinct(
                            comparer: StringComparer.Ordinal).SelectMany(selector: name => declared[name]))
            {
                if (reached.Add(item: used))
                {
                    open.Enqueue(item: used);
                }
            }
        }

        InvocationExpressionSyntax[] loads = [.. reached.Except(second: hub, comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal).SelectMany(selector: file => Loads(source: sources[file]))];
        loads.Select(selector: Site).ShouldBe(expected:
        [
            "CampaignArt.Load ResourceLoader.Load<Texture2D>",
            "FoundationInventoryArt.FoundationInventoryArt ResourceLoader.Load<Theme>",
            "FoundationInventoryArt.FoundationInventoryArt ResourceLoader.Load<Texture2D>",
            "FoundationInventoryArt.Region ResourceLoader.Load<Texture2D>",
            "InventoryPaneFigure.Build ResourceLoader.Load<PackedScene>",
            "RigLibrary.PropertyDeclaration ResourceLoader.Load<Texture2D>",
            "RigLibrary.Instantiate ResourceLoader.Load<PackedScene>",
            "FoundationAppearanceAssets.Part ResourceLoader.Load<Texture2D>",
            "FoundationGroundItemArt.FoundationGroundItemArt ResourceLoader.Load<Texture2D>",
            "FoundationStuckArrows.Create ResourceLoader.Load<Texture2D>",
        ]);
        loads.Where(predicate: call => !Retained(load: call)).Select(selector: Site).ShouldBeEmpty();
    }

    /// <summary>The hub opens its session before any selection can load and closes it on leaving the tree.</summary>
    [Fact]
    public void Session_InspectionRoot_OpensBeforeLoadsAndClosesOnExit()
    {
        MethodDeclarationSyntax[] methods = [.. Parse(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/inspection/InspectionRoot.cs")).DescendantNodes()
                .OfType<MethodDeclarationSyntax>()];
        string[] ready = Statements(methods: methods, name: "_Ready");
        ready.Take(count: 2).ShouldBe(expected: ["_gateway.RequireThread();", "HubResources.Open();"]);
        ready.Last().ShouldBe(expected: "Recheck();");
        Statements(methods: methods, name: "_ExitTree").Last().ShouldBe(expected: "HubResources.Close();");
        methods.SelectMany(selector: method => method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                .Count(predicate: call => call.Expression.ToString() is "HubResources.Open"
                        or "HubResources.Close").ShouldBe(expected: 2);
    }

    /// <summary>
    /// The game root ends its exit with the same blocking collection, so a texture the game left to the garbage
    /// collector is released before the engine shuts down, as at hub exit.
    /// </summary>
    [Fact]
    public void Exit_FoundationRoot_CollectsAndWaitsForFinalizers()
    {
        MethodDeclarationSyntax[] methods = [.. Parse(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation/FoundationRoot.cs")).DescendantNodes()
                .OfType<MethodDeclarationSyntax>()];
        Statements(methods: methods, name: "_ExitTree").TakeLast(count: 2).ShouldBe(
                expected: ["GC.Collect();", "GC.WaitForPendingFinalizers();"]);
    }

    /// <summary>Loads a fresh copy of the game assembly, so each test has its own static session state.</summary>
    private static Type Subject()
    {
        var assembly = Assembly.Load(rawAssembly: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/.godot/mono/temp/bin/Debug/KingdomZombies.dll")));
        return assembly.GetType(name: "KingdomZombies.Inspection.HubResources", throwOnError: true)
                ?? throw new InvalidOperationException();
    }

    private static bool IsOpen(Type subject)
    {
        PropertyInfo open = subject.GetProperty(name: "IsOpen", bindingAttr: BindingFlags.NonPublic
                | BindingFlags.Static) ?? throw new InvalidOperationException(message: "IsOpen");
        return open.GetValue(obj: null) is true;
    }

    private static void Call(Type subject, string name)
    {
        MethodInfo method = subject.GetMethod(name: name, bindingAttr: BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException(message: name);
        method.Invoke(obj: null, parameters: null);
    }

    [MethodImpl(methodImplOptions: MethodImplOptions.NoInlining)]
    private static WeakReference Kept(Type subject)
    {
        MethodInfo keep = subject.GetMethod(name: "Keep", bindingAttr: BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException(message: "Keep");
        var resource = new Version(major: 4, minor: 7);
        keep.MakeGenericMethod(typeArguments: typeof(Version)).Invoke(obj: null, parameters: [resource])
                .ShouldBeSameAs(expected: resource);
        return new WeakReference(target: resource);
    }

    [MethodImpl(methodImplOptions: MethodImplOptions.NoInlining)]
    private static WeakReference Dropped()
    {
        return new WeakReference(target: new Version(major: 4, minor: 7));
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Lists the calls that load a resource, in the order of the source.</summary>
    private static IEnumerable<InvocationExpressionSyntax> Loads(SyntaxNode source)
    {
        return source.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(predicate: call =>
                call.Expression.ToString().StartsWith(value: "ResourceLoader.Load",
                        comparisonType: StringComparison.Ordinal)
                        || call.Expression.ToString().StartsWith(value: "GD.Load",
                                comparisonType: StringComparison.Ordinal));
    }

    private static bool Retained(InvocationExpressionSyntax load)
    {
        return load.Parent is ArgumentSyntax { NameColon.Name.Identifier.ValueText: "resource" } argument
                && argument.Parent?.Parent is InvocationExpressionSyntax keep
                && keep.Expression.ToString() is "HubResources.Keep"
                && keep.ArgumentList.Arguments.Count == 1;
    }

    private static string Site(InvocationExpressionSyntax load)
    {
        MemberDeclarationSyntax member = load.Ancestors().OfType<MemberDeclarationSyntax>().First();
        string name = member switch
        {
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
            _ => member.Kind().ToString(),
        };
        return load.Ancestors().OfType<TypeDeclarationSyntax>().First().Identifier.ValueText + "." + name + " "
                + load.Expression;
    }

    private static string[] Statements(MethodDeclarationSyntax[] methods, string name)
    {
        return [.. methods.Single(predicate: method => StringComparer.Ordinal.Equals(x: method.Identifier.ValueText,
                y: name)).Body.ShouldNotBeNull().Statements.Select(selector: statement => statement.ToString())];
    }

    private static SyntaxNode Parse(string path)
    {
        return CSharpSyntaxTree.ParseText(text: File.ReadAllText(path: path).ReplaceLineEndings(replacementText: "\n"),
                cancellationToken: TestContext.Current.CancellationToken).GetRoot(
                        cancellationToken: TestContext.Current.CancellationToken);
    }
}
