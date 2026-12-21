---
phase: quick-261221-lnw
plan: 01
status: complete
subsystem: verification
tags: [rename, backlog-999.1, test-project, proof-scene, environment-variables]
requires: []
provides:
  - "test project KingdomZombies.Verification.Tests (project, assembly, namespaces, DLL path in every Node tool)"
  - "native proof scene game/proofs/ProofScene.cs / ProofScene.tscn (class and node ProofScene)"
  - "proof variables KZ_PROOF_* and package override KZ_PACKAGE_CACHE"
  - "engine proof markers ENGINE_PROOF_* parsed by marker length"
affects: [261221-lnw-02, 261221-lnw-03, 261221-lnw-04, 261221-lnw-05]
tech-stack:
  added: []
  patterns:
    - "marker constants (bootstrap.cjs ASSERT_MARKER / IDENTITY_MARKER, EngineEvidencePolicy.SurfaceMarker) used for both filter and slice"
key-files:
  created:
    - src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj
    - src/godot-game/game/proofs/ProofScene.cs
    - src/godot-game/game/proofs/ProofScene.tscn
  modified:
    - src/godot-game/build/Directory.Xunit.targets
    - src/godot-game/KingdomZombies.slnx
    - src/godot-game/core/KingdomZombies.Core.csproj
    - src/godot-game/tests/verification/EngineEvidencePolicy.cs
    - src/godot-game/tests/verification/EngineRun.cs
    - src/godot-game/tests/verification/RestoreMutationProof.cs
    - src/godot-game/tools/verification/bootstrap.cjs
    - src/godot-game/tools/workspace-paths.cjs
decisions:
  - "Surface marker constant lives on EngineEvidencePolicy as internal const SurfaceMarker (first member); EngineRun references it"
  - "RestoreMutationProof strips KZ_PROOF_* by prefix and KZ_PACKAGE_CACHE by exact ordinal match"
  - "The over-long DLL literal in RestoreMutationProof.cs is held in a local string assembly instead of a wrapped collection expression"
metrics:
  duration: "about 6 min wall clock (2026-12-21T23:39Z to 23:45Z)"
  completed: 2026-12-21
actuals:
  tokens: 17000
  tasks: 2
  commits: 2
plan_head_before: 1a8651a4e1923a47346d068268c4b603f49502eb
plan_head_after: 72ecb13c
---

# Phase quick-261221-lnw Plan 01: Test project, proof scene, proof variables and engine markers renamed by purpose

KingdomZombies.Phase1.Tests became KingdomZombies.Verification.Tests end to end, Phase1.cs/.tscn became ProofScene, the PHASE1_* proof variables became KZ_PROOF_* (package override KZ_PACKAGE_CACHE), and the engine stdout markers became ENGINE_PROOF_* parsed by marker length instead of fixed offsets.

## Commits

| Task | Commit | Description |
|------|--------|-------------|
| 1 | c6b46f22 | rename the test project to KingdomZombies.Verification.Tests (195 files, `git mv` of the csproj plus a one-string sweep over `src` and `docs`) |
| 2 | 72ecb13c | rename the proof scene, proof variables and engine proof markers (36 files) |

## Gate results

- Task 1 gate `git grep -n "Phase1\.Tests" -- src docs`: no output (pass).
- Task 1 `basic.strict-build`: PASS 1/1.
- Task 1 `node src/godot-game/tools/verification/check.cjs --list`: exit 0, no DISCOVERY_* diagnostic. **523 cases**: control 4, docs 40, engine 13, pins 25, rules 365, runner 32, state 44 (matches the `FLOORS` table in `verification/check.cjs`). Test names now read `KingdomZombies.Verification.Tests.<Class>.<Method>`. Plan 02 compares against these counts.
- Task 2 residue gate `git grep -n -P "PHASE1_|\bPhase1\.(cs|tscn)\b|proofs/Phase1|class Phase1\b" -- src docs` prints exactly the five expected lines:
  - `docs/workflow/platform-proof.md:156` (historical record, `PHASE1_IGNORE_DOWNLOADS`)
  - `src/godot-game/game/content/packs/delivery.json:286` (embedded copy of the game guide page; plan 04 regenerates)
  - `src/godot-game/tools/verification/linux-vm/start-vm.cjs:27`, `:29`, `:54` (`PHASE1_VM_ACCELERATOR`, `PHASE1_VM_CPU`, `PHASE1_LOCAL_LINUX_READY`; plan 04)
- Task 2 offset gate `git grep -n -E "slice\((14|16)\)|line\[15\.\.\]" -- bootstrap.cjs EngineRun.cs EngineEvidencePolicy.cs`: no output (pass).
- Task 2 `basic.strict-build`: PASS 1/1 (final build of the plan).
- Task 2 `node --test src/godot-game/tools/workspace-paths.test.cjs`: 17/17 pass.
- `node --check` on every changed `.cjs`: all pass.
- Extra check: no `PHASE1_<proof name>`, `KingdomZombies.Phase1` or `proofs/Phase1` remains anywhere outside `.planning`, `platform-proof.md` and `delivery.json`.

## Line rewraps

- `src/godot-game/tests/verification/RestoreMutationProof.cs:75`: the DLL path literal (122 characters after the rename) moved to a local `string assembly = "...";` (116 characters), and the arguments array starts with `[assembly,`. No other C# line passed 120 characters.

## Deviations from Plan

None in code. Notes on the plan text:

- `Directory.Xunit.targets` held six occurrences on the five lines the plan named (line 17 holds two). All replaced; the two seed literals on lines 5 and 13 are byte-identical; build passes without KZXUNIT002/KZXUNIT005.
- The Task 2 done text says `game/proofs/` holds only `ProofScene.cs`, `ProofScene.tscn` and `ProofSequence.cs`. The folder also holds the unrelated fixtures `InvalidFixture.tscn`, `LifecycleFixture.cs`, `LifetimeToken.cs`, `MainThreadGateway.cs`, `ProofResource.cs/.tres` and `ValidFixture.tscn`, which were never part of the rename. Read as "no Phase1 file remains", which holds.
- In commit 72ecb13c git records `Phase1.tscn` as a deletion plus an added `ProofScene.tscn` (the six-line file changed two lines, below git's rename similarity). This is the intended rename.

## Notes for plan 02 and later

- `delivery.json:286` still embeds the old `../proofs/Phase1.cs` link, and `src/godot-game/game/docs/README.md` changed, so `asset-bindings.cjs --check` reports the delivery guide until plan 04 runs `--write` (expected, not run here).
- The asset-pipeline cases `census.cjs`, `data-camp.cjs`, `export-profile.cjs`, `hub.cjs`, `main-buildings.cjs`, `ui-camp.cjs`, `ui-inventory.cjs`, `ui-kit.cjs` and others changed in both tasks; the local in `census.cjs` that requires `verification/check.cjs` is now named `verification`.
- New constants: `bootstrap.cjs` `ASSERT_MARKER`/`IDENTITY_MARKER`; `EngineEvidencePolicy.SurfaceMarker` (internal const, used by `EngineRun`). `EngineEvidenceTests.cs:73` and `EngineCaseTests.cs:97` still use the literal `"ENGINE_PROOF_SURFACE "` (the plan did not ask to switch them).
- `.local/runs` and `.local/temp` in the worktree were emptied with `workspace-cleanup.cjs`, including the one-shot replace script; build servers were shut down. Build outputs (`bin/`, `obj/`) of the renamed project exist in the worktree now.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND: src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj
- FOUND: src/godot-game/game/proofs/ProofScene.cs
- FOUND: src/godot-game/game/proofs/ProofScene.tscn
- FOUND: commit c6b46f22
- FOUND: commit 72ecb13c
