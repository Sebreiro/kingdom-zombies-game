using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace KingdomZombies.Phase1.Tests;
/// <summary>Resolves engine symbols while restricting adapters to exact types and guarded members.</summary>
/// <remarks>A permission key is <c>FullTypeName|Name(ParameterTypes)</c>, independent of the declaring file.</remarks>
internal static class EngineAccessPolicy
{
    /// <summary>Exposes the detached exact production member keys for independent permission controls.</summary>
    internal static IReadOnlyList<string> ProductionTuples => [.. _productionKeys.Order(
            comparer: StringComparer.Ordinal)];

    /// <summary>Exposes exact existing inspection member keys independently of the Foundation inventory.</summary>
    internal static IReadOnlyList<string> InspectionTuples => [.. _inspectionKeys.Order(
            comparer: StringComparer.Ordinal)];

    /// <summary>Rejects direct engine operations outside declared guarded adapter methods.</summary>
    internal static IReadOnlyList<string> Check(string source, string path, ConsumerCompilation? consumer = null)
    {
        consumer ??= ConsumerCompilation.Read(root: ProofProtocol.Root, project: ProjectEvaluator.Expected[2]);
        CSharpCompilation compilation = consumer.Create(source: source, path: path);
        ConsumerCompilation.RequireValid(compilation: compilation);
        SyntaxTree tree = compilation.SyntaxTrees.Single(predicate: candidate => StringComparer.Ordinal.Equals(
                x: candidate.FilePath, y: path));
        return CheckTree(tree: tree, compilation: compilation);
    }

    /// <summary>Checks resolved operations using the complete actual declaration compilation.</summary>
    internal static IReadOnlyList<string> CheckTree(SyntaxTree tree, CSharpCompilation compilation)
    {
        string path = tree.FilePath;
        SemanticModel model = compilation.GetSemanticModel(syntaxTree: tree);
        var errors = new List<string>();
        IEnumerable<IOperation> operations = tree.GetRoot().DescendantNodes().Select(selector: node =>
                model.GetOperation(node: node)).OfType<IOperation>().DistinctBy(keySelector: operation =>
                        (operation.Kind, operation.Syntax.Span));
        foreach (IOperation operation in operations)
        {
            ISymbol? symbol = operation switch
            {
                IInvocationOperation invocation => invocation.TargetMethod,
                IObjectCreationOperation creation => creation.Constructor,
                IMethodReferenceOperation reference => reference.Method,
                IPropertyReferenceOperation property => property.Property,
                IFieldReferenceOperation field => field.Field,
                IEventReferenceOperation @event => @event.Event,
                _ => null
            };
            if (symbol?.ContainingAssembly?.Name is not ("GodotSharp" or "GodotSharpEditor"))
            {
                continue;
            }

            if (operation is IMethodReferenceOperation || !Allowed(node: operation.Syntax, model: model))
            {
                FileLinePositionSpan location = operation.Syntax.GetLocation().GetLineSpan();
                errors.Add(item: "ENGINE_ACCESS " + path + "(" + (location.StartLinePosition.Line + 1)
                        .ToString(provider: CultureInfo.InvariantCulture) + "," + (location.StartLinePosition
                                .Character + 1).ToString(provider: CultureInfo.InvariantCulture) + ") "
                        + symbol.ToDisplayString());
            }
        }

        return errors;
    }

    /// <summary>Checks all actual handwritten game sources, retaining their checkout-relative identities.</summary>
    internal static IReadOnlyList<string> Repository()
    {
        var errors = new List<string>();
        var consumer = ConsumerCompilation.Read(root: ProofProtocol.Root,
                project: ProjectEvaluator.Expected[2]);
        CSharpCompilation compilation = consumer.Create();
        ConsumerCompilation.RequireValid(compilation: compilation);
        foreach (SyntaxTree tree in compilation.SyntaxTrees.Where(predicate: tree => consumer.AuthoredPaths.Contains(
                value: tree.FilePath, comparer: StringComparer.Ordinal)))
        {
            errors.AddRange(collection: CheckTree(tree: tree, compilation: compilation));
        }

        return errors;
    }

    /// <summary>Returns every permission key that names no method or constructor declared in the compilation.</summary>
    internal static IReadOnlyList<string> UnresolvedEntries(CSharpCompilation compilation)
    {
        var declared = new HashSet<string>(comparer: StringComparer.Ordinal);
        var pending = new Stack<INamespaceOrTypeSymbol>();
        pending.Push(item: compilation.Assembly.GlobalNamespace);
        while (pending.Count > 0)
        {
            INamespaceOrTypeSymbol container = pending.Pop();
            foreach (INamespaceOrTypeSymbol member in container.GetMembers().OfType<INamespaceOrTypeSymbol>())
            {
                pending.Push(item: member);
            }

            if (container is not INamedTypeSymbol type)
            {
                continue;
            }

            foreach (IMethodSymbol method in type.GetMembers().OfType<IMethodSymbol>())
            {
                declared.UnionWith(other: method.DeclaringSyntaxReferences.Select(selector: reference =>
                        reference.GetSyntax()).OfType<BaseMethodDeclarationSyntax>().Select(selector: syntax =>
                                Key(method: syntax, host: method)));
            }
        }

        return [.. _guarded.Concat(second: _firstGuarded).Where(predicate: key => !declared.Contains(item: key))
                .Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Former Foundation production members; the guard precedes the call.</summary>
    private static readonly string[] _productionKeys =
    [
        "KingdomZombies.Foundation.FoundationRoot|FoundationRoot()",
        "KingdomZombies.Foundation.FoundationRoot|_Ready()",
        "KingdomZombies.Foundation.FoundationRoot|_Input(InputEvent)",
        "KingdomZombies.Foundation.FoundationRoot|_Process(double)",
        "KingdomZombies.Foundation.FoundationRoot|_ExitTree()",
        "KingdomZombies.Foundation.FoundationRoot|Start()",
        "KingdomZombies.Foundation.FoundationRoot|ReturnToMenu()",
        "KingdomZombies.Foundation.FoundationRoot|Quit()",
        "KingdomZombies.Foundation.FoundationRoot|LoseFocus()",
        "KingdomZombies.Foundation.FoundationRoot|Observe()",
        "KingdomZombies.Foundation.FoundationRoot|Capture()",
        "KingdomZombies.Foundation.FoundationRoot|Enter(bool)",
        "KingdomZombies.Foundation.FoundationRoot|Browse()",
        "KingdomZombies.Foundation.FoundationRoot|JoinAddress()",
        "KingdomZombies.Foundation.FoundationRoot|ShowWorld()",
        "KingdomZombies.Foundation.FoundationRoot|PollKeys()",
        "KingdomZombies.Foundation.FoundationRoot|ActivateFocused()",
        "KingdomZombies.Foundation.Session.FoundationView|Project(Node2D,FoundationActorState,MainThreadGateway)",
        "KingdomZombies.Foundation.Session.FoundationView|"
                + "ProjectRoster(Node2D,FoundationSnapshot,string,MainThreadGateway,double?,bool)",
        "KingdomZombies.Foundation.Hud.FoundationHud|"
                + "Project(Control,FoundationSnapshot,string,bool,bool,MainThreadGateway)",
        "KingdomZombies.Foundation.Network.EnetConnectionService|Host(int)",
        "KingdomZombies.Foundation.Network.EnetConnectionService|Join(string,int)",
        "KingdomZombies.Foundation.Network.EnetConnectionService|Poll(int)",
        "KingdomZombies.Foundation.Network.EnetConnectionService|Send(int,ReadOnlyMemory<byte>,bool)",
        "KingdomZombies.Foundation.Network.EnetConnectionService|Close()",
        "KingdomZombies.Foundation.Network.EnetConnectionService|Check(Error)",
        "KingdomZombies.Foundation.Automation.FoundationAutomation|"
                + "Deliver(Control,JsonElement,MainThreadGateway,FoundationCoordinator?)",
        "KingdomZombies.Foundation.Automation.FoundationNativeRegression|Browser(Control,MainThreadGateway)",
        "KingdomZombies.Foundation.Automation.FoundationNativeRegression|Projection(Control,MainThreadGateway)",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Start()",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Stop()",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Draw()",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|ObserveActor(JsonElement)",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|ObserveControl(string)",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|ObserveControls()",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Capture()",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Write(int,int)",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Attach()",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Detach()",
        "KingdomZombies.Foundation.Menu.MenuProfilePane|CommitName()",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Browse()",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Tick(long)",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Attempt(string)",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Recover(string)",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Activate(Button)",
        "KingdomZombies.Foundation.Menu.FoundationMenu|PopupOpen()",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Escape()",
        "KingdomZombies.Foundation.Menu.MenuProfilePane|Profiles()",
        "KingdomZombies.Foundation.Menu.MenuProfilePane|Feedback(string)",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Refresh()",
        "KingdomZombies.Foundation.Menu.FoundationMenu|Back()",
        "KingdomZombies.Foundation.Menu.MenuBrowserPane|Lock(bool)",
        "KingdomZombies.Foundation.Menu.MenuBrowserPane|Rows()",
        "KingdomZombies.Foundation.Menu.MenuBrowserPane|AddRow(SessionAdvertisement)",
        "KingdomZombies.Foundation.Menu.MenuBrowserPane|Detail(SessionAdvertisement)",
        "KingdomZombies.Foundation.Menu.MenuBrowserPane|RowLabel(Button,string,int,int,bool)",
        "KingdomZombies.Foundation.Menu.MenuBrowserPane|HideDetail()",
    ];

    /// <summary>Former proof adapter members; the guard precedes the call.</summary>
    private static readonly string[] _adapterKeys =
    [
        "KingdomZombies.Proofs.Phase1|Phase1()",
        "KingdomZombies.Proofs.Phase1|_Ready()",
        "KingdomZombies.Proofs.Phase1|_ExitTree()",
        "KingdomZombies.Proofs.Phase1|WriteEvidence(string)",
        "KingdomZombies.Proofs.LifecycleFixture|LifecycleFixture()",
        "KingdomZombies.Proofs.LifecycleFixture|_EnterTree()",
        "KingdomZombies.Proofs.LifecycleFixture|_Ready()",
        "KingdomZombies.Proofs.LifecycleFixture|_Process(double)",
        "KingdomZombies.Proofs.LifecycleFixture|_ExitTree()",
        "KingdomZombies.Proofs.LifecycleFixture|Use()",
        "KingdomZombies.Proofs.LifecycleFixture|ApplyMode(string)",
        "KingdomZombies.Proofs.LifecycleFixture|CheckedExports()",
        "KingdomZombies.Proofs.ProofResource|ProofResource()",
        "KingdomZombies.Proofs.ProofResource|Read()",
        "KingdomZombies.Proofs.ProofSequence|Reject(Node,string,int)",
        "KingdomZombies.Proofs.ProofSequence|Tick(Node,string)",
        "KingdomZombies.Proofs.ProofSequence|Load(Node)",
        "KingdomZombies.Proofs.ProofSequence|Finish(Node,string)",
        "KingdomZombies.Proofs.ProofSequence|Cleanup(Node)",
        "KingdomZombies.Proofs.ProofSequence|Publish(string,string,int)",
    ];

    /// <summary>Former inspection members; the guard is the first statement.</summary>
    private static readonly string[] _inspectionKeys =
    [
        "KingdomZombies.Inspection.InspectionRoot|InspectionRoot()",
        "KingdomZombies.Inspection.InspectionRoot|_Ready()",
        "KingdomZombies.Inspection.InspectionRoot|_Process(double)",
        "KingdomZombies.Inspection.InspectionRoot|_ExitTree()",
        "KingdomZombies.Inspection.InspectionRoot|Recheck()",
        "KingdomZombies.Inspection.InspectionRoot|Cancel()",
        "KingdomZombies.Inspection.InspectionRoot|Read(string)",
        "KingdomZombies.Inspection.InspectionRoot|ChangeCategory(long)",
        "KingdomZombies.Inspection.InspectionRoot|ChangeStatus(long)",
        "KingdomZombies.Inspection.InspectionRoot|Filter(string)",
        "KingdomZombies.Inspection.InspectionRoot|Select(long)",
        "KingdomZombies.Inspection.InspectionRoot|Details()",
        "KingdomZombies.Inspection.InspectionRoot|Copy()",
        "KingdomZombies.Inspection.InspectionRoot|Project()",
        "KingdomZombies.Inspection.InspectionRoot|Rows()",
        "KingdomZombies.Inspection.InspectionRoot|Selection()",
        "KingdomZombies.Inspection.InspectionRoot|_Input(InputEvent)",
        "KingdomZombies.Inspection.InspectionRoot|AcceptPreview(int,Node)",
        "KingdomZombies.Inspection.InspectionInput|Dismiss(InputEvent)",
        "KingdomZombies.Inspection.InspectionInput|ReconcileFocus()",
        "KingdomZombies.Inspection.InspectionShell|Attach()",
        "KingdomZombies.Inspection.InspectionShell|Layout()",
        "KingdomZombies.Inspection.InspectionShell|Tick(double)",
        "KingdomZombies.Inspection.InspectionShell|Install(Node)",
        "KingdomZombies.Inspection.InspectionShell|Retire()",
        "KingdomZombies.Inspection.InspectionShell|Detach()",
        "KingdomZombies.Inspection.InspectionShell|AddButton(Node,string,string,Action)",
        "KingdomZombies.Inspection.InspectionShell|Play()",
        "KingdomZombies.Inspection.InspectionShell|Speed(long)",
        "KingdomZombies.Inspection.InspectionShell|Step()",
        "KingdomZombies.Inspection.InspectionShell|Reset()",
        "KingdomZombies.Inspection.InspectionShell|ShowTransport()",
    ];

    /// <summary>Presenter members; the guard is the first statement.</summary>
    private static readonly string[] _presenterKeys =
    [
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|ObserveAppearance()",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Obstructed(Control,Rect2,Rect2?)",
        "KingdomZombies.Foundation.Automation.FoundationDrawObserver|Enclosure(Control)",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Dispose()",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|"
                + "Observe(Node2D,FoundationRunReadback?,FoundationCoordinator,long)",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Remember(Node2D)",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Build()",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Draw()",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|DrawChoices()",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|AddButton(Control,string,string,Action,Rect2)",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Text(Control,string,Rect2)",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Backplate()",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|Place(Control,Rect2)",
        "KingdomZombies.Foundation.Hud.FoundationSpectatorPanel|"
                + "Arrange(Panel,Label,Label,Button,Button,Label,VBoxContainer)",
        "KingdomZombies.Foundation.Hud.HudRunScene|Dispose()",
        "KingdomZombies.Foundation.Hud.HudRunScene|Hide()",
        "KingdomZombies.Foundation.Hud.HudRunScene|Build()",
        "KingdomZombies.Foundation.Hud.HudPaneVitals|BuildVitals(Control)",
        "KingdomZombies.Foundation.Hud.HudPaneActions|BuildActions(Control)",
        "KingdomZombies.Foundation.Hud.HudRunScene|BuildDamage()",
        "KingdomZombies.Foundation.Hud.HudPaneVitals|UpdateVitals(FoundationHudState,string?,float)",
        "KingdomZombies.Foundation.Hud.HudPaneActions|UpdateActions(FoundationHudState,string?,bool)",
        "KingdomZombies.Foundation.Hud.HudPaneVitals|AddMeter(Control,string,Rect2,Color)",
        "KingdomZombies.Foundation.Hud.HudPaneActions|AddTile(Control,string,int,int)",
        "KingdomZombies.Foundation.Hud.HudPaneActions|DrawTile(Tile?,HudStateItem?,decimal,bool)",
        "KingdomZombies.Foundation.Hud.HudPaneActions|UpdateAmmo(int?)",
        "KingdomZombies.Foundation.Hud.HudPaneActions|OpenButton()",
        "KingdomZombies.Foundation.Hud.HudPaneVitals|UpdateMeter(Meter?,string,decimal,decimal)",
        "KingdomZombies.Foundation.Hud.HudRunScene|Emphasize(Label?,bool)",
        "KingdomZombies.Foundation.Hud.HudRunScene|Text(Control,string,Rect2)",
        "KingdomZombies.Foundation.Hud.HudRunScene|SetText(Label?,string)",
        "KingdomZombies.Foundation.Hud.HudRunScene|Fill(Control,string,Rect2,Color)",
        "KingdomZombies.Foundation.Hud.HudRunScene|Place(Control,Rect2)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePopup|ShowNotice(string)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePopup|UpdateNotice()",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryArt|Dispose()",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryArt|FoundationInventoryArt(MainThreadGateway)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryArt|Atlas(string,string,string)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryArt|Read(string)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|"
                + "Add(Control,InventoryModelGrid,ImmutableArray<(int x, int y)>,Action<Button, InventoryModelItem,"
                + " InputEvent>)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|"
                + "AddHighlights(Control,ImmutableArray<(int x, int y)>)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|"
                + "DrawHighlights(Control,ImmutableArray<(int x, int y)>)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|Decorate(Button,InventoryModelItem,bool)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|ShowFocusDetails(Button,string)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|HideFocusDetails()",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|DrawCells(Control,int,int)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|AddCount(Button,int)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryGrid|AddCondition(Button,decimal,decimal)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryWorkspace|EnsureLayer()",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryWorkspace|Draw()",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryWorkspace|RestoreFocus(string?,Button)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStorage|DrawEquipment()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStorage|"
                + "DrawSlot(Control,string,InventoryModelItem?,string,string,long,InventoryModelRect,ScrollContainer?)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStorage|DrawQuick()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStorage|"
                + "AddBoard(VBoxContainer,InventoryModelGrid,bool,ImmutableArray<(int x, int y)>)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneBags|DrawBag(InventoryModelWindow)",
        "KingdomZombies.Foundation.Inventory.FoundationInventoryWorkspace|Input(InputEvent)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|"
                + "ItemInput(Button,InventoryModelItem,bool,long,InputEvent)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|PointerMove(Vector2)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|PlacementAt(Vector2)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|Hits(InventoryPaneTargetRegion,Vector2)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|PaintPreview(Vector2)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|DrawPreviewOutline()",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|PaintSlots(InventoryModelItem?)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePointer|PreviewRect()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|ItemMenu(Button,InventoryModelItem,bool)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|SplitMenu(InventoryModelItem)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|Half(int)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|ConfirmSplitField(int)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|UpdateSplit(string,int)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|ConfirmSplit(string,int)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneBags|OpenBag(Button,InventoryModelItem,bool)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneBags|Grip(InventoryModelWindow,InputEvent)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneBags|MoveBag(long,Vector2)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|RemovePopup()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|AmountField(int)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneMenu|AmountText()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneSend|Feedback(string)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|Bounds()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|"
                + "Surface(Control,string,InventoryModelRect,float)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|Put(Control,InventoryModelRect)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|"
                + "ScrollFlow(Control,string,InventoryModelRect)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|"
                + "ButtonAt(Control,string,string,InventoryModelRect,Action)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|"
                + "LabelAt(Control,string,InventoryModelRect,bool)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|TextLine(Control,string)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePopup|Option(VBoxContainer,string,Action)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePopup|Popup(string,Rect2)",
        "KingdomZombies.Foundation.Inventory.InventoryPanePopup|FocusFirst(VBoxContainer)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|Retire(Control?)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|From(Rect2)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|Flow(float,float,float,Control[])",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|Compact(Button)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneLayout|Caption(Control,string,int)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneTarget|UpdateTargetMarker(Node2D)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneNearby|DrawExternal()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneNearby|DrawNearbySelector(Control)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneNearby|"
                + "DrawNearbyChoices(Control,ImmutableArray<(string kind, string id)>)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneNearby|"
                + "DrawListPages(Control,int,int,bool,Action<int>)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStash|BrowseEntry(LineEdit,FoundationRunView)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStash|DrawPager(Control,FoundationRunView)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStash|"
                + "DrawNearbyGear(VBoxContainer,FoundationRunView,ImmutableArray<InventoryModelItem>)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneStash|"
                + "DrawGroundItem(VBoxContainer,InventoryModelItem,long)",
        "KingdomZombies.Foundation.Inventory.InventoryPaneTarget|InspectExternal()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneTarget|RemoveTargetMarker()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneTarget|MarkerPolygon()",
        "KingdomZombies.Foundation.Inventory.InventoryPaneExternal|NearbyFeedback(string)",
        "KingdomZombies.Foundation.World.FoundationActorArt|Dispose()",
        "KingdomZombies.Foundation.World.FoundationActorArt|"
                + "FoundationActorArt(Node2D,MainThreadGateway,FoundationAppearanceAssets,string,bool)",
        "KingdomZombies.Foundation.World.FoundationActorArt|"
                + "Apply(EquipmentProjectionSubject,long,Vector2,(double x, double y)?,string?)",
        "KingdomZombies.Foundation.World.ActorArtTool|Tool(string?,double,int)",
        "KingdomZombies.Foundation.World.FoundationAppearance|Dispose()",
        "KingdomZombies.Foundation.World.FoundationAppearance|FoundationAppearance(Node2D,MainThreadGateway)",
        "KingdomZombies.Foundation.World.FoundationAppearance|"
                + "ProjectActors(Dictionary<string, FoundationActorArt>,IEnumerable<EquipmentProjectionSubject>,"
                + "EquipmentProjectionFrame,string?,(double x, double y)?,int)",
        "KingdomZombies.Foundation.World.FoundationAppearance|"
                + "Project(FoundationRunReadback,string?,(double x, double y)?)",
        "KingdomZombies.Foundation.World.FoundationAppearance|ProjectArrows(EquipmentProjectionFrame)",
        "KingdomZombies.Foundation.World.FoundationAppearance|Point(EquipmentProjectionFrame,(double x, double y))",
        "KingdomZombies.Foundation.World.FoundationAppearanceAssets|Dispose()",
        "KingdomZombies.Foundation.World.FoundationAppearanceAssets|Read(string)",
        "KingdomZombies.Foundation.World.FoundationAppearanceAssets|"
                + "SpriteTexture(JsonElement,string,string,string,string)",
        "KingdomZombies.Foundation.World.FoundationAppearanceAssets|Part(string,string)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|Dispose()",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|"
                + "FoundationCampWorld(Node2D,MainThreadGateway,FoundationAppearanceAssets)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|Project(JsonElement,long)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|ProjectSite(CampCueSite,CampArtCatalog,Scene)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|ProjectClearing(CampCueSite,CampArtCatalog,Scene)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|"
                + "DrawTree(Node2D,CampArtCatalog,CampArtTree,bool,bool,double)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|ProjectPlant(JsonElement,CampArtCatalog,Scene)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|ProjectPortal(JsonElement,CampArtCatalog,Scene)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|ProjectAnimal(JsonElement,CampArtCatalog,Scene)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|ProjectCarcass(JsonElement,CampArtCatalog,Scene)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|"
                + "ProjectGuard(JsonElement,CampArtCatalog,Scene,ImmutableArray<CampCueSite>,"
                + "ImmutableArray<(long Id, decimal X)>,Dictionary<string, decimal>)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|"
                + "DrawNodes(Node2D,CampArtCatalog,ImmutableArray<string>)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|DrawCommon(Node2D,CampArtSprite)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|Group(string,string)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|Place(string,Vector2)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|Sprite(Node2D,AtlasTexture,Vector2,int)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampWorld|Prune()",
        "KingdomZombies.Foundation.Camp.CampCopyLoader|Load(MainThreadGateway)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Load(MainThreadGateway)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|ReadDocument(MainThreadGateway,string)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|"
                + "ReadSample(MainThreadGateway,CampAudioSample,CampAudioBank)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Observe(FoundationRunReadback?,Node)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Start(CampAudioPlay,Node)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Reset()",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Dispose()",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Reap()",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Stop(long)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|ObserveWork(FoundationRunReadback?,string?,Node)",
        "KingdomZombies.Foundation.Camp.Audio.CampAudioPlayer|Interface(ImmutableArray<string>,Node)",
        "KingdomZombies.Foundation.RootResources|Load(MainThreadGateway)",
        "KingdomZombies.Foundation.RootObservation|"
                + "Write(Control,MainThreadGateway,string,FoundationCoordinator?,long,int)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Dispose()",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|"
                + "Observe(FoundationRunReadback?,Node2D?,string?,CampArtCatalog?,double)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Hide()",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Reset()",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Layer()",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Controls(Control,CampCue)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Apply(Entry,CampCue)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Text(Control,string)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Fill(Control,string,string)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Place(Control,int,int,int)",
        "KingdomZombies.Foundation.Camp.Cues.FoundationCampCues|Remove(string)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Bounds(Control)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Surface(Control,string,InventoryModelRect,float,Theme?)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Put(Control,InventoryModelRect)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Flow(float,float,float,Control[])",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Width(Control)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Compact(Button)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Caption(Control,string,int)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Heading(Label)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|BoundedHeading(Control,string,float,float,float)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|ScrollFlow(Control,string,InventoryModelRect)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|ButtonAt(Control,string,string,InventoryModelRect,Action)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Hovered(Button)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|LabelAt(Control,string,InventoryModelRect,bool)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|TextAt(Control,string,InventoryModelRect,bool)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|TextLine(Control,string)",
        "KingdomZombies.Foundation.Camp.FoundationCampLayout|Retire(Control?)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationCampWindow|Input(InputEvent)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationCampWindow|StepEscape()",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationCampWindow|Editing()",
        "KingdomZombies.Foundation.Camp.Tabs.CampTabLayer|EnsureLayer()",
        "KingdomZombies.Foundation.Camp.Tabs.CampTabLayer|Draw()",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationCampWindow|DrawHeader(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampTabLayer|DrawContent(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampNotice|ShowNotice(string)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|LeaveQuantity(Control?)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|DrawFoodRows(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|QuantityCaption(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|QuantityField(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|ApplyFoodList(FoodControls,CampQuoteView)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|ApplyQuote(FoodControls,CampQuoteView)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|ApplyStepper(Button,CampQuoteStepper,int)",
        "KingdomZombies.Foundation.Camp.Tabs.CampFoodTab|TypeQuantity(string)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|DrawPeople(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|HeaderCaption(Control,string)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|DrawGroups(Control,ScrollContainer,VBoxContainer)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|DrawDetail(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|JobRowControls(Control,string)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|ApplyHeader(PeopleControls,CampRosterHeader)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|ApplyRoster(PeopleControls,CampRosterView)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|SurvivorRowControls(PeopleControls,string)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|RowLabel(Button,int,int,int)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|ApplyDetail(DetailControls,CampRosterView)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|ShowJobs(DetailControls,bool)",
        "KingdomZombies.Foundation.Camp.Tabs.CampPeopleTab|PlaceJob(JobControls,CampRosterJobLine,float)",
        "KingdomZombies.Foundation.Camp.Tabs.CampMainTab|DrawMain(Control)",
        "KingdomZombies.Foundation.Camp.Tabs.CampMainTab|ApplyMainStatus(MainControls,CampOrderView?)",
        "KingdomZombies.Foundation.Camp.Tabs.CampMainTab|ApplyMainOrders(MainControls,CampOrderView?)",
        "KingdomZombies.Foundation.Camp.Tabs.CampMainTab|MainBar(Control,string,InventoryModelRect)",
        "KingdomZombies.Foundation.Camp.Tabs.CampMainTab|FillBar(ColorRect,double,bool)",
        "KingdomZombies.Foundation.Camp.Tabs.CampMainTab|"
                + "Optional(MainControls,Label?,string,string?,InventoryModelRect)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|Open(Theme?)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|"
                + "Apply(CampOrderView?,ImmutableArray<(string Id, string Label)>,bool,bool)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|"
                + "Selector(Controls,ImmutableArray<(string Id, string Label)>,bool,string?)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|Line(Controls,string,string,int)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|Bar(Controls,string,double,bool)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|OrderButton(Controls,CampOrderBlock)",
        "KingdomZombies.Foundation.Camp.Tabs.FoundationSitePanel|Arrange(Controls,List<Control>)",
        "KingdomZombies.Foundation.Automation.FoundationAutomation|ClickWorld(Control,JsonElement,MainThreadGateway)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|AttachWorld(Node2D)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|DetachWorld()",
        "KingdomZombies.Foundation.World.FoundationWorldInput|GainFocus()",
        "KingdomZombies.Foundation.World.FoundationWorldInput|Refresh(bool)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|Move()",
        "KingdomZombies.Foundation.World.FoundationWorldInput|HandleKey(InputEventKey)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|Point(FoundationRunReadback?,EquipmentProjectionFrame?)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|HandleWorkspace(InputEventKey)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|Click(InputEvent)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|Aim(Vector2?)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|SetAimVisible(bool)",
        "KingdomZombies.Foundation.World.FoundationWorldInput|Stroke(Vector2,Vector2)",
        "KingdomZombies.Inspection.Audio.AudioPlayback|Admit(string,JsonElement)",
        "KingdomZombies.Inspection.Audio.AudioPlayback|ApplyVolume(AudioStreamPlayer,JsonElement)",
        "KingdomZombies.Inspection.Audio.AudioPlayback|Play()",
        "KingdomZombies.Inspection.Audio.AudioPlayback|ReconcileLimits()",
        "KingdomZombies.Inspection.Audio.AudioPlayback|Remove(long)",
        "KingdomZombies.Inspection.Audio.AudioPlayback|Start(string,string,JsonElement,bool,bool)",
        "KingdomZombies.Inspection.AudioPreview|Build()",
        "KingdomZombies.Inspection.AudioPreview|Button(string,Action)",
        "KingdomZombies.Inspection.AudioPreview|Close()",
        "KingdomZombies.Inspection.AudioPreview|CurrentMuted()",
        "KingdomZombies.Inspection.AudioPreview|Limits()",
        "KingdomZombies.Inspection.AudioPreview|Open(InspectionShell?,MainThreadGateway,Func<string, byte[]?>,string)",
        "KingdomZombies.Inspection.AudioPreview|Refresh()",
        "KingdomZombies.Inspection.AudioPreview|Tick(double)",
        "KingdomZombies.Inspection.AudioPreview|Volume(string,double)",
        "KingdomZombies.Inspection.BuildingPreview|AddAccess(Node2D,int,JsonElement)",
        "KingdomZombies.Inspection.BuildingPreview|AddDefenseGeometry(Node2D,JsonElement,bool)",
        "KingdomZombies.Inspection.BuildingPreview|AddDefenseGuards(Node2D,JsonElement)",
        "KingdomZombies.Inspection.BuildingPreview|AddDefenseSprite(Node,string,string,bool)",
        "KingdomZombies.Inspection.BuildingPreview|AddGuards(Node2D,JsonElement)",
        "KingdomZombies.Inspection.BuildingPreview|AddSeatMark(Node)",
        "KingdomZombies.Inspection.BuildingPreview|AddSelector(Node,string,IEnumerable<string>)",
        "KingdomZombies.Inspection.BuildingPreview|AddSprite(Node,string,string,Vector2)",
        "KingdomZombies.Inspection.BuildingPreview|AddSurface()",
        "KingdomZombies.Inspection.BuildingPreview|AimGuard(int,float,float,bool)",
        "KingdomZombies.Inspection.BuildingPreview|Animate()",
        "KingdomZombies.Inspection.BuildingPreview|AnimateDefense()",
        "KingdomZombies.Inspection.BuildingPreview|Attach()",
        "KingdomZombies.Inspection.BuildingPreview|AttachDefense()",
        "KingdomZombies.Inspection.BuildingPreview|Detach()",
        "KingdomZombies.Inspection.BuildingPreview|LightSelected(long)",
        "KingdomZombies.Inspection.BuildingPreview|Position(JsonElement)",
        "KingdomZombies.Inspection.BuildingPreview|Project()",
        "KingdomZombies.Inspection.BuildingPreview|ProjectDefense()",
        "KingdomZombies.Inspection.BuildingPreview|ProjectDefenseMetadata(int,bool,bool,bool)",
        "KingdomZombies.Inspection.BuildingPreview|ProjectGuardPose(Node2D,int,float,int)",
        "KingdomZombies.Inspection.BuildingPreview|ResetDefense()",
        "KingdomZombies.Inspection.BuildingPreview|Restore(int,int,double,bool)",
        "KingdomZombies.Inspection.BuildingPreview|RestoreDefense(int,int,double,bool)",
        "KingdomZombies.Inspection.BuildingPreview|SelectDefenseSample(int)",
        "KingdomZombies.Inspection.BuildingPreview|SelectSample(int)",
        "KingdomZombies.Inspection.BuildingPreview|SetDefenseTexture(Sprite2D,string,bool)",
        "KingdomZombies.Inspection.BuildingPreview|SetTexture(Sprite2D,string)",
        "KingdomZombies.Inspection.BuildingPreview|ShowDefenseStatus(int,JsonElement,JsonElement)",
        "KingdomZombies.Inspection.BuildingPreview|ShowStatus(int,JsonElement,JsonElement)",
        "KingdomZombies.Inspection.BuildingPreview|ZoomSelected(long)",
        "KingdomZombies.Inspection.CampLayouts|AddAction(Node,string,string,string,bool)",
        "KingdomZombies.Inspection.CampLayouts|AddIcon(Node,string)",
        "KingdomZombies.Inspection.CampLayouts|AddLabel(Node,string,string,string)",
        "KingdomZombies.Inspection.CampLayouts|Attach(JsonElement)",
        "KingdomZombies.Inspection.CampLayouts|Clear()",
        "KingdomZombies.Inspection.CampLayouts|Cycle(JsonElement,int,long)",
        "KingdomZombies.Inspection.CampLayouts|MapControls(JsonElement)",
        "KingdomZombies.Inspection.CampLayouts|MapMarkers(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.CampLayouts|MapPoint(Control,JsonElement,string)",
        "KingdomZombies.Inspection.CampLayouts|MapSelected(long,long)",
        "KingdomZombies.Inspection.CampLayouts|MapTerrain(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.CampLayouts|MapView(JsonElement)",
        "KingdomZombies.Inspection.CampLayouts|Modal(int,int)",
        "KingdomZombies.Inspection.CampLayouts|Notifications(JsonElement)",
        "KingdomZombies.Inspection.CampLayouts|People(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.CampLayouts|Project(byte[],long)",
        "KingdomZombies.Inspection.CampLayouts|Rally(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.CampLayouts|Sale(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.CampLayouts|Site(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.CampLayouts|Spectator(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.Character.CharacterGear|AddBody(Node2D,JsonElement,int,JsonElement)",
        "KingdomZombies.Inspection.Character.CharacterGear|AddBowArms(Node2D,JsonElement,int)",
        "KingdomZombies.Inspection.Character.CharacterGear|"
                + "AddFittedSprite(Node2D,JsonElement,JsonElement,string,int,Vector2,Vector2,float,JsonElement,"
                + "JsonElement,string)",
        "KingdomZombies.Inspection.Character.CharacterArchery|AddGuard(Node2D,int)",
        "KingdomZombies.Inspection.Character.CharacterSelectors|AddSelector(Node,string,string,IEnumerable<string>)",
        "KingdomZombies.Inspection.Character.CharacterGear|AddSpentArrow(Node2D,JsonElement,int)",
        "KingdomZombies.Inspection.Character.CharacterControlPanel|AnimationControls(Node)",
        "KingdomZombies.Inspection.CharacterPreview|Attach()",
        "KingdomZombies.Inspection.Character.CharacterArchery|BowPose(JsonElement)",
        "KingdomZombies.Inspection.Character.CharacterWork|CancelWork()",
        "KingdomZombies.Inspection.Character.CharacterStaging|CloseComposition()",
        "KingdomZombies.Inspection.Character.CharacterGear|Contact(Node2D,JsonElement,int)",
        "KingdomZombies.Inspection.CharacterPreview|Detach()",
        "KingdomZombies.Inspection.Character.CharacterStaging|"
                + "DrawComposition(JsonElement,JsonElement,JsonElement,int,JsonElement)",
        "KingdomZombies.Inspection.Character.CharacterGear|"
                + "FitGeometry(JsonElement,JsonElement,JsonElement,string,string,JsonElement,Vector2)",
        "KingdomZombies.Inspection.CharacterPreview|Frame()",
        "KingdomZombies.Inspection.Character.CharacterArchery|GuardArms(Node2D,Image,JsonElement,Vector2,int)",
        "KingdomZombies.Inspection.Character.CharacterArchery|GuardArrow(Node2D,Vector2,int,float)",
        "KingdomZombies.Inspection.Character.CharacterArchery|"
                + "GuardLayer(Node2D,string,Image,Vector2,int,float,Vector2)",
        "KingdomZombies.Inspection.Character.CharacterArchery|GuardLower(Node2D,JsonElement,int,int)",
        "KingdomZombies.Inspection.Character.CharacterControlPanel|ObligationChoice(string,string)",
        "KingdomZombies.Inspection.Character.CharacterStaging|"
                + "OpenAttached(InspectionShell?,MainThreadGateway,Func<string, byte[]?>,string)",
        "KingdomZombies.Inspection.CharacterPreview|"
                + "OpenComposition(Node2D,MainThreadGateway,Func<string, byte[]?>,string,bool)",
        "KingdomZombies.Inspection.Character.CharacterControlPanel|Play()",
        "KingdomZombies.Inspection.Character.CharacterArt|Point(JsonElement)",
        "KingdomZombies.Inspection.CharacterPreview|Project()",
        "KingdomZombies.Inspection.Character.CharacterWork|ProjectBurst(Node2D,int)",
        "KingdomZombies.Inspection.Character.CharacterGear|"
                + "ProjectGear(Node2D,JsonElement,JsonElement,JsonElement,int,string)",
        "KingdomZombies.Inspection.Character.CharacterWork|ProjectSpit(Node2D,JsonElement,int)",
        "KingdomZombies.Inspection.Character.CharacterWork|ProjectWork(Node2D,JsonElement,JsonElement,int)",
        "KingdomZombies.Inspection.Character.CharacterControlPanel|ReconcileHands()",
        "KingdomZombies.Inspection.Character.CharacterControlPanel|Reset()",
        "KingdomZombies.Inspection.Character.CharacterStaging|"
                + "RestoreComposition(string,string,int,JsonElement,string?,JsonElement,IReadOnlySet<string>?)",
        "KingdomZombies.Inspection.Character.CharacterArt|RetireArt()",
        "KingdomZombies.Inspection.Character.CharacterArt|SegmentOffset(bool)",
        "KingdomZombies.Inspection.Character.CharacterStaging|SelectObligation(string)",
        "KingdomZombies.Inspection.Character.CharacterSelectors|Selected(string)",
        "KingdomZombies.Inspection.Character.CharacterArt|Texture(JsonElement,JsonElement,string)",
        "KingdomZombies.Inspection.Character.CharacterStaging|"
                + "TryOpenAttached(InspectionShell?,MainThreadGateway,Func<string, byte[]?>,string,Node2D)",
        "KingdomZombies.Inspection.Character.CharacterArchery|UpdateAim(bool)",
        "KingdomZombies.Inspection.Character.CharacterWork|WorkPayload(Node2D,JsonElement,int)",
        "KingdomZombies.Inspection.Character.CharacterWork|WorkPose(JsonElement,JsonElement,JsonElement)",
        "KingdomZombies.Inspection.Character.CharacterWork|WorkSprite(Node2D,string,string,Vector2,int,float)",
        "KingdomZombies.Inspection.Character.CharacterWork|WorkTool(Node2D,JsonElement,int)",
        "KingdomZombies.Inspection.CorpsePreview|Close()",
        "KingdomZombies.Inspection.CorpsePreview|CommonSprite(Node2D,string,string,Vector2)",
        "KingdomZombies.Inspection.CorpsePreview|Outline(Node2D)",
        "KingdomZombies.Inspection.CorpsePreview|Pile(Node2D,JsonElement,bool)",
        "KingdomZombies.Inspection.CorpsePreview|Project()",
        "KingdomZombies.Inspection.CorpsePreview|Retire()",
        "KingdomZombies.Inspection.CorpsePreview|Sprite(Node2D,JsonElement,JsonElement,string,Vector2)",
        "KingdomZombies.Inspection.CorpsePreview|Wildlife(Node2D,string,JsonElement)",
        "KingdomZombies.Inspection.CrowdPreview|Attach()",
        "KingdomZombies.Inspection.CrowdPreview|Close()",
        "KingdomZombies.Inspection.CrowdPreview|Identity(string)",
        "KingdomZombies.Inspection.CrowdPreview|Publish()",
        "KingdomZombies.Inspection.CrowdPreview|RetireWildlife(Node2D)",
        "KingdomZombies.Inspection.CrowdPreview|SetNight(bool)",
        "KingdomZombies.Inspection.CrowdPreview|Texture(string)",
        "KingdomZombies.Inspection.CrowdPreview|Wildlife(string,string,double,int,bool)",
        "KingdomZombies.Inspection.CrowdPreview|WildlifeOutline(Node2D,Sprite2D)",
        "KingdomZombies.Inspection.Data.DataTextPane|Build()",
        "KingdomZombies.Inspection.DataTextPreview|Close()",
        "KingdomZombies.Inspection.Data.DataTextRestore|Geometry(JsonElement)",
        "KingdomZombies.Inspection.Data.DataTextRestore|Grid(Node,JsonElement,string)",
        "KingdomZombies.Inspection.DataTextPreview|"
                + "Open(InspectionShell?,MainThreadGateway,Func<string, byte[]?>,string,Node2D)",
        "KingdomZombies.Inspection.Data.DataTextPane|Project()",
        "KingdomZombies.Inspection.Data.DataTextPane|ProjectLibrary()",
        "KingdomZombies.Inspection.Data.DataTextRestore|"
                + "Restore(AppearanceState?,WorldPreview?,AudioPreview?,BuildingPreview?)",
        "KingdomZombies.Inspection.Data.DataTextRestore|RestoreBuilding(JsonElement,BuildingPreview?)",
        "KingdomZombies.Inspection.Data.DataTextRestore|"
                + "RestoreOwners(JsonElement,WorldPreview?,AudioPreview?,BuildingPreview?)",
        "KingdomZombies.Inspection.Data.DataTextPane|Selector(Node,string,string[],int,ItemSelectedEventHandler)",
        "KingdomZombies.Inspection.Viewer.ResourceControls|AddState(string)",
        "KingdomZombies.Inspection.Viewer.ResourceControls|Changed(long)",
        "KingdomZombies.Inspection.Viewer.ResourceControls|Commit()",
        "KingdomZombies.Inspection.Viewer.ResourceControls|Connect()",
        "KingdomZombies.Inspection.Viewer.ResourceControls|Disconnect()",
        "KingdomZombies.Inspection.Viewer.ResourceControls|Step()",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|Close()",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|ProjectTypography(Node)",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|ProjectUiSymbol(Node,string)",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|SelectUiGallery()",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|UiItems()",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|UiTabs()",
        "KingdomZombies.Inspection.Viewer.ResourceGallery|UiWidget(string)",
        "KingdomZombies.Inspection.Viewer.ResourceLibrary|BuildIdentityGallery()",
        "KingdomZombies.Inspection.Viewer.ResourceLibrary|BuildUi(Node2D,float,float)",
        "KingdomZombies.Inspection.Viewer.ResourceLibrary|SelectUi()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|BuildCorpse()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|BuildCrowd()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|FilterCrowd()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|FilterWorld()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|ProjectZones()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|Select()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|SelectCorpse()",
        "KingdomZombies.Inspection.Viewer.ResourceScenes|SelectCrowd()",
        "KingdomZombies.Inspection.ResourceView|Build()",
        "KingdomZombies.Inspection.ResourceView|Close()",
        "KingdomZombies.Inspection.ResourceView|Open(InspectionShell?,MainThreadGateway,Func<string, byte[]?>,string)",
        "KingdomZombies.Inspection.ResourceView|RequireActive()",
        "KingdomZombies.Inspection.ResourceView|SelectState()",
        "KingdomZombies.Inspection.ResourceView|Tick(double)",
        "KingdomZombies.Inspection.IdentityKit|AddLabel(Node,string,string)",
        "KingdomZombies.Inspection.IdentityKit|Clear()",
        "KingdomZombies.Inspection.IdentityKit|ProjectBinding(JsonElement,JsonElement)",
        "KingdomZombies.Inspection.IdentityKit|ProjectCondition(JsonElement)",
        "KingdomZombies.Inspection.IdentityKit|ProjectPlayer(JsonElement)",
        "KingdomZombies.Inspection.IdentityKit|RequireActive()",
        "KingdomZombies.Inspection.IdentityKit|Row(string,string,string)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|AddCells(Control,int,int)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|AddIcon(Node,JsonElement,bool)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|AddLabel(Node,string,string)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|AddPlaced(Control,JsonElement)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|Attach(JsonElement)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|Clear()",
        "KingdomZombies.Inspection.InventoryLayouts|Project(byte[],long)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|ProjectActions(JsonElement,Node)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|ProjectGrids(JsonElement,Node)",
        "KingdomZombies.Inspection.Inventory.InventoryLegacyScenes|ProjectHistoric(Node,JsonElement,string,bool)",
        "KingdomZombies.Inspection.Inventory.InventoryLegacyScenes|ProjectHistoricItem(Control,JsonElement,bool)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|ProjectInventory(JsonElement)",
        "KingdomZombies.Inspection.Inventory.InventoryLegacyScenes|ProjectLegacy(JsonElement)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|ProjectSlots(JsonElement,Node)",
        "KingdomZombies.Inspection.Inventory.InventoryLegacyScenes|ProjectStash(JsonElement,Node)",
        "KingdomZombies.Inspection.Inventory.InventoryScenes|ProjectTargetRegion(Control,JsonElement,string)",
        "KingdomZombies.Inspection.Inventory.InventoryLegacyScenes|ProjectTargets(JsonElement,Node)",
        "KingdomZombies.Inspection.SessionLayouts|Action(Node,string,string,bool)",
        "KingdomZombies.Inspection.SessionLayouts|ApplySelectors(HBoxContainer,long,long)",
        "KingdomZombies.Inspection.SessionLayouts|Attach(JsonElement)",
        "KingdomZombies.Inspection.SessionLayouts|Bindings(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Browser(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Clear()",
        "KingdomZombies.Inspection.SessionLayouts|Diagnostics(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Endpoint(int,int,int,bool)",
        "KingdomZombies.Inspection.SessionLayouts|Exit(JsonElement,VBoxContainer,bool)",
        "KingdomZombies.Inspection.SessionLayouts|FinishConfirmation(long,bool)",
        "KingdomZombies.Inspection.SessionLayouts|Join(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Label(Node,string,string)",
        "KingdomZombies.Inspection.SessionLayouts|Lobby(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Main(VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Manual(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|ProjectSettings(JsonElement)",
        "KingdomZombies.Inspection.SessionLayouts|RequestConfirmation(long)",
        "KingdomZombies.Inspection.SessionLayouts|RequireActive(long)",
        "KingdomZombies.Inspection.SessionLayouts|Saves(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Selector(Node,string,string[])",
        "KingdomZombies.Inspection.SessionLayouts|SettingsFields(JsonElement,VBoxContainer)",
        "KingdomZombies.Inspection.SessionLayouts|Setup(JsonElement,VBoxContainer,bool)",
        "KingdomZombies.Inspection.SessionLayouts|WireSelectors(HBoxContainer,JsonElement)",
        "KingdomZombies.Inspection.World.WorldMapScene|AddCollision(string,float,float,float,float,uint)",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|AddInspectorChoice(Node,string,IEnumerable<string>)",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|ApplyInspectorLight()",
        "KingdomZombies.Inspection.WorldPreview|Attach()",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|AttachInspector()",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|CloseInspector()",
        "KingdomZombies.Inspection.World.WorldInspectorLibrary|FilterLibraryWorld(string)",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|InspectorArt()",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|LightInspector(long)",
        "KingdomZombies.Inspection.World.WorldInspectorViews|PopulateInspectorStates()",
        "KingdomZombies.Inspection.WorldPreview|Project()",
        "KingdomZombies.Inspection.World.WorldPortalScene|ProjectAnimation(JsonElement,Sprite2D,double,string)",
        "KingdomZombies.Inspection.World.WorldMapScene|ProjectClearingMarkers(string)",
        "KingdomZombies.Inspection.World.WorldEffectScene|ProjectEffect(WorldEffectState,double)",
        "KingdomZombies.Inspection.World.WorldMapScene|ProjectGeometry(string,string)",
        "KingdomZombies.Inspection.World.WorldInspectorViews|ProjectInspector()",
        "KingdomZombies.Inspection.World.WorldInspectorViews|ProjectInspectorBuilding()",
        "KingdomZombies.Inspection.World.WorldInspectorViews|ProjectInspectorItem()",
        "KingdomZombies.Inspection.World.WorldPortalScene|ProjectInterior(string,float,bool,double)",
        "KingdomZombies.Inspection.World.WorldInspectorLibrary|ProjectLibrarySites(Node2D)",
        "KingdomZombies.Inspection.World.WorldPortalScene|ProjectLoops(JsonElement,double)",
        "KingdomZombies.Inspection.World.WorldMapScene|ProjectMap(JsonElement,double,int)",
        "KingdomZombies.Inspection.World.WorldMapScene|"
                + "ProjectMapState(Sprite2D,string,JsonElement,JsonElement,double,double)",
        "KingdomZombies.Inspection.World.WorldMapScene|ProjectMinimap(JsonElement)",
        "KingdomZombies.Inspection.World.WorldEffectScene|ProjectParticles(WorldEffectState,JsonElement,double)",
        "KingdomZombies.Inspection.World.WorldPortalScene|ProjectPortalClip(JsonElement,string,float,double)",
        "KingdomZombies.Inspection.World.WorldPortalScene|ProjectPortals(string,double)",
        "KingdomZombies.Inspection.World.WorldPortalScene|ProjectRuin(JsonElement,float)",
        "KingdomZombies.Inspection.World.WorldEffectScene|ProjectWarning(WorldEffectState,JsonElement)",
        "KingdomZombies.Inspection.World.WorldCanvas|ReadColor(JsonElement)",
        "KingdomZombies.Inspection.World.WorldCanvas|RequireActive(Node2D,bool)",
        "KingdomZombies.Inspection.World.WorldInspectorViews|ResetInspectorItem()",
        "KingdomZombies.Inspection.World.WorldInspectorViews|RestoreInspectorChoices()",
        "KingdomZombies.Inspection.World.WorldCanvas|Retire(Node2D)",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|RetireInspector()",
        "KingdomZombies.Inspection.World.WorldInspectorLibrary|SelectLibraryBuilding(string)",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|ShowInspector()",
        "KingdomZombies.Inspection.World.WorldCanvas|Sprite(string,bool,string)",
        "KingdomZombies.Inspection.World.WorldInspectorViews|StateInspector(long)",
        "KingdomZombies.Inspection.World.WorldCanvas|Texture(string,bool)",
        "KingdomZombies.Inspection.World.WorldInspectorViews|TransformInspector(float,float)",
        "KingdomZombies.Inspection.World.WorldInspectorChrome|TransformInspectorArt()",
    ];

    private static readonly HashSet<string> _guarded = new(collection: _productionKeys.Concat(second: _adapterKeys),
            comparer: StringComparer.Ordinal);

    private static readonly HashSet<string> _firstGuarded = new(collection: _inspectionKeys.Concat(
            second: _presenterKeys), comparer: StringComparer.Ordinal);

    private static bool Allowed(SyntaxNode node, SemanticModel model)
    {
        BaseMethodDeclarationSyntax? method = node.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault();
        string? key = method is not null && model.GetDeclaredSymbol(declaration: method) is IMethodSymbol host
                ? Key(method: method, host: host) : null;
        bool first = key is not null && _firstGuarded.Contains(item: key);
        bool listed = first || key is not null && _guarded.Contains(item: key);
        return listed && !node.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().Any()
                && !node.Ancestors().OfType<LocalFunctionStatementSyntax>().Any()
                && !(method?.Modifiers.Any(kind: SyntaxKind.AsyncKeyword) ?? false)
                && (method?.Body?.Statements.OfType<ExpressionStatementSyntax>().Any(predicate: statement =>
                        (!first || statement.SpanStart == method?.Body?.Statements.FirstOrDefault()?.SpanStart)
                                && statement.SpanStart < node.SpanStart
                                && statement.Expression is InvocationExpressionSyntax guard
                                && model.GetSymbolInfo(node: guard).Symbol is IMethodSymbol symbol
                                && StringComparer.Ordinal.Equals(x: symbol.Name, y: "RequireThread")
                                && StringComparer.Ordinal.Equals(x: symbol.ContainingType.ToDisplayString(),
                                        y: "KingdomZombies.Proofs.MainThreadGateway")
                                && CapturedGuard(guard: guard, method: method, model: model)) ?? false);
    }

    private static string Key(BaseMethodDeclarationSyntax method, IMethodSymbol host)
    {
        string name = method is MethodDeclarationSyntax ordinary ? ordinary.Identifier.ValueText
                : method is ConstructorDeclarationSyntax constructor ? constructor.Identifier.ValueText : "";
        return host.ContainingType.ToDisplayString() + "|" + name + "(" + string.Join(separator: ",",
                values: host.Parameters.Select(selector: parameter => parameter.Type.ToDisplayString(
                        format: SymbolDisplayFormat.MinimallyQualifiedFormat))) + ")";
    }

    private static bool CapturedGuard(InvocationExpressionSyntax guard, BaseMethodDeclarationSyntax? method,
            SemanticModel model)
    {
        if (guard.Expression is not MemberAccessExpressionSyntax access)
        {
            return false;
        }

        ISymbol? symbol = model.GetSymbolInfo(node: access.Expression).Symbol;
        if (symbol is IPropertySymbol { IsStatic: true, Name: "Gateway", SetMethod: null } property
                && StringComparer.Ordinal.Equals(x: property.ContainingType.ToDisplayString(),
                        y: "KingdomZombies.Proofs.ProofSequence"))
        {
            return true;
        }

        if (access.Expression is not IdentifierNameSyntax)
        {
            return false;
        }
        if (symbol is IFieldSymbol { IsReadOnly: true, IsStatic: false, Name: "_gateway" })
        {
            return true;
        }

        return symbol is IParameterSymbol { Name: "gateway" } && method is not null
                && !method.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(predicate: assignment =>
                        SymbolEqualityComparer.Default.Equals(x: model.GetSymbolInfo(node: assignment.Left).Symbol,
                                y: symbol));
    }

}
