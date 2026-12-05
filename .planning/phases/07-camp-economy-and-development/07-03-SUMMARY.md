---
phase: 07-camp-economy-and-development
plan: "03"
subsystem: content-text
tags: [txt-01, txt-02, copy, d-22, d-23, foundation, asset-bindings, tier-1, tier-2]

requires:
  - phase: 04-asset-production
    provides: "text-data.cjs generator (COPY, TYPES, catalogRows, --author), TXT-01/TXT-02 catalogs, text-data pack and the asset-bindings cascade"
  - phase: 06-survivors-inventory-and-combat
    provides: "RunDefinitions strict JSON reader pattern, FoundationAppearanceAssets guarded res:// reader, EngineAccessPolicy _presenters"
provides:
  - "165 typed camp.* rows in TXT-01 (digest 9c892eb9…bbe521) with TXT-02 replacement text; 12 count-governed rows carry zero/one/other forms"
  - "FoundationCampCopy (engine-free): Parse(catalog, TXT-01|TXT-02), RequiredIds (177), Text, Format, SurvivorName, nested Argument (Integer, Number, Label, Countdown)"
  - "FoundationCampCopy.Load(MainThreadGateway): guarded packaged-text loader, registered presenter tuple"
  - "Rebound text-pack, compatibility, delivery, asset-pipeline module and pack-index bindings (asset-bindings --check PASS modules=423 valid=180)"
affects: [07-05, 07-09, 07-13, 07-18, 07-24, 07-25, 07-30, 07-31]

actuals:
  tokens: 99000
  tasks: 4
  commits: 5
plan_head_before: 7c202de9ffb4b913035452d10d1b1fe911df3aff
plan_head_after: b666cb074db6543f4e2cf4178452d79d4b79b7dd

tech-stack:
  added: []
  patterns:
    - "Camp copy rows live in text-data.cjs CAMP_COPY and reach en.json/expanded.json only through --author"
    - "UI text is FoundationCampCopy.Format(id, typed Arguments); single-pass substitution, ordinal IDs, no partial text on any error"
    - "Engine-free reader linked into the proof project; the Godot res:// loader is a separate partial registered as a presenter"

key-files:
  created:
    - src/godot-game/game/foundation/FoundationCampCopy.cs
    - src/godot-game/game/foundation/FoundationCampCopy.Load.cs
    - src/godot-game/tests/verification/Phase07CampCopyTests.cs
  modified:
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - src/godot-game/game/content/text/en.json
    - src/godot-game/game/content/text/expanded.json
    - src/godot-game/game/content/packs/text-data.json
    - src/godot-game/game/content/packs/compatibility.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/tools/asset-pipeline/required-cases.json
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs

key-decisions:
  - "07-03: Argument exposes Whole (long), Real (double) and Content (string?) because the factory names Integer/Number/Label/Countdown cannot also be property names"
  - "07-03: the sentence join applies to any substituted value ending in '.', which in practice is only a text label (UA-12)"
  - "07-03: a plural row must declare count as integer; otherwise Format rejects with CAMP_COPY_ARGUMENT <id> count"

patterns-established:
  - "A missing camp string is added to CAMP_COPY and rederived through --author and the binding chain, never hard-coded"

requirements-completed: []

coverage:
  - id: D1
    description: "Every Copywriting Contract string is a typed TXT-01 row with TXT-02 text; count rows carry plural forms"
    verification:
      - kind: integration
        ref: "node -e catalog check -> 522 165 12 11 0 9c892eb9eebf866e7047fd1fef63bfeb92045c3fcdd4db98f969841530bbe521"
        status: pass
      - kind: integration
        ref: "check.cjs --case asset-pipeline.text.catalog (c9a9f43f)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Engine-free reader parses, formats with UI-SPEC quantity rules under any culture, selects plurals and rejects malformed input atomically"
    verification:
      - kind: unit
        ref: "Phase07CampCopyTests (10 of 10)"
        status: pass
      - kind: unit
        ref: "check.cjs --pr (9d63cfdf): basic.pure 259 passed, 0 failed"
        status: pass
    human_judgment: false
  - id: D3
    description: "Guarded packaged loader registered and accepted by the engine source policy"
    verification:
      - kind: integration
        ref: "verification/check.cjs --case engine.source-policy (600bbb2f)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Content binding chain rederived; text, data and camp-layout asset cases pass; AC-42 documentation half confirmed"
    verification:
      - kind: integration
        ref: "asset-bindings.cjs --check -> PASS asset-bindings modules=423 valid=180"
        status: pass
      - kind: integration
        ref: "check.cjs asset cases (f86200f8): 6 PASS, content.census PYTHON_PIN environment failure only"
        status: pass
      - kind: integration
        ref: "AC-42 documentation check -> 4603 0 0 true"
        status: pass
    human_judgment: false

duration: 22min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 03: Camp Copy Catalog Summary

**All 165 camp strings of the 07-UI-SPEC Copywriting Contract, including `Survivor {ordinal}` (D-22), are now typed TXT-01 rows with TXT-02 replacement text. They are written only by `text-data.cjs --author`. The engine-free `FoundationCampCopy` parses the packaged catalog strictly. It formats rows with invariant integers, truncated hundredths, rounded-up `m:ss` countdowns, verbatim labels and zero/one/other plural forms. Every defect is rejected with a `CAMP_COPY_*` code and never yields partial text. A guarded `Load(MainThreadGateway)` reads `res://content/text/en.json`, and the asset binding cascade is rebound.**

## Performance

- Duration: about 22 min (start 11:14Z, end 11:36Z)
- Tasks: 4 of 4
- Files: 3 created, 11 modified

## Accomplishments

- **Tracer (Task 1, c561120).** `CAMP_COPY`, `CAMP_SOURCE`, `CAMP_DERIVED` and `ordinal:'integer'` were added to the generator. `--author` produced the first camp row. `FoundationCampCopy.Parse` has these checks:
  - size 1..2 MiB
  - strict UTF-8
  - JSON depth 16
  - unique properties
  - exact TXT-01/TXT-02 header identity
  - row shape
  - ordinal-unique IDs
  - placeholder equality with the text and every plural form
  - required rows

  `SurvivorName(12)` returns `Survivor 12`. The reader is linked into the proof project and into `FoundationLinkedSources.Paths`, as the orchestrator amendment requires.
- **Catalog (Task 2, a7ce3b9).** All 165 camp rows, 32 new `TYPES` names and the 11 derived rows with the 07-CONTEXT source. A `camp.` + `{count}` plural branch was added. The six anonymous `source.*` rows (`Stash` and the five job labels) merged into `camp.tab.stash` and `camp.role.*`.
- **Reader completion (Task 3, 4fc34e2).**
  - `RequiredIds` lists 177 IDs.
  - New argument factories: `Number` (decimal truncation, `0.##` invariant), `Label` (verbatim) and `Countdown` (ceil seconds, `m:ss`).
  - `Format` selects the plural form from `count`, and the sentence join gives UA-12 a single period. `Text` returns plain rows.
  - The `Load` partial was added, and its presenter tuple is registered in `EngineAccessPolicy._presenters`.
- **Bindings (Task 4, fb508c5 and b666cb0).** The text-pack hash `dd0451d6…86da21` was carried to compatibility and delivery, one line each. Then `asset-bindings.cjs --write` ran on the clean tree and rewrote three files. It fixed the stale `check.cjs` module hash from c012a6c, `e0f032ea…` → `10e3e155…` in 10 rows, and updated the `text-data.cjs` module hash in 29 rows.

## FoundationCampCopy API (for consumers)

Namespace `KingdomZombies.Foundation`, `internal sealed partial class FoundationCampCopy`:
- `MaximumBytes` (2 097 152) and `CatalogPath` (`content/text/en.json`).
- `RequiredIds` (177).
- `Parse(ReadOnlySpan<byte> catalog, string catalogId)` and `Load(MainThreadGateway gateway)`.
- `Text(string id)`, `Format(string id, params ReadOnlySpan<Argument> arguments)` and `SurvivorName(long ordinal)`.
- Nested `Argument` (a readonly record struct) has the factories `Integer(name, long)`, `Number(name, double)`, `Label(name, string)` and `Countdown(name, long milliseconds)`.

Call style: `copy.Format(id: "camp.food.sell", arguments: [Argument.Integer(name: "count", value: 4), Argument.Label(name: "food", value: "Berries"), Argument.Integer(name: "proceeds", value: 8)])`.

Error codes:
- `CAMP_COPY_SIZE`, `_ENCODING`, `_JSON`, `_IDENTITY`, `_ROW <index>`, `_DUPLICATE <id>`, `_PLACEHOLDER <id>`, `_PLURAL <id>`, `_MISSING <id>`
- `_ARGUMENT <id> <name>` and `_TYPE <id> <name>`
- the loader codes `_RESOURCE_SIZE` and `_RESOURCE_READ`

## Gate values (before → after)

| Check | Before (7c202de) | After |
| --- | --- | --- |
| In-process `validateCatalog` | `"strings":363`, `packagedDocumentationBytes` 2669521 | Task 1: `"strings":364`, 2669521. Task 2: 522 strings |
| Task 2 catalog check | `363 0 0 0 6 e3b0c442…b855` | `522 165 12 11 0 9c892eb9eebf866e7047fd1fef63bfeb92045c3fcdd4db98f969841530bbe521` |
| `grep -c '"id": "camp.survivor.name"'` en.json / expanded.json | 0 / 0 | 1 / 1 |
| `grep -cF` the stale-sale text in en.json | 0 | 4 (en.json carries the text and its three plural forms) |
| `grep -cF '"text": "Opening camp…"'` and `'"text": "Day {day} · Night in {remaining}"'` | 0, 0 | 1, 1 |
| `grep -cF '07-camp-economy-and-development/07-UI-SPEC.md'` en.json | 0 | 165 |
| `grep -c 'FoundationCampCopy.cs'` test csproj | 0 | 1 |
| `grep -c 'FoundationCampCopy.Load.cs'` test csproj | 0 | 0 |
| `grep -cE "^using (Godot\|KingdomZombies\.Core)"` FoundationCampCopy.cs | (no file) | 0 |
| `grep -c "gateway.RequireThread();"` Load.cs | (no file) | 1 |
| `grep -c "FoundationCampCopy.Load.cs\|KingdomZombies.Foundation"` EngineAccessPolicy.cs | 0 | 1 |
| `git diff --quiet da29629 -- docs/content/fields.md` | 0 | 0, byte-identical after every `--author` |
| `asset-bindings.cjs --check` | `FAIL … check.cjs stale moduleSha256` | `PASS asset-bindings modules=423 valid=180` |
| AC-42 documentation check | `4603 0 0 true` | `4603 0 0 true` |
| Re-author reproducibility (`git status --porcelain -- src/godot-game/game/content docs/content`) | — | empty |
| Inspection, UI, config, schema and compatibility diff since da29629 | empty | empty |

## Commands and outcomes

All reports are under `.local/runs/`.

| Command | Run | Result |
| --- | --- | --- |
| `game-tests/check.cjs --case basic.strict-build`, Task 1 red | b3c530b7 | FAIL: `FoundationCampCopy` missing (expected red) |
| same, Task 1 green | fccdd43c | PASS 1/1 |
| same, Task 3 red | 63a2c76f | FAIL: `Argument.Number` and `Argument.Label` missing (expected red) |
| same, Task 3 green | 68f020c5 | PASS 1/1 |
| `--filter-class *Phase07CampCopyTests` | — | Task 1: total 2, failed 0. Task 2: total 2, failed 0. Task 3: total 10, failed 0 |
| `game-tests/check.cjs --tier 1` | 461a8708 (Task 1), adae72e8 (Task 3) | PASS 1/1. basic.pure ran 251 tests, then more after Task 3, all passing |
| `verification/check.cjs --case engine.source-policy` | 600bbb2f | PASS 1/1 selected obligations |
| Tier-2 asset cases, one invocation | f86200f8 | `FAIL 6/7`. PASS: text.catalog (c9a9f43f), text.compatibility (0a629c7c), text.support-catalog (c635782a), data.economy (5bc128b1), data.world (94fce8f3), layouts.camp (a3f494c9). content.census (24ce2e7e) fails only with `PYTHON_PIN missing C:/Users/User/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`, the tolerated environment pin. |
| `game-tests/check.cjs --pr` | 9d63cfdf | exit 0, PASS 4/4. basic.pure: 259 passed, 0 failed |

Free space before the heavy step: 122.1 GiB on the checkout drive and 12.9 GiB on the profile drive.

Cleanup: these were deleted with `workspace-cleanup.cjs --apply --path`:
- `cache`, `home`, `http-cache`, `packages` and `temp` under layouts.camp a3f494c9;
- the same five folders under census 24ce2e7e/current-publication-controls;
- `imported-game` under the `--pr` headless run.

All reports are kept. No game window was opened, and no rendered group ran.

## Deviations from Plan

**1. [Rule 3 - Blocking] `PHASE1_ROOT` for the direct DLL runs**
- Found during: Task 1.
- Issue: the plan's bare `dotnet …Phase1.Tests.dll --filter-class` command resolves `ProofProtocol.Root` to the bin folder, so every file-reading test fails with `DirectoryNotFoundException`.
- Fix: the focused runs set `PHASE1_ROOT` to the worktree root. The delivered runners (`check.cjs --tier 1` and `--pr`) set the root themselves. No file changed.

**2. [Recorded drift, owned by 07-30] R-67.positive proof-project hash**
- Issue: the planned csproj link changes the proof-project bytes. `SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions` (R-67.positive) is a verification case, not Tier 1. It now fails on `docs/code/generated-callsite-adaptations.json` `phase1-baseline-mtp` `sourceInputs[0].sha256`, which expects the old `5ced3273…`.
- Its `CheckLinkedOwnership` half passes: the `FoundationLinkedSources.Paths` set equals the `<Compile Include>` set, as the orchestrator amendment requires.
- 07-30 commit C2 owns this rebind. The plan forbids binding `--write` modes other than `asset-bindings`.
- Recorded in `.planning/WINDOWS.md`. `--pr` and basic.pure pass.

**3. [Rule 2 - Correctness] Extra rejection proofs**
- `Format` on a row with an undeliverable type (`hub.loading` `{id}` is `content-id`) throws `CAMP_COPY_TYPE`.
- A number that overflows `decimal` (1e300) throws `CAMP_COPY_ARGUMENT`.
- Both are covered by `Format_InvalidArguments_RejectWithoutPartialText`.

**Total deviations:** 3, none of them architectural. **Impact:** none on the planned API or content.

## Known Stubs

None. The class has no consumer yet by design. 07-09 composes it.

## Threat model

- **T-07-11:** strict parse plus `Parse_MalformedCatalog_RejectsAtomically` (11 variants).
- **T-07-12:** the 2 MiB cap is checked on the file length and on the bytes, and depth is capped at 16.
- **T-07-13:** single-pass substitution, verbatim labels and ordinal IDs (`Format_LabelValues_InsertVerbatimInOnePass`).
- **T-07-14:** `--author` reproducibility, scripted one-line pin carries, `--write` committed alone, `--check` PASS, and the stale `check.cjs` hash declared and fixed.
- **T-07-15:** the guard is the first statement, the presenter tuple is exact, and `engine.source-policy` passes.
- No new network or auth surface.

## Hand-offs

- **07-05:** derive the D-22 ordinal from the stable survivor ID. Then either call `SurvivorName(ordinal)` or project the ordinal for the client to format. The ordinal must be ≥ 1.
- **07-09:** as the first Phase 7 writer of `FoundationRoot.cs`, construct the copy with `FoundationCampCopy.Load(gateway)` at composition time. The clock, hint and HUD rows are `camp.clock.*`, `camp.hint.*` and `camp.hud.*`. Countdowns use `Argument.Countdown(name: "remaining", milliseconds: …)`.
- **07-13:** owns `camp.tab.*`, `camp.close`, `camp.site.close`, `camp.pending.*` and `camp.access.*`. Use `FoundationCampCopy.Parse(bytes of expanded.json, "TXT-02")` for long-text layout proofs (UIC-23).
- **07-18:** owns `camp.people.*`, `camp.role.*`, `camp.activity.*`, `camp.guard.refuge`, `camp.survivor.name`, `camp.food.*`, `camp.money.need` and `camp.success.recruit|job`. Labels are inserted verbatim (UIC-24).
- **07-24:** owns `camp.order.*`, `camp.orders.*`, `camp.site.*`, `camp.work.*`, `camp.explain.*`, `camp.wait.*`, `camp.blocked.*`, `camp.structure.*`, `camp.side.*`, `camp.action.*`, `camp.error.*` and `camp.success.order|tier|repair`. Tier names come from `structure.{main,wall,tower}-{1,2,3}.name`.
- **07-25:** owns `camp.cue.*`.
- **All UI plans:** a missing string goes back into `CAMP_COPY` in `text-data.cjs` and through `--author` and the binding chain (pins, then `asset-bindings --write`). Never hard-code English.
- **07-30:** rebind the new C# files, `EngineAccessPolicy.cs` and the proof project through `current-replay.cjs` and `ac08-bindings.cjs`. The `phase1-baseline-mtp` csproj pin (C2) also clears the R-67.positive drift above.
- **07-31:** add the `content.census` `PYTHON_PIN` environment failure to the declared known pre-existing failures. Expect the Phase 4 asset rows that this content change reselects (D-23).
- ECON-02 and NPC-03 only contribute here and are not marked complete. Their owners are 07-06 and 07-14.

## Self-Check: PASSED

- Created files exist: FoundationCampCopy.cs, FoundationCampCopy.Load.cs and Phase07CampCopyTests.cs.
- Commits c561120, a7ce3b9, 4fc34e2, fb508c5 and b666cb0 are ancestors of HEAD, and `git rev-list --count 7c202de..b666cb0` is 5.
- The working tree was clean after the Task 4 re-author check.
