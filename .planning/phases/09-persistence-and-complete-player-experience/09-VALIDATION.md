---
phase: "09"
slug: "persistence-and-complete-player-experience"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-29"
---

# Phase 09: Validation Strategy

This page says how the phase is tested while it is built. It follows [09-RESEARCH.md](09-RESEARCH.md#validation-architecture) and the plan list of [09-PLAN-OUTLINE.md](09-PLAN-OUTLINE.md). The rules for local tests are in the [local testing strategy](../../../docs/workflow/local-testing.md).

The creator's pace: a build after every plan, only the plan's own and directly affected tests, and one full run at the end. After a repair only the failed and the affected cases run again (U-07).

---

## Test Infrastructure

| Property | Value |
| --- | --- |
| **Framework** | xUnit v3 with Shouldly (Tier 1); Node drivers on the shared runner (Tier 2 without a window, Tier 3 with one) |
| **Config file** | `src/godot-game/tools/game-tests/catalog.json`, read by `catalog.cjs` in the same folder |
| **Quick run command** | Strict build, then the changed test classes, see "Commands" |
| **Full suite command** | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 9 --review <review file>` |
| **Estimated runtime** | Strict build about 55 s; one class 3 to 10 s; all pure tests about 260 s; the one full pass about 4 h 15 min |

### Commands

Every command that builds, tests or runs the game needs `KZ_GODOT=<path of the Godot console executable>` in front of it.

| Purpose | Command |
| --- | --- |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| Repository and links | `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` |
| One test class | `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll --filter-class KingdomZombies.Verification.Tests.<Class> --no-ansi --progress off` |
| All pure tests | `node src/godot-game/tools/game-tests/check.cjs --case basic.pure` |
| Driver self-tests | `node --test <changed>.test.cjs` |
| One scenario | `node src/godot-game/tools/game-tests/check.cjs --case persistence.headless.<name>` |
| Bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 09` |

---

## Sampling Rate

- **After every task:** strict build and the test classes of the task, at most 30 s of tests.
- **After every plan:** strict build, `basic.repository`, the plan's new and directly affected classes, and `node --test` for changed drivers. At most one headless row, when the plan completes that behavior.
- **After plans 02, 26, 25 and 18:** the bindings check too. The slow content rows run once, in plan 22.
- **In plan 22:** `--pr`, the edge census, the content rows, all headless groups, and pictures of every new screen.
- **In plan 23:** one full pass. Then only failed and affected rows, each with the commit it ran on.
- **During a run** nobody changes a file of the tree. The runner compares the tree before and after and refuses the run.
- **Max feedback latency:** about 90 s, strict build and one test class.

`basic.pure` used 257 of 360 s before the phase. Phase 9 may add about 30 s. The limit stays. Tests share one saved run where they can.

---

## Requirement to Test Map

Every new class belongs to the plan that builds the behavior. The full map of the 37 criteria is in [09-RESEARCH-TESTS.md](09-RESEARCH-TESTS.md), section 2.2.

| Requirement | Unit tests | Game rows, with `persistence.` in front |
| --- | --- | --- |
| R1, R2 | `SaveStoreTests`, `SaveServiceTests` | `headless.saves`, `headless.lan.host` |
| R3 | `RunExitTests` | `headless.exit` |
| R4 | `LoadModelTests` | `headless.list`, `solo.screens` |
| R5, R7 | `SavedRunTests`, `FrozenConfigurationTests` | `headless.battle`, `headless.settings` |
| R6, R8 | `SaveFileTests`, `SaveConversionTests` | `headless.killed`, `headless.list` |
| R9, R10 | `RunSettingsTests`, `ConfigurationErrorTests` | `headless.settings` |
| R11 | `ConfigurationFieldTests`, `SessionSettingsTests` | none |
| R12, R15, R17 | LAN unit tests | `headless.lan.compatibility`, `headless.lan.host`, `lan.join` |
| R13, R14 | roster and succession tests | `headless.lan.join`, `headless.lan.return`, `lan.return` |
| R16 | `OpenRunRecordTests` | `headless.lan.loss`, `lan.loss` |
| R18, R19 | `DawnOnceTests`, map tests | `headless.lan.join` |
| R20 to R22 | model tests of each screen | `solo.play-on`, `solo.surfaces`, `solo.surfaces-large` |
| R23 | sound and control settings tests | `headless.list` |
| R24 | scan script, `CampCopyTests` | both surface rows |
| R25 | notice model tests | `lan.loss` |
| R26 | none | 29 hub rows |
| R27 | document checks | none |

N-01 is judged on every save that a LAN row writes, N-02 on every text a guest shows.

## Per-Task Verification Map

Filled from the plan files when they are written.

---

## Wave 0 Requirements

- [ ] The table `E001` to `E053` in `09-SPEC.md`, plan 02. Without it `edge-check.cjs 09` fails
- [ ] One shared start step, a private folder in every launcher, `fixture-step` for a loaded run, text into fields, plan 01
- [ ] Groups, impact tag, `09-SCENARIOS.md`, judges for N-01 and N-02 with a good and a bad sample, plan 01
- [ ] Two stops inside a save write, plan 04
- [ ] Window size option and the new layers in the draw observer, plan 21
- [ ] One real save of the first format as a tracked file, plan 22

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
| --- | --- | --- | --- |
| The three warnings are enough, retaliation stays silent | R25, U-03 | A creator decision that contradicts an older sentence | Mute the sound, open the inventory, destroy a portal and wait for the answer. Say if the silence is right |
| Screens feel clear and calm to a player | UX-01, UX-05 | Taste cannot be measured | Start a run with changed values, save, leave, load, and join from a second computer |

Everything else has automated checks. The run never marks these two as passed for the creator.

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency below 120 s for the quick run
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
