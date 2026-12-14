using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace QuickStructure;

/// <summary>
/// Promotes a nested type to a top-level type of its own file. A pure function of the workspace: it reads texts and
/// compilations and returns a change set; only <see cref="PromoteCommand"/> touches the disk. Names are rewritten by
/// symbol identity, and the change set is proved before it is returned: no new compile error in any compilation
/// (PROMOTE_UNRESOLVED) and every rewritten or same-named reference binds as before (PROMOTE_REBOUND). Refusals use
/// the codes of the plan (PROMOTE_PRIVATE_ACCESS, PROMOTE_NAME_TAKEN, ...).
/// </summary>
internal sealed class Promote
{
    private const int MaxLineLength = 120;

    private static readonly string[] BclNamespaces =
    [
        "System", "System.Collections.Generic", "System.Collections.Immutable", "System.IO", "System.Linq",
        "System.Text", "System.Text.Json",
    ];

    private readonly RuntimeWorkspace _workspace;
    private readonly PromoteRequest _request;
    private readonly Func<string, bool> _fileExists;
    private readonly List<string> _notices = [];
    private INamedTypeSymbol _target = null!;
    private string _targetKey = "";
    private ProjectModel _project = null!;
    private CSharpCompilation _compilation = null!;
    private MemberDeclarationSyntax _declaration = null!;
    private string _sourcePath = "";
    private string _sourceText = "";
    private List<INamedTypeSymbol> _containers = [];
    private HashSet<string> _containerKeys = [];
    private string _oldNamespace = "";
    private string _newNamespace = "";
    private string _newFullName = "";
    private string _newPath = "";

    private Promote(RuntimeWorkspace workspace, PromoteRequest request, Func<string, bool> fileExists)
    {
        _workspace = workspace;
        _request = request;
        _fileExists = fileExists;
    }

    /// <summary>Computes the change set of a promotion, or its refusal.</summary>
    public static PromoteOutcome Run(RuntimeWorkspace workspace, PromoteRequest request, Func<string, bool> fileExists)
    {
        try
        {
            return new Promote(workspace: workspace, request: request, fileExists: fileExists).Execute();
        }
        catch (PromoteFailure failure)
        {
            return PromoteOutcome.Failed(code: failure.Code, detail: failure.Detail);
        }
    }

    private string NewName => _request.Name;

    private string OldName => _target.Name;

    private PromoteOutcome Execute()
    {
        Resolve();
        Refuse();
        List<ReferenceSite> sites = FindReferences();
        (int removeStart, int removeEnd, bool deleteSource) = PlanRemoval();
        int movedStart = ContentLineStart(node: _declaration);
        bool InTarget(ReferenceSite site)
        {
            return site.Path == _sourcePath && site.Start >= movedStart && site.End <= _declaration.Span.End;
        }

        bool Dropped(ReferenceSite site)
        {
            return site.Path == _sourcePath && !InTarget(site)
                    && (deleteSource || (site.Start >= removeStart && site.End <= removeEnd));
        }

        List<ReferenceSite> moved = [.. sites.Where(InTarget)];
        List<ReferenceSite> dropped = [.. sites.Where(Dropped)];
        List<ReferenceSite> outside = [.. sites.Where(site => !InTarget(site) && !Dropped(site))];
        (string newText, int inserted) = NewFile(moved: moved, movedStart: movedStart);

        Dictionary<string, List<TextChange>> changes = new(StringComparer.Ordinal);
        Dictionary<string, (int References, int Qualified, int Added)> counts = new(StringComparer.Ordinal);
        foreach (IGrouping<string, ReferenceSite> group in outside.GroupBy(site => site.Path))
        {
            List<TextChange> list = [.. group.Where(site => site.Effective)
                    .Select(site => new TextChange(TextSpan.FromBounds(site.Start, site.End), site.NewText))];
            int added = 0;
            if (NeedsUsing(path: group.Key, sites: group))
            {
                list.Add(SourceEdits.UsingInsertion(unit: Unit(path: group.Key), name: _newNamespace));
                added = 1;
            }

            changes[group.Key] = list;
            counts[group.Key] = (group.Count(site => site.Effective),
                    group.Count(site => site.Effective && site.Qualified), added);
        }

        if (!deleteSource)
        {
            if (!changes.TryGetValue(_sourcePath, out List<TextChange>? list))
            {
                list = [];
                changes[_sourcePath] = list;
                counts[_sourcePath] = (0, 0, 0);
            }

            list.Add(new TextChange(TextSpan.FromBounds(removeStart, removeEnd), ""));
        }

        ImmutableDictionary<string, string>.Builder textsA = _workspace.Texts.ToBuilder();
        foreach ((string path, List<TextChange> list) in changes)
        {
            string applied = SourceEdits.Apply(text: _workspace.Texts[path], changes: list);
            string? sorted = SourceEdits.SortUsings(text: applied, options: Options(path: path));
            if (sorted is null)
            {
                _notices.Add("PROMOTE_USING_ORDER " + path);
            }

            textsA[path] = sorted ?? applied;
        }

        if (deleteSource)
        {
            textsA.Remove(_sourcePath);
        }

        textsA[_newPath] = newText;
        List<ProjectModel> owners = [.. _workspace.ProjectsOf(path: _sourcePath)];
        if (owners.Count > 1)
        {
            _notices.Add("PROMOTE_LINKED " + _newPath + " " + string.Join(",", owners.Select(owner => owner.Name)));
        }

        ImmutableArray<ProjectModel> projectsA = [.. _workspace.Projects.Select(project =>
        {
            if (!project.Documents.Contains(_sourcePath))
            {
                return project;
            }

            IEnumerable<string> documents = deleteSource
                    ? project.Documents.Where(path => path != _sourcePath)
                    : project.Documents;
            return project.WithDocuments(documents: [.. documents, _newPath]);
        })];
        RuntimeWorkspace stateA = _workspace.With(projects: projectsA, texts: textsA.ToImmutable());

        ImmutableDictionary<string, string>.Builder textsB = stateA.Texts.ToBuilder();
        Dictionary<string, int> removed = new(StringComparer.Ordinal);
        foreach (string path in changes.Keys.Where(path => !deleteSource || path != _sourcePath).Append(_newPath))
        {
            (string text, int count) = WithoutNewUnusedUsings(state: stateA, path: path, created: path == _newPath);
            textsB[path] = text;
            removed[path] = count;
        }

        RuntimeWorkspace stateB = stateA.With(projects: stateA.Projects, texts: textsB.ToImmutable());
        ProveErrors(after: stateB);
        ProveBindings(after: stateB, changed: [.. changes.Keys, _newPath, _sourcePath], dropped: dropped);

        List<PromoteEdit> edits = [];
        foreach (string path in changes.Keys.Where(path => !deleteSource || path != _sourcePath)
                .Order(StringComparer.Ordinal))
        {
            if (textsB[path] == _workspace.Texts[path])
            {
                continue;
            }

            (int references, int qualified, int added) = counts[path];
            edits.Add(new PromoteEdit
            {
                Path = path, Text = textsB[path], References = references, Qualified = qualified, UsingsAdded = added,
                UsingsRemoved = removed[path],
            });
        }

        PromoteEdit created = new()
        {
            Path = _newPath, Text = textsB[_newPath], References = moved.Count(site => site.Effective),
            Qualified = inserted, UsingsAdded = 0, UsingsRemoved = removed[_newPath],
        };
        foreach (PromoteEdit edit in edits.Append(created))
        {
            string[] lines = edit.Text.Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                if (lines[index].Length > MaxLineLength)
                {
                    _notices.Add("LONG_LINE " + edit.Path + ":" + (index + 1) + " " + lines[index].Length);
                }
            }
        }

        return new PromoteOutcome
        {
            OldDisplay = SymbolNames.Display(type: _target),
            OldChain = SymbolNames.Chain(type: _target),
            NewFullName = _newFullName,
            Created = created,
            Edits = [.. edits],
            Deleted = deleteSource ? [_sourcePath] : [],
            Notices = [.. _notices],
        };
    }

    private void Resolve()
    {
        string wanted = _request.Type.Replace('+', '.');
        foreach (ProjectModel project in _workspace.Projects.Where(project => project.Runtime))
        {
            CSharpCompilation compilation = _workspace.Compilations[project.Name];
            INamedTypeSymbol? found = AllTypes(space: compilation.Assembly.GlobalNamespace)
                    .FirstOrDefault(type => SymbolNames.Display(type: type).Replace('+', '.') == wanted);
            if (found is null)
            {
                continue;
            }

            _target = found;
            _targetKey = SymbolNames.Key(symbol: found);
            _project = project;
            _compilation = compilation;
            _declaration = (MemberDeclarationSyntax)found.DeclaringSyntaxReferences[0].GetSyntax();
            _sourcePath = _declaration.SyntaxTree.FilePath;
            _sourceText = _workspace.Texts[_sourcePath];
            _containers = SymbolNames.Containers(type: found, includeSelf: false);
            _containerKeys = [.. _containers.Select(container => SymbolNames.Key(symbol: container))];
            _oldNamespace = SymbolNames.Namespace(type: found);
            return;
        }

        throw new PromoteFailure(code: "NOT_FOUND", detail: _request.Type);
    }

    private void Refuse()
    {
        string display = SymbolNames.Display(type: _target);
        if (_target.ContainingType is null)
        {
            throw new PromoteFailure(code: "NOT_NESTED", detail: display);
        }

        if (_target.DeclaringSyntaxReferences.Length > 1
                || _declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword)))
        {
            throw new PromoteFailure(code: "PARTIAL", detail: display);
        }

        if (_target.Arity > 0 || _containers.Any(container => container.Arity > 0))
        {
            throw new PromoteFailure(code: "GENERIC", detail: display);
        }

        if (_target.DeclaredAccessibility is Accessibility.Protected or Accessibility.ProtectedOrInternal
                or Accessibility.ProtectedAndInternal)
        {
            throw new PromoteFailure(code: "ACCESS",
                    detail: display + " " + SymbolNames.Keyword(accessibility: _target.DeclaredAccessibility));
        }

        List<BaseNamespaceDeclarationSyntax> spaces = [.. _declaration.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()];
        if (spaces.Count != 1 || spaces[0] is not FileScopedNamespaceDeclarationSyntax)
        {
            throw new PromoteFailure(code: "BLOCK_NAMESPACE", detail: _sourcePath);
        }

        if (!SyntaxFacts.IsValidIdentifier(NewName) || SyntaxFacts.GetKeywordKind(NewName) != SyntaxKind.None
                || SyntaxFacts.GetContextualKeywordKind(NewName) != SyntaxKind.None || !char.IsUpper(NewName[0]))
        {
            throw new PromoteFailure(code: "NAME", detail: NewName);
        }

        RefuseNames();
        RefuseLocation();
        RefuseDirectives();
        RefusePrivateAccess();
    }

    private void RefuseNames()
    {
        List<CSharpCompilation> runtime = [.. _workspace.Projects.Where(project => project.Runtime)
                .Select(project => _workspace.Compilations[project.Name])];
        HashSet<string> runtimeAssemblies = [.. runtime.Select(compilation => compilation.AssemblyName ?? "")];
        foreach (INamedTypeSymbol type in runtime.SelectMany(compilation => AllTypes(space: compilation.Assembly.GlobalNamespace))
                .Where(type => type.Name == NewName))
        {
            if (type.ContainingType is null)
            {
                throw new PromoteFailure(code: "NAME_TAKEN", detail: SymbolNames.Display(type: type));
            }

            if (SymbolNames.Key(symbol: type) != _targetKey)
            {
                _notices.Add("PROMOTE_NAME_SHARED " + SymbolNames.Display(type: type));
            }
        }

        foreach (CSharpCompilation compilation in _workspace.Compilations.Values)
        {
            INamespaceSymbol? godot = compilation.GlobalNamespace.GetNamespaceMembers()
                    .FirstOrDefault(space => space.Name == "Godot");
            INamedTypeSymbol? clash = godot is null
                    ? null
                    : NamespaceTypes(space: godot).FirstOrDefault(type => type.Name == NewName
                            && !runtimeAssemblies.Contains(type.ContainingAssembly?.Name ?? ""));
            if (clash is not null)
            {
                throw new PromoteFailure(code: "GODOT_NAME", detail: clash.ToDisplayString());
            }
        }

        foreach (string name in BclNamespaces)
        {
            INamespaceSymbol? space = FindNamespace(root: _compilation.GlobalNamespace, name: name);
            if (space is not null && space.GetTypeMembers(NewName).Any(type => type.DeclaredAccessibility == Accessibility.Public))
            {
                throw new PromoteFailure(code: "BCL_NAME", detail: name + "." + NewName);
            }
        }

        HashSet<string> segments = new(StringComparer.Ordinal);
        foreach (ProjectModel project in _workspace.Projects.Where(project => project.Runtime))
        {
            segments.UnionWith(project.RootNamespace.Split('.'));
            segments.UnionWith(AllNamespaces(space: _workspace.Compilations[project.Name].Assembly.GlobalNamespace)
                    .Select(space => space.Name));
        }

        if (segments.Contains(NewName))
        {
            throw new PromoteFailure(code: "NAMESPACE_NAME", detail: NewName);
        }
    }

    private void RefuseLocation()
    {
        string folder = _request.Folder is null
                ? Path.GetDirectoryName(_sourcePath)?.Replace('\\', '/') ?? ""
                : _request.Folder.Replace('\\', '/').TrimEnd('/');
        if (folder != _project.Folder && !folder.StartsWith(_project.Folder + "/", StringComparison.Ordinal))
        {
            throw new PromoteFailure(code: "FOLDER", detail: folder + " is outside " + _project.Folder);
        }

        string[] below = folder.Length == _project.Folder.Length
                ? []
                : folder[(_project.Folder.Length + 1)..].Split('/');
        string? bad = below.FirstOrDefault(segment => !Regex.IsMatch(segment, "^[a-z]+$"));
        if (bad is not null)
        {
            throw new PromoteFailure(code: "FOLDER", detail: folder + " segment " + bad);
        }

        _newNamespace = _project.RootNamespace + string.Concat(below.Select(segment =>
                "." + char.ToUpperInvariant(segment[0]) + segment[1..]));
        _newFullName = _newNamespace + "." + NewName;
        _newPath = folder + "/" + NewName + ".cs";
        if (_workspace.Texts.ContainsKey(_newPath) || _fileExists(_newPath))
        {
            throw new PromoteFailure(code: "FILE_EXISTS", detail: _newPath);
        }
    }

    private void RefuseDirectives()
    {
        bool Directive(SyntaxTrivia trivia)
        {
            return trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia);
        }

        CompilationUnitSyntax unit = Unit(path: _sourcePath);
        if (_declaration.GetLeadingTrivia().Any(Directive) || _declaration.GetTrailingTrivia().Any(Directive)
                || unit.Usings.Any(directive => directive.GetLeadingTrivia().Any(Directive)))
        {
            throw new PromoteFailure(code: "DIRECTIVES", detail: _sourcePath);
        }
    }

    private void RefusePrivateAccess()
    {
        SemanticModel model = _compilation.GetSemanticModel(_declaration.SyntaxTree);
        foreach (SimpleNameSyntax name in _declaration.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            ISymbol? symbol = Bound(model: model, node: name);
            INamedTypeSymbol? owner = symbol is null ? null : OwnerOf(symbol: symbol);
            if (owner is not null && _containerKeys.Contains(SymbolNames.Key(symbol: owner))
                    && SymbolNames.Key(symbol: symbol!) != _targetKey
                    && symbol!.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected
                            or Accessibility.ProtectedAndInternal)
            {
                throw new PromoteFailure(code: "PRIVATE_ACCESS", detail: symbol.ToDisplayString());
            }
        }
    }

    private IEnumerable<(ProjectModel Project, string Path)> Documents()
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (ProjectModel project in _workspace.Projects.OrderBy(project => project.Runtime ? 0 : 1))
        {
            foreach (string path in project.Documents)
            {
                if (seen.Add(path) && !RuntimeWorkspace.IsGenerated(path: path, text: _workspace.Texts[path]))
                {
                    yield return (project, path);
                }
            }
        }
    }

    private List<ReferenceSite> FindReferences()
    {
        List<ReferenceSite> sites = [];
        foreach ((ProjectModel project, string path) in Documents())
        {
            string text = _workspace.Texts[path];
            if (!text.Contains(OldName, StringComparison.Ordinal))
            {
                continue;
            }

            SyntaxTree tree = _workspace.Tree(project: project, path: path);
            SemanticModel model = _workspace.Compilations[project.Name].GetSemanticModel(tree);
            foreach (SimpleNameSyntax node in tree.GetRoot().DescendantNodes(descendIntoTrivia: true)
                    .OfType<SimpleNameSyntax>().Where(node => node.Identifier.ValueText == OldName))
            {
                if (IsTarget(symbol: Bound(model: model, node: node)))
                {
                    sites.Add(Site(path: path, text: text, node: node, model: model));
                }
            }
        }

        return sites;
    }

    private ReferenceSite Site(string path, string text, SimpleNameSyntax node, SemanticModel model)
    {
        SyntaxNode replaced = node.Parent switch
        {
            QualifiedNameSyntax qualified when qualified.Right == node => qualified,
            AliasQualifiedNameSyntax alias when alias.Name == node => alias,
            MemberAccessExpressionSyntax access when access.Name == node => access,
            NameMemberCrefSyntax member when member.Parent is QualifiedCrefSyntax cref && cref.Member == member => cref,
            _ => node,
        };
        bool inDirective = node.Ancestors().Any(ancestor => ancestor is UsingDirectiveSyntax);
        string newText = inDirective ? _newFullName : NewName;
        string oldText = text[replaced.Span.Start..replaced.Span.End];
        InvocationExpressionSyntax? nameOf = node.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault(call =>
                call.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" }
                && call.ArgumentList.Arguments.Count == 1
                && model.GetSymbolInfo(call.Expression).Symbol is null);
        if (nameOf is not null && nameOf.ArgumentList.Arguments[0].Expression.Span.End == replaced.Span.End
                && OldName != NewName)
        {
            _notices.Add("PROMOTE_NAMEOF " + path + ":" + SourceEdits.LineOf(text: text, position: node.SpanStart));
        }

        return new ReferenceSite
        {
            Path = path,
            Start = replaced.Span.Start,
            End = replaced.Span.End,
            NewText = newText,
            InDirective = inDirective,
            Qualified = replaced != node,
            Effective = oldText != newText,
            Namespace = string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse()
                    .Select(space => space.Name.ToString())),
        };
    }

    private (int Start, int End, bool Delete) PlanRemoval()
    {
        SyntaxNode removed = _declaration;
        while (removed.Parent is TypeDeclarationSyntax parent && parent.Members.Count == 1
                && parent.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword)))
        {
            removed = parent;
        }

        CompilationUnitSyntax unit = Unit(path: _sourcePath);
        if (removed.Parent is BaseNamespaceDeclarationSyntax space && space.Members.Count == 1 && unit.Members.Count == 1)
        {
            return (0, _sourceText.Length, true);
        }

        if (removed.Parent is TypeDeclarationSyntax emptied && emptied.Members.Count == 1)
        {
            _notices.Add("PROMOTE_EMPTY_CONTAINER " + emptied.Identifier.ValueText);
        }

        SyntaxList<MemberDeclarationSyntax> siblings = removed.Parent switch
        {
            TypeDeclarationSyntax type => type.Members,
            BaseNamespaceDeclarationSyntax names => names.Members,
            _ => throw new PromoteFailure(code: "BLOCK_NAMESPACE", detail: _sourcePath),
        };
        int index = siblings.IndexOf((MemberDeclarationSyntax)removed);
        int start = removed.FullSpan.Start;
        int end = removed.FullSpan.End;
        if (index == 0 && removed.Parent is BaseNamespaceDeclarationSyntax)
        {
            start = ContentLineStart(node: removed);
        }

        if (index == 0 && index + 1 < siblings.Count)
        {
            end = ContentLineStart(node: siblings[index + 1]);
        }

        return (start, end, false);
    }

    private (string Text, int Inserted) NewFile(List<ReferenceSite> moved, int movedStart)
    {
        SemanticModel model = _compilation.GetSemanticModel(_declaration.SyntaxTree);
        List<TextChange> changes = [.. moved.Where(site => site.Effective)
                .Select(site => new TextChange(TextSpan.FromBounds(site.Start, site.End), site.NewText))];
        changes.AddRange(Renames().Select(token => new TextChange(token.Span, NewName)));
        TextChange? access = AccessChange();
        if (access is not null)
        {
            changes.Add(access.Value);
        }

        List<TextChange> qualifications = Qualifications(model: model, moved: moved);
        changes.AddRange(qualifications);
        string raw = _sourceText[movedStart.._declaration.Span.End];
        string changed = SourceEdits.Apply(text: raw, changes: changes.Select(change => new TextChange(
                new TextSpan(change.Span.Start - movedStart, change.Span.Length), change.NewText ?? "")));
        HashSet<int> keep = VerbatimLines(movedStart: movedStart);
        int amount = 4 * _containers.Count;
        string[] lines = changed.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            if (keep.Contains(index))
            {
                continue;
            }

            int spaces = 0;
            while (spaces < amount && spaces < lines[index].Length && lines[index][spaces] == ' ')
            {
                spaces++;
            }

            lines[index] = lines[index][spaces..];
        }

        CompilationUnitSyntax unit = Unit(path: _sourcePath);
        List<string> usings = [.. unit.Usings.Where(directive => !directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
                .Select(directive => directive.ToString())];
        string[] parts = _oldNamespace.Split('.');
        for (int count = parts.Length; count > 0; count--)
        {
            string prefix = string.Join(".", parts.Take(count));
            if (_newNamespace != prefix && !_newNamespace.StartsWith(prefix + ".", StringComparison.Ordinal)
                    && !usings.Contains("using " + prefix + ";"))
            {
                usings.Add("using " + prefix + ";");
            }
        }

        StringBuilder text = new();
        if (usings.Count > 0)
        {
            text.Append(string.Join("\n", usings)).Append("\n\n");
        }

        text.Append("namespace ").Append(_newNamespace).Append(";\n\n").Append(string.Join("\n", lines)).Append('\n');
        string result = text.ToString();
        return (SourceEdits.SortUsings(text: result, options: Options(path: _sourcePath)) ?? result, qualifications.Count);
    }

    private IEnumerable<SyntaxToken> Renames()
    {
        yield return _declaration switch
        {
            BaseTypeDeclarationSyntax type => type.Identifier,
            DelegateDeclarationSyntax method => method.Identifier,
            _ => throw new PromoteFailure(code: "KIND", detail: _declaration.Kind().ToString()),
        };
        if (_declaration is not TypeDeclarationSyntax declaration)
        {
            yield break;
        }

        foreach (MemberDeclarationSyntax member in declaration.Members)
        {
            if (member is ConstructorDeclarationSyntax constructor)
            {
                yield return constructor.Identifier;
            }
            else if (member is DestructorDeclarationSyntax destructor)
            {
                yield return destructor.Identifier;
            }
        }
    }

    private TextChange? AccessChange()
    {
        bool allPublic = _containers.All(container => container.DeclaredAccessibility == Accessibility.Public);
        SyntaxTokenList modifiers = _declaration.Modifiers;
        SyntaxToken publicToken = modifiers.FirstOrDefault(modifier => modifier.IsKind(SyntaxKind.PublicKeyword));
        SyntaxToken privateToken = modifiers.FirstOrDefault(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword));
        if (publicToken.IsKind(SyntaxKind.PublicKeyword))
        {
            if (allPublic)
            {
                _notices.Add("PROMOTE_PUBLIC " + _newFullName);
                return null;
            }

            return new TextChange(publicToken.Span, "internal");
        }

        if (privateToken.IsKind(SyntaxKind.PrivateKeyword))
        {
            return new TextChange(privateToken.Span, "internal");
        }

        if (modifiers.Any(modifier => modifier.IsKind(SyntaxKind.InternalKeyword)))
        {
            return null;
        }

        SyntaxToken keyword = modifiers.Count > 0
                ? modifiers[0]
                : _declaration switch
                {
                    TypeDeclarationSyntax type => type.Keyword,
                    EnumDeclarationSyntax enumeration => enumeration.EnumKeyword,
                    DelegateDeclarationSyntax method => method.DelegateKeyword,
                    _ => throw new PromoteFailure(code: "KIND", detail: _declaration.Kind().ToString()),
                };
        return new TextChange(new TextSpan(keyword.SpanStart, 0), "internal ");
    }

    private List<TextChange> Qualifications(SemanticModel model, List<ReferenceSite> moved)
    {
        HashSet<int> siteStarts = [.. moved.Select(site => site.Start)];
        List<TextChange> changes = [];
        foreach (SimpleNameSyntax node in _declaration.DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            if (IsQualifiedPosition(node: node) || siteStarts.Contains(node.SpanStart))
            {
                continue;
            }

            ISymbol? symbol = Bound(model: model, node: node);
            INamedTypeSymbol? owner = symbol is null ? null : OwnerOf(symbol: symbol);
            if (owner is null || !_containerKeys.Contains(SymbolNames.Key(symbol: owner))
                    || SymbolNames.Key(symbol: symbol!) == _targetKey)
            {
                continue;
            }

            changes.Add(new TextChange(new TextSpan(node.SpanStart, 0), SymbolNames.Chain(type: owner) + "."));
        }

        return changes;
    }

    private HashSet<int> VerbatimLines(int movedStart)
    {
        int firstLine = SourceEdits.LineOf(text: _sourceText, position: movedStart);
        HashSet<int> keep = [];
        void Keep(TextSpan span)
        {
            int start = SourceEdits.LineOf(text: _sourceText, position: span.Start);
            int end = SourceEdits.LineOf(text: _sourceText, position: span.End);
            for (int line = start + 1; line <= end; line++)
            {
                keep.Add(line - firstLine);
            }
        }

        foreach (SyntaxToken token in _declaration.DescendantTokens())
        {
            if (token.IsKind(SyntaxKind.StringLiteralToken) && token.Text.StartsWith('@'))
            {
                Keep(span: token.Span);
            }
        }

        foreach (InterpolatedStringExpressionSyntax interpolated in _declaration.DescendantNodes()
                .OfType<InterpolatedStringExpressionSyntax>())
        {
            string start = interpolated.StringStartToken.Text;
            if (start.Contains('@') && !start.Contains("\"\"\"", StringComparison.Ordinal))
            {
                Keep(span: interpolated.Span);
            }
        }

        return keep;
    }

    private bool NeedsUsing(string path, IEnumerable<ReferenceSite> sites)
    {
        bool outsideNamespace = sites.Any(site => !site.InDirective && site.Namespace != _newNamespace
                && !site.Namespace.StartsWith(_newNamespace + ".", StringComparison.Ordinal));
        if (!outsideNamespace)
        {
            return false;
        }

        return !Unit(path: path).DescendantNodes().OfType<UsingDirectiveSyntax>().Any(directive =>
                directive.Alias is null && !directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                && directive.NamespaceOrType.ToString() == _newNamespace);
    }

    private (string Text, int Removed) WithoutNewUnusedUsings(RuntimeWorkspace state, string path, bool created)
    {
        string text = state.Texts[path];
        List<UsingDirectiveSyntax> after = UnusedUsings(state: state, path: path);
        List<string> before = created || !_workspace.Texts.ContainsKey(path)
                ? []
                : [.. UnusedUsings(state: _workspace, path: path).Select(directive => directive.ToString())];
        List<UsingDirectiveSyntax> remove = [];
        foreach (UsingDirectiveSyntax directive in after)
        {
            if (!before.Remove(directive.ToString()))
            {
                remove.Add(directive);
            }
        }

        if (remove.Count == 0)
        {
            return (text, 0);
        }

        CompilationUnitSyntax unit = (CompilationUnitSyntax)remove[0].SyntaxTree.GetRoot();
        return (SourceEdits.Apply(text: text, changes: SourceEdits.UsingRemovals(unit: unit, remove: remove)), remove.Count);
    }

    private static List<UsingDirectiveSyntax> UnusedUsings(RuntimeWorkspace state, string path)
    {
        ProjectModel project = state.ProjectsOf(path: path).First();
        SyntaxTree tree = state.Tree(project: project, path: path);
        SemanticModel model = state.Compilations[project.Name].GetSemanticModel(tree);
        SyntaxNode root = tree.GetRoot();
        return [.. model.GetDiagnostics().Where(diagnostic => diagnostic.Id == "CS8019")
                .Select(diagnostic => root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<UsingDirectiveSyntax>())
                .OfType<UsingDirectiveSyntax>()
                .Distinct()];
    }

    private void ProveErrors(RuntimeWorkspace after)
    {
        List<string> warnings = [];
        foreach (ProjectModel project in after.Projects)
        {
            ImmutableArray<Diagnostic> afterDiagnostics = after.Compilations[project.Name].GetDiagnostics();
            ImmutableArray<Diagnostic> beforeDiagnostics = _workspace.Compilations[project.Name].GetDiagnostics();
            foreach (DiagnosticSeverity severity in new[] { DiagnosticSeverity.Error, DiagnosticSeverity.Warning })
            {
                List<string> before = [.. beforeDiagnostics.Where(diagnostic => diagnostic.Severity == severity)
                        .Select(Signature)];
                foreach (Diagnostic diagnostic in afterDiagnostics.Where(diagnostic => diagnostic.Severity == severity))
                {
                    if (before.Remove(Signature(diagnostic: diagnostic)))
                    {
                        continue;
                    }

                    string where = Where(diagnostic: diagnostic);
                    if (severity == DiagnosticSeverity.Error)
                    {
                        throw new PromoteFailure(code: "UNRESOLVED",
                                detail: where + " " + diagnostic.Id + " " + diagnostic.GetMessage());
                    }

                    warnings.Add("PROMOTE_NEW_WARNING " + where + " " + diagnostic.Id + " " + diagnostic.GetMessage());
                }
            }
        }

        _notices.AddRange(warnings.Distinct().Take(20));
    }

    private void ProveBindings(RuntimeWorkspace after, List<string> changed, List<ReferenceSite> dropped)
    {
        INamedTypeSymbol? created = after.Compilations[_project.Name].GetTypeByMetadataName(_newFullName);
        if (created is null)
        {
            throw new PromoteFailure(code: "REBOUND", detail: _newFullName + " is not declared after the move");
        }

        string createdKey = SymbolNames.Key(symbol: created);
        HashSet<string> paths = new(changed, StringComparer.Ordinal);
        paths.UnionWith(after.Texts.Where(pair => pair.Value.Contains(NewName, StringComparison.Ordinal)).Select(pair => pair.Key));
        Dictionary<string, int> balance = new(StringComparer.Ordinal);
        foreach (string path in paths)
        {
            if (_workspace.Texts.ContainsKey(path))
            {
                Tally(state: _workspace, path: path, balance: balance, sign: 1, dropped: dropped);
            }

            if (after.Texts.ContainsKey(path))
            {
                Tally(state: after, path: path, balance: balance, sign: -1, dropped: [], createdKey: createdKey);
            }
        }

        List<string> differences = [.. balance.Where(pair => pair.Value != 0).Select(pair => pair.Key + " " + pair.Value)];
        if (differences.Count > 0)
        {
            throw new PromoteFailure(code: "REBOUND", detail: string.Join("; ", differences.Take(5)));
        }
    }

    private void Tally(RuntimeWorkspace state, string path, Dictionary<string, int> balance, int sign,
            List<ReferenceSite> dropped, string? createdKey = null)
    {
        ProjectModel? project = state.ProjectsOf(path: path).FirstOrDefault();
        if (project is null || RuntimeWorkspace.IsGenerated(path: path, text: state.Texts[path]))
        {
            return;
        }

        SyntaxTree tree = state.Tree(project: project, path: path);
        SemanticModel model = state.Compilations[project.Name].GetSemanticModel(tree);
        foreach (SimpleNameSyntax node in tree.GetRoot().DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            string name = node.Identifier.ValueText;
            if (name != OldName && name != NewName)
            {
                continue;
            }

            if (node.Ancestors().Any(ancestor => ancestor is UsingDirectiveSyntax { Alias: not null }))
            {
                continue;
            }

            if (dropped.Any(site => site.Path == path && node.SpanStart >= site.Start && node.Span.End <= site.End))
            {
                continue;
            }

            ISymbol? symbol = Bound(model: model, node: node);
            string key;
            if (createdKey is null && IsTarget(symbol: symbol))
            {
                key = "promoted type";
            }
            else if (createdKey is not null && symbol is not null
                    && (SymbolNames.Key(symbol: symbol) == createdKey
                            || (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
                                    && SymbolNames.Key(symbol: constructor.ContainingType) == createdKey)))
            {
                key = "promoted type";
            }
            else if (name == NewName)
            {
                key = symbol is null ? "unbound " + name : SymbolNames.Key(symbol: symbol);
            }
            else
            {
                continue;
            }

            balance[key] = balance.GetValueOrDefault(key) + sign;
        }
    }

    private bool IsTarget(ISymbol? symbol)
    {
        return symbol is not null && (SymbolNames.Key(symbol: symbol) == _targetKey
                || (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.Destructor } method
                        && SymbolNames.Key(symbol: method.ContainingType) == _targetKey));
    }

    private static ISymbol? Bound(SemanticModel model, SyntaxNode node)
    {
        SymbolInfo info = model.GetSymbolInfo(node);
        if (info.Symbol is not null)
        {
            return info.Symbol;
        }

        return info.CandidateSymbols.Length > 0
                && info.CandidateSymbols.Select(candidate => SymbolNames.Key(symbol: candidate)).Distinct().Count() == 1
                ? info.CandidateSymbols[0]
                : null;
    }

    private static INamedTypeSymbol? OwnerOf(ISymbol symbol)
    {
        return symbol.Kind is SymbolKind.Method or SymbolKind.Field or SymbolKind.Property or SymbolKind.Event
                or SymbolKind.NamedType
                ? symbol.ContainingType
                : null;
    }

    private static bool IsQualifiedPosition(SimpleNameSyntax node)
    {
        return node.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Name == node,
            QualifiedNameSyntax qualified => qualified.Right == node,
            AliasQualifiedNameSyntax alias => alias.Name == node,
            MemberBindingExpressionSyntax => true,
            NameColonSyntax or NameEqualsSyntax => true,
            AssignmentExpressionSyntax assignment => assignment.Left == node
                    && assignment.Parent is InitializerExpressionSyntax,
            NameMemberCrefSyntax member => member.Parent is QualifiedCrefSyntax,
            XmlNameAttributeSyntax => true,
            _ => false,
        };
    }

    private static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol space)
    {
        foreach (INamedTypeSymbol type in space.GetTypeMembers())
        {
            foreach (INamedTypeSymbol nested in WithNested(type: type))
            {
                yield return nested;
            }
        }

        foreach (INamespaceSymbol child in space.GetNamespaceMembers())
        {
            foreach (INamedTypeSymbol type in AllTypes(space: child))
            {
                yield return type;
            }
        }
    }

    private static IEnumerable<INamedTypeSymbol> WithNested(INamedTypeSymbol type)
    {
        yield return type;
        foreach (INamedTypeSymbol nested in type.GetTypeMembers().SelectMany(WithNested))
        {
            yield return nested;
        }
    }

    private static IEnumerable<INamedTypeSymbol> NamespaceTypes(INamespaceSymbol space)
    {
        return space.GetTypeMembers().Concat(space.GetNamespaceMembers().SelectMany(NamespaceTypes));
    }

    private static IEnumerable<INamespaceSymbol> AllNamespaces(INamespaceSymbol space)
    {
        foreach (INamespaceSymbol child in space.GetNamespaceMembers())
        {
            yield return child;
            foreach (INamespaceSymbol nested in AllNamespaces(space: child))
            {
                yield return nested;
            }
        }
    }

    private static INamespaceSymbol? FindNamespace(INamespaceSymbol root, string name)
    {
        INamespaceSymbol? current = root;
        foreach (string segment in name.Split('.'))
        {
            current = current?.GetNamespaceMembers().FirstOrDefault(space => space.Name == segment);
        }

        return current;
    }

    private static string Signature(Diagnostic diagnostic)
    {
        return diagnostic.Id + "|" + diagnostic.GetMessage();
    }

    private static string Where(Diagnostic diagnostic)
    {
        FileLinePositionSpan span = diagnostic.Location.GetLineSpan();
        return (span.Path.Length == 0 ? "<compilation>" : span.Path) + ":" + (span.StartLinePosition.Line + 1);
    }

    private int ContentLineStart(SyntaxNode node)
    {
        SyntaxToken first = node.GetFirstToken(includeZeroWidth: true);
        SyntaxTrivia content = first.LeadingTrivia.FirstOrDefault(trivia =>
                !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia));
        int position = content == default ? first.SpanStart : content.SpanStart;
        return SourceEdits.LineStart(text: _sourceText, position: position);
    }

    private CompilationUnitSyntax Unit(string path)
    {
        ProjectModel project = _workspace.ProjectsOf(path: path).First();
        return (CompilationUnitSyntax)_workspace.Tree(project: project, path: path).GetRoot();
    }

    private CSharpParseOptions Options(string path)
    {
        ProjectModel project = _workspace.ProjectsOf(path: path).FirstOrDefault() ?? _project;
        return (CSharpParseOptions)_workspace.Tree(project: project, path: project.Documents.Contains(path)
                ? path
                : _sourcePath).Options;
    }
}
