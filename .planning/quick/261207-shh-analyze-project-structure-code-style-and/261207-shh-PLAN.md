---
phase: quick-261207-shh
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  - docs/code/structure-review.md
  - docs/code/README.md
  - src/godot-game/tools/verification/required-cases.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
autonomous: true
requirements: [QUICK-261207-SHH]

estimate:
  tokens: 86000
  raw_tokens: 86000
  tasks: 3
  confidence: low

must_haves:
  truths:
    - "A reader who opens `docs/code/README.md` finds one row that links `docs/code/structure-review.md`. That page has exactly three main parts in this order (`## What is good`, `## What is bad`, `## What to improve`) followed by one short `## How it was measured` note."
    - "Each of the creator's three observations (flat folders, several types per file, single-responsibility violations) has a verdict with counts and named files or types measured on the current tree, not copied from RESEARCH.md."
    - "The page reports 'several classes per file' as nested types used as a grouping device and referenced outside their container, cites the Framework Design Guidelines page on nested types, states that MA0048 already enforces one top-level type per file, and does not recommend adding MA0048 or SA1402."
    - "Sizes are given per type with `Type.Part.cs` parts summed. For ten of the largest and most nested types the page lists the distinct responsibilities found by reading the code, with member names as evidence and a proposed split, under Robert C. Martin's 'one reason to change' formulation."
    - "The page challenges the project's own rules: SCR0001 with a real code excerpt and a narrowed alternative, SCR0003, SCR0002, SCR0008 and SCR0009 as rules that hurt readability, each left to the creator to decide; and as missing rules a check for nested types used outside their container, IDE0130 with the folder-name facts, file and type size limits, and CA1502, CA1505 and CA1506 with their documented defaults."
    - "The improvement part is prioritized. It gives the order of work with the path-pinned checkers that make restructuring expensive, one target folder tree with matching sub-namespaces for each of core, game and multiplayer-abstractions, and the types to split first with their file names. It contains no file-by-file move map and never proposes removing the inspection hub."
    - "No section restates another section's numbers or reasons: each rule's options and their cost stand in its rule section only, the target trees carry no file counts, and the review table carries no sizes."
    - "Every external guideline is cited with a URL that RESEARCH.md confirmed; nothing listed under its 'Not confirmed' heading is cited; NDepend and MA0051 numbers are labelled as tool defaults."
    - "The tracked changes on the branch are the page, one index row and the two catalogs rewritten by `ac08-bindings.cjs --write`. No C# file, project file, analyzer, rule or configuration file changed, and nothing was pushed."
    - "`ac08-bindings.cjs --check` prints PASS with `rows=719`, and the docs group, the runner group and the `rules.source-format` case pass on the committed content; or the SUMMARY names the exact check that could not run, with its command, exit status and error, and claims no pass for it."
    - "The SUMMARY lists every check group the branch selects in the shared catalog: the groups this plan ran with their results, and `verification.rules`, the seven `gameplay-checks` rows without a game window and the three rendered groups as not run by this plan, each with its exact command for the orchestrator."
    - "The folder `.local/temp/structure-review/` no longer exists when the plan ends, and the measuring script was never committed."
  artifacts:
    - path: docs/code/structure-review.md
      provides: "the good, bad and improve report on structure, code style and architecture"
      contains: "# Structure, code style and architecture review"
      min_lines: 180
    - path: docs/code/README.md
      provides: "the code index row that routes readers to the report"
      contains: "(structure-review.md)"
    - path: src/godot-game/tools/verification/required-cases.json
      provides: "ac-08 source inventory row for the new page, written by ac08-bindings.cjs --write"
      contains: "docs/code/structure-review.md"
  key_links:
    - from: docs/code/README.md
      to: docs/code/structure-review.md
      via: "last row of the index table"
      pattern: "\\[Structure review\\]\\(structure-review\\.md\\)"
    - from: docs/code/structure-review.md
      to: docs/code/README.md
      via: "opening paragraph names the code index as the rule authority"
      pattern: "\\[code index\\]\\(README\\.md\\)"
    - from: src/godot-game/tools/verification/required-cases.json
      to: docs/code/structure-review.md
      via: "sources row of the ac-08.complete case"
      pattern: "\"path\": \"docs/code/structure-review\\.md\""
    - from: docs/code/structure-review.md
      to: "the confirmed guideline pages"
      via: "inline links with the exact URLs from RESEARCH.md"
      pattern: "learn\\.microsoft\\.com/en-us/dotnet/standard/design-guidelines/nested-types"
---

<objective>
Write one tracked report page, `docs/code/structure-review.md`, that tells the creator what is good, what is bad and what to improve in the structure, code style and architecture of the game runtime C#. Every finding carries measured evidence and a cited guideline. Link the page from the code index and keep the repository source inventory consistent with the new tracked file.

Purpose: the creator wants code that is easy to read and understand, and asked for a report with only useful information, with no filler and no fact stated twice. The creator named three observations (flat folders, several classes per file, single-responsibility violations); the report checks each against the code.

Output:
- `docs/code/structure-review.md`, the report.
- One new row in the table of `docs/code/README.md`.
- The two verification catalogs rewritten by `ac08-bindings.cjs --write` for the new tracked path.
- Four commits on `feature/261207-shh-code-structure-review` and an uncommitted SUMMARY.

Decision sources: 261207-shh-CONTEXT.md has no D-NN numbering, so tasks cite each locked decision by its CONTEXT heading: "Scope", "Depth of the improvement part", "The project's own rules", "Report location", "Report content". Choices under "Claude's Discretion" are marked "(discretion)".

Shape: tracer-first. Task 1 proves one whole path: measure the code, publish the findings that rest on counts alone, link the page from the index, get the source inventory and the documentation checker to accept it. Tasks 2 and 3 add the findings that need reading and judgment.

Executor runs: the orchestrator dispatches this plan as two fresh executors, one after the other. Run A does Task 1 and stops: it writes no SUMMARY and deletes nothing, so `.local/temp/structure-review/` stays. Run B starts with an empty context, does Tasks 2 and 3 and writes the SUMMARY. Run B reads first, in this order: this plan, `.local/temp/structure-review/handoff.md`, `.local/temp/structure-review/summary.md` and `docs/code/structure-review.md`. Nothing else passes from run A to run B. The `estimate` block carries the larger run (run B, about 86,000 tokens; run A about 58,000), because the budget is per executor context. Tasks 2 and 3 each depend on disk state only, so a further boundary after Task 2 is also safe; the largest run would then be about 69,000.

Limits for the executor:
- Commit only the four files in `files_modified`, staged by explicit path. Commit nothing under `.planning/` (the orchestrator commits PLAN, SUMMARY and STATE). Do not push and do not open a pull request.
- Change no `.cs` file, project file, analyzer, rule, checker, `.editorconfig` or configuration file. The two catalogs change only through `ac08-bindings.cjs --write`.
- Run every git command as a plain, separate command with literal arguments: no `cd`, no chaining, no command substitution around it. The session's shell guard refuses anything else.
- Write throwaway files only under `.local/temp/structure-review/`.
- Make no network request. All guideline text and URLs come from 261207-shh-RESEARCH.md.

Context budget: the 186 runtime files hold about 66,000 lines. Never read a runtime source file over 400 lines in full; work from the measuring script's output and targeted reads. Read RESEARCH.md once in each run. Do not open `docs/code/rule-matrix.md` or `docs/code/register.json` in full.
</objective>

<execution_context>
@.claude/gsd-core/workflows/execute-plan.md
@.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@AGENTS.md
@.planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-CONTEXT.md
@.planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-RESEARCH.md
@docs/code/README.md

Environment facts (checked while planning, 2026-12-07, at `13a969f0`, which is also `origin/dev`):
- Work happens in a linked worktree on branch `feature/261207-shh-code-structure-review`. Each Bash call starts at the checkout root; every command below assumes that.
- Node v24.22.1 is on PATH (the shared copy of the main checkout). `.local/locks/` is empty. The worktree has no `.local/temp/` yet.
- Scope: 186 tracked `.cs` files under `src/godot-game/core` (80), `src/godot-game/game` (99: `foundation` 76, `inspection` 15, `proofs` 6, root 2) and `src/godot-game/multiplayer-abstractions` (7). A folder walk that skips `bin`, `obj` and `.godot` finds the same 186.
- The documentation checker reads tracked paths only, so the new page must be committed before any docs check sees it (`DocumentationValidator.ReadRepository`).
- The checker skips links that start with `http:`, `https:` or `mailto:` (`DocumentationLinks.CheckTarget`), so external guideline links need no special form.
- The checker reads link syntax everywhere outside fenced blocks, including inside inline code and table cells: an inline link is a bracket pair followed by a parenthesis pair, a reference link is two adjacent bracket pairs, and a line that starts with a bracketed label and a colon is a link definition. Local targets must be tracked files in exact case; a link into `.claude/`, `.codex/`, `.agents/` or `.local/` fails.
- Every tracked text file outside `.claude/`, `.codex/`, `.agents/` and `.planning/` is a row of the ac-08 source inventory in `src/godot-game/tools/verification/required-cases.json`. A new tracked page adds one row, so both catalogs must be re-derived with `node src/godot-game/tools/verification/ac08-bindings.cjs --write` after the page is committed. `.md` rows have kind `outside-validator` and `sha256` null, so later edits to the page need no second `--write`. Quick task 261205-vad did the same for its new page.
- The format checker (`SourceFileFormat.Check`, case `rules.source-format`) applies to every tracked text file: UTF-8 without BOM, no CR, no tab, no space before a line end, final newline. `.gitattributes` sets `* text=auto eol=lf`.
- The ten `.tscn` files under `src/godot-game/game` attach four scripts: `proofs/LifecycleFixture.cs`, `proofs/Phase1.cs`, `inspection/InspectionRoot.cs` and `foundation/FoundationRoot.cs`. None of the twelve multi-file partial types is among them (RESEARCH assumption A4; Task 1 re-checks it).
- The scoped files hold 6 `using static` lines and 34 using-alias lines, so a nested type can be used outside its container without a qualified name.
- The inspection hub (`src/godot-game/game/inspection`) is a permanent developer view. The report may propose splitting its types; it never proposes removing or shrinking the hub.

Check groups this branch selects (`docs/workflow/local-testing.md`: a group is an affected regression when the branch changes one of its declared inputs). Found while planning by evaluating `select` of `src/godot-game/tools/game-tests/catalog.cjs` in phase-end mode for the four paths of `files_modified` against `13a969f0`, with the catalog rewrite modelled on quick task 261205-vad. Costs are from the Phase 5 verification record unless marked.

| Selected | Why | Recorded cost | Who runs it |
| --- | --- | --- | --- |
| `verification.docs`, 36 cases | `docs/code/README.md` is a declared input | 81 s (261205-vad) | this plan, Task 1 step 9 and Task 3: `node src/godot-game/tools/verification/check.cjs --group docs` |
| `verification.runner`, 36 cases | the rewritten catalog lies in its declared input `src/godot-game/tools/verification/` | 69 s | this plan, Task 3: `node src/godot-game/tools/verification/check.cjs --group runner` |
| `verification.rules`, 451 active cases | `docs/code/` is a declared input; the rewrite changes hashes in six of its rows | 3,729 s | this plan runs its case `rules.source-format` only. The orchestrator, before the pull request: `node src/godot-game/tools/game-tests/check.cjs --group verification.rules` (the older `verification/check.cjs --group rules` also selects six pending rows and cannot pass) |
| seven `gameplay-checks` rows without a game window | the rewrite changes one hash in the `gameplay-checks` catalog, and the impact map tags every change in that folder `solo-proof` | 957 s | the orchestrator: `node src/godot-game/tools/game-tests/check.cjs --case gameplay-checks.core.authority,gameplay-checks.core.input,gameplay-checks.core.lifecycle,gameplay-checks.core.permissions,gameplay-checks.runner.integrity,gameplay-checks.runner.processes,gameplay-checks.runner.repeatability` |
| rendered groups `gameplay-checks.rendered` (9 rows), `phase07.solo` (8), `phase07.lan` (3) | the same change, through the tag `solo-rendered` | 225 s for the first; none recorded here for the others | the orchestrator, with a game window and a review file: `node src/godot-game/tools/game-tests/check.cjs --group GROUP --review FILE` |

This plan runs the selected groups that need no game window and are recorded under two minutes. It claims no pass for a group it does not run. Quick task 261205-vad rewrote the same two catalogs and ran the docs group only. The phase baseline and Critical rows of a `--phase-end` run do not come from this branch's changes.

Page skeleton (the gates compare this heading list exactly; no other heading, and no line inside a fenced block starts with `#`):
- `# Structure, code style and architecture review`
- `## What is good`
- `## What is bad`
- `### Flat folders and one namespace per project`
- `### Nested types used as a grouping device`
- `### Types with several responsibilities`
- `### No limit on file or type size`
- `### Project rules that hurt readability`
- `### Rules that are missing`
- `## What to improve`
- `### Order of work`
- `### Target folder trees`
- `### Types to split first`
- `## How it was measured`

Report rules (all tasks; CONTEXT "Report content"):
- Readers: the creator, and later readers who never saw this task. Plain words and short sentences. Every sentence carries a fact, a verdict or an action. No introduction beyond the opening paragraph, no closing summary, no praise, no hedging.
- A fact appears once, in the section that owns it. Any other section names that section and repeats neither its numbers nor its reasons. Owners: folder, namespace and prefix counts in `### Flat folders and one namespace per project`; nested-type counts and why MA0048 and CA1034 do not cover them in `### Nested types used as a grouping device`; file and type sizes and the 60-line body limit in `### No limit on file or type size`; responsibilities and splits in `### Types with several responsibilities`; what a rule or a missing check requires, its source, its cost here, the options and what each option costs in the two rule sections.
- Counts go in tables. Each "bad" finding has a verdict sentence, the evidence (counts and named files or types), the guideline it conflicts with (a quoted phrase of at most 25 words and its link) and the effect on a reader.
- Every number comes from the measuring run of Task 1 or from a targeted count made in this plan. A number from RESEARCH.md is re-measured or left out.
- External links are inline at first use, with the exact URL string from RESEARCH.md. Only sources RESEARCH.md confirmed are cited. A number from NDepend or MA0051 is labelled a tool default.
- Local links are relative, exact case and point at tracked files outside `.planning/`. Name source files in code font; give no source line numbers, because they move.
- C# excerpts go in fenced `csharp` blocks and folder trees in fenced `text` blocks. Tasks 1 and 2 write no fenced block, and no section before `### Project rules that hurt readability` holds a `csharp` block, so the first `csharp` block on the page is the SCR0001 excerpt that Task 3's gate checks. Outside fenced blocks write no two adjacent bracket pairs (the namespace template in RESEARCH row A4 has that shape: describe it in words) and start no line with a bracketed label and a colon.
- UTF-8 without BOM, LF line ends, spaces only, no trailing spaces, one final newline. Final length between 180 and 420 lines.
- The page decides nothing for the creator: rule changes are options with their cost.
- Report what the code shows. When a measurement or a reading contradicts the creator's observation or RESEARCH.md, state the measured result and note the difference in the SUMMARY.

Gate baselines at `13a969f0` (each gate must change from these values):
- The page and `.local/temp/structure-review` do not exist, so every gate that reads them fails. All three verify commands parse (`bash -n`) and exit with 1 on the unchanged tree.
- `docs/code/README.md` has 0 lines with `structure-review` and 21 lines (`wc -l`; the gates expect 22). `[.editorconfig](../../.editorconfig)` is present and must stay (a documentation test pins it).
- The verification catalog has 0 rows with the page's path. `ac08-bindings.cjs --check` prints `PASS ac08-bindings 13a969f0703f rows=718 checked=396 sourceStages=25 callers=6`; the gates expect `rows=719` and the other three numbers unchanged.
- Task 3's format-and-links gate (its first `node -e` command) passes on `docs/code/README.md` today. On eight pages under `docs/` it reported only its deliberate refusal of links into `.planning/`.
- The short format gate of Tasks 1 and 2 uses `grep -U`, because without it this shell's grep does not see CR. It passed a clean sample and rejected a sample of each defect it names. Without its fenced-block term it reports nothing on eight pages under `docs/`.
- On synthetic trees, the fast gates of each task passed a page of that stage. Task 3's rejected, one at a time, an unknown URL, an unconfirmed source name, a changed heading list, an invented excerpt, two adjacent bracket pairs and a `csharp` block before the rule section. Every URL the gates require is in RESEARCH.md.
- The absence gate for the two unconfirmed source names guards a new file; `test -f` runs before it, and RESEARCH.md has 2 matching lines, so the pattern can match copied text.
- `test ! -e .local/temp/structure-review` in Task 3 passes at HEAD on its own; it has meaning only after Task 1's gate, which requires that folder's `summary.md`.
- The docs group (`PASS 36/36 selected obligations`, about 81 seconds, from quick task 261205-vad) and the runner group (36 declared cases, none pending) were not run while planning; the gates check equal counts, not the number.
- No verify command names git or a GitHub URL, because this session's shell guard refuses compound commands that do. Git checks are plain commands in the task steps and in `<verification>`.

Planner gates run at planning time: the external-service coverage detector reported `detected: false` for this plan's text, so there is no coverage matrix; `assumption-delta scan` returned `skipped: phase_unresolved`, because a quick task has no ROADMAP phase section; no schema file pattern appears in CONTEXT, RESEARCH or this plan's files; the plan installs no package; the `<threat_model>` uses ASVS level 1 and blocks on high.
</context>

<source_audit>
| Source | Item | Task | Status |
| --- | --- | --- | --- |
| GOAL | A good, bad and improve report on structure, code style and architecture, with only useful information | 1, 2, 3 | COVERED |
| REQ | QUICK-261207-SHH | 1, 2, 3 | COVERED |
| CONTEXT | "Scope": game runtime C# only; tests, analyzers and Node tools read only to evaluate the project's rules | 1 (script scope), 3 (rules) | COVERED |
| CONTEXT | "Depth of the improvement part": prioritized findings, target folder tree, worst files and classes to split; no move map | 2 (review table), 3 (`## What to improve`; `### Types to split first` names the files) | COVERED |
| CONTEXT | "The project's own rules": challenge them; rules that hurt readability and rules that are missing | 3 | COVERED |
| CONTEXT | "Report location": tracked page in `docs/code`, linked from the code index, passes the documentation checker | 1 (page, row, checker), 3 (final checker run) | COVERED |
| CONTEXT | "Report content": three parts, no filler, nothing twice, guidelines cited with links, goal of readable code | 1, 2, 3 (report rules, gates) | COVERED |
| CONTEXT | The three observations are checked against the code with counts and named examples | 1 (folders, nested types, size), 2 (responsibilities) | COVERED |
| CONTEXT | Discretion: no code or rule change; file name, section order, prioritization, metrics | objective limits; skeleton; Task 1 definitions | COVERED |
| RESEARCH | Summary finding 1 and Pitfall 1: nested types, not a missing one-type-per-file rule | 1 | COVERED |
| RESEARCH | Tables A to E: guidelines, project status and source URLs | 1 (A), 2 (C1, C2, B2), 3 (B, C3 to C8, D, E) | COVERED |
| RESEARCH | Pitfall 2: IDE0130 folder-name facts | 3 (`### Rules that are missing`, `### Target folder trees`) | COVERED |
| RESEARCH | Pitfall 3: measure size per type with partial parts summed | 1 | COVERED |
| RESEARCH | Pitfall 4: vendor numbers are tool defaults | 3 | COVERED |
| RESEARCH | Pitfall 5 and "Project rules the report will challenge": path-pinned checkers and the order of work | 3 (`### Order of work`) | COVERED |
| RESEARCH | Assumption A4: are multi-file partial types attached scripts | 1 (measure), 2 (statement) | COVERED |
| RESEARCH | Assumption A5 and open question 2: re-measure with a script | 1 | COVERED |
| RESEARCH | Open question 1: SCR0001 as the top rule with a narrowed alternative, decision left to the creator | 3 | COVERED |
| RESEARCH | Assumptions A2 and A3 (IDE0130 and the CA metric rules on the real projects) | 3 states them as not tried; trying them needs edits to tracked build files | NOT A GAP |
| RESEARCH | "Not confirmed" sources | never cited (report rules, Task 3 gates) | NOT A GAP |
</source_audit>

<tasks>

<task type="tracer">
  <name>Task 1: Measure the runtime code and publish the count-based findings end to end</name>
  <precondition>The branch is `feature/261207-shh-code-structure-review`, `git status --porcelain` lists nothing outside `.planning/`, `node --version` prints `v24.22.1`, `.local/locks/` holds no file, and `node src/godot-game/tools/verification/ac08-bindings.cjs --check` prints `PASS` with `rows=718 checked=396 sourceStages=25 callers=6`; if any of these fails, stop and report.</precondition>
  <files>docs/code/structure-review.md, docs/code/README.md, src/godot-game/tools/verification/required-cases.json, src/godot-game/tools/gameplay-checks/required-cases.json</files>
  <read_first>
    - .planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-CONTEXT.md (every locked decision)
    - .planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-RESEARCH.md (Summary, tables A to E, Quick counts, Pitfalls 1 to 5, Assumptions Log)
    - docs/code/README.md (the index table and the link convention in its last paragraph)
    - .editorconfig (the MA0048 line and its comment only; a targeted search is enough)
  </read_first>
  <action>
Step 1. Run `git rev-parse --short HEAD` and keep the value as the measured revision. No runtime source changes in this plan, so it holds for the whole report.

Step 2. Create `.local/temp/structure-review/` and write the throwaway script `.local/temp/structure-review/measure.cjs` (CONTEXT "Claude's Discretion": which metrics to collect; RESEARCH open question 2). It uses Node built-in modules only, reads source files as text, never runs project code and writes only into its own folder. Run it with `node .local/temp/structure-review/measure.cjs`. Never stage it.

Scope of the script (CONTEXT "Scope"): every `.cs` file under `src/godot-game/core`, `src/godot-game/game` and `src/godot-game/multiplayer-abstractions`, skipping folders named `bin`, `obj` and `.godot`. It must find 186 files. If it finds another number, stop, list the tracked files with the plain command `git ls-files src/godot-game/core src/godot-game/game src/godot-game/multiplayer-abstractions`, and report the difference before measuring.

Masking: before any count, replace comments, string literals (regular, verbatim, interpolated with nested holes, raw), character literals and preprocessor lines with spaces, and keep every line break.

Definitions (they go into the method note, so apply them exactly):
- Lines of a file: its number of newline characters.
- Type declaration: the keyword `class`, `struct`, `interface`, `enum` or `record` (also `record struct` and `record class`) followed by a name. A keyword inside a generic constraint is not a declaration. The span of a declaration runs from its first line to the line of its closing brace, or to its semicolon when it has no body.
- Type identity: namespace, chain of containing type names, name and generic arity. A `partial` type declared in several files is one type: its lines are the sum of its spans and its files are counted.
- Nested type: a type declared inside another type's body. Level 1 is a direct child.
- Members of a type: fields, constants, properties, indexers, events, methods, constructors and operators declared directly in its body, over all parts. Nested types and enum values are not members and are counted separately.
- A nested type is used outside its container when the masked code of a scoped file that declares no part of the same top-level type contains the nested name qualified by its direct container's name as whole identifiers, or declares a using-alias to it, or has a `using static` for the container and uses the bare name as a whole identifier. Test code is outside the scope and is not counted.

Outputs in `.local/temp/structure-review/`:
- `metrics.json`: the raw data.
- `summary.md`, at most 220 lines, with these tables: check results (below); files, namespaces and subfolders per folder; file-name prefix groups (first PascalCase word, and first two words, for groups of at least 3 files) per project; files that import Godot per folder; accessibility of top-level types per project; files over 200, 400, 600 and 1000 lines, types over the same sizes by summed lines, and the 15 longest files with the type each holds; type totals by kind and nesting level; nested types by accessibility; nested types used outside their container (the total, and the 15 containers with the most nested types: container, files, nested count, used-outside count, lines); the 20 largest types by summed lines (name, folder, files, lines, lines without nested types, members, nested count); the 10 types with the most members; every multi-file partial type (name, parts, summed lines, base list of its declaration, and whether a `.tscn` under `src/godot-game/game` attaches a script file named after it); records (count, total lines, share of all scoped lines, median member count); occurrences of five named-argument call patterns on one-parameter library methods that you choose and name, for example `.Add(item:` and `Math.Min(val1:`; and for each review type the line offset of its first field or constant and of its first nested type from the type's first line.
- `outlines/` with one text file per review type, at most 80 lines each: files, summed lines and base list, then the members in source order (part file, line, access, kind, name, body length in lines) and the nested types (kind, access, lines, used outside or not). When a type has more than 60 members, list members of the same kind and access as names on one line.

Review set of ten top-level types for Task 2, chosen from the ranking by summed lines: first the two types with the most parts, then the two types with the most nested types, then the largest remaining types, with at most three types from `src/godot-game/game/inspection` so that core and `game/foundation` are covered. Print the set, the reason for each entry and each entry's file names in `summary.md`.

Checks the script prints at the top of `summary.md` and that make it exit with an error when one fails: brace depth is zero at the end of every file; no file has more than one top-level type (MA0048 is at error and the build passes, so a second one means a script error); no file has more than one namespace; the spans of a file's top-level types do not exceed its lines; every type closes at or after the line where it opens.

Step 3. Verify the script by hand on three files: one small file, `src/godot-game/core/RunItemActions.cs` (RESEARCH counted 17 nested types, 14 used outside) and one part of a multi-file type. Compare the script's nested-type list and member count with the declarations a targeted search finds. Where they differ, correct the script and run it again, at most three times. If a nested-type list, the file count or a type's summed lines still differs after the third run, stop and report both values, because the findings rest on them; leave any other metric that still differs off the page and list it in the handoff record. Then compare the totals with RESEARCH "Quick counts". A difference above 5 percent gets one line of explanation for the SUMMARY; the tree is the authority.

Step 4. Write `docs/code/structure-review.md` with the title, the opening paragraph and these sections of the skeleton, in skeleton order: `## What is bad` with `### Flat folders and one namespace per project`, `### Nested types used as a grouping device` and `### No limit on file or type size`, then `## How it was measured`. Follow the report rules. Leave out every other skeleton heading; Tasks 2 and 3 add them with their content.

Opening paragraph, four to six sentences: the page is a review the creator requested on 2026-12-07 (quick task 261207-shh); it is a dated report and not a rule authority, which the [code index](README.md) lists; it covers the game runtime C# in the three folders, with the measured file and line totals and the measured revision; tests, analyzers and tools were read only to evaluate the project's own rules; the aim is code that is easy to read and understand; the review changed no code and no rule, and the rule choices are the creator's.

`### Flat folders and one namespace per project` (creator's observation 1):
- One verdict sentence, then a table of folder, `.cs` files, namespaces and subfolders with C# files.
- The feature level lives in file-name prefixes: a table of the largest prefix groups per project with their file counts.
- The guidelines it conflicts with: namespaces organised around features (Framework Design Guidelines, names of namespaces; describe the template in words), a feature folder of five to fifteen closely related items (Steve Smith's MSDN Magazine article; say that it was written for web applications) and Godot's project organization page.
- The architectural effect: inside core every top-level type shares one namespace and the measured accessibility, so nothing separates camp, combat, inventory and snapshot code, and no boundary check between features is possible before sub-namespaces exist.
- No project rule asks for the flat layout: the [layout policy](../architecture/repository-layout.md) covers the workspace level only.

`### Nested types used as a grouping device` (creator's observation 2; RESEARCH Pitfall 1):
- The verdict: the observation holds in effect and not in letter. Every file has one top-level type, because MA0048 is at error in the [.editorconfig](../../.editorconfig) and passes; the other types are nested. Give the measured numbers of nested declarations and of files that hold them.
- A table of counts: total, by kind, by accessibility, level 1 and deeper, used outside their container. A second table of the eight containers with the most nested types: type, files, nested, used outside, lines.
- The guideline: the Framework Design Guidelines page on nested types, with its sentence on types referenced outside the containing type and its sentence on grouping. Say in one clause that its grouping sentence speaks of public nested types and these are internal or private, and that the page warns its content may be dated; the reading cost is the same.
- Why it happens: one top-level type per file (R-32) together with types internal unless registered (R-34) makes nesting the cheapest way to add a data type, an enum or a state record without a new file.
- No rule covers it: MA0048 checks top-level types only, as the passing build with these nested types shows (link its rule page), and CA1034 reports only externally visible nested types and exempts enums, so it would stay silent (link its rule page).
- Do not recommend MA0048 or SA1402: the rule is already enforced.

`### No limit on file or type size`:
- The verdict: no rule limits file length, type length or member count. SCR0006 limits a member body to 60 lines, so size shows as many members and many nested types.
- One table for the sizes 200, 400, 600 and 1000 lines: the files over each size with their share of the 186 files, and the types over each size by summed lines. One table of the ten largest types with parts summed, followed by the review types that are not among them: type, folder, files, lines, members, nested, and a mark on the review types. Task 2's review table gives no sizes and points here.
- `Type.Part.cs` files split one type over several files (MA0048 cuts the file name at the first dot). Give the number of multi-file types and say that the split hides a type's size from anyone who reads one file. Leave thresholds to `### Rules that are missing`.

`## How it was measured`, at most twelve lines: the scope and revision; that a throwaway script counted syntax without a compiler and was not kept; the definitions above in short form; that test code does not count as an outside user; the date.

Step 5. Add one row at the end of the table in `docs/code/README.md`, after the "Selecting proofs and interpreting results" row and before the blank line: the Need cell reads "Review of structure, code style and architecture: what is good, what is bad, what to improve (a dated report, not a rule authority)" and the other cell is `[Structure review](structure-review.md)` (CONTEXT "Report location"). Change no other line.

Step 6. Commit 1. Run `git add docs/code/structure-review.md docs/code/README.md`, then `git commit` with two `-m` arguments: the subject `docs(quick-261207-shh): add the structure, code style and architecture review` and the Co-Authored-By line from the session instructions. Then run the plain command `git diff --numstat origin/dev..HEAD -- docs/code/README.md`; it must show 1 added and 0 deleted lines.

Step 7. Re-derive the source inventory. Run `git status --porcelain`; it must list nothing outside `.planning/`. Run `node src/godot-game/tools/verification/ac08-bindings.cjs --write` and expect a line that starts with `WROTE ac08-bindings rows=719`. Run `git diff --stat`: only the two catalogs change. Run `git diff` on them: the change is one new `sources` row for the page (kind `outside-validator`, `sha256` null) and hash values (`sourceSetSha256`, `repositorySha256`). If a stage, a time limit or any other field changes, or the command refuses or fails, stop and report its exact output; never edit a catalog by hand. Commit 2: `git add src/godot-game/tools/verification/required-cases.json src/godot-game/tools/gameplay-checks/required-cases.json`, then `git commit` with the subject `chore(quick-261207-shh): re-derive the ac-08 source inventory for the review page` and the same Co-Authored-By line.

Step 8. Write `.local/temp/structure-review/handoff.md` for run B, which starts with an empty context; never stage it. It holds: the measured revision; the three hand comparisons with the number of correction runs and any metric left off the page; each difference from RESEARCH "Quick counts" with its line of explanation; any other fact where the tree differed from RESEARCH.md; the `WROTE` line, a one-line description of the catalog diff and the `--check` line.

Step 9. Run this task's verify command once with the longest timeout the tool allows, or as a background command. It runs the docs check group, which restores and builds the proof project first. A tool timeout is not a check result; never start a second docs run while one runs. If the group reports a documentation diagnostic for the page or the index row (`DOC_TARGET`, `DOC_ANCHOR`, `DOC_CASE`, `DOC_REFERENCE`, `DOC_ESCAPE`), correct the named line, commit the correction as its own commit and run the command again. If it fails for a reason this task did not cause, or cannot run here, claim no pass, change no test, runner or catalog, and stop: report the command, its exit status and its first error lines. Tasks 2 and 3 build on this proof. After a pass, append to the handoff record the docs group's PASS line, its exit status, the revision it tested (plain command `git rev-parse HEAD`) and any correction commit. Then stop: run A writes no SUMMARY and deletes nothing.
  </action>
  <verify>
    <automated>p=docs/code/structure-review.md && test -s .local/temp/structure-review/summary.md && test -s .local/temp/structure-review/handoff.md && test -f "$p" && test "$(grep -E '^#{1,6} ' "$p" | tr '\n' '|')" = '# Structure, code style and architecture review|## What is bad|### Flat folders and one namespace per project|### Nested types used as a grouping device|### No limit on file or type size|## How it was measured|' && for s in '[code index](README.md)' 'MA0048' 'KingdomZombies.Core' 'https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/nested-types' 'https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-namespaces' 'https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1034'; do grep -qF -- "$s" "$p" || { echo "page lacks: $s"; exit 1; }; done && grep -q '^| .* | \[Structure review\](structure-review\.md) |$' docs/code/README.md && grep -qF '[.editorconfig](../../.editorconfig)' docs/code/README.md && test "$(wc -l < docs/code/README.md)" -eq 22 && ! grep -UnE $'^```|\t|\r| $|\\]\\[|^ {0,3}\\[[^]]+\\]:' "$p" && test -z "$(tail -c1 "$p")" && grep -q '"path": "docs/code/structure-review.md"' src/godot-game/tools/verification/required-cases.json && out="$(node src/godot-game/tools/verification/ac08-bindings.cjs --check)" && printf '%s\n' "$out" && printf '%s\n' "$out" | grep -Eq '^PASS ac08-bindings [0-9a-f]{12} rows=719 checked=396 sourceStages=25 callers=6 ' && { docs="$(node src/godot-game/tools/verification/check.cjs --group docs 2>&1)"; code=$?; printf '%s\n' "$docs" | tail -n 40; test "$code" -eq 0; } && printf '%s\n' "$docs" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations'</automated>
  </verify>
  <done>The measuring script ran over 186 files with all its checks passing and its three hand comparisons agreeing within three correction runs, or a differing minor metric left off the page and recorded. The page exists with the opening paragraph, the three count-based findings and the method note, each number taken from the measuring run. The code index links the page with one new row and no other change. The two catalogs were rewritten by the tool, and `ac08-bindings.cjs --check` prints PASS with `rows=719 checked=396 sourceStages=25 callers=6`. The docs group printed `PASS N/N selected obligations` on the committed page. Two commits exist (docs, catalogs); nothing under `.planning/` or `.local/` is in them and nothing was pushed. The handoff record for run B exists and holds the docs group result.</done>
</task>

<task type="auto">
  <name>Task 2: Judge single responsibility by reading the ten review types</name>
  <precondition>Run B starts here with an empty context. `.local/temp/structure-review/` holds `handoff.md`, `summary.md` and `outlines/`; the plain command `git log --oneline origin/dev..HEAD` lists the docs commit and the catalogs commit of Task 1; `git status --porcelain` lists nothing outside `.planning/`; if any of these fails, stop and report.</precondition>
  <files>docs/code/structure-review.md</files>
  <read_first>
    - .local/temp/structure-review/handoff.md (what run A measured, compared and proved)
    - .local/temp/structure-review/summary.md (the review set, the multi-file partial table)
    - .local/temp/structure-review/outlines/ (one outline per review type)
    - .planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-RESEARCH.md (rows C1, C2, B2 and A7; assumption A4)
    - docs/code/structure-review.md (the page from Task 1)
  </read_first>
  <action>
Add `### Types with several responsibilities` to the page, between `### Nested types used as a grouping device` and `### No limit on file or type size` (creator's observation 3; CONTEXT "Depth of the improvement part").

Judge by reading the code, not by size. For each of the ten review types:
1. Read its outline. Group its members by reason to change, in Robert C. Martin's formulation: "Gather together the things that change for the same reasons. Separate those things that change for different reasons." A reason to change is a distinct source of change requests, for example a game rule, a save format, a screen layout or a network message.
2. Confirm the grouping by reading member bodies where a name does not show what the member does. Read at most 100 lines of bodies per type and 600 lines in total, and never a whole file over 400 lines.
3. Decide: several responsibilities, or one responsibility in a type that is only long or only a container of nested data types. Say which. A cohesive type is reported as cohesive; do not force a finding.

Write the section:
- Two or three sentences: the principle with its link (Martin, 2014) and the Framework Design Guidelines sentence that a type is a well-defined set of related members (type design page), then the scope of the verdict: how many of the ten types mix responsibilities, how many are cohesive but long, and that types outside the ten were not read. Do not extend the verdict to the whole code base.
- One table with one row per review type and these columns: type and folder; the responsibilities found, each with two to four member names as evidence; how it would split, as new type names with the feature folder each belongs to. Give no sizes: name the type table of `### No limit on file or type size`, which owns them. For a cohesive type the responsibilities cell says so and the split cell says what else helps, for example moving nested data types to their own files.
- Below the table, the node-script question (RESEARCH assumption A4): which multi-file partial types derive from a Godot type and whether a `.tscn` attaches any of them, from the multi-file table of `summary.md`. For each Godot-derived multi-file type find with one targeted search how it enters the scene tree. State the result in two or three sentences: a script attached in a scene keeps its class in a file of the same name (Godot C# basics page), where each multi-file Godot type is created, and whether the repository holds an attached script that is split over files. Claim that Godot accepts a multi-file attached script only when the repository shows one; otherwise say that it is unproven here and name the four attached scripts as the ones to keep in one `Type.cs` file each until a probe proves the split.

Keep the report rules: member names in code font, no source line numbers, no fenced block, no two adjacent bracket pairs, no fact that another section owns.

Run the fast gates of this task's verify command, then commit 3: `git add docs/code/structure-review.md`, then `git commit` with the subject `docs(quick-261207-shh): add single-responsibility findings to the structure review` and the Co-Authored-By line from the session instructions.
  </action>
  <verify>
    <automated>p=docs/code/structure-review.md && test -d .local/temp/structure-review/outlines && test -f "$p" && grep -qxF '### Types with several responsibilities' "$p" && for s in 'https://blog.cleancoder.com/uncle-bob/2014/05/08/SingleReponsibilityPrinciple.html' 'https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/type' 'https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_basics.html' '.tscn'; do grep -qF -- "$s" "$p" || { echo "page lacks: $s"; exit 1; }; done && rows="$(awk '/^### Types with several responsibilities$/{inside=1;next} /^##/{inside=0} inside' "$p" | grep -c '^| ')" && test "$rows" -ge 12 && test "$(grep -E '^#{1,6} ' "$p" | tr '\n' '|')" = '# Structure, code style and architecture review|## What is bad|### Flat folders and one namespace per project|### Nested types used as a grouping device|### Types with several responsibilities|### No limit on file or type size|## How it was measured|' && ! grep -UnE $'^```|\t|\r| $|\\]\\[|^ {0,3}\\[[^]]+\\]:' "$p" && test -z "$(tail -c1 "$p")" && out="$(node src/godot-game/tools/verification/ac08-bindings.cjs --check)" && printf '%s\n' "$out" | grep -Eq '^PASS ac08-bindings [0-9a-f]{12} rows=719 checked=396 sourceStages=25 callers=6 '</automated>
  </verify>
  <done>The page has the section `### Types with several responsibilities` in skeleton order. Its table has one row for each of the ten review types, with the responsibilities found by reading, member names as evidence and a proposed split, and cohesive types are reported as cohesive. The verdict states how many of the ten mix responsibilities and does not extend to unread types. The node-script question is answered from the repository. One commit added the section, and the source inventory still passes with `rows=719`.</done>
</task>

<task type="auto">
  <name>Task 3: Add the rule findings, what is good and the improvement plan; run the final checks and clean up</name>
  <files>docs/code/structure-review.md</files>
  <read_first>
    - .planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-RESEARCH.md (tables B, C, D and E, "The twelve custom analyzers", "Project rules the report will challenge", Pitfalls 2, 4 and 5, Assumptions A2 and A3, open question 1)
    - .local/temp/structure-review/handoff.md and .local/temp/structure-review/summary.md (prefix groups, Godot imports, records, named-argument counts, first-field offsets, the 15 longest files, the review set with its file names)
    - .editorconfig and src/godot-game/game/.editorconfig (once)
    - docs/architecture/boundaries.md (17 lines)
    - docs/code/structure-review.md (the page from Tasks 1 and 2)
    - docs/workflow/cleanup.md (the sections "Record evidence before deleting it" and "Cleanup command" only)
  </read_first>
  <action>
Complete the page to the full skeleton. Before stating a fact about a rule or a checker, confirm it with a targeted search in the named file; where the tree differs from RESEARCH.md, follow the tree and note the difference for the SUMMARY.

`## What is good`, placed before `## What is bad`: a table or a short list, each entry with its evidence and, where one exists, the guideline it meets.
- The three-project split follows the dependency rule and executable checks enforce it: core and multiplayer-abstractions reference no project and game references both. Link the [boundaries page](../architecture/boundaries.md) and Robert C. Martin's Clean Architecture article.
- The engine stays out of the game rules: the measured number of files that import Godot per project. Link Godot's node alternatives page.
- No autoload singleton exists (confirm in `src/godot-game/game/project.godot`). Link Godot's autoloads page.
- The build, not review, enforces the mainstream style: file-scoped namespaces, using order, four spaces, Allman braces, naming, `var` rules, sealed types and XML comments on public members agree with Microsoft's conventions and the Godot C# style guide. Name the one difference: the 120-column limit against the 100 that Godot suggests.
- One sentence that restates neither: two more enforced rules, one top-level type per file and the member body limit, are described where they fall short, in `### Nested types used as a grouping device` and `### No limit on file or type size`.

`### Project rules that hurt readability` (CONTEXT "The project's own rules"; RESEARCH table D and open question 1):
- SCR0001 first, as the strongest case: what the analyzer requires; a real excerpt of at most 8 consecutive lines copied exactly from a runtime file, in a `csharp` block and named by file and member (RESEARCH points at `src/godot-game/core/RunCampSites.cs`); Microsoft's position that named arguments serve ambiguous calls, with its link; the measured occurrences of the five patterns; the options and what each costs: keep it; narrow it (name an argument only when it is a literal or when adjacent parameters have the same type), shown as the same excerpt rewritten in a second `csharp` block; drop it; and that the rule was inherited from the LangProj register.
- One table for SCR0003, SCR0002, SCR0008 and SCR0009: what the rule requires, the mainstream position with its link, the cost measured here (records and their lines for SCR0003; the first-field offsets for SCR0008; line width together with named arguments for SCR0009), and a narrower option with what adopting it costs.
- Leave out the static-field naming rule and the null-forgiving rule; RESEARCH found no readability cost in them.

`### Rules that are missing` (RESEARCH tables A and C, Pitfalls 2 and 4): one table with the missing check, what it would catch here, its source, and its setting or mechanism with what adding it costs. Where a finding section owns a fact, the cell names that section.
- Nested types used outside their container, or a cap on nested types per type: a custom check. For what it would catch and why MA0048 and CA1034 do not cover it, name `### Nested types used as a grouping device`.
- Namespace matches folder: IDE0130 with `dotnet_style_namespace_match_folder`, its severity line and the two `CompilerVisibleProperty` items that command-line builds need. Give the folder-name facts of the SDK 10.0.404 probe: a single lowercase word folder with a PascalCase namespace segment is accepted, a snake_case folder forces a snake_case segment, and a kebab-case folder gets no diagnostic at all. Say that it was not tried on the real projects.
- File and type size limits: Microsoft publishes no threshold for file length, type length or member count. Give the NDepend numbers and the MA0051 numbers as tool defaults. For what a limit at each size would flag today, name the size table of `### No limit on file or type size`.
- CA1502, CA1505 and CA1506 with their documented defaults (cyclomatic complexity above 25; maintainability index below 10; class coupling of 95 for a type and 40 for other symbols), each with its link. Say that they are off by default in .NET 10, that `AnalysisLevel` `10.0-recommended` does not turn them on, that thresholds go in a `CodeMetricsConfig.txt` additional file, and that they were not tried here.

`## What to improve` (CONTEXT "Depth of the improvement part"; RESEARCH Pitfall 5), placed before `## How it was measured`:
- `### Order of work`: a numbered list in this order, each step with one reason for its place. First make the path-pinned checkers independent of file paths; then add folders and sub-namespaces; then enable IDE0130; then split types and move nested types used outside their container into their own files; then add the missing rules so the result stays. Under the first step, a table of the pins: `EngineAccessPolicy` (the folder, the single namespace and the not-nested condition it grants engine access by), `FoundationLinkedSources`, `required-cases.json`, `visibility-exemptions.json`, the `Compile Remove` item of the game project file, and the script paths in `.tscn` scenes. For each give what it pins and a count you re-counted with a targeted search; where the form of a pin makes a count unreliable, describe the pin without a number. Say that the pins should come from one manifest or from namespaces before any file moves. End the section with one sentence that names the two rule sections as the place of the rule options.
- `### Target folder trees`: one fenced `text` tree per runtime project (core, game, multiplayer-abstractions), built from the measured prefix groups. Each folder line gives the folder and its sub-namespace (for example `KingdomZombies.Core.Camp` in core and `KingdomZombies.Foundation.Camp` in game), and names the prefix groups it collects only where the folder name does not show them. Put no file counts in the trees; the prefix table of `### Flat folders and one namespace per project` owns them. Folder names are single lowercase words, for the reason in the IDE0130 row of `### Rules that are missing`. Aim at five to fifteen files per folder, and below a tree name each folder that would hold more and how it could divide. Keep `foundation`, `inspection` and `proofs` as the top level of game and add feature folders below them. For a project that needs no subfolders say so with its file count. Give no file-by-file move map.
- `### Types to split first`: a ranked list of five types from the review table. Each entry gives the type's file names (every part of a multi-file type) and one reason for its rank; name the review table for the rest. Then one line for each of the five longest files that holds none of those types: the file, its type and why it ranks lower.

Then finish in this order:
1. Check the whole page against the report rules: read it once for filler, repeated facts and sentences without a fact, and cut them. For each owner named in the report rules, confirm that no other section repeats its numbers or reasons. Confirm the length is between 180 and 420 lines.
2. Run the fast gates of this task's verify command, up to and excluding the cleanup test.
3. Commit 4: `git add docs/code/structure-review.md`, then `git commit` with the subject `docs(quick-261207-shh): add rule findings and the improvement plan to the structure review` and the Co-Authored-By line from the session instructions.
4. Start the SUMMARY with the measurement record before deleting anything, taken from `handoff.md` and `summary.md`: the measured revision, the script's definitions and check results, the key totals, the differences from RESEARCH "Quick counts", the review set and why each type is in it.
5. Delete the throwaway folder with the cleanup command, never by hand: first the dry run `node src/godot-game/tools/workspace-cleanup.cjs --path .local/temp/structure-review`, then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/temp/structure-review`. Record what it deleted and its free-space line. If it refuses or fails, report the entry and the error.
6. Run this task's verify command once on the committed content, with the longest timeout the tool allows or in the background. It runs the docs group, the runner group and the `rules.source-format` case, one after the other. For a documentation or format diagnostic on the page, correct the named line, commit the correction as its own commit and run the command again. For a failure this task did not cause, or a check that cannot run here, claim no pass, change no test, runner or catalog, and record the command, its exit status and its first error lines under the SUMMARY heading `Checks not run or failing`, naming the must_haves truth that stays unproven.
7. Stop the build servers the checks started, under the project isolation, in one command: `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && dotnet build-server shutdown`.
8. Run the plain commands `git status --porcelain`, `git log --oneline origin/dev..HEAD` and `git diff --stat origin/dev..HEAD` and record their output. Leave the runner reports under `.local/runs/verification/` in place; the orchestrator's task-end cleanup removes them.
  </action>
  <verify>
    <automated>p=docs/code/structure-review.md && test -f "$p" && test "$(grep -E '^#{1,6} ' "$p" | tr '\n' '|')" = '# Structure, code style and architecture review|## What is good|## What is bad|### Flat folders and one namespace per project|### Nested types used as a grouping device|### Types with several responsibilities|### No limit on file or type size|### Project rules that hurt readability|### Rules that are missing|## What to improve|### Order of work|### Target folder trees|### Types to split first|## How it was measured|' && for s in 'SCR0001' 'SCR0003' 'SCR0002' 'SCR0008' 'SCR0009' 'IDE0130' 'dotnet_style_namespace_match_folder' 'CompilerVisibleProperty' 'CA1502' 'CA1505' 'CA1506' 'CodeMetricsConfig.txt' 'EngineAccessPolicy' 'FoundationLinkedSources' 'required-cases.json' 'visibility-exemptions.json' 'Compile Remove' 'KingdomZombies.Core.' 'KingdomZombies.Foundation.' 'https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0130' 'https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1502' 'https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1505' 'https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1506' 'https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments' 'https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html' 'https://docs.godotengine.org/en/4.7/tutorials/best_practices/project_organization.html' 'https://www.ndepend.com/default-rules/NDepend-Rules-Explorer.html?ruleid=ND1000'; do grep -qF -- "$s" "$p" || { echo "page lacks: $s"; exit 1; }; done && grep -qi 'tool default' "$p" && test "$(grep -c '^```csharp$' "$p")" -ge 2 && test "$(grep -c '^```text$' "$p")" -ge 3 && test "$(grep -n -m1 '^```csharp$' "$p" | cut -d: -f1)" -gt "$(grep -n -m1 '^### Project rules that hurt readability$' "$p" | cut -d: -f1)" && lines="$(grep -c '' "$p")" && test "$lines" -ge 180 && test "$lines" -le 420 && ! grep -Eiq 'sonar|cockburn' "$p" && node -e 'const fs=require("fs"),path=require("path").posix;const bad=[];for(const page of process.argv.slice(1)){let bytes;try{bytes=fs.readFileSync(page)}catch(error){bad.push(page+": missing");continue}if(bytes[0]===0xEF&&bytes[1]===0xBB&&bytes[2]===0xBF)bad.push(page+": BOM");let text;try{text=new TextDecoder("utf-8",{fatal:true}).decode(bytes)}catch(error){bad.push(page+": invalid UTF-8");continue}text.split("\n").forEach((line,index)=>{if(/[\r\t]/.test(line))bad.push(page+":"+(index+1)+": CR or tab");if(/ $/.test(line))bad.push(page+":"+(index+1)+": trailing space");if(/(^|[^A-Za-z])[A-Za-z]:[\\\/][A-Za-z]/.test(line))bad.push(page+":"+(index+1)+": machine path")});if(!text.endsWith("\n"))bad.push(page+": no final newline");let fence=null;const source=text.split("\n").map(line=>{const trimmed=line.trimStart();if(trimmed.startsWith("```")||trimmed.startsWith("~~~")){const marker=trimmed.slice(0,3);fence=fence===null?marker:fence===marker?null:fence;return""}return fence===null?line:""}).join("\n");if(/^ {0,3}\[[^\]\n]+\]:\s*\S+/m.test(source))bad.push(page+": reference definition line");for(const match of source.matchAll(/\[[^\]\n]+\]\[[^\]\n]*\]/g))bad.push(page+": bracket pair read as a reference link: "+match[0]);for(const match of source.matchAll(/\[[^\]\n]*\]\((<[^>\n]+>|[^)\n]+)\)/g)){const url=match[1].trim().replace(/^<|>$/g,"");if(/^(https?|mailto):/.test(url))continue;if(/[\\:?]/.test(url)||url.startsWith("//")){bad.push(page+": url "+url);continue}const file=decodeURIComponent(url.split("#")[0]);if(!file)continue;const target=file.startsWith("/")?file.slice(1):path.normalize(path.join(path.dirname(page),file));let folder=".",found=!/^\.(claude|codex|agents|local|planning)\//.test(target);for(const part of target.split("/")){if(!found)break;found=fs.existsSync(folder)&&fs.statSync(folder).isDirectory()&&fs.readdirSync(folder).includes(part);folder+="/"+part}if(!found)bad.push(page+" -> "+url)}}if(bad.length){console.error(bad.join("\n"));process.exit(1)}console.log("format and links ok")' "$p" docs/code/README.md && node -e 'const fs=require("fs");const page=fs.readFileSync(process.argv[1],"utf8");const block=/^```csharp\n([\s\S]*?)^```$/m.exec(page);if(!block){console.error("no csharp block");process.exit(1)}let code="";const walk=folder=>{for(const entry of fs.readdirSync(folder,{withFileTypes:true})){if(entry.isDirectory()){if(!["bin","obj",".godot"].includes(entry.name))walk(folder+"/"+entry.name)}else if(entry.name.endsWith(".cs"))code+=fs.readFileSync(folder+"/"+entry.name,"utf8")+"\n"}};["src/godot-game/core","src/godot-game/game","src/godot-game/multiplayer-abstractions"].forEach(walk);const lines=block[1].split("\n").map(line=>line.trim()).filter(Boolean);const missing=lines.filter(line=>!code.includes(line));if(!lines.length||lines.length>8||missing.length){console.error("the first csharp block must be 1 to 8 real lines; not found: "+missing.join(" | "));process.exit(1)}console.log("excerpt is real: "+lines.length+" lines")' "$p" && node -e 'const fs=require("fs");const page=fs.readFileSync(process.argv[1],"utf8"),research=fs.readFileSync(process.argv[2],"utf8");const urls=[...new Set((page.match(/https?:\/\/[^\s)>\]|`]+/g)||[]).map(url=>url.replace(/[.,;:]+$/,"")))];const unknown=urls.filter(url=>!research.includes(url));if(urls.length<Number(process.argv[3])||unknown.length){console.error("urls="+urls.length+" not in the research: "+unknown.join(" "));process.exit(1)}console.log("external urls ok: "+urls.length)' "$p" .planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-RESEARCH.md 14 && test ! -e .local/temp/structure-review && out="$(node src/godot-game/tools/verification/ac08-bindings.cjs --check)" && printf '%s\n' "$out" && printf '%s\n' "$out" | grep -Eq '^PASS ac08-bindings [0-9a-f]{12} rows=719 checked=396 sourceStages=25 callers=6 ' && { docs="$(node src/godot-game/tools/verification/check.cjs --group docs 2>&1)"; code=$?; printf '%s\n' "$docs" | tail -n 40; test "$code" -eq 0; } && printf '%s\n' "$docs" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations' && { runner="$(node src/godot-game/tools/verification/check.cjs --group runner 2>&1)"; code=$?; printf '%s\n' "$runner" | tail -n 20; test "$code" -eq 0; } && printf '%s\n' "$runner" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations' && { format="$(node src/godot-game/tools/verification/check.cjs --case rules.source-format 2>&1)"; code=$?; printf '%s\n' "$format" | tail -n 20; test "$code" -eq 0; } && printf '%s\n' "$format" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations'</automated>
  </verify>
  <done>The page has the full skeleton in order and is between 180 and 420 lines. It lists what is good with evidence, challenges SCR0001 with a real excerpt and a narrowed alternative and SCR0003, SCR0002, SCR0008 and SCR0009 in one table, names the four missing checks with their sources and caveats, and gives the order of work with the re-counted path pins, three target folder trees with sub-namespaces and five types to split first with their file names. Each rule's options and their cost stand in its rule section only. Every external URL on the page is in RESEARCH.md and no unconfirmed source is cited. The docs group, the runner group and the `rules.source-format` case passed on the committed content, or the SUMMARY names the failing check and claims no pass. The SUMMARY lists the selected groups this plan did not run, with their commands. `ac08-bindings.cjs --check` prints PASS with `rows=719`. The folder `.local/temp/structure-review` is deleted through the cleanup command, the build servers are stopped, and `git diff --stat origin/dev..HEAD` lists only the four files of `files_modified`.</done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| report text -> the creator's restructuring decisions | Later refactoring and rule changes will be planned from this page |
| RESEARCH.md and web guidelines -> report text | Quoted guidance and thresholds enter a tracked page as authority |
| executor -> verification catalogs | Two catalogs are rewritten and bind the Phase 1 rule suite |
| executor -> tracked source | The task has write access to code, rules and configuration it must not change |
| runtime source text -> measuring script and executor | Source files, comments and strings are read as input |

## STRIDE Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-261207-shh-01 | Tampering | Wrong or copied numbers in the report steering refactoring work | medium | mitigate | Task 1 re-measures with stated definitions, five script checks that stop the run, three hand comparisons and a comparison with RESEARCH; the report rules forbid any number that was not measured in this plan; `## How it was measured` states the method |
| T-261207-shh-02 | Spoofing | Vendor defaults or unconfirmed sources presented as standards | medium | mitigate | The report rules allow only URLs confirmed in RESEARCH.md and require the tool-default label; Task 3's source-URL gate rejects any URL absent from RESEARCH.md and its absence gate rejects the two unconfirmed source names |
| T-261207-shh-03 | Tampering | Hand-edited or partly derived ac-08 catalogs | medium | mitigate | Task 1 writes them only with `ac08-bindings.cjs --write` on a clean tree, inspects the diff for anything beyond one row and hash values, commits them alone and runs `--check`; Tasks 2 and 3 run `--check` again |
| T-261207-shh-04 | Elevation of privilege | The executor changing code, rules, analyzers or configuration, pushing or opening a pull request | medium | mitigate | The objective limits forbid it; commits stage four named paths only; Task 3 step 8 records `git diff --stat origin/dev..HEAD`, which must list only the four files of `files_modified` |
| T-261207-shh-05 | Information disclosure | Machine paths or personal details in the tracked page or the SUMMARY | low | mitigate | The format-and-links gate rejects drive-letter paths on the page; the script and its output stay under the ignored `.local/temp/structure-review/` and are deleted in Task 3; the plan makes no network request |
| T-261207-shh-06 | Spoofing | Text in source comments or strings read as instructions | low | mitigate | The measuring script masks comments and strings before counting and never runs project code; the executor treats everything read from source files as data |
| T-261207-shh-07 | Denial of service | Throwaway output left in ignored folders, or a deletion outside the task folder | low | mitigate | One output folder only; Task 3 deletes it with `workspace-cleanup.cjs --apply --path`, which refuses entries outside `.local/runs` and `.local/temp`; its gate tests that the folder is gone |
| T-261207-shh-08 | Repudiation | A check group that the branch selects is left unrun and read as covered | medium | mitigate | The context table names every selected group with who runs it and the command; the SUMMARY copies it with a result column and claims no pass for a group this plan did not run |
| T-261207-shh-SC | Tampering | npm/pip/cargo installs | low | accept | The plan installs no package; the measuring script uses Node built-in modules only, so no legitimacy checkpoint is needed |
</threat_model>

<verification>
Run from the checkout root after the three tasks. Task 1's and Task 2's verify commands test the throwaway folder, which exists only until Task 3 step 5; after that step use the checks below.
- Task 3's verify command passed once on the committed content: the heading comparison, the required rule names and URLs, the excerpt gate, the source-URL gate, `ac08-bindings.cjs --check` with `rows=719 checked=396 sourceStages=25 callers=6`, `check.cjs --group docs`, `check.cjs --group runner` and `check.cjs --case rules.source-format`, each with `PASS N/N selected obligations`. If one of these checks could not run, the SUMMARY says so under `Checks not run or failing` and no pass is claimed.
- The SUMMARY's check-group table marks the selected groups this plan did not run, each with its command. They are the orchestrator's before the pull request; this plan's result claims nothing for them.
- Plain command `git log --oneline origin/dev..HEAD`: the docs commit, the catalogs commit, the single-responsibility commit and the rules commit, plus any correction commit.
- Plain command `git diff --stat origin/dev..HEAD`: only `docs/code/structure-review.md`, `docs/code/README.md` and the two catalogs.
- Plain command `git status --porcelain`: only entries under `.planning/`.
- Spot checks for the verifier, because the measuring script is deleted: count the tracked `.cs` files of one folder with a plain `git ls-files` command and compare with the page's folder table; compare the line count of the longest file on the page with `wc -l`; for one container in the nested-types table, find its nested declarations with a targeted search and compare the count.
- Read-through for the verifier (prose has no executable check): the page states a verdict for each of the creator's three observations; the "several classes per file" finding names nested types and recommends no rule that is already enforced; the review table judges responsibilities from members, not from size; vendor numbers carry the tool-default label; no section repeats numbers or reasons that another section owns (rule options and costs, prefix file counts, type sizes); no proposal removes the inspection hub; no file-by-file move map exists.
</verification>

<success_criteria>
- The creator can open `docs/code/README.md`, follow one link and read a dense report with three parts: what is good, what is bad, what to improve.
- Each of the three observations has a measured verdict; the improvement part has an order of work, three target trees with sub-namespaces and the types to split first.
- The project's own rules are challenged in both directions, with every rule change left to the creator.
- Every external guideline on the page has a URL that RESEARCH.md confirmed.
- The branch differs from `origin/dev` only in the page, one index row and the two tool-written catalogs; the source inventory, the docs group, the runner group and the format case pass, or the gap is reported exactly. The selected groups this plan does not run are listed for the orchestrator with their commands.
- The throwaway folder is gone and nothing was pushed.
</success_criteria>

<output>
Create `.planning/quick/261207-shh-analyze-project-structure-code-style-and/261207-shh-SUMMARY.md` when done, and do not commit it. Include:
- Each commit hash with its subject, and the list of changed files.
- The measurement record written before cleanup: measured revision, the script's definitions, its check results, the key totals, the differences from RESEARCH "Quick counts" with one line of explanation each, the review set and why each type is in it, and the answer to the node-script question.
- A table that maps each locked decision of CONTEXT.md ("Scope", "Depth of the improvement part", "The project's own rules", "Report location", "Report content") to the page section that meets it, and one line per Claude's Discretion item with the choice made.
- Facts where the tree differed from RESEARCH.md.
- The `WROTE` line, a one-line description of the catalog diff and every `--check` line.
- A **Check groups** table: the five rows of "Check groups this branch selects" with one more column. For a group this plan ran, the column holds the PASS line, the exit status and the tested revision (Task 1's docs run from `handoff.md`, Task 3's runs from its verify command). For the others it holds `not run by this plan` beside the command. Add the `rules.source-format` result as its own line. A plan check that failed or could not run goes under `Checks not run or failing`.
- The cleanup result: what was deleted, its free-space line, and what remains for the orchestrator's task-end cleanup (the runner reports under `.local/runs/verification/`).
- A **How to reproduce** list of the exact commands from the checkout root, for the orchestrator's pull request description.
- Notes for the pull request description: the two catalogs changed only through `ac08-bindings.cjs --write`, because a new tracked page adds a row to the ac-08 source inventory; the report changes no rule and leaves every rule decision to the creator; the measuring script was a throwaway and its method is in the page's last section; the check groups that the branch selects and this plan did not run.
</output>
