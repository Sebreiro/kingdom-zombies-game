# Shared game tests

Run these commands from the checkout root using the pinned tools in [Development setup](setup.md). The shared catalog links the acceptance scenarios, production checks and existing suites. It records the expected setup, actions, outcomes and evidence for each scenario.

| Command arguments | Selection |
| --- | --- |
| `--list` | Validate and print the catalog |
| `--pr` | Strict build, repository checks, one pure test process and one headless solo smoke |
| `--tier 1` | Pure tests in one process |
| `--tier 2` | Active headless scenarios with their declared group setup |
| `--tier 3 --review FILE` | Active rendered scenarios |
| `--phase-end --review FILE` | Required Critical cases, new or changed cases, and affected regressions against `origin/dev` |
| `--case ID[,ID]` or `--group GROUP` | An exact selection using IDs from the shared catalog |
| `--failed REPORT` | Failed and blocked cases from the named shared run |
| `--full --review FILE` | All active executable checks, across all importance levels |

For example, run `node src/godot-game/tools/game-tests/check.cjs --pr`. Use `--base REF` if the branch to compare for `--phase-end` differs from `origin/dev`. Use `--phase N` for later phases. The default is 5. For a focused rendered rerun, include `--review FILE`.

## Phase-end procedure

1. After the whole-phase code review, put its verdict in a local JSON file with `revision`, `reviewer` and `status`. Use the reviewed commit's full Git ID and set `status` to `clean` after resolving the review findings. Use the development Windows desktop at 1280×720 and keep the game in the foreground while the rendered driver runs.
2. Run the selection in the order of [local testing](local-testing.md#phase-workflow) steps 4 and 5, with the case IDs declared in its step 3. First run the step 4 cases. For 4a, run `--case basic.pure` for the pure tests, `--group verification.NAME` for each verification group whose declared inputs changed, and `--case ID[,ID]` for the headless cases. Only catalog cases that pass through this runner count as step 4 passes. For 4b, run the new or changed game-window cases with `--case ID[,ID] --review FILE`. Fix and rerun step 4 failures with `--failed REPORT` or `--case` until step 4 ends. Every fix is a new commit, and the runner refuses a review file for another revision: review the fix and write a new clean review file before a game-window case reruns, never just edit the revision. Then run every other selected case with `--case ID[,ID] --review FILE`, leaving out only the cases that passed in step 4, because the runner has no option that leaves cases out. With `--case`, the runner records only the listed IDs; the selection reasons and omissions are the ones recorded in local testing step 3, so keep that record with the run reports. When no case passed in step 4, `--phase-end --phase N --review FILE` (N is the current phase) runs the whole selection and records its selection, reasons and omissions before work starts. Read the resulting `summary.json` and linked logs, observations, images and suite reports under `.local/runs/`. Per-case failures include exact replay arguments.
3. Inspect the hub images and record P1–P4 using the Phase 4 procedure. Cite the tested commit, invocation, checkpoint and evidence for every judgment. The objective run reports `needs_review` while these observations are pending.
4. If a failure requires a repair, keep its original report. Run `--failed REPORT`, plus any newly affected cases, against the repaired build. When those checks pass, run the final selected-set pass of local testing step 8 on the repaired, reviewed commit: first `--case ID[,ID] --review FILE` with the cases the repairs affect, then, when they pass, `--case ID[,ID] --review FILE` with every other selected case, the step 4 cases included. If the last focused rerun already passed the affected cases on that commit, it is the first part; do not launch them again. A step 4 pass counts while no later fix changes code its case covers. So when the step 5 run passes without repairs, the step 4 passes and that run supply the final pass, and nothing is launched again. The record names each run's tested commit.
5. Preserve the tested revision, selection, commands, timing, outcomes, observed judgments and evidence locations in the phase record, then follow [Workspace cleanup](cleanup.md).

Planned cases and omitted checks receive no result credit. Hosted PR, rendered desktop, physical LAN, reference hardware and endurance evidence serve distinct acceptance procedures.

## Adding checks

Add a test to the existing verification project and opt pure tests into tier 1 using `[Trait("Tier", "1")]`. Name specification edge tests with the phase and edge identity, for example `Phase06_E001_Description`. Run `node src/godot-game/tools/game-tests/edge-check.cjs 6` to check the Phase 6 test inventory against the specification. Add scenario rows to the shared catalog with effective phase, requirement, impact inputs, group order, setup, production actions, expected outcomes and artifact requirements. For a new native scenario group, add a `scenario` row to `game-tests/catalog.json` and a driver file under `src/godot-game/tests/scenarios/`. Use one driver path per run group. Its exports are `open(context)`, `cases` keyed by catalog ID, `reset(state, context)` and `close(state, context)`, and `endFiles` when a case names evidence that only the end of the group writes. The context given to `open` lists the selected cases in run order as `selectedCases`. Each case uses the group state and returns the paths of required evidence written inside the run directory. Keep production input, fresh state and process ownership in the scenario driver. The shared runner owns selection, ordering, bounded execution and report publication.

The runner stops a scenario group's subprocess at its time limit. The group writes its results after each case, so a finished case keeps its result and every other case is blocked. If all cases were finished, the group failed in its cleanup, and its last case fails.

A finished case of a stopped group passes only when all evidence that exists before the end of the group is there. Some files are written only at the end, for example `ordinary-cleanup.json`, the `terminal.json` of each process, or the record of the physical input. The driver declares their names as patterns in `endFiles`. When such a file is missing, the case still passes, its message in `summary.json` names the file, and the run prints a line that starts with `NOTE`. When any other file is missing, the case fails.

A driver without a budget gets 20 minutes. A driver that times its own session exports `budgetMs(ids)`, which returns its budget in milliseconds for the selected cases. That budget may not exceed 60 minutes, and the subprocess limit is the budget plus 5 minutes for source preparation, launch and owned cleanup. A budget that is missing for a selected case, invalid or over the cap blocks the group before launch. Set each case's allowance from the slowest measured full run of that case, with a clear margin. A focused selection then gets a short limit. The `survivors.inspection` allowances are about 1.4 times the measured durations, so all 18 cases have 44 minutes 20 seconds and a 49-minute 20-second subprocess limit.

Escape never leaves a run: it closes what is open and then opens the in-run menu. A driver that leaves a run uses the one keyboard path in [run-menu.cjs](../../src/godot-game/tools/gameplay-checks/run-menu.cjs), normally through `leave` in the headless and LAN runners or `menu` in the rendered scenario drivers.

E uses the only thing in reach. With two or more it opens a list, and then nothing happens until a row is chosen. A driver that wants something with E names its kind and ID to `useTarget`, in the headless or in the rendered survivor drivers. Both read the open list with [target-choice.cjs](../../src/godot-game/tools/gameplay-checks/target-choice.cjs). A bare press of E is right only where no list can open: with a panel, the map or the defeat screen open, and for a dead player.

A survivor looks at the pointer once the game has seen one, and walks against its look only at the backward speed. A driver that walks puts the pointer on the side of the travel first, normally through `moveUntil` in the rendered scenario drivers, `move` in the headless ones or `look`. A held left button draws the bow and only its release shoots, so a driver that needs a strong shot holds the button until the public `DrawUntil`. Each frame record has `sounds`: the newest character sounds as `cue:actor`, their running count, the music and the outdoor beds. `soundsStarted` and `hear` in `survivors-headless.cjs` find what started after a row.

The existing runners still expose their original entry points for individual suite diagnosis.
