# Test run optimization: report and plan

Written 2026-12-27 on `dev` @ `1eb6a119`. Nothing was built, run or changed for this report: every number is read from code, from stored run reports, from the phase records, from GitHub Actions or from the Claude session transcripts.

## Short summary

- **Tests are where the time goes.** In the stored sessions of 15–27 December, 105 of 252 working hours (42 %) were spent only waiting for a build or a test.
- **The biggest single waste is how tests are started, not what they test.** The six verification groups start a new `dotnet` process for each of their 520 cases. The `rules` group needs about 80 minutes for work that fits in a few minutes in one process.
- **The 3,894 pure tests run one after another on a 16-thread PC.** They take 256 s of the 380 s basic check. The code is already prepared for parallel running; a switch in the runner turns it off.
- **A full game-window pass takes about 102 minutes, and 62 % of it tests the developer inspection hub, not the game.** 18 of those hub rows run at every phase end whatever changed. The hub driver starts a new PowerShell for every key press and every picture.
- **Big runs are started too early and repeated too often.** Runs of more than 30 cases failed 76 % of the time. The window set of one task was run completely six times. The written rule still demands a full rerun after any repair, although you told the sessions on 26 December to rerun only failed tests.
- **Each `check.cjs` call pays 72–78 s before its first test** (clean rebuild, project copy, import). 606 calls ran exactly one case.
- **The game writes a full state record to disk every frame.** That is the 9 GB of the headless campaign group.
- **CI is used as a retry loop.** 68 of the last 200 CI runs failed; one branch pushed 53 failing runs in a row. Old runs are not cancelled when a new push arrives.
- **Few true duplicate tests exist.** The pure game tests are well written. Real duplicates are small: 18 tests run twice, 7 engine cases have identical code, 16 Godot launches cover 4 modes.
- **Best way to test Godot better:** send input inside the game process (already done in headless runs) also in window runs. Then windows need no focus, no desktop lock and can run side by side. Second: one game clock, so headless runs can use `--fixed-fps` and stop waiting in real time.

The plan in [section 9](#9-plan) orders the work. Its first block is small changes that remove about 75 minutes from a `rules` run, about 3 minutes from every basic check and about 30 minutes from every phase end.

## 1. Sources and confidence

| Mark | Meaning |
| --- | --- |
| [M] | Measured: read from a run report, a phase record, GitHub Actions or a transcript timestamp |
| [C] | Counted or read in code on `dev` |
| [D] | Derived by arithmetic from [M] or [C] values |
| [E] | Estimate; not measured |

| Source | Used for |
| --- | --- |
| `--pr` run `14418032-4c99-4f90-bb49-22b54e96266e` of 2026-12-27 (worktree `kz-261227-c1k-cloth-physics`, `dev` plus cloth physics) | Per-test and per-step times of the basic check |
| `.planning/phases/07-*`, `08-*` records (`08-42-SUMMARY.md`, `08-RENDERED-EVIDENCE.md`, `08-SCENARIOS.md`, `07-RENDERED-EVIDENCE.md`) | Group and row times of headless and window runs |
| 30 Claude sessions with 492 subagent threads, 39,157 shell calls, 2026-12-15 → 12-27 | How tasks really go: counts, durations, repeats, failure causes |
| GitHub Actions, last 200 runs of `basic-checks.yml`, 2026-12-23 → 12-27 | CI duration and failures |
| Godot 4.7.2 engine source and documentation, tool repositories | Section 8 |

Limits: phases 1–6 are not in the transcripts. The main checkout has no `.local/runs`, so per-case times of the verification groups do not exist anywhere. 477 of 1,139 `check.cjs` calls went through ad-hoc wrapper scripts and are classified by their output. Failure counts include runs that were red on purpose (test-first).

## 2. What the tests are

Pinned stack: Godot 4.7.2 .NET, .NET SDK 10.0.404, xUnit v3 4.0.2 on Microsoft Testing Platform, Node 24.

| Layer | Size [C] | Runner |
| --- | --- | --- |
| C# test project `tests/verification` | 334 files, about 120,000 lines, 3,070 methods, 4,548 test rows in 278 classes | one assembly |
| – pure tests (`Tier=1`, `basic.pure`) | 3,894 rows, 2,487 methods, 232 classes | 1 process, serial |
| – verification cases (`Case` trait, 6 groups) | 520 cases: rules 365, state 44, docs 40, runner 32, pins 25, engine 14 | 1 process **per case** |
| – without Tier or Case | 139 rows in 16 classes; 4 of them are started by nothing | by tool name |
| Node tests of the tools (`*.test.cjs`) | 26 files, 1,214 tests | inside `basic.repository` |
| Catalog rows | 369: 225 required, 144 planned | `check.cjs` |
| – required headless or tool rows (tier 2) | 110 | game without a window |
| – required window rows (tier 3) | 88 (docs still say 85) | real 1280×720 windows, OS input |
| Edge cases of phases 6, 7, 8 | 132 + 168 + 164 IDs, each on exactly one test method | pure tests |

Pure tests by area [M]: `Camp*` 1,446 rows / 93 s, `Campaign*` 500 / 76 s, `Map*` 59 / 27 s, `Zombie*` 196 / 5 s, `Survivors*` 294 / 4 s.

Window rows by purpose [C]: 36 inspection-hub rows (survivors 18, campaign 11, camp 6, navigation 1), 33 game rows of phases 6–8, 9 foundation rows of phase 2, 10 LAN foundation rows of phase 3.

## 3. Where the time goes

### 3.1 Basic check (`check.cjs --pr`), 379.5 s [M]

| Part | Seconds | Share |
| --- | ---: | ---: |
| Pure test execution | 256.6 | 68 % |
| Strict build (clean, no build server) | 54.1 | 14 % |
| Repository checks (1,214 node tests 29 s, C# 4.5 s) | 36.2 | 10 % |
| Headless smoke | 30.5 | 8 % |

`basic.pure` grew from 820 tests / 36.5 s on 2026-12-07 to 3,894 tests / 256.6 s on 2026-12-27 [M]. Its time limit was raised from 240 s to 360 s after it stopped runs that had no failed test; quick task `261222-i0x` lost at least 8 runs to the old limit [M].

Half of the pure time is in 8 classes [M]:

| Class | Tests | Seconds | Cause [C] |
| --- | ---: | ---: | --- |
| `CampaignCostTests` | 50 | 24.6 | 6 speed guards (100 people, 300 zombies, 90 steps each) and 1 memory guard |
| `MapIdTests` | 15 | 24.5 | 6 IDs × 6 names = 36 played runs of 320 steps, each loading all tables |
| `CampClearingTreesTests` | 35 | 21.8 | 4 rows × 33 start distances × 3.5 s of game time |
| `CampaignTableExtremesTests` | 18 | 20.3 | every numeric field × 2 values, each with a table load and a played run |
| `CampCoherenceTests` | 15 | 19.0 | the same populated camp is built again in most tests |
| `CampaignWireTests` | 25 | 6.5 | – |
| `CampWorkPlacesTests` | 26 | 5.1 | – |
| `CampaignFixtureTests` | 52 | 4.4 | – |

42 rows of 1 s or more hold 47 % of the time; 1,768 rows take under 10 ms.

### 3.2 Verification groups [M, phase 7; no newer per-group time exists]

| Group | Cases now | Seconds | Process starts per run [C] |
| --- | ---: | ---: | --- |
| rules | 365 | 4,841–4,889 (about 80 min, about 20 GB) | 365 + about 84 restores + about 142 builds inside the tests |
| engine | 14 | 1,056–1,070 | 14 + 16 game builds + 16 Godot starts |
| state | 44 | 135 | 44 |
| pins | 25 | 112 | 25 |
| runner | 32 | 77 | 32 + 17 full `check.cjs` child runs |
| docs | 40 | 68 | 40 |

`verification.rules` had no complete run in phase 8 and one run was stopped because of it in task `261223-m4l` [M]. `asset-pipeline` tier 2 took 7,318 s in phase 7 [M].

### 3.3 Headless game groups [M]

| Group | Rows | Seconds |
| --- | ---: | ---: |
| campaign.headless + .lan | 13 + 5 | 1,406 |
| camp.headless | 20 | 648 (15 rows, before PR #44) |
| survivors.packaged | 1 | 204 |
| survivors.headless | 7 | 137 |
| camp.headless.lan | 3 | 89 |

Inside `campaign.headless`: `retreat` 299 s (two full runs in one row), `archetypes` 225 s, `belongings` 189 s, `nights` 136 s. These four are about 60 % of the 13 solo rows [D].

### 3.4 Window pass, phase 8, about 102 min [M]

| Block | Seconds | Share |
| --- | ---: | ---: |
| survivors.inspection, 18 rows, 3 calls | 2,334 | 38 % |
| campaign.inspection, 11 rows | 870 | 14 % |
| camp.inspection, 6 rows | 584 | 10 % |
| gameplay + LAN foundation + hub navigation, 20 rows | 786 | 13 % |
| campaign.solo + expanded, 7 rows | 445 | 7 % |
| campaign.lan, 3 rows | 410 | 7 % |
| camp.solo, 10 rows | 314 | 5 % |
| camp.lan + survivors.solo + survivors.lan | 260 | 4 % |

The three inspection groups are 3,788 s = 62 % [D]. Four hub rows (H14, H16, H17, H18) alone take about 1,180 s. The same 18 survivors.inspection rows ran in 1,662 s in one call in phase 7 and in about 2,340 s as three calls in phase 8 [M].

### 3.5 Fixed cost per `check.cjs` call

Wall time minus row time is 72–78 s for single-row calls (`retaliation` 72, `lan.start` 72, `walls` 75, `races` 75, `guards` 76, `solo.map` 78) [M]. It consists of [C]:

- Toolchain check, locked restore and `dotnet build --no-incremental --disable-build-servers -p:UseSharedCompilation=false` of the whole solution, for every call, even for one row (`tools/game-tests/basic.cjs:83-87`).
- A copy of the project without `.import` files and a full headless editor import, per scenario group, per gameplay window call and once per `lan-checks` network row (`tools/lan-checks/network.cjs:24-42`, `:455-461`).
- Hub groups copy the source, import and build once more: 96 s [M] (`tools/asset-pipeline/scenarios.cjs:138-177`).

The split between build and import is not recorded.

### 3.6 Sessions, 2026-12-15 → 12-27 [M]

| Fact | Value |
| --- | --- |
| Active session time | 252 h |
| Time with nothing happening except a build or test wait | 105 h (42 %) |
| `check.cjs` calls | 1,139; total 92.6 h; 23 % failed |
| Direct `dotnet test` calls | 527; 13.9 h; 33 % failed |
| Sleep/poll calls waiting for a run | 2,131; median 176 s; 249 chains of more than 2 polls, longest 29 |
| Runner invocations with exactly 1 case | 606 of 1,144 |
| Reruns of an identical command in one session | 789 extra runs, 30.8 h |
| Context compactions | 471 (178 in the phase 8 session) |
| Subagents | 492, about 150 of them reviews |

Fail rate by run size [M]:

| Cases in the run | Runs | Failed |
| --- | ---: | ---: |
| 1 | 606 | 26 % |
| 2–4 | 310 | 30 % |
| 5–10 | 99 | 25 % |
| 11–30 | 88 | 34 % |
| 31 and more | 41 | **76 %** |

Failure causes of the 584 failed test and build calls [M]:

| Cause | Calls | Hours | Is it a game defect? |
| --- | ---: | ---: | --- |
| Game rule or assertion | 201 | 6.8 | yes, or a test-first red run |
| Compile or analyzer error | 162 | 2.0 | code style, found by the build |
| Unidentified (log deleted) | 68 | 13.6 | unknown |
| Stale hash, pin, binding or membership | 54 | 6.3 | **no** |
| Timeout or wait condition | 41 | 7.0 | mostly script timing or PC load, by the sessions' own diagnosis |
| `GODOT_MISSING` | 23 | 0.1 | **no** |
| Wrong usage or folder | 11 | 0.1 | **no** |
| Focus or desktop lock | 10 | 1.8 | **no** |
| Dirty tree or review gate | 7 | 0.2 | **no** |
| File lock (`EBUSY`) | 2 | 1.3 | **no** |

At least 107 failed calls and 9.8 h had a cause outside the game and the test logic [D].

## 4. Findings: pure tests and verification groups

| # | Finding | Evidence | Change | Saving |
| --- | --- | --- | --- | --- |
| P1 | Each verification case is its own `dotnet` process | `tools/verification/check.cjs:319-325`: loop over cases with `--filter-trait Case=<id>` | Run all cases of a group in one process and split the report by `Case` trait; keep a process of its own only for cases that build or start something | 276 of the 365 `rules` cases are in-memory Roslyn tests; 39 such tests take 3.4 s in one process [M]. About 275 process starts and 275 `msbuild` starts go away. `rules`: about 80 min → 10–15 min [E] together with P2 |
| P2 | 48 `rules` cases each copy `core`, restore and clean-build the same source before their real check; 16 architecture cases do the same with one model build | `tests/verification/EnforcementTests.cs` (`VerifyConsumer`), `ArchitectureRuleTests.cs:136,192`, `BuildFixture.cs:20,78` | One shared restored and built copy per run (class fixture) | about 60 of 84 restores and 60 of 142 builds [D] |
| P3 | Pure tests run serially | `tools/game-tests/basic.cjs:14`: `--parallel none`. `tests/verification/CampSerialGroup.cs` already keeps 4 timing classes (30 s) serial "after the parallel classes" | Remove `--parallel none` for `basic.pure`; add `CharacterSoundTests` and `CrowdStepsTests` (wall-time asserts of 4 ms and 1 ms) to the serial group or widen their limits | 256 s → about 86 s with 4 workers, about 58 s with 8 [D, perfect scaling]. CI runners have fewer cores |
| P4 | Engine group builds the game and starts Godot 16 times for 4 modes | `tests/verification/EngineRun.cs:28`, `EngineCaseTests.cs`: 7 cases call the identical `Check(id)` with mode `valid` | One build, one launch per mode, shared by the cases | 12 builds and 12 Godot starts; about 17 min → about 5 min [E] |
| P5 | Six verification groups never share setup | `tools/game-tests/suites.cjs` batches by row; each group runs SDK checks, restore, build, listing and two SHA-256 snapshots of `src`, `docs`, `specs` | One setup for all selected groups | 5 setups per full verification run |
| P6 | 18 tests run twice | 9 `RandomContractTests` carry `Tier=1` and a `Case`; 3 `gameplay-checks.core.*` and 6 `lan-checks.core.*` rows start `Tier=1` tests again | Remove the second run | 18 process starts |
| P7 | `MapIdTests.OrdinaryId_PlaysAndLoads` multiplies 6 IDs × 6 names | `tests/verification/MapIdTests.cs:118` | Each ID once and each name once: 11 runs instead of 36 | about 16 s [D] |
| P8 | `CampaignCost` speed guards cost 23.7 s per run with a limit of 160 ms per step, ten times the 16 ms target | `tests/verification/CampaignCostTests.cs:537-588,671` | Run them only when `core` changes, or outside the basic check | 23.7 s; they stay serial after P3 |
| P9 | Three slow classes rebuild the same world per test | `CampCoherenceTests`, `CampClearingTreesTests` (33 distances), `CampaignTableExtremesTests` | Cache the built world as `CampaignCoherenceTests.cs:713,719` already does (140 tests in 4.0 s); thin the 33 distances | up to about 40 s serial [E]; lowers the parallel floor of P3 |
| P10 | 14 of 32 runner cases only call `node -e` on two functions | `tests/verification/RunnerContractTests.cs` | Make them plain node tests in `tools/verification/check.test.cjs`, which the basic check already runs | 14 process starts |

Wrong or weak tests [C]:

| Test | Problem |
| --- | --- |
| `CampaignCostTests.cs:718` `CampaignCost_Steps_AreMeasured` | 8 rows return at once without `KZ_CAMPAIGN_COST` and count as 8 passes |
| `RunnerContractTests.cs:284` `Assert_RealControl_Passes` | `(2 + 2).ShouldBe(4)` in its own process |
| 7 engine cases (`ac-14`, `ac-15`, `ac-17`, four `edge.rule-06.*`) | Names promise ordering, idempotency and concurrency; all run the same check |
| `R-83.positive`, `ac-10.complete`, `docs.projects` | All three only validate the repository documents |
| `NamespaceRuleTests`, `ComplexityRuleBuildTests`, `StructureRuleBuildTests` (4 tests) | No runner starts them, but `docs/code/README.md:13` names them as the proof of their rules |
| `SnapshotTests`, `RestoreAtomicityTests`, `StateInputTests` (32 tests) | They test `ExampleState` and `SnapshotCodec`, which only each other use, not the game's own save |
| `SurvivorsPublicationTests.cs:43`, `HostileRowsTests.cs:294` | Protocol version written as a literal; failed right after the version changed |
| Five tests that parse the repository's own C# source text (`HubResourceRetentionTests`, `CampaignConvergenceTests.cs:141`, `PortalStageTests.cs:612`, `CampaignFixtureTests.cs:712`, `RandomContractTests.cs:275`) | Break on a rename or reformat |
| `state.uncontrolled` | Timed out in phase 7 and again in task `261223-m4l` |

Not found: duplicate edge IDs, copy-paste test methods in gameplay classes, tests that read old runs or `.phase*` folders. 46 clusters of methods that differ only in literals exist (194 methods), 34 of them in the analyzer tests; merging them saves time only while P1 is open.

## 5. Findings: headless game runs

| # | Finding | Evidence | Change | Saving |
| --- | --- | --- | --- | --- |
| H1 | One full state record is appended to `frames.ndjson` every frame, with a file open and close each time; headless runs at up to about 145 frames per second | `game/foundation/automation/FoundationDiagnostics.cs:161-175`; `FrameLogRule.cs` shortens only above 64 bodies; record 9–108 KB [M] | Write a complete record on change or every 100 ms, keep every played cue; hold the file open; cap headless runs with `--max-fps 60` | Most of the 9 GB of `campaign.headless` and 7 GB of a window pass [E]. Drivers that judge consecutive frames need a check first |
| H2 | Every `check.cjs` call rebuilds cleanly and re-imports | section 3.5 | Key the build output and the imported project copy by commit and reuse them inside one task; keep the clean build for CI and the final pass | about 1 min per call after the first [E]; 606 single-case calls in the sessions |
| H3 | No engine fast-forward. Rows step simulated time through a file handshake polled every 25 ms: far steps up to 180 s, near steps 150–1,000 ms | `FoundationFixtureEntry.cs`, `tests/scenarios/camp-headless.cjs`, `tools/lan-checks/network.cjs:120` | Start modes at a later time of day for `nights`, `sources`, `retreat`, `lan.start` (start modes exist only for places, not for times) | part of about 630 s [E] |
| H4 | `archetypes` and `belongings` start the same siege and fight the same way | `tests/scenarios/campaign-headless.cjs`; 414 s together [M] | One fight, both sets of checks | up to about 190 s [E]; one failure then hides two rows |
| H5 | `frames()` re-reads and re-parses the whole record file every 25 ms in LAN network rows and `basic.headless` | `tools/lan-checks/network.cjs:13`; other drivers read incrementally | Incremental reader | not measured |
| H6 | Six headless LAN rows take the desktop lock although they open no window | `tools/lan-checks/network.cjs` imports `acquireLock` | No lock for headless rows | 248 s of lock time per run; other sessions waited for it in phase 8 [M] |
| H7 | Headless groups run one after another | `tools/game-tests/suites.cjs` | Run groups in parallel from one build: ports, user data and project copies are already private | up to the length of the shorter groups; four rows already failed under CPU load, so start with 2 in parallel |

## 6. Findings: window runs

| # | Finding | Evidence | Change | Saving |
| --- | --- | --- | --- | --- |
| W1 | The hub driver starts a new `powershell.exe` for every input and every capture | `tools/asset-pipeline/scenarios.cjs:587-611,796`; its comment gives about 1 s per start; a wheel action measured 2.1 s. The LAN driver already keeps one process (`tools/lan-checks/rendered.cjs:39`) | Use the persistent driver in the hub | The hub is 3,788 s of the pass. Inputs were not counted, so no figure; probably the largest cut in window time |
| W2 | The gameplay-checks window driver does the same | `tools/gameplay-checks/rendered.cjs:134`: 9 rows in 225–279 s against 10 LAN rows in about 100 s [M] | Same driver | 2–3 min [E] |
| W3 | 18 survivors.inspection rows are selected at every phase end with no declared inputs | `tools/game-tests/catalog.cjs:319-321` (`phaseEnd: true`) | Select them by inputs (`game/inspection/`, assets, hub tools) | 28–39 min per phase end when the hub is unchanged [M] |
| W4 | survivors.inspection ran as three calls | 1,662 s in one call, about 2,340 s in three [M] | One call again; the split was made for the 256 MiB debugger traffic cap (F58), which H1 reduces | about 11 min [M] |
| W5 | Old foundation rows stay always selected: `gameplay-checks.rendered.tracer` and `lan-checks.rendered.walkers` as Critical; all phase 2 and 3 window rows on any change in `game/foundation/` | `catalog.cjs:75-78`, `catalog.json:4431-4437` | `survivors.solo.world` and `survivors.lan.population` cover launch, menu, start and walking with the real game; make them the smoke set | about 13 min per affected run [M, the 20-row block] |
| W6 | Each behaviour is proven at 3–5 levels | walking: pure, `survivors.headless.world`, `survivors.solo.world`, `.movement`, four `gameplay-checks` rows, `lan walkers`. Food sale: 4 rows. Wall build: 6 rows. Victory and defeat: 5 rows | Keep in the window row only what a window adds (drawn controls, pictures, physical keys); remove state checks a headless row already makes, for example the motion speeds in `survivors.solo.movement` | shorter rows; needs a row-by-row read. No complete window row was found that reads only state, except `gameplay-checks.rendered.resources` |
| W7 | Pictures are checked for size, format and colour count only; an agent or person judges them afterwards | `tools/lan-checks/png.cjs` | Pixel comparison with committed baseline images (section 8); review only changed pictures | review turns; also catches the flaws that made task `261223-m4l` repeat its final pass six times (walls and portals 7 px above ground) |

## 7. Findings: rules, selection, CI and the task pipeline

### 7.1 Rules that multiply runs

| # | Finding | Evidence | Change |
| --- | --- | --- | --- |
| R1 | Step 8 of `docs/workflow/local-testing.md` demands the entire selected set again after any repair: about 100 min window + about 70 min headless, + 80 min with `rules` | Session `25230507` completed its 67-row window set 6 times; session `38b3c7eb` ran 85 window rows fully twice plus partial repeats. User messages of 2026-12-26: "return only tests for failed moments. Not full run. Because it takes too long", "Only affected tests", "Run full test suit only at the end. If some test fails - after fix rerun only those tests." | Rewrite step 8: after a repair, rerun the failed rows and the rows whose declared inputs the repair changed. One full pass per task, at the end, not repeated for a script-only or picture-only fix |
| R2 | Every fix needs a new commit and a new clean code review file before any window row may run | `check.cjs` `codeReview`; phase 8: 19 review rounds, 145 findings; phase 7: 13 runs, 30 repair rounds | Require the review once before the final pass; for repair reruns accept the last review plus the diff since it |
| R3 | A change in `tests/scenarios/`, `tools/lan-checks/`, `core/`, `game/foundation/` or `content/config/` selects survivors, camp and campaign together, headless and window | `tools/game-tests/catalog.json:4414-4416` | Map each driver file to its own group; a fix in `campaign-headless.cjs` then selects one group |
| R4 | Camp and campaign window rows also carry the tags `solo-rendered` and `inspection` | catalog tags; a change in `game/inspection/`, `game/assets/` or even `02-SCENARIOS.md` selects them | Remove the two tags from those rows |
| R5 | `.editorconfig`, `Directory.Build.*`, the test project or an unmapped file in `tests/verification/` select all six verification groups | `sharedRuleInputs` in `catalog.cjs` | Affordable after P1, P2 and P4; no rule change needed then |
| R6 | A second run on the desktop fails at once with `DESKTOP_LOCKED` instead of waiting | `tools/gameplay-checks/desktop-lock.cjs`; 23 hits; explicit waits of 83, 76 and 48 min between sessions | Wait in a queue with a time limit |
| R7 | Stored checksums of the specification and of documents fail runs | 54 failed calls, 6.3 h, plus 782 hash and pin commands, 4.2 h | Drop pins on text files that Git already versions; keep pins only for downloaded tools and binary assets |
| R8 | `KZ_GODOT` is missing in the app shell | 23 failed calls in 10 sessions; 530 commands set it inline | Read the path from a local settings file in `.local/` when the variable is unset |

### 7.2 How sessions use the tests

| # | Finding | Evidence | Change |
| --- | --- | --- | --- |
| S1 | Large runs start before small ones are green | 76 % of runs with more than 30 cases failed, usually on 1–8 cases; in one run 53 of 54 blocked cases came from one startup error | A fixed ladder in the workflow page: build → changed pure classes → one smoke row per kind → the full selection once. A startup failure stops the run instead of blocking each row |
| S2 | `--case basic.strict-build` is the compile step: 241 direct calls, median 44 s, clean rebuild every time | 95 calls in one session | A documented incremental `dotnet build` for the inner loop; the strict clean build only before a commit is pushed |
| S3 | `--failed` exists and was used 5 times in 1,139 calls | section 3.6 | Name it in the repair step of the workflow page as the command to use |
| S4 | Waiting is done by polling: 2,131 sleep calls, each a model turn | 249 chains, longest 29 | Start long runs in the background and wait for the completion notice; one fallback check after the expected duration |
| S5 | The same documents are read again by most agents: specification 955 reads by 222 agents, `catalog.json` 360 by 135, `local-testing.md` 240 by 137 | transcripts | A one-page test quick reference (commands, ladder, limits); `check.cjs --list` output instead of reading the 4,400-line `catalog.json` |
| S6 | Runs of several sessions disturb each other: two parallel runs caused 4 time-limit failures; `EBUSY` on shared files | sessions `38b3c7eb`, `1707b53d` | Covered by R6, H6 and W-series; with in-process input (section 8) windows stop competing for focus |

### 7.3 CI (`.github/workflows/basic-checks.yml`)

Last 200 runs, 2026-12-23 → 12-27 [M]: 130 passed, 68 failed, median 6.9 min, 90th percentile 8.6 min, maximum 16.4 min. Total 1,326 run-minutes, each with two OS jobs. Step "Run basic checks" took 413–472 s of a 7.5 min run; setup about 35–70 s.

| # | Finding | Evidence | Change |
| --- | --- | --- | --- |
| C1 | CI is the test loop of some tasks | `feature/261223-m4l-camp-buildings`: 76 runs, 56 failed, 53 in a row. The same 182–185 pure tests failed in 6 consecutive pushes; `TEST_DISCOVERY_ASCII` failed 10 pushes in a row | Run `check.cjs --pr` locally (207 s median) before pushing a draft PR; with P3 it takes about 2 min |
| C2 | A new push does not cancel the old run | no `concurrency` block; three runs of one branch were in progress together on 2026-12-27 | `concurrency` with `cancel-in-progress: true` per PR |
| C3 | Caches are not shared between PRs and exceed the limit | only trigger is `pull_request`; 77 caches, 10.76 GB against a 10 GB default limit | Add a `push` run on `dev` that fills the caches; PR jobs only restore. It also tests the merged `dev`, which nothing tests today |
| C4 | A PR that changes only documents runs the full check | no path filter | Run only the repository checks for it. This report's PR is such a case |
| C5 | Pure tests are serial in CI too | P3 | P3 |

## 8. Better ways to test a Godot game

Checked against Godot 4.7.2 source and documentation on 2026-12-27. None of this was tried in this project; savings are not measured.

| # | Technique | Facts | Fit | What it needs |
| --- | --- | --- | --- | --- |
| G1 | **Input inside the game process in window runs** | Headless runs already deliver keys and mouse with `Input.ParseInputEvent` (`FoundationAutomation.cs`). Window runs use OS input, which needs the foreground window, the desktop lock and the 2×2 grid. In a normal window `Viewport.GetMousePosition()` returns the real OS cursor ([viewport.cpp](https://github.com/godotengine/godot/blob/4.7.2-stable/scene/main/viewport.cpp)), so injected mouse moves are not seen | **High.** Removes focus failures (`OWNED_FOCUS_UNACKNOWLEDGED` 22, `DRIVER_*_NOT_OWNED`), the turn-taking of LAN peers and the limit of one window run per PC | One pointer value in the game that remembers the last mouse event, used at 5 call sites (`FoundationWorldInput.cs:246,399`, `InventoryPanePointer.cs:56,67`, `InventoryPaneMenu.cs:82`); a test-only "treated as focused" switch; the project setting `display/window/size/no_focus` for the window. Keep a small OS-input set for real focus and cursor behaviour |
| G2 | **`--fixed-fps` for headless solo rows** | Constant delta, no frame sleep, no real-time sync ([command line tutorial](https://docs.godotengine.org/en/4.7/tutorials/editor/command_line_tutorial.html)). The game steps its simulation from `delta` but reads `Time.GetTicksMsec()` in 17 places in `game/foundation` | **High** for the 13 solo campaign rows (about 19 min). Not for LAN rows: each peer would run at its own speed | One injectable game clock first |
| G3 | `--max-fps 60` in headless runs | Without a window the engine runs at up to about 145 frames per second ([os.cpp](https://github.com/godotengine/godot/blob/4.7.2-stable/core/os/os.cpp)) | **High** for record volume (H1): about 2.4 times fewer records. Saves disk, not time | `idleWindow` checks need at least 60 frames in 2 s; do not go below 60 |
| G4 | Step the engine-free core directly for long campaign rules | `_coordinator.Update(elapsedMilliseconds)` is callable without Godot; `CampConvergenceTests` already compares host and guest this way | **High.** The cheapest place for long-running rules and host/guest convergence | Keep a few headless rows for scene wiring |
| G5 | Pixel comparison with baseline images | [pixelmatch](https://github.com/mapbox/pixelmatch) 8.0.0 (JavaScript, small) or [odiff](https://github.com/dmtrKovalenko/odiff) 4.5.1 (faster, native binary). Practice from the [Playwright guide](https://playwright.dev/docs/test-snapshots): baselines made in the same environment, wait for two equal frames, small tolerance, baseline changes reviewed in Git | **High.** The tools already decode PNG | Frozen clock and seed for the captured scenes; one baseline set per renderer |
| G6 | Window tests in CI on Linux with Xvfb and Mesa llvmpipe | Used by [gdUnit4-action](https://github.com/godot-gdunit-labs/gdUnit4-action); the window tests already use the `gl_compatibility` renderer | Medium. After G1 and G5 | Own baselines; slow CPU rendering |
| G7 | True offscreen rendering (`--offscreen`) | Not in any release: [PR #94530](https://github.com/godotengine/godot/pull/94530), [PR #103062](https://github.com/godotengine/godot/pull/103062) unmerged. `--headless` has a dummy renderer and cannot make pictures | None now | – |
| G8 | Test frameworks | [gdUnit4Net](https://github.com/godot-gdunit-labs/gdUnit4Net): stable 5.0.0 lists Godot up to 4.4; 5.1.0-rc7 lists 4.7.2; uses VSTest while this project uses Microsoft Testing Platform. [GoDotTest](https://github.com/chickensoft-games/GoDotTest) 2.0.54: in-game runner, no parallel runs. [GodotTestDriver](https://github.com/chickensoft-games/GodotTestDriver) 3.1.93: input and fixture helpers. GUT and gdUnit4 are GDScript | Low. None covers several game processes, evidence or the catalog. Extending `FoundationAutomation` costs less than a migration | – |
| G9 | xUnit parallel collections | [xUnit documentation](https://xunit.net/docs/running-tests-in-parallel): parallel by class is the default | **High**: this is P3 | – |
| G10 | Several multiplayer peers in one process | `SceneTree.SetMultiplayer(api, path)` allows it; the game drives `ENetMultiplayerPeer` directly, and input, focus and audio are shared singletons | Low. G4 with an in-memory `IConnectionService` gives more | – |

## 9. Plan

Order: cheapest and safest first. Each step is independent unless "needs" names another.

### Block A: runner switches and rules (small changes, largest return)

| Step | Change | Files | Saving | Risk |
| --- | --- | --- | --- | --- |
| A1 | One process per verification group instead of one per case (P1) | `tools/verification/check.cjs` | `rules` about 80 min → 10–15 min with A2 [E]; about 100 fewer starts in the other groups | A crashing case takes its group's process down: keep per-case processes for the build and Godot cases |
| A2 | Shared built copy for `EnforcementTests` and `ArchitectureRuleTests` (P2) | `tests/verification/BuildFixture.cs` and both classes | about 60 restores and 60 builds per `rules` run | low |
| A3 | Parallel pure tests (P3), with the two wall-time classes moved to the serial group | `tools/game-tests/basic.cjs:14`, `CampSerialGroup` members | about 170–200 s per basic check on the PC [D] | hidden shared state; prove with 5 repeated runs |
| A4 | Rewrite step 8 and the review rule (R1, R2) in `docs/workflow/local-testing.md` | docs | one full pass per task instead of 2–6: 100–170 min each | a regression outside the declared inputs is found one pass later |
| A5 | Select survivors.inspection by inputs (W3); remove the wide tags (R3, R4) | `tools/game-tests/catalog.cjs:319-321`, `catalog.json` | 28–39 min per phase end; a full window pass per script-only fix | a missing input mapping skips an affected row: add the mapping test first |
| A6 | CI: `concurrency`, `push` on `dev`, documents-only filter (C2, C3, C4) | `.github/workflows/basic-checks.yml` | one run per superseded push; warm caches | low |
| A7 | Workflow page: test ladder, `--failed`, incremental build for the inner loop, background runs without polling, local `--pr` before a push (S1–S4, C1) | `docs/workflow/local-testing.md`, one new quick-reference page | most of the 30.8 h of identical reruns and of the 53-run CI streaks cannot repeat | none |

### Block B: driver and runner work

| Step | Change | Needs | Saving |
| --- | --- | --- | --- |
| B1 | Persistent PowerShell driver in the hub and gameplay-checks (W1, W2) | – | a large part of 3,788 s hub time and 2–3 min [E]; measure the input count first |
| B2 | Frame record on change, file kept open, `--max-fps 60` headless (H1, G3) | check of drivers that judge consecutive frames | most of 9 GB + 7 GB; lifts the reason for the three-call split (W4, 11 min) |
| B3 | Reuse build and imported project per commit inside a task (H2) | – | about 1 min per `check.cjs` call after the first |
| B4 | Engine group: one build, four launches (P4); shared setup of the groups (P5) | A1 | about 12 min per `engine` run [E] |
| B5 | No desktop lock for headless LAN rows; lock queue instead of an immediate failure (H6, R6) | – | 248 s of lock per run; no failed starts |
| B6 | Remove double runs and dead tests (P6, P10, the weak-test table) | – | 32 process starts; 4 orphan tests get a runner or are deleted |
| B7 | Slow pure classes (P7, P8, P9) | A3 | about 60–80 s serial [E] |
| B8 | Drop checksum pins on Git-tracked text (R7); `KZ_GODOT` from a local settings file (R8) | – | 77 failed calls, about 6.4 h in the measured period |

### Block C: change how the game is driven

| Step | Change | Needs | Saving |
| --- | --- | --- | --- |
| C1 | Pointer and focus switches, then in-process input in no-focus windows (G1). Prove with `survivors.solo.movement` and `survivors.lan.population` | – | window groups can run in parallel and beside other sessions; focus failures end |
| C2 | One game clock, then `--fixed-fps` for the 13 solo campaign rows (G2) | – | most of about 19 min [E] |
| C3 | Start modes at a later time of day; merge `archetypes` and `belongings` (H3, H4) | – | up to about 13 min [E]; less after C2 |
| C4 | Baseline pictures with pixel comparison (G5, W7) | frozen clock (C2) for captured scenes | review only changed pictures |
| C5 | Reduce window rows to what a window adds; new smoke set from game rows (W5, W6) | C1 | about 13 min per affected run, shorter rows |
| C6 | Parallel headless groups (H7) | B3 | up to half of the headless time on this PC [E] |

### Expected result after block A and B [D/E]

| Run | Today | After |
| --- | --- | --- |
| Basic check (`--pr`) on the PC | 380 s | about 150–200 s |
| `verification.rules` | about 80 min | 10–15 min |
| `verification.engine` | about 17 min | about 5 min |
| Window pass when the hub is unchanged | about 102 min | about 60 min, less after B1 |
| Full passes per task | 2–6 | 1 |
| Run records of `campaign.headless` | about 9 GB | under 2 GB |

## 10. Not established

Each item needs one measured run before the step that depends on it.

- Per-case times of the verification groups and the current time of `rules` and `engine` after their case counts fell (A1, B4).
- Real scaling of parallel pure tests on the PC and on CI runners (A3).
- Number of inputs per hub row and seconds per PowerShell start (B1).
- Share of build against import in the 72–78 s per call (B3).
- Share of the 9 GB by file (B2).
- Compiler time against analyzer time in the strict build.
- Whether a no-focus window stays usable for every drawn control, and whether a window placed off-screen stays there (C1).
- Why `--parallel none` was chosen. Decision U-67 in `261223-m4l-DECISIONS.md` rejects parallel runs because "some tests measure time" and does not mention `CampSerialGroup`.
- 68 failed calls (13.6 h) have no identifiable cause because their logs were deleted with the run folders.
