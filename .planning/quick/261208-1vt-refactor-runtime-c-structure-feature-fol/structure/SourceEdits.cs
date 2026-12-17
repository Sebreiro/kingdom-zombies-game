using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace QuickStructure;

/// <summary>Text-level edits on LF source: change application, using order (SCR0010), using insertion and removal.</summary>
internal static class SourceEdits
{
    /// <summary>Applies non-overlapping changes to a text; untouched characters stay identical.</summary>
    public static string Apply(string text, IEnumerable<TextChange> changes)
    {
        List<TextChange> ordered = [.. changes.OrderBy(change => change.Span.Start).ThenBy(change => change.Span.End)];
        for (int index = 1; index < ordered.Count; index++)
        {
            if (ordered[index].Span.Start < ordered[index - 1].Span.End)
            {
                throw new PromoteFailure(code: "OVERLAP", detail: "overlapping edits at " + ordered[index].Span.Start);
            }
        }

        return ordered.Count == 0 ? text : SourceText.From(text).WithChanges(ordered).ToString();
    }

    /// <summary>The 1-based line of a position.</summary>
    public static int LineOf(string text, int position)
    {
        int line = 1;
        for (int index = 0; index < position && index < text.Length; index++)
        {
            if (text[index] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    /// <summary>The start of the line holding a position.</summary>
    public static int LineStart(string text, int position)
    {
        int index = Math.Min(position, text.Length);
        while (index > 0 && text[index - 1] != '\n')
        {
            index--;
        }

        return index;
    }

    /// <summary>SCR0010 order: global usings first; plain, static, alias; System first; then ordinal ignoring case.</summary>
    public static int Compare(UsingDirectiveSyntax left, UsingDirectiveSyntax right)
    {
        int byGroup = Group(directive: left) - Group(directive: right);
        if (byGroup != 0)
        {
            return byGroup;
        }

        return CompareNames(left: SortName(directive: left), right: SortName(directive: right));
    }

    /// <summary>The insertion change for `using {name};` in a compilation unit, in SCR0010 order.</summary>
    public static TextChange UsingInsertion(CompilationUnitSyntax unit, string name)
    {
        string text = unit.SyntaxTree.GetText().ToString();
        string line = "using " + name + ";\n";
        UsingDirectiveSyntax? before = unit.Usings.FirstOrDefault(directive => Group(directive: directive) > 3
                || (Group(directive: directive) == 3
                        && CompareNames(left: name, right: SortName(directive: directive)) < 0));
        if (before is not null)
        {
            return new TextChange(new TextSpan(LineStart(text: text, position: before.SpanStart), 0), line);
        }

        if (unit.Usings.Count > 0)
        {
            UsingDirectiveSyntax last = unit.Usings[^1];
            return new TextChange(new TextSpan(last.FullSpan.End, 0), line);
        }

        SyntaxToken first = unit.GetFirstToken(includeZeroWidth: true);
        SyntaxTrivia content = first.LeadingTrivia.FirstOrDefault(trivia =>
                !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia));
        int position = content == default ? first.SpanStart : content.SpanStart;
        return new TextChange(new TextSpan(LineStart(text: text, position: position), 0), line + "\n");
    }

    /// <summary>
    /// Restores SCR0010 order of the compilation-unit usings when they are contiguous one-per-line directives.
    /// Returns the text unchanged when it is already ordered; null when it is out of order and cannot be sorted.
    /// </summary>
    public static string? SortUsings(string text, CSharpParseOptions options)
    {
        CompilationUnitSyntax unit = (CompilationUnitSyntax)CSharpSyntaxTree.ParseText(text, options).GetRoot();
        SyntaxList<UsingDirectiveSyntax> usings = unit.Usings;
        bool ordered = true;
        for (int index = 1; index < usings.Count; index++)
        {
            ordered &= Compare(left: usings[index - 1], right: usings[index]) <= 0;
        }

        if (ordered)
        {
            return text;
        }

        int start = LineStart(text: text, position: usings[0].SpanStart);
        int end = usings[^1].FullSpan.End;
        string block = text[start..end];
        string[] lines = block.Split('\n');
        if (lines.Length != usings.Count + 1
                || usings.Any(directive => directive.ToFullString().Trim() != directive.ToString()))
        {
            return null;
        }

        IEnumerable<string> sorted = usings.ToList().OrderBy(directive => directive, Comparer<UsingDirectiveSyntax>.Create(Compare))
                .Select(directive => directive.ToString() + "\n");
        return text[..start] + string.Concat(sorted) + text[end..];
    }

    /// <summary>Changes that remove whole using lines; when every compilation-unit using goes, the blank lines too.</summary>
    public static List<TextChange> UsingRemovals(CompilationUnitSyntax unit, IReadOnlyCollection<UsingDirectiveSyntax> remove)
    {
        string text = unit.SyntaxTree.GetText().ToString();
        List<TextChange> changes = [];
        foreach (UsingDirectiveSyntax directive in remove)
        {
            int start = LineStart(text: text, position: directive.SpanStart);
            changes.Add(new TextChange(TextSpan.FromBounds(start, directive.FullSpan.End), ""));
        }

        if (unit.Usings.Count > 0 && unit.Usings.All(remove.Contains))
        {
            int end = unit.Usings[^1].FullSpan.End;
            int next = end;
            while (next < text.Length && (text[next] == '\n' || text[next] == ' ' || text[next] == '\t'))
            {
                next++;
            }

            next = LineStart(text: text, position: next);
            if (next > end)
            {
                changes.Add(new TextChange(TextSpan.FromBounds(end, next), ""));
            }
        }

        return changes;
    }

    private static int CompareNames(string left, string right)
    {
        int bySystem = SystemRank(name: left) - SystemRank(name: right);
        return bySystem != 0 ? bySystem : StringComparer.OrdinalIgnoreCase.Compare(left, right);
    }

    private static int Group(UsingDirectiveSyntax directive)
    {
        int kind = directive.Alias is not null ? 2 : directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) ? 1 : 0;
        return directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) ? kind : 3 + kind;
    }

    private static string SortName(UsingDirectiveSyntax directive)
    {
        return directive.Alias is { } alias ? alias.Name.Identifier.ValueText : directive.NamespaceOrType.ToString();
    }

    private static int SystemRank(string name)
    {
        return name == "System" || name.StartsWith("System.", StringComparison.Ordinal) ? 0 : 1;
    }
}
