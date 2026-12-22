# Quick Task 261221-lnw: Fix backlog 999.1 and 999.17 and remove 999.13, all in one PR - Context

**Gathered:** 2026-12-21
**Status:** Ready for planning
**Branch:** `feature/261221-lnw-backlog-cleanup` (worktree `D:/GitWorktrees/KingdomZombies/kz-261221-lnw-backlog-cleanup`), one pull request into `dev`.

<domain>
## Task Boundary

Three roadmap backlog items in `.planning/ROADMAP.md` (section `## Backlog`), delivered in one pull request:

- **999.1** Rename phase-named identifiers (widened, see below).
- **999.17** Small wording and documentation leftovers of the structure refactor (items 1-7; item 4 moves out, see below).
- **999.13** Remove the retired entry from the roadmap.

This task edits `.planning/ROADMAP.md` on purpose (the backlog itself is the subject), unlike an ordinary quick task.

</domain>

<decisions>
## Implementation Decisions

### Rename scope (999.1) - creator decision
- Rename **every** delivery-phase number in identifiers, not only the 999.1 list: `Phase1.cs`/`Phase1.tscn`, the `KingdomZombies.Phase1.Tests` project, all `PHASE1_`..`PHASE5_` and `KZ_PHASE4_` environment variables, the `phase1`/`phase2`/`phase3` case families, `phase06`/`phase07` scenario files and case IDs (for example `phase07.lan.purchase`), the `Phase4 Windows inspection` export preset, the Linux VM user `phase1` and its markers (`PHASE1_LOCAL_LINUX_READY`, instance id), and any other code, test, case-ID, env-var or current-documentation name that carries a phase number.
- Keep as written: the handling of legacy `.phaseN/` folders (`workspace-migrate.cjs`, `workspace-cleanup.cjs`, `workspace-paths.cjs` and their tests and docs, which must still recognise those old folders), and historical records under `.planning/phases/` and `.planning/quick/` (past plans, summaries, reviews). Planning records describe the past and are not rewritten.
- Renaming changes test fully qualified names and case IDs across the registers (catalogs, required-cases, selections). Rebind them in the same change so every register, catalog and guard stays consistent.

### Naming scheme (999.1) - creator decision
- Name by purpose under one `KZ_` prefix for environment variables. Examples: `PHASE3_ROLE` -> `KZ_LAN_ROLE`, `PHASE1_NONCE` -> a proof-purpose name, `Phase1.cs` -> a name for what the scene does (for example `ProofScene`), `phase3` cases -> `lan`, the test project -> a purpose name such as `KingdomZombies.Verification.Tests`. Research proposes the full mapping; it must avoid collisions and keep names unambiguous.

### 999.17 item 4 (lost expectedDiagnostic cross-check) - creator decision
- **Out of this PR.** Moved to a new single backlog item together with the analyzer-replacement review (below). Do not change `ProofProtocol.Record` or the analyzer tests here.

### New backlog item - creator decision
- Add one new backlog entry (next free number, 999.18) to `.planning/ROADMAP.md`: "Review the custom analyzers against ready-made rules and restore the diagnostic-label check". Content:
  - Review each of the fifteen SCR analyzers against existing rules. Findings from 2026-12-21 research: close replacements exist for SCR0006 BodyLength (Meziantou MA0051, installed but switched off), SCR0007 LineLength (Roslynator RCS0056 with `roslynator_max_line_length`), SCR0004 RegionDirective (StyleCop SA1124), SCR0010 UsingOrder (StyleCop SA1208/SA1210 family), SCR0008 MemberOrder (StyleCop SA1201/SA1202 with `elementOrder`), SCR0011 ThisQualification (IDE0003; the `.editorconfig` comment says it is not reported at build, unverified on the current SDK). Partial: SCR0005 NullForgiving (Nullable.Extended.Analyzer NX0001 allows justified uses), SCR0015 NestedType (CA1034 only public), SCR0013 SizeLimit (Sonar S104/S1448), SCR0002 BodyComment (SA1108, NoCommentsAnalyzer), SCR0001 NamedArgument (RequireNamedArgs, posseth.NamedArguments). None: SCR0003 PrimaryConstructor, SCR0009 ContinuationIndent, SCR0012 LocalNewDeclaration, SCR0014 PartialType. Decide per rule whether to replace it (dropping its code and tests) or keep it; weigh behaviour differences and the cost of adding StyleCop or Sonar.
  - Restore or consciously drop the `expectedDiagnostic` cross-check lost in 261208-1vt (former 999.17 item 4, REVIEW-114 LO-02): option A, `ProofProtocol.Record` takes the expected ID and fails on mismatch; option B, accept the gap and make sure no doc says the runner checks the label. For the rules that stay custom.

### 999.17 item 7 (P1-P4 hub judgments) - creator decision
- Close as superseded: later rendered runs (PRs 29-32) exercised the hub since. Record the closure in the 261208-1vt record (`261208-1vt-RENDERED.md`) with that reason.

### 999.17 item 6 - confirmed
- `docs/code/engine-generated-spans.json` does not exist on `origin/dev` (checked 2026-12-21). Retire 999.2 and 999.4 by removing their entries.

### Roadmap backlog edits
- Remove the entries 999.1, 999.17 (done here), 999.13 (retired), 999.2 and 999.4 (retired by 999.17 item 6). Fix any link elsewhere that points at a removed entry. Leave 999.3, 999.5, 999.7, 999.11, 999.12, 999.14, 999.15 untouched.

### Claude's Discretion
- 999.17 item 1: reword TEST-09 in `REQUIREMENTS.md` to describe the mechanism that exists now (keep it ticked if the current mechanism satisfies it), noting the reword date.
- 999.17 item 2: document the 90 s default case limit of `check.cjs`; make `--timeout-ms` and `--inputs` clearly fixture-only (hide from help or reject outside tests, whichever is smaller and keeps the fixtures working).
- 999.17 item 3: correct `docs/workflow/local-testing.md:33` to say selection is per group.
- 999.17 item 5: `PROJECT.md` "twelve custom analyzers" -> fifteen.
- Exact new names, as long as they follow the purpose scheme.
- Research open points D1-D4 (orchestrator took the research defaults on 2026-12-21; report them to the creator in the PR):
  - D1: keep the `Phase06_E###` / `Phase07_E###` edge-test method prefixes. They are keys into the phase SPEC edge tables (history), and `edge-check.cjs` depends on them.
  - D2: keep the file names `phase4-layout-integration.md` and `pre-phase5-testing.md`, which 29 history files link to.
  - D3: in the kept backlog entries 999.3 and 999.14, swap in only the renamed identifiers.
  - D4: REQUIREMENTS completion citations stay as quotes of the history record; update only forward-looking text.
  - Keep the asset logical paths `tools/phase4/` and `production/phase4/`, which are stable identities inside hash-pinned content, and the history keys `selected.phase2`/`phase3` read from `03-SELECTION.json`.
- Verification: build after each plan. Run one full test pass at the end: the strict build, the verification groups, tier 2 headless, the driver node tests and the rebind gates. Add one focused rendered run of only the groups that read rendered-only variables (`KZ_SOLO_*` and the capture/input variables), because a static check alone does not prove them. Check free space first, as cleanup.md requires.

</decisions>

<specifics>
## Specific Ideas

- The "ù" title note in the 999.13 text is not a defect (console code page); removing the entry loses nothing that is not already in quick task 261218-h68.
- Tests run once at the end (creator preference): build after each plan, one full relevant test run at verification.
- No game build unless the creator asks.

</specifics>

<canonical_refs>
## Canonical References

- `.planning/ROADMAP.md` `## Backlog` (999.1, 999.2, 999.4, 999.13, 999.17)
- `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-REVIEW-114.md` (LO-02, LO-05, LO-06)
- `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-RENDERED.md`
- `docs/workflow/ai-collaboration.md` (branch and PR rules), `docs/workflow/cleanup.md` (task-end cleanup, PR "How to reproduce" section)
- `docs/workflow/local-testing.md` (test inputs, run groups)

</canonical_refs>
