# Local testing strategy

Creator-approved on 2026-11-15 (Europe/Paris), including the Phase 5 discussion. This is the current policy for routine local verification in every phase, starting immediately with the active Phase 2. It supersedes conflicting older platform, resolution, per-task game-launch and phase-end rerun instructions. Required game behavior and separate release acceptance remain defined by the specifications.

**Amendment, creator-approved on 2026-11-23:** Five rules change to cut repeated testing cost while Phases 6–10 are built. Critical becomes a fixed smoke set with a time budget. A verification group runs at phase end only when its inputs changed. Specification edge cases are unit tests carrying their IDs, not catalog scenarios. No plan reruns the whole selection. Evidence is the tested commit with its run report and artifacts. The amended passages are step 1, the Critical definition, the rule-suite paragraph, the edge-case and shared-runner paragraphs, the evidence paragraphs and the Phase 11 section. Phase 11 restores full certification under TEST-12. Where it differs from the 2026-11-15 text, this amendment governs.

**Amendment, creator-approved on 2026-11-28 ([06-CONTEXT D-49](../../.planning/phases/06-survivors-inventory-and-combat/06-CONTEXT.md)):** Rendered on-screen LAN cases on the development PC run a host and one guest. A case whose intent survives with two players keeps its ID and is reduced in place; its four-player form is a planned Phase 11 variant, `<id>.four-player`. A case that needs three or more participants, such as `lan-checks.rendered.admission`, is planned for Phase 11 unchanged. Four-player rendered runs, including the four-player `timing` proof under the unchanged 250 ms limit, belong to Phase 11. Under the D-49 addendum of 2026-11-29 the two-player `lan-checks.rendered.timing` case is also planned for Phase 11 unchanged, because its unresolved burst delivery recurred with a host and one guest (Run 2c). Headless (no-window) LAN cases keep their four peers. The `walkers` case walks the peers in turns, because only the focused window applies world movement. Where step 5 or the Critical definition below names more participants, this amendment governs.

**Amendment of 2026-11-30, requested by the creator (quick task 261130-nzg):** The bulky payload of superseded runs (export, publish and source copies, imported projects, control copies and per-run homes and package caches) is deleted during the task once their results are recorded, following the [during-a-task rule](cleanup.md#during-a-task), because test outputs filled the disk and stopped work. Reports, logs, observations and images stay until the task ends. The amended passages are step 7 and the first evidence paragraph. Where the older text differs, this amendment governs.

## Phase workflow

1. Implement the whole phase before opening a real game window. Builds, analyzers, pure tests, repository checks and other checks without a real game window may run during implementation: each task runs its own pure tests and each plan runs the headless groups it touched. Do not add rendered gates between small fixes, tasks or plans, and do not rerun the whole selection at the end of each plan.
2. Review the complete phase code and fix the findings before rendered testing.
3. Declare the selected scenarios and their game-run groups before execution. Run only on the development operating system, without starting a VM. Every routine local game window uses **1280×720**.
4. Before the first run of the selected set, run the tests of the phase's new or changed code in two parts, first 4a and then 4b. Fix and rerun failures as steps 6 and 7 describe, until every step 4 case passes or each remaining failure has a recorded cause. A recorded cause is a cause outside the phase's code, for example a known [engine defect](engine-defects.md) or the environment, written in the phase record with its evidence. Such a case still runs in step 5 and later, and the same recorded cause ends the repair cycle for it. Every fix is a new commit. A game-window case reruns only with a clean code review of that exact commit, because the runner refuses a review file for another revision: review the fix and write a new review file, never just edit the revision in the old one. If a fix changes code that an already-passed step 4 case covers, rerun that case in step 4. A case that reruns in step 4 because a fix affected it also counts as a step 4 case. Step 4 ends when every step 4 case has passed and no later fix has changed the code it covers, except a case whose remaining failure has a recorded cause.
   - **4a.** Run the tests without a game window that cover the code the phase added or changed, and the new or changed tests themselves: pure tests, headless cases and the verification groups whose declared inputs changed.
   - **4b.** Run the selected game-window cases that are new or changed in the phase, in their game-run groups as step 5 describes, with the code review file of the [phase-end procedure](shared-game-tests.md#phase-end-procedure).
5. Run the rest of the selected set: skip the cases that passed in step 4 and run every other selected case, including a step 4 case that ended with a recorded-cause failure. Run as many compatible scenarios as practical in one game process. Use ordinary menu/session controls to reset state between scenarios, preserve scenario independence and run destructive exit checks last. For multiplayer, one group may require a host and several guests; reuse that process set for compatible scenarios. Do not reduce required participants to achieve one window. Rendered LAN peers open in a fixed 2×2 grid of [window slots](../../src/godot-game/tools/lan-checks/network.cjs), so the visible work area of one monitor must be at least 2700×1780 physical pixels; the development desktop is a single 3840×2160 monitor. The desktop has no room for a fifth slot, so a fifth or later live peer must name the slot of a peer that the case does not drive while it lives, and it quits before that peer is driven again; an unnamed fifth launch fails with `WINDOW_SLOT_EXHAUSTED`. The LAN input driver reports the virtual screen (the bounding box of all monitors) before the first input, and a peer slot outside it fails with `WINDOW_SLOT_DESKTOP`. The check does not see the taskbar or gaps between monitors, so a slot hidden there still fails later with `DRIVER_MOUSE_POINT_NOT_OWNED`.
6. Collect scenario failures and logs, then continue independent scenarios while the process remains usable. Do not stop to edit code or relaunch after each assertion failure. A crash or unusable state blocks remaining dependent scenarios and is recorded separately from a pass.
7. Fix the collected problems together. Rerun failed or blocked scenarios, grouped into as few launches as practical. Include newly affected scenarios if a repair changes their behavior. Repeat the repair cycle until these pass or each remaining failure has a recorded cause, as step 4 defines. After recording each repair iteration's results, delete the bulky payload of its superseded runs as [workspace cleanup](cleanup.md#during-a-task) describes, before the next launch. Keep their reports: the completion and `--failed` commands read them.
8. After the focused repair checks pass, rerun the **entire selected scenario set** on the repaired build. First run the cases the repairs affect; when they pass, run all the other selected cases, the step 4 cases included. If the last focused rerun of step 7 already passed the affected cases on the final commit, that run is the first part; do not launch them again. Use the declared compatible groups and as few game runs as practical. If this final pass finds another problem, repeat the repair cycle and final selected-set pass. The final regression pass is required after repairs; combining earlier passes with focused repair results alone does not replace it.

A step 4 pass counts toward the final selected-set pass while no later fix changes code its case covers; step 4 already reruns those cases. So when the step 5 run passes without repairs, the step 4 passes and the step 5 run together supply the final selected-set pass; do not launch the selected set again merely to duplicate the result. Fixes made inside step 4 are not repairs here. The record names each run's tested commit. Keep builds and prerequisite checks separate from game-window runs.

## Selection and importance

Use a smaller phase-end selection **immediately**, before nightly testing exists. Always select:

- The **Critical smoke set**, including its entries from earlier phases.
- Every new or changed case in the phase, regardless of importance.
- Every regression affected by the implementation or its repairs, regardless of importance, including consumers, transitive dependencies and shared inputs.

These obligations are cumulative. An unchanged folder alone does not prove a case unaffected. Resolve uncertain impact before narrowing the selection. A broad shared change can select the full applicable suite. Priority never removes a case from the catalog, changes its required/planned lifecycle or supplies a pass for an unexecuted case.

A verification group is an affected regression only when the phase branch changed an input that this group declares. A group has three kinds of input:

1. The paths the [catalog](../../src/godot-game/tools/game-tests/catalog.cjs) declares for the group: the analyzers, their tests and the `docs/code/` pages for `rules`; the engine run helper and the proof scenes for `engine`; the state input tests and the proof scenes for `state`; the runner tools, the runner contract tests and their process fixture for `runner`; the tool pins, the bootstrap, the SDK pin, the NuGet configuration and the central package versions for `pins`; the documentation checker and the two index pages (`docs/code/README.md` and `docs/architecture/README.md`) for `docs`.
2. The test source files that carry the group's `Group` trait. A scan finds them when the catalog loads, so no list of test files is kept.
3. The shared build inputs: `.editorconfig`, the build properties and targets, the test project and its lock file.

A changed or deleted file under `src/godot-game/tests/verification/` that is an input of no group selects all six groups. The exception is a test file that carries `Tier` traits and neither a `Group` nor a `Case` trait: `basic.pure` already runs it at every phase end. Otherwise the strict build is the regression check, because it applies every analyzer to all real code.

| Importance | Meaning | Routine selection |
| --- | --- | --- |
| Critical | A member of the fixed, listed smoke set: launch, menu, start, movement and host with one guest walking in turns now (D-49), and later the flows whose failure stops play or corrupts, loses or duplicates possessions, saves or authority. The set has a rendered time budget, proposed at ten minutes and set from measurement. | Always, once the feature is active. |
| High | A major supported player flow or important gameplay behavior fails. | Whenever new, changed or affected. |
| Normal | Standard behavior, boundaries and recoverable failure paths. | Whenever new, changed or affected. |
| Low | Lower-impact presentation or rare, nonblocking details. | Whenever new, changed or affected. |

The Phase 5 benchmark sets a five-second Tier 1 execution target on the development Windows host once preparation is ready. The fixed Critical smoke set has a two-minute rendered execution budget at 1280×720. Measure strict build and tool preparation separately. [Phase 5 measurements](../../.planning/phases/05-ci-and-repeatable-game-testing/05-VERIFICATION.md)

Assign importance from the consequence of failure, with a short rationale. A case joins the smoke set only inside its time budget or by replacing another; a serious boundary case outside the set is High and runs whenever it is new, changed or affected. Do not rank all edge cases Low. An unimplemented future case stays planned even when its importance is Critical.

Record the selected and omitted IDs with reasons before testing. Report unselected cases as **not selected for this phase run**, without pass/skip credit. Distinguish them from selected failures, blockers, invalid evidence and future planned work. This reduced selection does not certify the complete catalog. Before Phase 11, lower-priority unaffected cases can remain unexecuted under this explicit policy; no nightly result is presumed.

## Scenarios saved by every phase

Every phase must add or update repository-stored, AI-readable test scenarios alongside its feature, including phases before Phase 5. Preserve stable case IDs and link each scenario to the existing requirement/source acceptance ID and owning phase. Do not renumber A-01–A-47.

From Phase 6, each specification edge case is a unit test that carries its edge ID, and one check confirms that every edge ID in the phase's specification has a test. Edge cases are not catalog scenarios and need no per-case command or evidence file.

Each scenario records:

- Its title, importance and rationale, required/planned status, and feature/dependency tags used for impact selection.
- Preconditions, required environment/process roles, reproducible setup or seed, ordered production input/actions, and explicit expected results.
- Required observations, logs and image/review checkpoints, plus the command or repeatable procedure an agent follows.
- A persistent game-run group ID, its order within that group, and how to reset or recover through ordinary controls before the next scenario.
- Any need for a fresh process or incompatible setup, with a concrete reason, and bounded waits/owned cleanup.

Each game-run group lists its ordered scenarios, shared launch/setup, process roles, resets and exit behavior. A pure/build case declares that it needs no game window. Store definitions in the owning phase's tracked scenario document or catalog and link them from its context/verification record. Later phases consume these definitions and add regressions instead of relying on chat memory. Phase 5 integrates the existing phase catalogs, validates metadata and supplies shared selection/grouping/report mechanisms; writing scenarios does not wait for that framework.

Once Phase 5 delivers the shared runner and catalog, a phase adds test files and catalog rows only. It adds no runner, manifest or negative-control suite of its own.

Keep group identity distinct from an execution's invocation identity. Shared process/logs are allowed, but every scenario retains its own outcome and evidence references. Use fresh scenario state inside a reused process. Never silently add a launch per case; record why additional groups/processes are necessary.

## Groups of the zombie campaign

The [scenario page](../../.planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md) describes each row, its times and its limit. The minutes are measured on the development PC and include the build.

| Group | What it runs | Window | Minutes |
| --- | --- | --- | --- |
| `campaign.headless` | 13 rows for one player, then 5 rows with a host and three guests | no | 24 |
| `campaign.solo` | 7 rows for one player; the row with longer test texts has its own process | yes | 9 |
| `campaign.lan` | 3 rows with a host and one guest | yes | 7 |
| `campaign.inspection` | 11 rows of the inspection hub | yes | 15 |

One pass of all 85 window rows, with those of the older phases, takes about 110 minutes.

`campaign.headless` writes about 9 GB of records. Look at the free space first, and delete the files of a superseded run by [the rule](cleanup.md#during-a-task). `campaign.lan.night` needs a PC without other load.

## Test inputs on a fresh clone

Creator rule of 2026-12-18 (quick task 261218-h68). Every test and every verification case passes on a fresh clone of the repository after the steps in [setup](setup.md). There is no exception.

A test reads only three kinds of input:

- Files tracked in the repository.
- Files the test generates in its own run.
- Files the documented setup provides: Godot through `KZ_GODOT` or `godot` on `PATH`, the export templates file, the pinned Python with Pillow and the .NET tools.

A test never reads `.phase*` folders, `.local/temp`, `.local/runs` from earlier runs, donor folders, old production archives or commits outside the current history. A test that needs a new input adds a tracked file, a generator or a setup step.

## Evidence and broader verification

Preserve original reports, tested revisions, invocation IDs, logs, images, failures and repair attempts until the task ends. During the task, delete only the bulky payload of superseded runs, as [workspace cleanup](cleanup.md#during-a-task) describes. At task end, record the results and reproduction steps of every run and delete the local files, as [workspace cleanup](cleanup.md) requires. Link the step 4 focused runs, the initial selected-set run of step 5, the focused repair runs and the final selected-set runs in the record by their recorded identities (revision, invocation, report hash), because the local files do not survive cleanup. The report shows selection reasons, importance, run-group membership, launches/process roles, results, review status and omissions. Log collection does not turn an assertion failure into success.

For Phases 5–10 the evidence is each run's tested commit, the run report and its logs, observations and images. Per-file hash bindings, receipts and rebind commits are not required. Phase 11 restores strict provenance for nightly and release evidence.

Phase 5 delivers dependency-aware selection through the shared runner. Evidence reuse validation belongs to Phase 11; until it exists, earlier passing evidence is history and every selected case is executed afresh in the current phase workflow, where the step 4 passes count as its rules describe. Existing commands are only those documented for delivered tooling; this policy does not invent a priority selector.

Hosted Windows/Linux CI remains separate from routine local testing. Basic PR checks target about ten minutes per OS with cached dependencies and run the build, analyzers, boundary, documentation and catalog checks, the pure tests and one headless game scenario, without a game window. Full hosted runs of rendered, LAN and coverage checks are Phase 11 work; a local other-OS VM is not a phase-completion requirement. Other-OS execution can be established by its real hosted/native environment, never by a Windows cross-build.

The supported Windows/Linux product, required display support, actual mixed-computer/mixed-OS LAN, reference-PC 1920×1080 stress and real-duration endurance/release procedures retain their distinct owners. Catalog outstanding evidence under those hosted or release procedures; do not require a local VM or an extra routine local resolution as Phase 5 catch-up. Historical missing evidence remains unperformed until its own procedure is executed.

## Phase 11: nightly full regression testing

Phase 11 introduces scheduled full-suite execution across all active importance levels, with the complete catalog, existing run groups and inspectable results/artifacts. Planned future cases receive no pass credit. Nightly full runs complement the reduced phase-end selection above, which starts now. Preserve manual full execution and distinct release procedures. The schedule, execution environment and runner availability are Phase 11 planning decisions; no nightly automation is created by this policy discussion. Phase 11 also runs the rendered LAN cases that D-49 moved there, with the two-player and four-player `timing` proofs and their per-peer delivery diagnostics.

Phase 11 also owns the certification deferred from Phase 5 under TEST-12: measured 90% line / 80% branch coverage with the eight transferred identities, full Windows/Linux runs of the complete scope, evidence reuse validation, exhaustive runner trials, the remaining Phase 4 rendered cases, the renewal of the Phase 4 review-bound gates and the Phase 1 follow-ups. None of it is recorded as passed before then.
