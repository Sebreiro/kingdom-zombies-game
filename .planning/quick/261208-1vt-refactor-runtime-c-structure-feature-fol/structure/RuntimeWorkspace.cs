using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace QuickStructure;

/// <summary>
/// Projects, document texts and their compilations. Texts are keyed by checkout-relative path, so a linked file that
/// two projects compile has one text. Parsed trees are reused while their text is unchanged.
/// </summary>
internal sealed class RuntimeWorkspace
{
    private static ImmutableArray<MetadataReference>? _framework;

    private readonly Dictionary<(string Project, string Path), SyntaxTree> _trees;

    private RuntimeWorkspace(ImmutableArray<ProjectModel> projects, ImmutableDictionary<string, string> texts,
            Dictionary<(string Project, string Path), SyntaxTree> trees)
    {
        Projects = projects;
        Texts = texts;
        _trees = trees;
        Compilations = Compile();
    }

    /// <summary>Gets the projects in dependency order.</summary>
    public ImmutableArray<ProjectModel> Projects { get; }

    /// <summary>Gets the document texts by checkout-relative path.</summary>
    public ImmutableDictionary<string, string> Texts { get; }

    /// <summary>Gets the compilations by project name.</summary>
    public ImmutableDictionary<string, CSharpCompilation> Compilations { get; }

    /// <summary>Gets the managed assemblies of the running shared framework.</summary>
    public static ImmutableArray<MetadataReference> Framework
    {
        get
        {
            _framework ??= LoadFramework();
            return _framework.Value;
        }
    }

    /// <summary>Creates a workspace from in-memory projects and texts.</summary>
    public static RuntimeWorkspace Create(IEnumerable<ProjectModel> projects, IReadOnlyDictionary<string, string> texts)
    {
        return new RuntimeWorkspace(projects: Order(projects: projects.ToImmutableArray()),
                texts: texts.ToImmutableDictionary(StringComparer.Ordinal), trees: []);
    }

    /// <summary>Loads the evaluated projects of `structure.cjs` and reads their documents from the checkout.</summary>
    public static RuntimeWorkspace Load(string root, string projectsFile, string godotSharp)
    {
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(projectsFile));
        List<ProjectModel> projects = [];
        Dictionary<string, string> texts = new(StringComparer.Ordinal);
        List<JsonElement> items = [.. json.RootElement.GetProperty("projects").EnumerateArray()];
        HashSet<string> names = [.. items.Select(item => item.GetProperty("name").GetString() ?? "")];
        foreach (JsonElement item in items)
        {
            string name = item.GetProperty("name").GetString() ?? throw new InvalidDataException("project name");
            string folder = item.GetProperty("folder").GetString() ?? "";
            ImmutableArray<string> documents = [.. item.GetProperty("compile").EnumerateArray()
                    .Select(element => element.GetString() ?? "")
                    .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))];
            foreach (string path in documents)
            {
                if (!texts.ContainsKey(path))
                {
                    texts[path] = File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
                }
            }

            projects.Add(new ProjectModel
            {
                Name = name,
                Folder = folder,
                RootNamespace = item.GetProperty("rootNamespace").GetString() ?? name,
                Runtime = item.GetProperty("runtime").GetBoolean(),
                Defines = [.. item.GetProperty("defines").EnumerateArray().Select(element => element.GetString() ?? "")],
                LanguageVersion = ParseVersion(text: item.GetProperty("langVersion").GetString()),
                InternalsVisibleTo = [.. item.GetProperty("internalsVisibleTo").EnumerateArray()
                        .Select(element => element.GetString() ?? "")],
                Documents = documents,
                ProjectReferences = ReferencesOf(name: name, names: names),
                References = ExtraReferences(root: root, name: name, folder: folder, godotSharp: godotSharp),
            });
        }

        return Create(projects: projects, texts: texts);
    }

    /// <summary>Returns a workspace with replaced texts and documents; unchanged trees are reused.</summary>
    public RuntimeWorkspace With(ImmutableArray<ProjectModel> projects, ImmutableDictionary<string, string> texts)
    {
        Dictionary<(string Project, string Path), SyntaxTree> trees = [];
        foreach (KeyValuePair<(string Project, string Path), SyntaxTree> pair in _trees)
        {
            if (texts.TryGetValue(pair.Key.Path, out string? text) && Texts.TryGetValue(pair.Key.Path, out string? old)
                    && ReferenceEquals(text, old))
            {
                trees[pair.Key] = pair.Value;
            }
        }

        return new RuntimeWorkspace(projects: Order(projects: projects), texts: texts, trees: trees);
    }

    /// <summary>Is true for generated code: by file name or an auto-generated header comment.</summary>
    public static bool IsGenerated(string path, string text)
    {
        string name = Path.GetFileName(path);
        string[] suffixes = [".g.cs", ".g.i.cs", ".designer.cs", ".generated.cs"];
        if (suffixes.Any(suffix => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        string start = text.TrimStart('﻿', ' ', '\t', '\r', '\n');
        return start.StartsWith("//", StringComparison.Ordinal)
                && start.Split('\n')[0].Contains("<auto-generated", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Gets the project that declares the path, runtime projects first.</summary>
    public IEnumerable<ProjectModel> ProjectsOf(string path)
    {
        return Projects.Where(project => project.Documents.Contains(path));
    }

    /// <summary>Gets the syntax tree of a document in a project.</summary>
    public SyntaxTree Tree(ProjectModel project, string path)
    {
        return _trees[(project.Name, path)];
    }

    private static LanguageVersion ParseVersion(string? text)
    {
        return LanguageVersionFacts.TryParse(text ?? "", out LanguageVersion version) ? version : LanguageVersion.Default;
    }

    private static ImmutableArray<string> ReferencesOf(string name, HashSet<string> names)
    {
        string[] wanted = name switch
        {
            "KingdomZombies" => ["KingdomZombies.Core", "KingdomZombies.Multiplayer.Abstractions"],
            "KingdomZombies.Phase1.Tests" => ["KingdomZombies.Core"],
            _ => [],
        };
        return [.. wanted.Where(names.Contains)];
    }

    private static ImmutableArray<MetadataReference> ExtraReferences(string root, string name, string folder,
            string godotSharp)
    {
        if (name == "KingdomZombies")
        {
            return [MetadataReference.CreateFromFile(godotSharp)];
        }

        if (name != "KingdomZombies.Phase1.Tests")
        {
            return [];
        }

        string assets = Path.Combine(root, folder, "obj", "project.assets.json");
        if (!File.Exists(assets))
        {
            throw new StructureException(
                    "STRUCTURE_ASSETS_MISSING: run check.cjs --case basic.strict-build first (" + assets + ")");
        }

        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(assets));
        string[] packageFolders = [.. json.RootElement.GetProperty("packageFolders").EnumerateObject()
                .Select(property => property.Name)];
        JsonElement libraries = json.RootElement.GetProperty("libraries");
        JsonElement target = json.RootElement.GetProperty("targets").GetProperty("net10.0");
        List<MetadataReference> references = [];
        foreach (JsonProperty library in target.EnumerateObject())
        {
            if (library.Value.GetProperty("type").GetString() != "package"
                    || !library.Value.TryGetProperty("compile", out JsonElement compile))
            {
                continue;
            }

            string libraryPath = libraries.GetProperty(library.Name).GetProperty("path").GetString() ?? "";
            foreach (JsonProperty asset in compile.EnumerateObject())
            {
                if (asset.Name.EndsWith("_._", StringComparison.Ordinal))
                {
                    continue;
                }

                string? file = packageFolders.Select(folderPath => Path.Combine(folderPath, libraryPath, asset.Name))
                        .FirstOrDefault(File.Exists);
                if (file is null)
                {
                    throw new StructureException("STRUCTURE_ASSETS_MISSING: " + library.Name + " " + asset.Name);
                }

                references.Add(MetadataReference.CreateFromFile(file));
            }
        }

        return [.. references];
    }

    private static ImmutableArray<MetadataReference> LoadFramework()
    {
        string folder = Path.GetDirectoryName(typeof(object).Assembly.Location) ?? "";
        List<MetadataReference> references = [];
        foreach (string file in Directory.GetFiles(folder, "*.dll").Order(StringComparer.Ordinal))
        {
            using FileStream stream = File.OpenRead(file);
            using PEReader reader = new(stream);
            if (reader.HasMetadata)
            {
                references.Add(MetadataReference.CreateFromFile(file));
            }
        }

        return [.. references];
    }

    private static ImmutableArray<ProjectModel> Order(ImmutableArray<ProjectModel> projects)
    {
        List<ProjectModel> ordered = [];
        HashSet<string> done = [];
        while (ordered.Count < projects.Length)
        {
            ProjectModel? next = projects.FirstOrDefault(project => !done.Contains(project.Name)
                    && project.ProjectReferences.All(done.Contains));
            if (next is null)
            {
                throw new StructureException("STRUCTURE_PROJECT_CYCLE");
            }

            ordered.Add(next);
            done.Add(next.Name);
        }

        return [.. ordered];
    }

    private ImmutableDictionary<string, CSharpCompilation> Compile()
    {
        Dictionary<string, CSharpCompilation> compilations = [];
        foreach (ProjectModel project in Projects)
        {
            CSharpParseOptions options = new(languageVersion: project.LanguageVersion,
                    documentationMode: DocumentationMode.Diagnose, preprocessorSymbols: project.Defines);
            List<SyntaxTree> trees = [];
            foreach (string path in project.Documents)
            {
                if (!_trees.TryGetValue((project.Name, path), out SyntaxTree? tree))
                {
                    tree = CSharpSyntaxTree.ParseText(text: Texts[path], options: options, path: path,
                            encoding: Encoding.UTF8);
                    _trees[(project.Name, path)] = tree;
                }

                trees.Add(tree);
            }

            if (!project.InternalsVisibleTo.IsEmpty)
            {
                string attributes = string.Concat(project.InternalsVisibleTo.Select(name =>
                        "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"" + name + "\")]\n"));
                trees.Add(CSharpSyntaxTree.ParseText(text: attributes, options: options,
                        path: "<internals-visible-to>/" + project.Name + ".cs", encoding: Encoding.UTF8));
            }

            List<MetadataReference> references = [.. Framework, .. project.References];
            references.AddRange(project.ProjectReferences.Select(name => compilations[name].ToMetadataReference()));
            compilations[project.Name] = CSharpCompilation.Create(assemblyName: project.Name, syntaxTrees: trees,
                    references: references, options: new CSharpCompilationOptions(
                            outputKind: OutputKind.DynamicallyLinkedLibrary,
                            nullableContextOptions: NullableContextOptions.Enable,
                            allowUnsafe: true));
        }

        return compilations.ToImmutableDictionary(StringComparer.Ordinal);
    }
}
