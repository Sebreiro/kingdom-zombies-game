# Quick Task 261207-shh: Analyze project structure, code style and architecture and write a good/bad/improve report - Context

**Gathered:** 2026-12-07
**Status:** Ready for planning

<domain>
## Task Boundary

Analyze the project structure, the code style (including Godot and C# code style rules) and the project architecture, and write a report: what is good, what is bad and what can be improved.

The creator's request, verbatim:

> I want you to analyze project structure and code style (including godot and c# code style rules), And project architecture.
>
> And create report what is good what is bad.
> No subfolders used to group files (.cs )- all of them as a flat list in the directory.
> .cs files contains multiple classes (or class and DTOs).
> A lot of classes breaks Single responsibility rules.
>
> I want the project to have easy to read and understand code.
> YOu need to use web search for the guidelinse and standarts.
>
> Result should be a report with only usefull info (without "water" and dpulicated info) with what good, what bad and what we can improve.

The three observations (flat folders, several types per file, single-responsibility violations) are the creator's starting points. The report must check each against the code and give counts and named examples, not repeat them as assumptions.

</domain>

<decisions>
## Implementation Decisions

### Scope
- Analyze the game runtime C# only: `src/godot-game/core`, `src/godot-game/game` (root, `foundation`, `inspection`, `proofs`) and `src/godot-game/multiplayer-abstractions`, about 186 `.cs` files.
- `src/godot-game/tests/verification`, the `src/godot-game/tools/code-rules` analyzers and the Node tools are not analyzed as code. They are read only where the report evaluates the project's own rules.

### Depth of the improvement part
- Prioritized findings with evidence, plus a proposed target folder tree and a list of the worst files and classes to split.
- No file-by-file move map.

### The project's own rules
- Challenge them. Compare the 85-rule register, the 12 custom analyzers and `.editorconfig` with Microsoft and Godot guidelines.
- Name the rules that hurt readability and the rules that are missing (for example one type per file, namespace matches folder).

### Report location
- A tracked page in `docs/code` (for example `docs/code/structure-review.md`), linked from the code index `docs/code/README.md`.
- It must pass the documentation checker.

### Report content
- Three parts: what is good, what is bad, what to improve.
- Only useful information: no filler, nothing stated twice.
- Guidelines and standards come from web search and are cited with links.
- The goal the report serves: code that is easy to read and understand.

### Claude's Discretion
- The task changes no C# code, project files, analyzers or rules. It delivers the report only; refactoring is a later task.
- Exact file name of the report, its section order and how findings are prioritized.
- Which metrics to collect as evidence (files per folder, types per file, lines per file and per type, public members per type).

</decisions>

<specifics>
## Specific Ideas

- Evidence comes from measurements over the scoped folders: files per directory, files that declare more than one type, largest files and types, and types that mix several responsibilities.
- Every "bad" finding names concrete files and a guideline it conflicts with.
- The improvement part gives a target folder tree per project and names the worst files and classes to split first.

</specifics>

<canonical_refs>
## Canonical References

- `AGENTS.md` — documentation entry point
- `docs/code/README.md` — code rule index (register, rule matrix, exemptions, analyzers)
- `docs/code/register.json`, `docs/code/rule-matrix.md` — the project's own rules
- `.editorconfig` — source format, naming and severity
- `src/godot-game/tools/code-rules/` — the 12 custom analyzers
- `docs/architecture/README.md`, `docs/architecture/boundaries.md`, `docs/architecture/repository-layout.md`, `docs/architecture/decisions/` — project boundaries and layout policy
- `src/godot-game/tests/verification/DocumentationValidator.cs` — documentation checker the new page must pass
- `docs/workflow/verification.md` — how to run the checks

</canonical_refs>
