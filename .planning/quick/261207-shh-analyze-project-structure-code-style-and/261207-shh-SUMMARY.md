---
phase: quick-261207-shh
plan: 01
subsystem: docs
tags: [code-review, structure, code-style, architecture, documentation]
status: complete
requires: []
provides:
  - docs/code/structure-review.md (good, bad and improve report on the game runtime C#)
  - one row in docs/code/README.md that links the report
affects:
  - any later restructuring or rule-change task (the report is its input)
tech-stack:
  added: []
  patterns: []
key-files:
  created:
    - docs/code/structure-review.md
  modified:
    - docs/code/README.md
    - src/godot-game/tools/verification/required-cases.json
    - src/godot-game/tools/gameplay-checks/required-cases.json
decisions:
  - "The report states the measured result where it differs from the request or the research: 'several classes per file' is reported as nested types, and 256 (not 186) nested types are used outside their container."
  - "The report adds one finding the plan did not list: the game folder's own .editorconfig (root = true) keeps the root .editorconfig rules from the 99 game files."
  - "Every rule change is written as an option with its cost; the report decides none."
requirements: [QUICK-261207-SHH]
metrics:
  completed: 2026-12-07
  duration: "run C about 20 minutes; runs A and B did not record theirs"
  tasks: 3
  files: 4
actuals:
  tokens: 12500    # chars/4 over the realized diff: the 48505-byte page, one index row and about 20 catalog lines
  tasks: 3
  commits: 5
commits: 5
plan_head_before: 13a969f0703f05392fa0bd84b3427d37252c17a3
plan_head_after: 762db99d3bceb31bde7bb43eecca2124519ce6ec
---

# Quick Task 261207-shh Plan 01: Structure, code style and architecture review Summary

One tracked report page, `docs/code/structure-review.md` (367 lines after the review fixes; 361 at commit 4), tells the creator what is good, what is bad and what to improve in the 186 game runtime C# files, with counts measured at `13a969f0` and guideline links confirmed in RESEARCH.md. It is linked from the code index. No C# file, project file, analyzer, rule or configuration changed.

The plan ran as three executors in sequence: run A (Task 1), run B (Task 2), run C (Task 3 and this summary). The records of runs A and B come from their handoff file, which run C read in full before it was deleted.

## Measurement record (written before cleanup)

Measured revision: `13a969f0` (`13a969f0703f05392fa0bd84b3427d37252c17a3`, equal to `origin/dev`). No runtime source changed on the branch, so the revision holds for the whole report.

### The script

A throwaway Node script (`.local/temp/structure-review/measure.cjs`, built-in modules only, never staged, now deleted) read the 186 `.cs` files of `src/godot-game/core`, `src/godot-game/game` and `src/godot-game/multiplayer-abstractions` as text, without `bin`, `obj` and `.godot`. Before counting it blanked comments, string and character literals and preprocessor lines. Last output: `files=186 lines=66033 types=536 top=155 nested=381 summaryLines=217`, `all checks passed`, exit 0.

Definitions as the script applied them:

- Lines of a file: its newline characters.
- Type: a `class`, `struct`, `interface`, `enum` or `record` declaration (also `record struct`, `record class`), identified by namespace, containing types, name and generic arity. A `partial` type in several files is one type; its lines are summed.
- Type span: from the first line of the declaration (attributes included, documentation comment excluded) to the line of its closing brace or semicolon.
- Nested type: declared inside another type's body. Level 1 is a direct child.
- Members: fields, constants, properties, indexers, events, methods, constructors and operators declared directly in the type, over all parts. Nested types, enum values and the two delegates in scope are not members.
- Access when no modifier is written: top-level type internal, nested type private, interface member public, other member private.
- Used outside its container: a scoped file that declares no part of the same top-level type names the nested type through `Container.Nested`, through a `using` alias, or as a bare name under `using static` for the container. Test code is outside the scope and does not count.
- Prefix: the leading PascalCase words of a file name before its first dot; groups of at least 3 files.

Check results (each stops the script when it fails):

| Check | Failures |
| --- | --- |
| brace depth is zero at the end of every file | 0 |
| no file has more than one top-level type | 0 |
| no file has more than one namespace | 0 |
| top-level spans do not exceed the file lines | 0 |
| every type closes at or after its opening line | 0 |

Hand comparisons (run A): `core/RunFood.cs` (4 nested types, members), `core/RunItemActions.cs` (17 nested types, 28 direct members, 14 of 17 used outside) and `core/RunCampDefinitions.cs` (15 members in the part, 2 nested records) all agreed with the script. One correction run was needed before the comparisons: two `delegate` declarations had been counted as members. No metric was left off the page because of a disagreement.

### Key totals

| Measure | Value |
| --- | --- |
| Files and lines | 186 files, 66033 lines |
| Files per folder | core 80, game root 2, game/foundation 76, game/inspection 15, game/proofs 6, multiplayer-abstractions 7 |
| Namespaces | one per folder; the two game root files declare none |
| Types | 536: 155 top-level, 381 nested (365 at level 1, 16 deeper) |
| Top-level kinds | 143 classes, 6 interfaces, 4 records, 1 struct, 1 enum |
| Public top-level types | 19 (core 9, game 3, multiplayer-abstractions 7) |
| Nested by kind | 202 records, 128 classes, 33 enums, 17 record structs, 1 interface |
| Nested by access | 319 internal, 62 private |
| Nested used outside their container | 256 of 381 (level 1: 249 of 365); 186 by qualified name, 32 only through a `using` alias, 38 only through `using static` |
| Files with nested types | 77; in 61 top-level types |
| Files over 200, 400, 600, 1000 lines | 106, 57, 34, 11 |
| Top-level types over the same sizes, parts summed | 82, 49, 33, 18 |
| Longest files | `core/ContentPack.cs` 3454, `game/inspection/WorldPreview.cs` 2122, `game/inspection/CharacterPreview.cs` 2058, `game/foundation/FoundationCampCueState.cs` 1860 |
| Multi-file partial types | 12, over 41 files |
| Records | 223 (206 record classes, 17 record structs; 219 nested), 4106 lines, 6.2 percent of the lines, median 5 members and 15 lines |
| Files with a `using Godot` line | core 0 of 80, multiplayer-abstractions 0 of 7, game 48 of 99 |
| `using static` lines, `using` aliases | 6, 34 |
| Five most frequent one-parameter named-argument calls | 1208 in scope (741 in core) |

Counted by run C with targeted text counts over the same 186 files: 14 `//` comment lines in 7 files, 2975 documentation comment lines, 7385 lines longer than 100 characters (11.2 percent), 5 expression-bodied methods in the game project and 0 in core.

### Differences from RESEARCH "Quick counts"

| Measure | RESEARCH | Measured | Explanation |
| --- | --- | --- | --- |
| Files per folder, namespaces, files with two top-level types | 80, 76, 15, 7, 6, 2; one per folder; 0 | same | none |
| Files with nested types; nested declarations; level 1 by kind | 77; 381; 365 (189, 125, 33, 17, 1) | same | none |
| Level 1 nested types referenced outside | 186 of 365 | 249 of 365 (256 of 381 at all levels) | Above 5 percent. RESEARCH counted only the qualified form `Outer.Nested`; the script finds the same 186 by that route and adds 32 reached only through a `using` alias and 38 reached only through `using static`. |
| Level 1 nested by access | 309 internal, 56 private | same (all levels: 319 and 62) | none |
| Files over 200, 400, 600, 1000 lines | 106, 57, 34, 11 | same | none |
| Largest files | 3455, 2123, 2059, 1861 | 3454, 2122, 2058, 1860 | RESEARCH's numbers are one above the newline count; under 0.1 percent. |
| Types split over several files | 12 | 12 (41 files) | none |
| Named-argument patterns | "five such BCL patterns alone occur 560 times in core" | the five most frequent one-parameter patterns: 1208 in scope, 741 in core | Not comparable: RESEARCH does not name its five patterns. The page uses the measured table. |

### Review set (Task 2) and why each type is in it

| # | Type | Folder | Reason |
| --- | --- | --- | --- |
| 1 | `RunCampDuty` | core | most parts (6 files) |
| 2 | `FoundationCoordinator` | game/foundation | most parts (5 files) |
| 3 | `RunSnapshotDocument` | core | most nested types (39) |
| 4 | `RunCampDefinitions` | core | most nested types (35) |
| 5 | `ContentPack` | core | largest remaining (3438 lines) |
| 6 | `FoundationInventoryWorkspace` | game/foundation | largest remaining (2138 lines) |
| 7 | `WorldPreview` | game/inspection | largest remaining (2106 lines) |
| 8 | `CharacterPreview` | game/inspection | largest remaining (2043 lines) |
| 9 | `FoundationCampCueState` | game/foundation | largest remaining (1843 lines) |
| 10 | `FoundationCampWindow` | game/foundation | largest remaining (1813 lines) |

At most three types came from `game/inspection`, so that core and `game/foundation` are covered. Verdict: eight types have several responsibilities; `RunSnapshotDocument` has one (a container of data classes, no split proposed); `RunCampDuty` has none of its own (a container of six duty rules). No reviewed type was cohesive and merely long. The judgment rests on the full member list of each type and on 591 lines of member bodies (cap 600; at most 100 per type); no runtime file was read in full.

### The node-script question (RESEARCH assumption A4)

Not proven in this repository, and not needed by any current multi-file type. None of the 12 multi-file types has a Godot base type. Five types derive from a Godot type, each in one file: `FoundationRoot : Control`, `InspectionRoot : Node2D`, `LifecycleFixture : Node`, `Phase1 : Node`, `ProofResource : Resource`. Five of the ten `.tscn` scenes attach a script; the scripts are `foundation/FoundationRoot.cs`, `inspection/InspectionRoot.cs`, `proofs/LifecycleFixture.cs` (two scenes) and `proofs/Phase1.cs`. `FoundationCoordinator` is created with `new` in `FoundationServices.cs`. The page says that the split of an attached script over `Type.Part.cs` files is unproven here and that the four scripts stay in one file each until a probe shows it.

## Commits

Branch `feature/261207-shh-code-structure-review`, created from `origin/dev` at `13a969f0703f05392fa0bd84b3427d37252c17a3`. Nothing was pushed and no pull request was opened.

| # | Hash | Subject | Files |
| --- | --- | --- | --- |
| 1 | `3624e6ea` | `docs(quick-261207-shh): add the structure, code style and architecture review` | `docs/code/structure-review.md` (new), `docs/code/README.md` (one row: 1 added, 0 deleted) |
| 2 | `167c5e7d` (`167c5e7de23642ae0251482ff2c61e46caa60fc5`) | `chore(quick-261207-shh): re-derive the ac-08 source inventory for the review page` | `src/godot-game/tools/verification/required-cases.json`, `src/godot-game/tools/gameplay-checks/required-cases.json` |
| 3 | `9762e5ee` (`9762e5eee8a660a45b7a40a240fbaa16c8bffab4`) | `docs(quick-261207-shh): add single-responsibility findings to the structure review` | `docs/code/structure-review.md` (29 insertions, 1 deletion) |
| 4 | `4f641064` (`4f6410642f8c5d30d104216aa93fc9928df6321a`) | `docs(quick-261207-shh): add rule findings and the improvement plan to the structure review` | `docs/code/structure-review.md` (200 insertions) |
| 5 | `762db99d` (`762db99d3bceb31bde7bb43eecca2124519ce6ec`) | `docs(quick-261207-shh): correct the structure review after its accuracy review` | `docs/code/structure-review.md` (59 insertions, 53 deletions) |

Commit 5 applies the accuracy review (section "Review fixes" below). No correction commit for a documentation diagnostic was needed. `commits: 5` is measured with `git rev-list --count 13a969f0703f05392fa0bd84b3427d37252c17a3..HEAD`. The ledger file under the git directory was never written, because the session's shell guard refuses a compound command that names git; the base is the branch point recorded by run A.

`git diff --stat origin/dev..HEAD` after commit 4 (the section "Review fixes" has the one after commit 5):

```text
 docs/code/README.md                                |   1 +
 docs/code/structure-review.md                      | 361 +++++++++++++++++++++
 .../tools/gameplay-checks/required-cases.json      |   2 +-
 .../tools/verification/required-cases.json         |  18 +-
 4 files changed, 375 insertions(+), 7 deletions(-)
```

`git status --porcelain` after commit 4 and all checks: only `?? .planning/quick/261207-shh-analyze-project-structure-code-style-and/`.

## CONTEXT decisions and where the page meets them

| Locked decision | Page section |
| --- | --- |
| Scope | Opening paragraph and `## How it was measured`: the 186 runtime files of the three folders; tests, analyzers and tools read only for the rule sections |
| Depth of the improvement part | `## What to improve`: `### Order of work` (five steps and the path pins), `### Target folder trees` (one tree per project with sub-namespaces), `### Types to split first` (five types with their file names). No file-by-file move map |
| The project's own rules | `### Project rules that hurt readability` (SCR0001 with a real excerpt and a narrowed rewrite; SCR0003, SCR0002, SCR0008, SCR0009 in one table) and `### Rules that are missing` (nested-type check, IDE0130, size limits, CA1502, CA1505, CA1506, and the game folder configuration) |
| Report location | `docs/code/structure-review.md`, linked from the last row of the table in `docs/code/README.md`; the docs group passes on the committed page |
| Report content | `## What is good`, `## What is bad`, `## What to improve`; every external link is a URL confirmed in RESEARCH.md (23 distinct URLs, 0 unknown); each fact stands in one section and other sections name that section |

Claude's Discretion:

- No code or rule change: kept. The branch changes the page, one index row and the two tool-written catalogs.
- File name and section order: `docs/code/structure-review.md`, with the skeleton of the plan (good, bad, improve, method note).
- Prioritization: the order of work puts the path pins first; the types to split first are ranked by cost and risk (`RunCampDuty`, `RunCampDefinitions`, `ContentPack`, `FoundationCoordinator`, `FoundationCampCueState`).
- Metrics: files per folder, prefix groups, nested types by kind, access and outside use, sizes per file and per type with parts summed, members per type, records, named-argument patterns, comment lines, line widths, first-field offsets.

## Facts where the tree differed from RESEARCH.md

From runs A and B:

- Nested types used outside their container: 256 of 381, not 186 of 365 (see the differences table above).
- Largest file line counts are one lower than in RESEARCH (newline count).
- RESEARCH A4 left open whether `FoundationCoordinator` is an attached script. It is not: it has no base type and is created with `new`.
- Five of the ten `.tscn` scenes attach a script; the other five attach none. A fifth Godot-derived type, `ProofResource : Resource`, exists beside the four attached scripts.
- Core imports no Godot, as RESEARCH says, but `ContentPack.CompletedNativeNode` in core checks Godot scene text and names Godot node types as strings. The page words the engine-independence statement accordingly.

From run C:

- RESEARCH tables B1 and D mark the mainstream style rules "Enforced" without a limit of scope. The tree shows a limit: the tracked file `src/godot-game/game/.editorconfig` (four lines, `root = true`) stops the root `.editorconfig` for the 99 files of the game project. Evidence: a compiler probe on SDK 10.0.404 (below) and five expression-bodied methods in the game project (four in `FoundationNativeRegression.cs`, one in `InspectionRoot.cs`) against none in core, although `docs/code/rule-matrix.md` lists R-22 (IDE0022 at error) with exemption "None". The page reports it in `### Rules that are missing` and limits the style row of `## What is good` to core and multiplayer-abstractions.
- RESEARCH names one folder rule in `EngineAccessPolicy` (`game/foundation`). The file has three (also `inspection` and `proofs`), each with the path, single-namespace and not-nested conditions, and a literal list that names 35 files.
- RESEARCH counted 33 verification C# files and 15 tool files that name runtime paths, and 467 mentions in `required-cases.json`. Run C counted 35 and 16 (files that contain the path of a runtime `.cs` file). All 186 runtime files are named in the catalog; the mention count was left off the page, because the search pattern also matches project file names.
- The narrowed SCR0001 rule from RESEARCH open question 1 (literals and neighbouring parameters of the same type), applied faithfully to the excerpt, keeps the names in `Math.Min(val1:, val2:)`, because both parameters are `decimal`. The page says so.
- RESEARCH says all twelve analyzers work on syntax. `NamedArgumentAnalyzer` registers an operation action. The page claims only that a "used outside" check needs the whole compilation.
- Confirmed as RESEARCH states: `projects.json` edges; no `autoload` section in `project.godot`; `AnalysisLevel` `10.0-recommended`; 19 rows in `visibility-exemptions.json` (9, 3, 7); 47 paths in `FoundationLinkedSources` (41 and 6); the `Compile Remove` item with 2 paths; no `RootNamespace`, `CompilerVisibleProperty`, IDE0130 or CA metric line in the build files or the root `.editorconfig`; register dispositions 48 retained, 31 adapted, 6 inapplicable.

### Compiler probe (run C)

A throwaway project under `.local/temp/structure-review/probe/` (deleted with that folder): `Probe.csproj` (`net10.0`, `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors`, `AnalysisLevel` `10.0-recommended`), a root `.editorconfig` with `csharp_style_expression_bodied_methods = false:error` and `dotnet_diagnostic.IDE0022.severity = error`, `Top.cs` with one expression-bodied method, and `sub/` with a byte copy of `src/godot-game/game/.editorconfig` (`cmp` equal) and `Nested.cs` with the same kind of method. `dotnet build` under the project environment (SDK 10.0.404) reported exactly one error, `Top.cs(5,31): error IDE0022: Use block body for method`, and nothing for `sub/Nested.cs`; exit 1 as expected. The pinned Meziantou package (3.0.312) lists MA0048 with default severity `warning` in its `configuration/default.editorconfig`, and each of the twelve custom analyzers declares `DiagnosticSeverity.Error`. Not measured: the number of diagnostics the game project gets once the root file applies.

## Source inventory

- `node src/godot-game/tools/verification/ac08-bindings.cjs --write` (run A, after commit 1): `WROTE ac08-bindings rows=719 callers=6 repositorySha256=be0dbab85063071ff8af4ae34f4e22a14c73ba50756e73d34babe581faa598c0`, exit 0.
- Catalog diff: one new `sources` row for `docs/code/structure-review.md` (kind `outside-validator`, `owners` empty, `sha256` null), one `sourceSetSha256` value and six `repositorySha256` values in the verification catalog; one `repositorySha256` value in the gameplay-checks catalog. No stage, time limit or other field changed (13 insertions, 7 deletions).
- `--check` at `167c5e7` (run A, twice, before and after its docs run): `PASS ac08-bindings 167c5e7de236 rows=719 checked=396 sourceStages=25 callers=6 repositorySha256=be0dbab85063071ff8af4ae34f4e22a14c73ba50756e73d34babe581faa598c0`, exit 0.
- `--check` before commit 3 (run B): the same line, exit 0.
- `--check` at `9762e5e` (run B): `PASS ac08-bindings 9762e5eee8a6 rows=719 checked=396 sourceStages=25 callers=6 repositorySha256=be0dbab85063071ff8af4ae34f4e22a14c73ba50756e73d34babe581faa598c0`, exit 0.
- `--check` at `4f64106` (run C, after cleanup): `PASS ac08-bindings 4f6410642f8c rows=719 checked=396 sourceStages=25 callers=6 repositorySha256=be0dbab85063071ff8af4ae34f4e22a14c73ba50756e73d34babe581faa598c0`, exit 0.

## Check groups

| Selected | Why | Recorded cost | Who runs it | Result |
| --- | --- | --- | --- | --- |
| `verification.docs`, 36 cases | `docs/code/README.md` is a declared input | 81 s (261205-vad) | this plan: `node src/godot-game/tools/verification/check.cjs --group docs` | Run A: `PASS 36/36 selected obligations`, exit 0, tested `167c5e7de23642ae0251482ff2c61e46caa60fc5`. Run C: `PASS 36/36 selected obligations`, exit 0, tested `4f6410642f8c5d30d104216aa93fc9928df6321a` |
| `verification.runner`, 36 cases | the rewritten catalog lies in its declared input `src/godot-game/tools/verification/` | 69 s | this plan: `node src/godot-game/tools/verification/check.cjs --group runner` | Run C: `PASS 36/36 selected obligations`, exit 0, tested `4f6410642f8c5d30d104216aa93fc9928df6321a` |
| `verification.rules`, 451 active cases | `docs/code/` is a declared input; the rewrite changes hashes in six of its rows | 3,729 s | the orchestrator, before the pull request: `node src/godot-game/tools/game-tests/check.cjs --group verification.rules` | not run by this plan (only its case `rules.source-format`, below) |
| seven `gameplay-checks` rows without a game window | the rewrite changes one hash in the `gameplay-checks` catalog | 957 s | the orchestrator: `node src/godot-game/tools/game-tests/check.cjs --case gameplay-checks.core.authority,gameplay-checks.core.input,gameplay-checks.core.lifecycle,gameplay-checks.core.permissions,gameplay-checks.runner.integrity,gameplay-checks.runner.processes,gameplay-checks.runner.repeatability` | not run by this plan |
| rendered groups `gameplay-checks.rendered` (9 rows), `phase07.solo` (8), `phase07.lan` (3) | the same change, through the tag `solo-rendered` | 225 s for the first; none recorded for the others | the orchestrator, with a game window and a review file: `node src/godot-game/tools/game-tests/check.cjs --group GROUP --review FILE` | not run by this plan |

`rules.source-format`: `node src/godot-game/tools/verification/check.cjs --case rules.source-format` printed `PASS 1/1 selected obligations`, exit 0, tested `4f6410642f8c5d30d104216aa93fc9928df6321a` (run C).

The working tree had no tracked change during any of these runs, so each result is for the named commit.

Page gates of each task, all run as separate commands, because the shell guard refuses the `for` loop of the plan's verify commands. None was skipped:

- Task 1 (run A): heading list, six required strings, index row, `.editorconfig` link kept, 22 lines in the index, format gate, final newline, catalog row: all exit 0.
- Task 2 (run B): section heading, four required strings, `rows=12` in the review table, heading list, format gate, final newline: all exit 0.
- Task 3 (run C), on the page that became commit 4: heading list equal to the skeleton; 19 rule and pin strings; 8 required URLs; the tool-default label; `csharp` blocks 2 and `text` blocks 3; first `csharp` block after the rule heading; `lines=361`; no unconfirmed source name; `format and links ok` (page and index); `excerpt is real: 6 lines`; `external urls ok: 23`; `test ! -e .local/temp/structure-review` after cleanup: all exit 0.

## Checks not run or failing

No check of this plan failed and none was left out. Not run by this plan, by design, and still open before the pull request: the full `verification.rules` group, the seven headless `gameplay-checks` rows and the three rendered groups, with the commands in the table above.

## Cleanup

- Before the dry run, the build servers of the probe build were stopped: `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && dotnet build-server shutdown`, exit 0.
- Dry run `node src/godot-game/tools/workspace-cleanup.cjs --path .local/temp/structure-review`: `delete   .local/temp/structure-review  (named with --path)`, 1 path, exit 0.
- `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/temp/structure-review`: `deleted  .local/temp/structure-review  (named with --path)`, exit 0. Free space line after cleanup: `checkout drive 121.4 GiB, user profile drive 12.6 GiB`. The folder held `measure.cjs`, `metrics.json`, `summary.md`, `handoff.md`, `outlines/`, `docs-run.log` and the probe project.
- After the final checks the build servers were stopped again with the same command, exit 0. `.local/locks/` holds no file.
- Left for the orchestrator's task-end cleanup: four run reports under `.local/runs/verification/` (`10f51251-806e-4f91-b8ef-0234396a7c86` docs at `167c5e7`, `dfad1d92-a31e-48f8-979b-785b72e1bddc` docs at `4f64106`, `3970496c-1188-469b-93d3-74b94262b89d` runner, `f9411ab8-385c-4d57-b030-2901f7761d57` source format), and in `.local/temp/` the check runs' own temporary entries (`cli-home`, `VBCSCompiler`, `docs-*` folders, `graph-*.log`, workload logs and random-named entries). Nothing else was deleted.
- Two small files written to the system temp folder for one path comparison were removed by the same command that wrote them.

## How to reproduce

From the checkout root, on branch `feature/261207-shh-code-structure-review` at `762db99d3bceb31bde7bb43eecca2124519ce6ec`:

1. `git log --oneline origin/dev..HEAD` lists the five commits above; `git diff --stat origin/dev..HEAD` lists only the page, the index and the two catalogs.
2. `node src/godot-game/tools/verification/ac08-bindings.cjs --check` prints `PASS ac08-bindings 762db99d3bce rows=719 checked=396 sourceStages=25 callers=6 ...`.
3. `node src/godot-game/tools/verification/check.cjs --group docs` prints `PASS 36/36 selected obligations`.
4. `node src/godot-game/tools/verification/check.cjs --group runner` prints `PASS 36/36 selected obligations`.
5. `node src/godot-game/tools/verification/check.cjs --case rules.source-format` prints `PASS 1/1 selected obligations`.
6. `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && dotnet build-server shutdown` stops the build servers the checks start.
7. Spot checks of the page's numbers, because the measuring script is deleted: `git ls-files src/godot-game/core` filtered to `.cs` gives 80 files; `wc -l src/godot-game/core/ContentPack.cs` gives 3454; a search for nested declarations in `src/godot-game/core/RunItemActions.cs` gives 17; a search for `) =>` on member header lines gives 5 methods in `src/godot-game/game` and 0 in `src/godot-game/core`.
8. Open before the pull request, not run by this plan: the three commands in the last three rows of the check-group table.

## Notes for the pull request description

- The two catalogs changed only through `ac08-bindings.cjs --write`, because a new tracked page adds a row to the ac-08 source inventory. No catalog was edited by hand.
- The report changes no rule and leaves every rule decision to the creator. Each option on the page carries its cost.
- The measuring script was a throwaway; its method is in the page's last section, `## How it was measured`.
- The branch selects check groups this plan did not run: the full `verification.rules` group, seven headless `gameplay-checks` rows and three rendered groups (commands in the table above).
- One finding goes beyond the plan and the research and deserves the creator's attention: `src/godot-game/game/.editorconfig` starts with `root = true`, so the `[*.cs]` rules of the root `.editorconfig` do not reach the 99 files of the game project. The page gives the evidence and two options; this task changed nothing.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Correctness] The style row of `## What is good` is limited to core and multiplayer-abstractions, and a finding on the game folder configuration was added**

- **Found during:** Task 3, while confirming the "build enforces the style" statement in the named files, as the task requires.
- **Issue:** The plan asks the page to state that the build enforces the mainstream style. The tracked `src/godot-game/game/.editorconfig` has `root = true`, and the game project holds five expression-bodied methods that the root file sets to error. The statement would have been false for 99 of the 186 files.
- **Fix:** A read-only compiler probe in the throwaway folder confirmed the mechanism. The page limits the row, adds the paragraph `**Configured rules that do not reach the game project.**` to `### Rules that are missing` with the evidence and two options, and names it once in `### Order of work`. Two bullets were added to the method note (twelve in total, the plan's limit).
- **Files modified:** `docs/code/structure-review.md`
- **Commit:** `4f641064`

### Other deviations

2. Run B (Task 2): two edits outside its new section, to keep the page accurate (the `Reviewed` column wording and a tenth method bullet); a third and fourth verdict case beside "mixes" and "cohesive but long" (one cohesive container of data types, one container with no responsibility of its own); two short paragraphs below the review table (`**What repeats.**`, `**Effect on a reader.**`).
3. All three runs: each plan verify command was run as separate commands, because the shell guard refuses its `for` loop. Every check it names ran.
4. Run C: the pin table stands directly under step 1 of the numbered list and the list continues with "2." below it. The rule options of SCR0001 are bold-lead paragraphs, not a bullet list, so that the second `csharp` block starts at the line start as the gate requires.
5. Run C: the build servers were stopped once more before the cleanup dry run, so that no compiler server held a file in the folder to delete. The plan's order of the other steps was kept.
6. Run C: the target trees assign files by file name and, where a name shows no feature, by the member names in the measuring data. No runtime file was read for the assignment; the page says so.
7. The plan ran as three executors instead of the two its text describes, at the further boundary the plan allows. The ledger file was not written (see Commits).

## Known Stubs

None. The page has no placeholder text.

## Self-Check: PASSED

- FOUND: `docs/code/structure-review.md` (367 lines after the review fixes), the index row in `docs/code/README.md` (1 match), the catalog row (1 match).
- FOUND: commits `3624e6ea`, `167c5e7d`, `9762e5ee`, `4f641064`, `762db99d` in `git log --oneline origin/dev..HEAD`.
- GONE: `.local/temp/structure-review`, `.local/temp/structure-review-fix`.

## Review fixes

Applied the accuracy review `261207-shh-REVIEW.md` (1 Critical, 6 Warnings, 11 Info) to `docs/code/structure-review.md` in one commit. Every finding's evidence was confirmed in the repository before the page changed. No other tracked file changed. Nothing was pushed.

### Commit

`762db99d` (`762db99d3bceb31bde7bb43eecca2124519ce6ec`), `docs(quick-261207-shh): correct the structure review after its accuracy review`: `docs/code/structure-review.md`, 59 insertions, 53 deletions. The page has 367 lines (48505 bytes). The heading list is unchanged.

`git diff --stat origin/dev..HEAD` after commit 5:

```text
 docs/code/README.md                                |   1 +
 docs/code/structure-review.md                      | 367 +++++++++++++++++++++
 .../tools/gameplay-checks/required-cases.json      |   2 +-
 .../tools/verification/required-cases.json         |  18 +-
 4 files changed, 381 insertions(+), 7 deletions(-)
```

`git status --porcelain` after the commit, the checks and the cleanup: only `?? .planning/quick/261207-shh-analyze-project-structure-code-style-and/`.

### Findings

No finding was rejected and none was left unverified. Where the page differs from the reviewer's wording, the line says how.

- CR-01: applied. Step 3 of the order of work is now "Correct the configuration of the game folder, then enable IDE0130", with the reason and the same precondition for every later `.editorconfig` line (the CA rules of step 5). The sentence "independent of this order" is gone. The IDE0130 row and the configuration paragraph of "Rules that are missing" say the same limit once. Evidence: `src/godot-game/game/.editorconfig` line 1 is `root = true` and the file has no `[*.cs]` section; the game tree holds 10 of the 21 proposed folders.
- WR-01: applied. Evidence: in `EngineAccessPolicy.Allowed` the inspection rule is "folder rule or `Presenter`"; `_presenters` has 476 entries over 35 files, 9 of them part files, and 25 entries name the nested type `IdentityKit.ResourceView`.
- WR-02: applied with numbers counted here: 27 and 12 (definition below).
- WR-03: applied and extended. The pin table names the `Compile Include` items of the proof project, the register and rule matrix, the `.tres` resource and the silent `Compile Remove`. Beyond the reviewer's wording it also counts two documentation links to files the trees move (`core/SnapshotDto.cs` on `docs/code/review.md`, `game/inspection/WorldPreview.cs` on `docs/workflow/engine-defects.md`) and states that no check for the lost `Compile Remove` target was found in the verification project or the tools. An evaluation probe on SDK 10.0.404 (`dotnet msbuild -getItem:Compile` on a throwaway project whose `Compile Remove` names two paths that match no file) exited 0 with no message and kept the moved file in `Compile`.
- WR-04: applied in another form. Step 1 now covers names as well as paths and no longer offers "from namespaces". The costs of steps 2 and 4 stand in a fourth column of the pin table ("Changed by the later steps") instead of sentences in steps 2 and 4, so each number is stated once.
- WR-05: applied with other numbers. The reviewer's file counts (33 and 18 runtime files, 36 verification files with a `using` of the two namespaces) did not reproduce with a plain-directive count (`using KingdomZombies.Core;`: 26 game files, 85 verification files; `using KingdomZombies.Foundation;`: 0 runtime files, 35 verification files). The page instead counts the files that name a type the trees place in a namespace they do not see, which is the edit the move forces.
- WR-06: applied with the second option. The SCR0009 cell says its own cost was not measured and that SCR0007, SCR0001 and SCR0009 share the line-width count; the option cell says its gain was not measured.
- IN-01: applied. The three `Trip` names are replaced by real members: `Gather.Decide`, `Haul.Decide`, `Hunt.Stance`.
- IN-02: applied. "each of its six files holds one nested static class, and five of these hold one nested type of their own" (6 + 5 = 11, the size table's number); the split entry says each class "keeps what it holds".
- IN-03: applied. Evidence: `docs/code/register.json` has no text "LangProj"; R-38 is `retained` with `headingRefs` into `src/backend/docs/CodeRules/code-style.md`.
- IN-04: applied. Evidence: `dotnet_sort_system_directives_first = true` has no severity; `UsingOrderAnalyzer` (SCR0010) has default severity error.
- IN-05: applied. The sentence now says MA0048 fails the build in every project and points to the section that says how.
- IN-06: applied. The cell says "Expected" and gives the real basis. Evidence: the project files are `KingdomZombies.Core.csproj`, `KingdomZombies.csproj` and `KingdomZombies.Multiplayer.Abstractions.csproj`, and no `RootNamespace` is set.
- IN-07: applied by noting the alias edit under the game tree. Evidence: `FoundationHud.Live.cs` line 5; of the 14 alias names and all declared type names of the 186 files, only `Hud` equals a proposed namespace segment.
- IN-08: applied. One sentence in the rule section (register row, rule matrix row, bound proofs, catalog hashes) and one in the configuration paragraph (hashed catalog input, copied into the build fixtures). Evidence: `required-cases.json` holds hashes for `register.json`, the analyzer sources and both `.editorconfig` files; `BuildFixture.cs` copies the game folder's file.
- IN-09: applied, with two choices to confirm. (1) The Files and Lines columns left the nested-type table as the reviewer proposed. That also removes ten confirmed cells of five types that the size table does not list: `RunItemActions` 1 file and 694 lines, `RunProjections` 3 and 1093, `FoundationCampRoster` 1 and 976, `FoundationCampAudio` 2 and 1186, `RunCampResources` 3 and 1004. Restore the two columns if these should stay on the page. (2) The file lists of "Types to split first" became part names (`Build`, `Jobs`, `Admission`) with one sentence that maps a part to its file, not bare file counts, because the plan's must-have asks for the file names. Also done: the scope bullet of the method note merged into the tool bullet, the "All 381" row removed, the sentence that announced the two previews removed.
- IN-10: applied. The unsupported sentence is deleted; the comment sentence follows the analyzer (all 14 `//` lines sit outside member bodies); the review-set note says "then the six largest of the rest"; the method note states the folders and the pattern of the pin count.
- IN-11: applied. Step 5 points to the cost in "Rules that are missing" and says the splits shorten the list of exempt types and do not empty it.

### Counts measured for the fixes

Measured at `762db99d` with throwaway Node scripts (text only, deleted). The runtime C# and the verification project are identical to `13a969f0`.

| Measure | Old page | New page | Definition |
| --- | --- | --- | --- |
| Verification `.cs` files that contain the path of a runtime file | 35 | 27 of 192 | the text, with adjacent string literals joined, holds the full repository path of one of the 186 runtime files |
| Tool `.cjs` and `.json` files that do | 16 | 12 of 115 | the same; a pattern for any `src/godot-game/.../*.cs` text gives 36 and 16 |
| Engine access, folder rules | 3 rules | 15 types, 109 members | `_production` 8 and 57, `_adapters` 4 and 20, `_inspection` 3 and 32 |
| Engine access, second list | 35 files | 476 entries, 35 files, 9 part files | `_presenters` |
| Entries whose path and type name change in step 2 | none | 310 of 476; 7 of the 15 folder-rule types | 224 entries in `game/foundation` (none in the four files that stay) plus `CharacterPreview` 44 and `WorldPreview` 42 |
| Entries of reviewed types | none | 176 | `FoundationInventoryWorkspace` 56, `CharacterPreview` 44, `WorldPreview` 42, `FoundationCampWindow` 34 |
| Proof project compile lists | 47 paths in one list | 47 in each of two lists; 39 move | the `.csproj` items are the same 47 files as `FoundationLinkedSources`; `FoundationDisplay.cs` and `FoundationInput.cs` stay |
| Files with a new namespace under the trees | none | 146 of 186 (117 of 155 top-level types) | each file placed by the target trees: core 80, game/foundation 76 and the two previews checked against the trees' own notes (camp 19, content 2, projections 3, world 3, foundation/camp 18, foundation/session 15) |
| Public `core` types with a new namespace | none | 8 of 9 | `ProofValue` stays |
| Mentions of moved files in the register, the rule matrix and page links | none | 19 | `core/SnapshotCodec.cs` 10 + 6 + 1, `core/SnapshotDto.cs` 1, `game/inspection/WorldPreview.cs` 1 |
| Script attachments | 5 scenes, 4 scripts | 6 files, 5 scripts | adds `proofs/ProofResource.tres` with `ProofResource.cs` |
| Runtime files that name a type in a namespace they would not see | none | 122 of 186: core 63, game/foundation 52, game/inspection 7 | whole-word match of a top-level type name in code with comments and strings blanked; a file sees its own namespace and those above it. 403 `using` lines by the same count (not on the page) |
| Verification files that name a type with a new namespace | none | 86 of 192 | the same match; 436 `using` lines (not on the page) |
| Runtime `using` alias and `using static` directives whose full name changes | none | 34 of 34 and 6 of 6 | the named top-level type gets a new namespace |
| Verification `using` alias directives whose full name changes | none | 25 of 27 | the two that stay name `FoundationInput.WorkspaceCommand` |
| Lines over 100 and over 120 characters | 7385 | 7385 and 0 | unchanged; 1590 lines are 101 to 104 characters wide (not on the page: it does not isolate the indent) |

### Checks

Page gates of Task 3, each run as its own command on the page that became commit 5, all exit 0: file exists; heading list equal to the skeleton; 19 rule and pin strings; 8 required URLs; the tool-default label; `csharp` blocks 2 and `text` blocks 3; first `csharp` block after the rule heading; `lines=367` within 180 and 420; no unconfirmed source name (the absence gate's grep exits 1 as required); `format and links ok` (page and index); `excerpt is real: 6 lines`; `external urls ok: 23`. The gate for the deleted folder `.local/temp/structure-review` does not apply.

On the committed content, tree clean outside `.planning/`, tested revision `762db99d3bceb31bde7bb43eecca2124519ce6ec`:

- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings 762db99d3bce rows=719 checked=396 sourceStages=25 callers=6 repositorySha256=be0dbab85063071ff8af4ae34f4e22a14c73ba50756e73d34babe581faa598c0`, exit 0. No `--write` was run.
- `node src/godot-game/tools/verification/check.cjs --group docs`: `PASS 36/36 selected obligations`, exit 0.
- `node src/godot-game/tools/verification/check.cjs --case rules.source-format`: `PASS 1/1 selected obligations`, exit 0.
- `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && dotnet build-server shutdown`: exit 0, run after the checks and again after the evaluation probe.

Not run in this pass: the runner group (the task did not ask for it; its last result is for `4f641064`), and the groups the table "Check groups" leaves to the orchestrator.

### Left on disk

- Two new run reports under `.local/runs/verification/`: `a8b6f8ee-7892-496f-8e75-8a436a3248d7` (docs at `762db99d`) and `0effb20e-db08-443c-9318-168e6fb0ebf0` (source format at `762db99d`), beside the four of the earlier runs.
- In `.local/temp/` the check runs' own temporary entries (`cli-home`, `VBCSCompiler`, `docs-*` folders, `graph-*.log`, workload logs and random-named entries).
- Deleted with `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/temp/structure-review-fix` (dry run first, both exit 0): the throwaway counting scripts, the gate scripts, the two check logs and the evaluation probe. `.local/locks/` holds no file.
