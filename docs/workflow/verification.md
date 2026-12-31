# Verification

For pull-request, focused and phase-end testing, see the [shared game test commands](shared-game-tests.md).

**Every phase follows the creator's 2026-11-15 [local testing strategy](local-testing.md), effective immediately.** Implement the whole phase, review/fix its code, then use grouped development-OS-only 1280×720 game runs without a VM. Select all active Critical cases plus every new/changed case and affected regression. First run the tests of new or changed code without a window, then the new/changed game-window cases, then the rest of the selected set. Collect failures, batch repairs, check failed/blocked/newly affected cases, then rerun the entire selected set on the repaired build, the repair-affected cases first. Every phase saves AI-readable scenarios with importance and ordered run groups. Phase 11 introduces nightly full testing; reduced selection starts now. This supersedes older complete-catalog closure, VM, extra-local-resolution and failed-only carry-forward rules.

**Current Phase 1 closure boundary (creator instruction, 2026-11-14):** The [one-time exception](../../.planning/phases/01-code-rules-and-documentation/01-CLOSURE-EXCEPTION.md) accepts the recorded complete Windows baseline plus actual focused Linux strict/native/rule/state/graph evidence without a host restart. The narrow GODOT_LINUXBSD test correction passed separately on both OSes. A complete Linux suite, its original graph capacity failure and fourteen individually unreviewed human components remain explicit [follow-ups](../../.planning/phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md), not passes. Historical evidence limits remain explicit; current routine local verification does not require a VM.

## Shared test policy

The [shared commands](shared-game-tests.md) list the active catalog, run the three tiers and choose the reduced phase-end set. The pull-request workflow runs the strict build with analyzers, repository and catalog checks, one pure test process, and one headless solo game on both Windows and Ubuntu. The cached PR target is about ten minutes per operating system. Rendered inspection, four-process LAN, inherited rule proofs and coverage have their own selections. Every test and case reads only the inputs the [fresh-clone rule](local-testing.md#test-inputs-on-a-fresh-clone) allows.

The phase-end run compares source with `origin/dev` and includes the fixed Critical set, new or changed cases, and their affected consumers. An unknown change blocks selection. After review, use the development OS at 1280×720 and reconcile every selected result and omission. Repair batches use fresh focused runs followed by the full reduced selection. Record visual judgments against the current native captures.

Each execution owns its report, revision, inputs and artifacts. Preserve the reports of earlier attempts through [task cleanup](cleanup.md) and keep exact outcomes and replay steps of every attempt in the phase record. During the task, delete only the bulky payload of superseded attempts, such as export copies and imported projects, as [workspace cleanup](cleanup.md#during-a-task) describes (amendment of 2026-11-30 requested by the creator, quick task 261130-nzg). The accepted Phase 5 timings and reproduction commands are in the [Phase 5 verification record](../../.planning/phases/05-ci-and-repeatable-game-testing/05-VERIFICATION.md). Phase 11 owns validation of evidence reuse, full hosted execution, coverage certification and the remaining inherited review-bound checks under TEST-12.

## Existing Phase 1 Commands and Evidence

The delivered [LAN foundation commands](lan-foundation-checks.md) add exact Phase 3 selection, no-window native/runner proofs, saved G0–G4 scenarios and source-bound post-review Windows 1280×720 execution. Their independent catalog and saved selection preserve all inherited source IDs, current omissions and image-review obligations. Headless or synthetic-driver results receive no rendered or physical-input credit; actual rendered feasibility remains separate until executed.

Use [setup](setup.md) for prerequisites and isolated tool configuration. Run from the checkout root on Windows PowerShell or Linux. The [runner](../../src/godot-game/tools/verification/check.cjs) finds its cases in the built test assembly: each test method carries `[Trait("Case", id)]` and its class carries `[Trait("Group", name)]`. `--list` prints the cases found in the last build, so it needs a built assembly. A run restores and builds first, runs each selected case alone with a fresh proof record, and requires exact fresh results and actual subject evidence. No list of test names or ids lives in a second file. The `basic.repository` case of the shared runner selects the tests tagged `[Trait("Check", "repository")]` the same way and requires at least two of them, so a lost or mistyped `Check` trait fails.

Discovery reads one unfiltered listing of the assembly and fails before any case is selected when the case set is not the intended one. `--list` applies the same checks.

- `DISCOVERY_GROUP`: a test has a `Case` trait and no `Group` trait.
- `DISCOVERY_CASE`: a test of a `Group` class has no `Case` trait. A test that carries a `Check` or a `Tier` trait is exempt, because a basic check (`basic.repository` or `basic.pure`) runs it.
- `DISCOVERY_CATALOG`: a group name has no catalog row, or a catalog group has no case.
- `DISCOVERY_FLOOR`: a group holds fewer cases than its floor.

The seven floors, one for each of the six groups and one for `control`, are the constant `FLOORS` in the runner. Lower a floor only in the change that removes cases, and raise it when cases are added. A test with neither trait is not a runner case, and only the floor of its group notices a case that lost both traits. The runner compares group names with the keys of `FLOORS`. The shared [catalog](../../src/godot-game/tools/game-tests/catalog.cjs) fails to load with `CATALOG_VERIFICATION_GROUPS` when its six `verification.<group>` rows, those keys and the `Group` traits in the test sources name different groups.

`basic.repository` fails with `TEST_WITHOUT_ROW` and names each test method that no active catalog row runs. Give a test without sockets and processes `Trait("Tier", "1")`, so `basic.pure` runs it. Give any other test a verification `Group` and `Case`, or name it in a row.

| Need | Command |
| --- | --- |
| List the cases found in the built test assembly with their groups | `node src/godot-game/tools/verification/check.cjs --list` |
| Focused feedback while editing documentation | `node src/godot-game/tools/verification/check.cjs --group docs` |
| Focused code, state, engine, pin or runner feedback | `node src/godot-game/tools/verification/check.cjs --group rules` (or `state`, `engine`, `pins`, `runner`) |
| Canonical navigation tracer | `node src/godot-game/tools/verification/check.cjs --case docs.navigation` |
| Portable documentation contract | `node src/godot-game/tools/verification/check.cjs --case docs.portable` |
| Every grouped case (the explicit `control` fixtures of the runner's own tests are never part of it) | `node src/godot-game/tools/verification/check.cjs --all` |
| Setup check: raw toolchain and engine compatibility; needs Godot through `KZ_GODOT` or `godot` on `PATH` ([setup](setup.md#godot)) | `node src/godot-game/tools/verification/bootstrap.cjs --probe engine` |

Every selected case runs in its own test process under the xUnit option `--timeout 150s`, inside a 152-second outer limit that stops the process. The options `--timeout-ms` and `--inputs` exist only for the runner's own fixtures, which set `KZ_PROOF_MUTATION`, so the runner rejects them otherwise.

The original two-local-OS/VM policy is superseded for routine local testing by the current strategy above. Hosted full-workflow compatibility and distinct release procedures retain their own actual-evidence requirements. Planning/prose-only changes use focused docs and consistency checks (D-11). Failures, skips, empty execution selection, stale evidence and missing results remain failures. Groups are `pins`, `runner`, `rules`, `state`, `engine` and `docs`.

Selection uses the traits of the tests, never implementation status or prior results. `--case id` and `--cases id,id` take exact ids, `--group name` takes one group, `--all` takes every grouped case; one selector at a time, and `--list` can stand alone. An unknown id, an empty selection, a missing trait, a duplicate id, a group below its floor, a group without a catalog row and every failure before the cases are selected (tool pins, restore, build, discovery) fail the run; the last kind is published as one failure with id `selection`. Unresolved selected cases fail. The certification cases that Phase 11 owns under TEST-12 have no declaration until Phase 11 creates them as tests with the two traits, and they earn no pass or skip credit before that. The older `acceptanceCriteria` allocation table retains its original implementation meaning; current complete two-platform Phase 1 execution belongs to 01-17. The [Phase 5 handoff](../../.planning/phases/05-ci-and-repeatable-game-testing/05-PHASE1-HANDOFF.md) records the transferred identities as they stood before the case manifest was removed on 2026-12-17.

After applying the isolation settings in setup, run direct .NET commands from the game workspace so its SDK pin applies. Node runners still run from the checkout root. The strict whole-solution build command is identical on both platforms:

```sh
cd src/godot-game
dotnet build KingdomZombies.slnx --no-restore --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false -p:NuGetAudit=false -v:q
cd ../..
node src/godot-game/tools/verification/check.cjs --all
```

The canonical runner performs locked restore and proof-project build itself. Whole-solution build also checks the game project. Each clean checkout needs the locked restore from nuget.org in setup. To request the original complete Phase 1 baseline, run clean restore, strict solution build, native bootstrap and `--all` on both environments. Current Phase 1 closure instead follows the explicit exception above; unperformed full-Linux obligations remain follow-ups. Existing analyzer/docs/state/engine and implemented failure variants remain tests with their traits. Inspect reports and subject evidence, not exit zero alone. Use acceleration when available. Coverage and unfinished aggregate/advanced certification are Phase 11 work under TEST-12. Keep tested inputs fixed and never rewrite historical records.

Each run publishes an immutable `.local/runs/verification/<nonce>/summary.json` in the checkout that ran it, per-case `tests.json`, actual process logs, command identities and nonempty subject logs. The report records tested revision, input/tool/platform hashes and invocation nonce. Inspect the actual exit code and every independent failure. The runner collects independent cases; blocked and skipped obligations are never passes (D-13). Negative controls pass only after successful setup and the intended subject rejection. Exit zero or raw passing tests alone cannot establish acceptance. Reports are local: record their results and reproduction steps, then delete them at task end under [workspace cleanup](cleanup.md).

Relay concise completed/pass/fail counts and the active case during long verification, then give the final accepted/failed/blocked counts, report identity and relevant failure-log links (D-12). Preserve diagnostic runs until the task ends, batch related repairs and verify affected controls. Under the current local policy, renew selected failed/blocked/newly affected cases, then obtain a fresh entire-selected-set rendered pass after repairs. Validate eligible unchanged evidence separately; broad impact can select the full scope. Do not mix records within an invocation, manually edit reports, stage files from a checker or silently replace failed controls.

Earlier summaries preserve historical identities rather than certifying changed inputs. The pre-review f4658bb Windows 670-case pass and sixteen Linux outcomes are historical. Phase 1's current exception accepts its recorded 676-case Windows baseline and explicitly scoped Linux/amendment evidence; complete Linux execution and individual human outcomes remain named follow-ups, not synthetic passes. Consult current STATE.md and the exception for closure status. Module-reference validation is `node src/godot-game/tools/verification/check.cjs --case docs.projects`. Coverage and qualitative judgment remain distinct.

Phase 11 owns genuine measured line/branch coverage under TEST-12, from the real analyzer and native-hosted managed production scopes, with unchanged inclusive 90% line / 80% branch targets and no silent exclusions. Collection/instrumentation, exact threshold/report checks and complete platform/runner certification remain required. No accepted measured coverage report exists yet; do not invent a pass or collection command. Environment preparation alone supplies no executed result; actual focused Linux evidence establishes only its recorded scope. Reuse requires the evidence reuse validation that Phase 11 delivers under TEST-12 and complete matching module/environment inputs described above.

The [code index](../code/README.md) defines exact documentation URL/anchor conventions. The documentation checker uses `git ls-files -z` plus its explicit newly authored list, checks strict UTF-8 and ordinal segment identities, and preserves both authored bytes and the Git index. [AI collaboration](ai-collaboration.md) records the platform-testing rule, interactive question preference and `workflow.text_mode=false`.
