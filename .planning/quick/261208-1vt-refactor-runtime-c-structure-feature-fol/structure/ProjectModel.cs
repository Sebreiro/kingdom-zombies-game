using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace QuickStructure;

/// <summary>One C# project as the tool sees it: evaluated settings, checkout-relative documents, references.</summary>
internal sealed class ProjectModel
{
    /// <summary>Gets the assembly name, also the compilation name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the checkout-relative project folder with `/` separators.</summary>
    public required string Folder { get; init; }

    /// <summary>Gets the root namespace; a folder below the project adds its PascalCase segments.</summary>
    public required string RootNamespace { get; init; }

    /// <summary>Gets whether the project is one of the measured runtime projects.</summary>
    public required bool Runtime { get; init; }

    /// <summary>Gets the preprocessor symbols.</summary>
    public required ImmutableArray<string> Defines { get; init; }

    /// <summary>Gets the language version.</summary>
    public required LanguageVersion LanguageVersion { get; init; }

    /// <summary>Gets the assembly names that see this project's internals.</summary>
    public required ImmutableArray<string> InternalsVisibleTo { get; init; }

    /// <summary>Gets the checkout-relative paths of the compiled documents.</summary>
    public required ImmutableArray<string> Documents { get; init; }

    /// <summary>Gets the names of referenced projects of the same workspace.</summary>
    public required ImmutableArray<string> ProjectReferences { get; init; }

    /// <summary>Gets metadata references beyond the shared framework.</summary>
    public required ImmutableArray<MetadataReference> References { get; init; }

    /// <summary>Returns a copy with another document list.</summary>
    public ProjectModel WithDocuments(ImmutableArray<string> documents)
    {
        return new ProjectModel
        {
            Name = Name,
            Folder = Folder,
            RootNamespace = RootNamespace,
            Runtime = Runtime,
            Defines = Defines,
            LanguageVersion = LanguageVersion,
            InternalsVisibleTo = InternalsVisibleTo,
            Documents = documents,
            ProjectReferences = ProjectReferences,
            References = References,
        };
    }
}
