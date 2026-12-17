# Quick Task 261217-wdh: Focused first run (new step 4) and retiring backlog 999.6 - Research

**Researched:** 2026-12-17
**Domain:** Documentation edit (`docs/workflow/local-testing.md` phase workflow), roadmap backlog removal
**Confidence:** HIGH (every claim below comes from files read in this worktree this session)

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- The focused run becomes a **new step 4** with two sub-steps; old steps 4–7 become 5–8.
- **4a:** run the tests without a game window (headless checks and unit/pure tests) that relate to the code the phase changed or added, and the new or changed tests themselves.
- **4b:** run the selected game-window cases that are new or changed in the phase, in their run groups, with the review file.
- Fix and rerun in step 4 until every step 4 case passes or each remaining failure has a recorded cause.
- If a fix made during step 4 changes code that an already-passed step 4 case covers, rerun that case in step 4. Step 4 ends only when every step 4 case passes on the current code.
- Steps 1 and 2 stay unchanged: no game window opens before the phase is implemented and reviewed.
- The first run of the selected set (new step 5) **skips the cases that already passed in step 4**; it runs the rest of the selected set.
- New step 8 (old 7): after repairs, the final pass first runs the cases affected by the repairs; only when those pass does it run all the other selected cases (the step 4 cases included).
- The rule "when the initial selected-set run passes without repairs, it already supplies the final pass" must be restated so it stays correct now that the first full run skips step 4 cases (step 4 passes plus a clean full run together supply the final pass).
- Do **not** add a dated amendment paragraph. Edit the workflow text directly.
- Existing references to step numbers (the 2026-11-28 D-49 amendment's "Where step 4 …" and the 2026-11-30 amendment's "The amended passages are step 6") must point at the right step after renumbering, in `local-testing.md` and anywhere else in the repository that cites these steps.
- Delete the whole `### Phase 999.6` section from `.planning/ROADMAP.md`. Do not renumber other backlog items.

### Claude's Discretion
- Exact wording of steps 4, 4a, 4b, 5 and 8 and of the "no repairs" paragraph, in the document's existing plain style.
- How "related to the changed code" is phrased for 4a, reusing the selection vocabulary already in the document (new or changed cases, affected regressions, verification group inputs).

### Deferred Ideas (OUT OF SCOPE)
- None listed. Every other part of 999.6 (notably its part (2), running earlier phases' no-window checks during step 1) is discarded, not deferred.
</user_constraints>

## Summary

Only **two live step-number references** exist outside dated records, and both are inside `local-testing.md` itself (amendment paragraphs at lines 7 and 9). No tool, test, README, AGENTS.md, PROJECT.md, REQUIREMENTS.md or STATE.md cites a numbered step of the phase workflow. The only other live citation is the 999.6 roadmap text, which is being deleted. "999.6" appears nowhere else except dated quick-task records.

The documentation checker (`docs` group, `DocumentationValidator`) checks links, anchors, UTF-8 and required pages of owned documents, which include `docs/**` and `.planning/ROADMAP.md`. It has no list-numbering, line-length or wording lint. The `#phase-workflow` anchor that `unattended-decisions.md:91` links to must survive, so keep the `## Phase workflow` heading unchanged.

One operational gap matters for planning. `docs/workflow/shared-game-tests.md` "Phase-end procedure" (lines 19–25) is the command-level copy of the same workflow. Its step 2 runs `--phase-end --review FILE` as the first window run, and the runner has no option to exclude cases. Left unedited, it contradicts the new step 4/5 order.

**Primary recommendation:** Edit `local-testing.md` lines 13–21 (new step 4 with 4a/4b as a nested list, renumber, rewrite step 8 and the no-repairs paragraph), fix the two amendment references (line 7 "step 4"→"step 5", line 9 "step 6"→"step 7"), delete ROADMAP lines 783–792, and make a minimal matching edit to `shared-game-tests.md` step 2/4. Run `node src/godot-game/tools/verification/check.cjs --group docs`.

## 1. Step-number references (complete inventory)

Search covered `docs/`, `AGENTS.md`, `README.md`, `specs/`, top-level `.planning/*.md` and `config.json`, `src/**` (tools `.cjs`, tests, catalog JSON) and project `.claude/`. The `.claude`/`.codex` hits are GSD framework internals with their own "Step N" text, unrelated. Patterns used: `step(s) N`, `repair cycle`, `final selected-set`, `selected-set`, `phase-workflow`, `local-testing`.

| File:line | Exact text | Action |
|---|---|---|
| `docs/workflow/local-testing.md:5` | "The amended passages are step 1, the Critical definition, …" | **No change**: step 1 stays step 1 [VERIFIED: local-testing.md:5] |
| `docs/workflow/local-testing.md:7` | "Where step 4 or the Critical definition below names more participants, this amendment governs." | **Change to step 5**. The participant rule ("For multiplayer, one group may require a host and several guests … Do not reduce required participants") is in old step 4 → new step 5 [VERIFIED: local-testing.md:7,16] |
| `docs/workflow/local-testing.md:9` | "The amended passages are step 6 and the first evidence paragraph." | **Change to step 7**. The superseded-payload cleanup sentence is in old step 6 → new step 7 [VERIFIED: local-testing.md:9,18] |
| `docs/workflow/local-testing.md:16–19` | list items `4.`–`7.` | **Renumber to 5.–8.** Insert new `4.` after line 15 |
| `docs/workflow/local-testing.md:19` | "If this final pass finds another problem, repeat the repair cycle and final selected-set pass." | Rewrite as new step 8 (affected first, then the rest). "repair cycle" keeps meaning step 7 |
| `docs/workflow/local-testing.md:21` | "When the initial selected-set run passes without repairs, it already supplies the final selected-set pass; do not launch it again merely to duplicate the result." | **Rewrite** (locked decision): step 4 passes plus a clean step 5 run supply the final pass |
| `docs/workflow/local-testing.md:76` | "Link initial, focused repair and final selected-set runs in the record by their recorded identities …" | **Recommended**: add the step 4 focused runs to the runs that are linked (no number cited today) |
| `docs/workflow/unattended-decisions.md:91` | "Fix it in the phase through the [repair cycle](local-testing.md#phase-workflow)." | No change. No number, and the anchor survives if the `## Phase workflow` heading is kept |
| `AGENTS.md:22` | "Local test selection, saved scenarios, run grouping, and the phase repair cycle" | No change (no number) |
| `.planning/ROADMAP.md:783–792` | `### Phase 999.6 …` section (cites "step 3", "step 6", "steps 1 and 2", "step 1") | **Delete whole section** |
| `.planning/ROADMAP.md:867` (999.17) | "(3) `local-testing.md:33` says \"the runner's declared inputs\" …" | Leave (another backlog item; out of scope). Its line reference drifts after the insertion. The quoted phrase is already absent from line 33 ("A verification group is an affected regression only when the phase branch changed an input that this group declares."), so it is already stale |
| `.planning/STATE.md:39` | "On 2026-12-07 07-31 Task 4 steps 2 to 6 ran" | Historical (plan task steps, not workflow steps). No change |
| `docs/workflow/engine-defects.md:74` | "The Phase 7 full selected-set run, Run 10 …" | Historical record. No change |
| `src/godot-game/**` hits (`Steps 1 000 ms`, `step 180000`, `Step 0.125s`) | game-simulation steps | Unrelated |
| `src/godot-game/tools/game-tests/catalog.json:902` | `"procedure": "docs/workflow/local-testing.md#phase-11-nightly-full-regression-testing"` | No change. `existingProcedure` (catalog.cjs:442–456) checks only that the file exists, not the anchor, and that heading is untouched anyway |
| `src/godot-game/tools/lan-checks/check.cjs:37` | `inputManifest` includes `'docs/workflow/local-testing.md'` | No text change. Editing the file changes the legacy `lan-checks` input hash. That route is already blocked by the stale Phase 3 review (backlog 999.16), and the `game-tests` route is unaffected |
| `.planning/phases/**`, `.planning/quick/**` (522 files match the broad patterns) | dated phase and quick records | **Must NOT change** |

**Summaries without step numbers** (all say "collect failures, batch repairs, check failures, then rerun the entire selected set"): `PROJECT.md:5`, `REQUIREMENTS.md:5`, `ROADMAP.md:16`, `verification.md:5,13`, `ai-collaboration.md:53`, `pre-phase5-testing.md:5`, `lan-foundation-checks.md:54`. They stay true under the new rules, because step 8 still reruns the entire selected set after repairs. They do not mention the focused step, but they cite no step number, so leave them alone. `lan-foundation-checks.md:54` "An initially clean full selected run already supplies that pass" is slightly imprecise now but is a Phase 3 page. Leave it.

**Operational procedure that does conflict:** `docs/workflow/shared-game-tests.md:19–25` "Phase-end procedure" [VERIFIED: read lines 1–36]:
- Step 2: "Run `--phase-end --review FILE`." This is the first window run, and it runs the whole selection.
- Step 4: "When those checks pass, run the complete reduced selection once on the repaired, reviewed commit. An initial clean run needs no duplicate launch."

The runner's modes are `'list', 'pr', 'full', 'phase-end', 'case', 'group', 'tier', 'failed'`, plus `base`, `review` and `phase` [VERIFIED: game-tests/check.cjs:18,23]. There is no exclude or skip option, so "skip step 4 passes" can only be done with `--case ID[,ID] --review FILE` (table row line 13). Recommendation: in the same edit, make step 2 point to the new local-testing step 4 (focused `--case … --review FILE` runs) before the rest of the selection, and make step 4 match new step 8. See Open Question 1.

## 2. Documentation checks

- **Checker:** `src/godot-game/tests/verification/DocumentationValidator.cs` with `DocumentationLinks.cs` and `DocumentationAnchors.cs`. `IsOwned` (lines 87–96) covers `.planning/ROADMAP.md`, `.planning/STATE.md` and every `docs/` path, so **both edited files are checked** [VERIFIED: DocumentationValidator.cs:87-96,137-150].
- **Diagnostics that can fire:** `DOC_ANCHOR <file:line> <target>#<anchor>` (DocumentationLinks.cs:109–112), broken target links, `DOC_UTF8`, `DOC_COLLISION`, `DOC_REQUIRED`/`DOC_EMPTY` (required pages only; `local-testing.md` is not in `Authored`). Anchors are heading slugs: lowercase, punctuation except `_`/`-` removed, whitespace → `-` (DocumentationAnchors.cs:22–29). So `shared-game-tests.md#phase-end-procedure`, `cleanup.md#during-a-task` and `local-testing.md#phase-workflow` resolve. Link targets must be **tracked** files (`ReadTrackedPaths`). Do not link to the uncommitted quick folder.
- **No** list-numbering, line-length, heading-style or wording lint exists for Markdown. The 120-character limit applies to C# only.
- **Run locally (D-11 rule: "Planning/prose-only changes use focused docs and consistency checks", verification.md:42):**
  `node src/godot-game/tools/verification/check.cjs --group docs` (restores and builds the test project first; docs floor is 40 cases, check.cjs:23). Optional broader: `node src/godot-game/tools/game-tests/check.cjs --pr` (its `basic.repository` runs the `Check=repository` tests, including `ac-10.complete`).
- **Catalog impact:** the `docs` verification group's declared inputs are `DocumentationFixture.cs`, `DocumentationValidator.cs`, `docs/code/README.md`, `docs/architecture/README.md` (catalog.cjs:71–72). This edit selects no verification group at a phase end.
- **Removing 999.6:** the GSD parser does not count backlog items (`gsd-tools roadmap analyze` returns 12 phases, none numbered 999.x), so deletion is safe. No `.planning/phases/999*` folder exists. "999.6" occurs only at `ROADMAP.md:783` plus dated records (`261207-jye-SUMMARY.md:113`, `261207-kwt-CONTEXT.md:12`, `261207-kwt-RESEARCH.md:38`) and this task's CONTEXT. Those records stay. `lan-checks/revisions.cjs:6` treats `ROADMAP.md` as metadata and does not parse it. Exact deletion: lines 783–792 (heading through the blank line after `- [ ] TBD …`), so `### Phase 999.5` is followed by one blank line and then `### Phase 999.7`.

## 3. Vocabulary to reuse (from local-testing.md)

- Step 1 (line 13): "Builds, analyzers, pure tests, repository checks and other checks without a real game window"; "each task runs its own pure tests and each plan runs the headless groups it touched".
- Selection (lines 27–29): "Every new or changed case in the phase"; "Every regression affected by the implementation or its repairs … including consumers, transitive dependencies and shared inputs".
- Groups (line 33): "A verification group is an affected regression only when the phase branch changed an input that this group declares."
- Grouping: "game-run groups" (line 15), "declared compatible groups" (line 19), "A pure/build case declares that it needs no game window" (line 68).
- Repair: "the repair cycle", "focused repair checks", "final selected-set pass", "final regression pass".
- "Review file": local-testing.md never defines it. Link it as "the code review file ([shared game tests](shared-game-tests.md#phase-end-procedure))". That page step 1 defines the local JSON verdict file with `revision`, `reviewer`, `status`.

Suggested 4a phrasing: "Run the checks without a game window for the new or changed code: the new or changed pure tests and headless cases, the affected regressions among them, and the verification groups whose inputs changed."

## Recommended shape (discretion areas)

- Format 4a/4b as a nested bullet list under item 4 (indented `   - **4a.** …`). Markdown would render a nested ordered list as 1./2., not a/b.
- Step 4 body: fix and rerun "as step 7 describes". That inherits batching and superseded-payload cleanup. Add the locked rerun-on-covered-code rule. 4b should say its cases run in their game-run groups "as step 5 describes", so the D-49 two-player amendment (now "step 5") also governs them.
- Step 5 opens with: run the rest of the selected set, skipping the cases that passed in step 4. Then keep old step 4's text unchanged.
- Step 8: "rerun the entire selected scenario set on the repaired build: first the cases the repairs affect; when they pass, all other selected cases, the step 4 cases included." Replace "Prefer one game run" with "Use as few game runs as practical", because the two-part order rules out a single run. Keep "combining earlier passes with focused repair results alone does not replace it".
- No-repairs paragraph: when step 5 passes without repairs, the step 4 passes and the step 5 run together supply the final selected-set pass, provided both ran on the same build. Do not launch the set again. Keep the closing sentence about builds and game-window runs.

## Common Pitfalls

1. **Breaking `#phase-workflow`:** renaming the `## Phase workflow` heading breaks `unattended-decisions.md:91` (`DOC_ANCHOR`).
2. **"Prefer one game run" left in step 8:** this contradicts "affected first, then the rest".
3. **Recorded-cause failures in step 4:** a case that ends step 4 failing with a recorded cause did not pass. Read literally, step 5 runs it again (it is not among the "cases that already passed"). See Open Question 2.
4. **Same-build condition:** the combined final pass (step 4 + step 5) is valid only if no code changed between them. Line 80 says "every selected case is executed afresh" and evidence is "the tested commit" (line 78). State the same-build condition so skipping is not read as evidence reuse.
5. **Editing historical records:** dated `.planning/phases/**` and `.planning/quick/**` files must stay unchanged.
6. **Adding an amendment paragraph:** forbidden by the locked decision. Edit the steps in place, and do not add a dated note to lines 3–9.
7. **ROADMAP blank lines:** leave exactly one blank line between the 999.5 and 999.7 sections.

## Project Constraints (from AGENTS.md / memory)

- Work only in the worktree. Quick task branch `feature/261217-wdh-focused-first-run`. Finish with the [workspace cleanup rules](docs/workflow/cleanup.md).
- Docs must describe actual behavior (code-review.md:24). Plain declarative style, short sentences, no dated amendment note (CONTEXT).
- The STATE quick-task row must link the SUMMARY file, not the folder: a folder link fails `basic.repository` (user memory).
- There is no separate Markdown style guide in `docs/` (searched `docs/**`, AGENTS.md, README.md; no CLAUDE.md exists).

## Validation Architecture

| Property | Value |
|---|---|
| Framework | xUnit documentation cases run by `src/godot-game/tools/verification/check.cjs` |
| Quick run | `node src/godot-game/tools/verification/check.cjs --group docs` |
| Full (PR-level) | `node src/godot-game/tools/game-tests/check.cjs --pr` |
| Manual checks | grep `step [4-8]` in `docs/workflow/local-testing.md` and confirm each points at the right content. Grep `999.6` in `.planning/ROADMAP.md` and expect 0 hits |

No Wave 0 gaps: the existing docs checks cover link and anchor integrity, and nothing new needs a test.

## Environment Availability

| Dependency | Available | Version |
|---|---|---|
| node | yes | v24.22.1 |
| dotnet SDK | yes | 10.0.404 |

## Security Domain

Docs-only change: no code, input handling or secrets. ASVS categories do not apply.

## Assumptions Log

| # | Claim | Risk if wrong |
|---|---|---|
| A1 | The creator wants `shared-game-tests.md` Phase-end procedure aligned in this task (not named in CONTEXT) | Low. If not wanted, leave it and record the inconsistency as a follow-up |

## Open Questions

1. **Align `shared-game-tests.md` Phase-end procedure?** It is outside CONTEXT's named files, but it is the procedure agents actually run, and it contradicts the new order. Recommendation: make a minimal edit to steps 2 and 4 that points to local-testing steps 4–8 and uses `--case ID[,ID] --review FILE` for the focused and remaining runs. The creator's stated goal is that "next agents get a full correct steps".
2. **Step 4 cases that end with a recorded-cause failure:** literally, step 5 runs them again. The alternative is to carry them straight into step 6's collected failures. Recommendation: follow the literal locked wording (step 5 skips only the cases that passed in step 4).

## Sources (all read this session)
- `docs/workflow/local-testing.md` (whole file), `docs/workflow/shared-game-tests.md:1-36`, `docs/workflow/verification.md:5-44`, `docs/workflow/unattended-decisions.md:91`
- `.planning/ROADMAP.md:740-873`, CONTEXT.md, top-level PROJECT/REQUIREMENTS/STATE grep lines
- `src/godot-game/tests/verification/DocumentationValidator.cs`, `DocumentationAnchors.cs`, `DocumentationTests.cs:12-53`
- `src/godot-game/tools/game-tests/catalog.cjs:66-75,438-456`, `game-tests/check.cjs:17-37,125-158`, `verification/check.cjs:12-23`, `lan-checks/check.cjs:37`, `lan-checks/revisions.cjs:4-9`
- `gsd-tools roadmap analyze` output (12 phases, no 999.x)
