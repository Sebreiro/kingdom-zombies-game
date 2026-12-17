---
phase: quick-261217-sjc
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  # Task 1: runner discovery guards and the basic.repository minimum
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/check.test.cjs
  - src/godot-game/tools/game-tests/basic.cjs
  - src/godot-game/tools/game-tests/basic.test.cjs
  # Task 2: group test sources as catalog inputs, group-name agreement, docs rebind gate floor
  - src/godot-game/tools/game-tests/catalog.cjs
  - src/godot-game/tools/game-tests/catalog.test.cjs
  - src/godot-game/tools/verification/rebind-gates.cjs
  - src/godot-game/tools/verification/bindings.test.cjs
  # Task 3: documents, backlog removal, final gate
  - docs/workflow/verification.md
  - docs/workflow/local-testing.md
  - .planning/ROADMAP.md
autonomous: true
requirements: [QUICK-261217-SJC]

estimate:
  tokens: 60000
  raw_tokens: 60000
  tasks: 3
  confidence: low

must_haves:
  truths:
    - "A verification run or --list fails with DISCOVERY_FLOOR when any of the seven groups holds fewer cases than its floor in FLOORS"
    - "A verification run or --list fails with DISCOVERY_CASE when a test of a Group class has no Case trait and carries neither a Check nor a Tier trait"
    - "A verification run or --list fails with DISCOVERY_CATALOG when a discovered group has no floor and catalog row, or a catalog group has no case"
    - "Catalog load fails with CATALOG_VERIFICATION_GROUPS when the catalog rows, the runner floors and the Group traits in the test sources name different groups"
    - "At --phase-end a changed EnforcementTests.cs selects verification.rules, a changed SnapshotTests.cs selects verification.state, a changed helper without a trait or a deleted file under tests/verification selects all six groups, and a Tier-only test file selects none"
    - "The docs rebind gate fails when the docs group passes fewer cases than the docs floor, and basic.repository fails when fewer than two tests carry Check=repository"
    - "The existing runner contract cases (check.cjs --group runner) and game-tests check.cjs --pr still pass"
    - "docs/workflow/verification.md and docs/workflow/local-testing.md state what is checked, and the ROADMAP backlog no longer lists 999.8, 999.9 and 999.10"
  artifacts:
    - path: "src/godot-game/tools/verification/check.cjs"
      provides: "FLOORS, requireGroups, single unfiltered listing in discover, Group-without-Case rule in fromListing"
      contains: "DISCOVERY_FLOOR"
    - path: "src/godot-game/tools/verification/check.test.cjs"
      provides: "Negative and positive proofs of the discovery guards with fabricated listings"
    - path: "src/godot-game/tools/game-tests/catalog.cjs"
      provides: "Scan of Group traits in the test sources, per-group inputs, unmapped-source rule, CATALOG_VERIFICATION_GROUPS"
      contains: "CATALOG_VERIFICATION_GROUPS"
    - path: "src/godot-game/tools/verification/rebind-gates.cjs"
      provides: "Docs gate that compares n with the docs floor"
  key_links:
    - from: "src/godot-game/tools/verification/check.cjs discover"
      to: "requireGroups(fromListing(listing))"
      via: "every listing, including --list, passes the guards before selection"
      pattern: "requireGroups\\(fromListing"
    - from: "src/godot-game/tools/game-tests/catalog.cjs"
      to: "src/godot-game/tools/verification/check.cjs FLOORS"
      via: "require of ../verification/check.cjs and the name agreement at catalog load"
      pattern: "verification/check\\.cjs"
    - from: "src/godot-game/tools/game-tests/basic.cjs repositoryControls"
      to: "src/godot-game/tools/verification/check.test.cjs"
      via: "basic.repository runs the guard proofs in every --pr"
      pattern: "verification/check\\.test\\.cjs"
    - from: "src/godot-game/tools/verification/rebind-gates.cjs judgeDocs"
      to: "FLOORS.docs"
      via: "require of ./check.cjs"
      pattern: "FLOORS"
---

<objective>
Guard the verification case set (backlog 999.8, 999.9 and 999.10, promoted by the creator as one quick task).

After quick task 261208-1vt the verification runner finds its cases through the `Case` and `Group` xUnit traits of the
built test assembly. A lost trait, a mistyped group or a removed test shrinks the set and the run still prints
`PASS n/n`. This plan makes that fail:

- 999.8: a shrinking set fails (a Group test without a Case, a group below its floor, a docs rebind below the floor,
  fewer than two `Check=repository` tests), with seven floor numbers and no second list of case names.
- 999.9: every discovered group has exactly one catalog row, checked by the runner on the assembly and by the catalog
  on the test sources.
- 999.10: a group is reselected at `--phase-end` when the test sources that carry its `Group` trait change.

Purpose: `PASS n/n` must mean the intended cases ran, and a phase end must rerun a group whose members changed.
Output: guards in `verification/check.cjs`, per-group source inputs in `game-tests/catalog.cjs`, a docs gate floor,
node proofs for every guard, corrected documents, and a backlog without the three promoted items.

No C# file and no game runtime file changes in this plan. If a step seems to need a C# change, stop and report it.
</objective>

<execution_context>
@.claude/gsd-core/workflows/execute-plan.md
@.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@.planning/STATE.md
@AGENTS.md
@docs/workflow/verification.md
@docs/workflow/local-testing.md
@docs/workflow/cleanup.md
@.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-REVIEW-114.md
@src/godot-game/tools/verification/check.cjs
@src/godot-game/tools/verification/rebind-gates.cjs
@src/godot-game/tools/game-tests/catalog.cjs
@src/godot-game/tools/game-tests/basic.cjs

<facts_observed_at_planning>
Observed in this worktree (branch feature/261217-sjc-guard-verification-case-set, cut from origin/dev 7639e7d7) on
2026-12-17. The worktree had no built test assembly, so these facts come from the sources, not from a listing.
Task 1 measures the listing and the measured values win.

1. Group traits. 31 of the 168 `.cs` files under `src/godot-game/tests/verification/` (without `bin` and `obj`) carry
   a literal `Trait("Group", "<name>")`: rules 17 files, state 4, pins 3, engine 3, docs 2, runner 1, control 1
   (`RunnerProcessFixture.cs`). No file names a group through a constant.
2. Case counts by source (test methods equal Case traits in every grouped file but one): rules 365, engine 13,
   runner 32, pins 25, docs 40, state 44, control 4, total 523. They equal the REVIEW-114 numbers.
3. The one Group test without a Case trait is `ConfigurationTests.Check_GameCompileItems_NameExistingFiles`. Its
   attributes are `[Fact, Trait("Tier", "1")]`. It carries NO `Check` trait: "Check" is only the method name prefix.
   It belongs to `basic.pure` (Tier=1), not to `basic.repository`. Only two tests carry `Trait("Check", "repository")`
   (`docs.projects` and `ac-10.complete`), and both have a Case trait.
4. In grouped files a `Tier` trait is always on a method, never on a class (`ConfigurationTests.cs` 1,
   `RandomContractTests.cs` 9, each of those nine also has a Case).
5. Files without a Group trait: 73 carry only `Tier` traits (the pure gameplay and foundation tests that
   `basic.pure` runs), 64 carry no trait at all (helpers such as `ProofProtocol.cs` and `BuildFixture.cs`, and test
   classes other adapters run by name). No file has a Case trait without a Group trait.
6. `RunnerProcessFixture.CopyFixtureInputs` copies only `check.cjs`, `bootstrap.cjs`, `toolchain.json`, `dotnet.cjs`
   and `workspace-paths.cjs` into each isolated fixture root, and `RunnerProcessFixture.Finish` kills a fixture run
   after 5 seconds. So `check.cjs` must not require a new module, and discovery must not start a second process.
7. `game-tests/catalog.json` `impact.pure` already covers `src/godot-game/tests/verification/`, so `affected()` never
   reports such a path as `SELECTION_UNKNOWN_IMPACT`. The new rule only adds verification rows to the selection.
8. `verification/check.cjs` requires only `bootstrap.cjs`, `dotnet.cjs` and `workspace-paths.cjs`. No tool requires
   `game-tests/catalog.cjs` except `game-tests` files and one scenario test, so `catalog.cjs` may require
   `../verification/check.cjs` without a cycle.
9. Hosted CI runs only `game-tests/check.cjs --pr`. Its `basic.repository` case runs the node files in
   `repositoryControls` of `basic.cjs`. A node test outside that list never runs in a pull request.
10. Existing C# assertions on `fromListing` that must keep their results: `runner.selection` (empty listing gives
    DISCOVERY_EMPTY, a Group test without Case gives DISCOVERY_CASE, a Case test without Group gives DISCOVERY_GROUP,
    a repeated id gives DISCOVERY_DUPLICATE) and `edge.rule-01.empty` (empty listing gives DISCOVERY_EMPTY).
11. `toolchain.json` pins Node 24.22.1 and `node --version` on this machine printed v24.22.1.
12. `.planning/ROADMAP.md` has 17 backlog headings that start with `### Phase 999.`; the three promoted numbers
    appear nowhere else in the repository.
</facts_observed_at_planning>

<decisions_refined_from_the_code>
The creator approved the design in the planning request. These five details differ because the code forces them.
Each is implemented as written here; the summary must repeat them for the creator.

R1 (999.8a exemption). The decided exemption was "tests carrying a `Check` trait", with the pins test as its example.
   Fact 3 shows that test carries `Tier`, not `Check`. The exemption is therefore: a Group test without a Case trait
   is accepted only when it carries a `Check` trait or a `Tier` trait, that is, when a `basic.*` check runs it. No C#
   file changes and pins stays at 25. The floor of the group still protects an exempt test that used to be a case.
R2 (999.8a listing). The decided design added a second, unfiltered listing. Fact 6 forbids a second process. `discover`
   asks for ONE unfiltered listing instead of the filtered one, and `fromListing` skips tests that are not runner
   cases.
R3 (999.9 names). `check.cjs` cannot require `game-tests/catalog.cjs` (fact 6). The keys of `FLOORS` in `check.cjs`
   are the group names the runner compares the listing with. `catalog.cjs` requires `check.cjs` and fails at load when
   its six rows, the floor keys without `control`, and the Group traits in the sources differ.
R4 (999.10 unmapped rule). A file under `src/godot-game/tests/verification/` selects all six groups when no
   verification row covers it, EXCEPT a test file that carries `Tier` traits and neither a `Group` nor a `Case` trait.
   Such a file is a `basic.pure` test file; `basic.pure` runs at every phase end. Without this exception every game
   phase (each adds Tier-1 tests there) would select all six groups, which contradicts the cost rule of
   `docs/workflow/local-testing.md` ("Otherwise the strict build is the regression check"). Helpers without a trait,
   untagged test classes, files with a Case and no Group, non-C# files and deleted files still select all six.
R5 (proof in pull requests). The guard proofs live in the new `verification/check.test.cjs`, and `basic.cjs` adds it
   to `repositoryControls` (fact 9), so every `--pr` run executes them.
</decisions_refined_from_the_code>
</context>

<tasks>

<task type="tracer">
  <name>Task 1: Runner discovery guards end to end (999.8a, 999.8b, 999.8d, runner half of 999.9)</name>
  <files>src/godot-game/tools/verification/check.cjs, src/godot-game/tools/verification/check.test.cjs, src/godot-game/tools/game-tests/basic.cjs, src/godot-game/tools/game-tests/basic.test.cjs</files>
  <precondition>`node --version` prints v24.22.1 (the Node pinned in src/godot-game/tools/verification/toolchain.json; see docs/workflow/setup.md), and no other check holds .local/locks/check.lock.</precondition>
  <read_first>
    src/godot-game/tools/verification/check.cjs (fromListing, discover, select, main, module.exports);
    src/godot-game/tools/game-tests/basic.cjs (repositoryControls, membersOf, xunit, the basic.repository branch);
    src/godot-game/tools/game-tests/basic.test.cjs (style of the pure-function tests);
    src/godot-game/tests/verification/RunnerContractTests.cs lines 372-404 and PinEdgeTests.cs lines 32-44 (the C# assertions that must keep passing; do not edit these files);
    src/godot-game/tests/verification/RunnerProcessFixture.cs (CopyFixtureInputs and Finish: why check.cjs gets no new require and no second listing).
  </read_first>
  <behavior>
    Tests in the new check.test.cjs (node:test, fabricated listings, no process and no assembly):
    - fromListing: a test with neither Case nor Group is skipped; a Tier-only test is skipped; a listing that holds only such tests gives DISCOVERY_EMPTY; an empty tests array gives DISCOVERY_EMPTY.
    - fromListing: a test with Group and no Case gives DISCOVERY_CASE and the message names the test; the same test with a Check=repository trait, or with a Tier=1 trait, is skipped and the other rows are returned.
    - fromListing: Case without Group gives DISCOVERY_GROUP; a repeated id gives DISCOVERY_DUPLICATE; valid rows come back sorted by group, then id.
    - requireGroups(rows, floors): rows that meet every floor are returned unchanged; one group one case short gives DISCOVERY_FLOOR and the message holds the group name, the count and the floor; two short groups are both named in one message.
    - requireGroups: a row whose group is not a floor key (for example a mistyped "rulez") gives DISCOVERY_CATALOG naming that group; a floor key with no row gives DISCOVERY_CATALOG naming that group; the control group below its floor gives DISCOVERY_FLOOR.
    - FLOORS: frozen, its keys are exactly rules, engine, runner, pins, docs, state and control, and every value is a positive integer; CONTROL is "control".
    Tests added to basic.test.cjs:
    - verifyMembership(listed, expected, minimum): two equal lists of two names pass; equal lists of one name give REPOSITORY_TEST_FLOOR; lists that differ give REPOSITORY_TEST_MEMBERSHIP.
  </behavior>
  <action>
    Step 1, build and measure (before any edit). Run `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` once; it restores and builds the whole solution in this new worktree, test assembly included. Then run `node src/godot-game/tools/verification/check.cjs --list` with the unchanged runner and count the rows per group. Expected from the sources: rules 365, engine 13, runner 32, pins 25, docs 40, state 44, control 4 (523 rows). Use the measured counts as the floors. If a measured count differs from the expected one, use the measured one and record both in the summary.

    Step 2, write check.test.cjs first (red), then change check.cjs (green). All changes stay inside check.cjs; add no require to it (fact 6).

    a. FLOORS (999.8b): add one frozen constant FLOORS beside CONTROL with the seven measured numbers, keyed by group name. Its comment says: the fewest cases each group may hold; lower a number only in the change that removes cases; raise it when cases are added; the keys are also the only group names the runner accepts.

    b. fromListing (999.8a, R1, R2): it now receives the unfiltered listing. Keep the first check (tests missing, not an array, or empty gives DISCOVERY_EMPTY). For each test read its Case, Group, Check and Tier trait values. A test with no Case and no Group is skipped. A test with a Group and no Case is skipped when it carries a Check or a Tier trait, otherwise it is rejected with DISCOVERY_CASE and its display name. A test with a Case keeps today's rules unchanged: one valid id or DISCOVERY_CASE, one valid group or DISCOVERY_GROUP, a repeated id is DISCOVERY_DUPLICATE. When no row remains after the loop, reject with DISCOVERY_EMPTY. Return the rows sorted as today. Update the JSDoc line above the function to say which tests are skipped and why.

    c. requireGroups(rows, floors = FLOORS) (999.8b and the runner half of 999.9): a new pure function with a JSDoc line. Count the rows per group. First compare names: a discovered group that is not a key of floors, or a key of floors with no row, is rejected with the new diagnostic DISCOVERY_CATALOG; the message names every such group and says which direction failed (no catalog row, or no case). Then compare counts: every group whose count is below its floor is rejected with the new diagnostic DISCOVERY_FLOOR; the message lists every short group as name, measured count and floor, so a conscious lowering needs no second run. Return rows.

    d. discover (R2): remove the Case filter arguments from the listing command so one unfiltered listing is read, and return requireGroups(fromListing(listing)). Add a comment that one listing serves both the cases and the Group-without-Case rule because the runner contract fixtures bound a whole run to five seconds. `--list` calls discover, so it fails closed too; that is intended.

    e. Exports: add FLOORS, CONTROL and requireGroups to module.exports. Correct the header comment on line 3 only if it becomes untrue (case names still come only from the assembly; the floors are counts).

    Step 3, basic.cjs (999.8d, R5).
    a. Add `tools + '/verification/check.test.cjs'` to repositoryControls so basic.repository runs the guard proofs in every `--pr`.
    b. Add an exported pure function verifyMembership(listed, expected, minimum): it asserts that the two sorted name lists are equal with the existing message REPOSITORY_TEST_MEMBERSHIP, and that listed holds at least minimum names with the new message REPOSITORY_TEST_FLOOR. xunit takes the membership as a trait pair plus a minimum and calls verifyMembership; the basic.repository branch passes Check=repository with minimum 2. basic.pure is unchanged.
    c. Rewrite the comment above xunit: the comparison only proves that the xunit trait filter and the node-side trait read agree; the minimum of two is what notices a lost or mistyped Check trait.

    Do not edit any C# file. If `--list` fails with DISCOVERY_CASE on the real assembly, a Group test other than `ConfigurationTests.Check_GameCompileItems_NameExistingFiles` lacks a Case: stop, do not widen the exemption, and report the test names.
  </action>
  <verify>
    <automated>node --test src/godot-game/tools/verification/check.test.cjs src/godot-game/tools/game-tests/basic.test.cjs</automated>
    <automated>node src/godot-game/tools/verification/check.cjs --list | node -e "let s='';process.stdin.on('data',d=>s+=d).on('end',()=>{const c={};for(const r of JSON.parse(s))c[r.group]=(c[r.group]||0)+1;const f=require('./src/godot-game/tools/verification/check.cjs').FLOORS;console.log(JSON.stringify(c));process.exit(Object.keys(f).length===Object.keys(c).length&&Object.keys(f).every(g=>c[g]===f[g])?0:1)})"</automated>
    <automated>node src/godot-game/tools/verification/check.cjs --cases runner.selection,runner.process.timeout,runner.process.repeat,edge.rule-01.empty</automated>
  </verify>
  <acceptance_criteria>
    - Baseline at origin/dev 7639e7d7: the first command fails because check.test.cjs does not exist; the second fails because check.cjs exports no FLOORS.
    - The first command reports 0 failed tests, and its output lists the new fromListing, requireGroups, FLOORS and verifyMembership tests.
    - The second command exits 0 and prints the seven per-group counts; they equal FLOORS exactly (floors are the measured values) and sum to the measured total.
    - The third command prints `PASS 4/4 selected obligations`: a real run goes through the single unfiltered listing and the guards, the two C# cases that assert fromListing still pass unchanged, and the timeout and repeat fixtures still finish inside their 5 second bound.
    - `git status --porcelain` lists no file under src/godot-game/tests/ and no file outside the four task files.
  </acceptance_criteria>
  <done>A real `--list` and a real four-case run pass through the new guards on the built assembly; fabricated listings prove DISCOVERY_CASE (with the Check or Tier exemption), DISCOVERY_CATALOG in both directions and DISCOVERY_FLOOR; basic.repository requires two Check=repository tests and runs check.test.cjs. Committed as one task commit.</done>
</task>

<task type="auto" tdd="true">
  <name>Task 2: Group test sources as catalog inputs, name agreement at catalog load, docs gate floor (999.10, catalog half of 999.9, 999.8c)</name>
  <files>src/godot-game/tools/game-tests/catalog.cjs, src/godot-game/tools/game-tests/catalog.test.cjs, src/godot-game/tools/verification/rebind-gates.cjs, src/godot-game/tools/verification/bindings.test.cjs</files>
  <read_first>
    src/godot-game/tools/game-tests/catalog.cjs (ruleInputs, sharedRuleInputs, verificationRows, loadCatalog, covers, affected, select);
    src/godot-game/tools/game-tests/catalog.json (impact.pure and neutralPaths only);
    src/godot-game/tools/game-tests/catalog.test.cjs (the two verification tests near lines 369-390 and CatalogInputs_NamedPaths_ExistInTheCheckout);
    src/godot-game/tools/verification/rebind-gates.cjs (child, the docs section, runGate, module.exports);
    src/godot-game/tools/verification/bindings.test.cjs (the docs judge test near line 184 and the passes and fails helpers).
  </read_first>
  <behavior>
    Tests added to catalog.test.cjs (write them first):
    - classifySources with fabricated file texts: a file with one Group literal maps to that group; a file with two different Group literals maps to both; a file with Tier traits and neither Group nor Case is "outside"; a file with a Case and Tier but no Group is neither mapped nor outside; a file with no trait is neither.
    - The loaded catalog: the inputs of verification.rules include src/godot-game/tests/verification/EnforcementTests.cs, those of verification.state include SnapshotTests.cs, those of verification.docs include DocumentationTests.cs; no verification input holds a bin or obj path segment; RunnerProcessFixture.cs (control) stays an input of verification.runner only.
    - phase-end selection with changes [EnforcementTests.cs]: the selected verification rows are exactly [verification.rules], reason "declared input changed". With [SnapshotTests.cs]: exactly [verification.state].
    - phase-end selection with [ProofProtocol.cs] (a helper without a trait) and, separately, with [RemovedTests.cs] (a path that does not exist): all six verification rows are selected, reason "verification source outside every group changed".
    - phase-end selection with [Phase07CampSeamTests.cs] (Tier-only): no verification row. With a path under tests/verification/bin/: no verification row. None of these selections throws SELECTION_UNKNOWN_IMPACT.
    - Group-name agreement: the pure checker passes for the real three name sets; it throws CATALOG_VERIFICATION_GROUPS when a source file names "rulez" (the message names the group and the file), when a catalog group has no source file, and when a floor key has no catalog row.
    - verificationRows(root) legacy ids, sorted, equal the keys of FLOORS without CONTROL, sorted.
    Tests changed in bindings.test.cjs:
    - judgeDocs: PASS floor/floor passes; PASS (floor-1)/(floor-1) and PASS 0/0 fail with "below the floor"; FAIL 35/36, PASS 35/36 and an empty stdout fail with "missing"; exit 1 fails with "exit 1"; the module no longer exports the launch precondition function.
  </behavior>
  <action>
    catalog.cjs (999.10, R3, R4).

    a. Require FLOORS and CONTROL from `../verification/check.cjs` at the top (fact 8: no cycle).

    b. Add an exported pure function classifySources(files), where files is a list of path and text pairs. It returns the map from group name to its sorted file paths, and the set of "outside" paths. A file belongs to every group whose literal `Trait("Group", "<name>")` it contains (allow spaces inside the parentheses). A file is "outside" when it contains a `Trait("Tier", ...)` literal and neither a Group nor a Case trait literal (R4).

    c. Add verificationSources(root): walk `src/godot-game/tests/verification/` recursively, skip every directory named bin, obj or .godot, read each `.cs` file, and pass repository-relative forward-slash paths to classifySources. A missing folder is an error (CATALOG_VERIFICATION_SOURCES), never an empty result. The result may be cached per root for the life of the process.

    d. verificationRows(root): keep the six rows and every field as today, and build `inputs` as the unique union of sharedRuleInputs, the hand-declared ruleInputs of the group, and the scanned files of that group. No per-file list is typed anywhere. Files of the control group get no row. Update the comment above the function to say that the test sources that carry the Group trait are found by the scan. Its only outside caller is catalog.test.cjs; update that call.

    e. Name agreement (catalog half of 999.9): add an exported pure checker that takes the catalog group names (keys of ruleInputs), the floor names (keys of FLOORS without CONTROL) and the scanned group names with their files (without CONTROL), and throws CATALOG_VERIFICATION_GROUPS when the three sets are not equal. The message names each differing group, the side that lacks it, and for a source-only name the file that carries it. Call it in loadCatalog before validateCatalog.

    f. loadCatalog: pass root to verificationRows and attach the "outside" set to the catalog as a non-enumerable property beside root, manifests and declared.

    g. select, phase-end mode only: compute once the changed paths that (1) start with `src/godot-game/tests/verification/`, (2) hold no bin, obj or .godot path segment, (3) are covered by no verification row's inputs, and (4) are not in the "outside" set. When that list is not empty, every verification row counts as changed. Give those rows the reason "verification source outside every group changed"; a row selected through its own inputs keeps "declared input changed". A deleted file is in no scan result, so rules 3 and 4 make it select all six, as decided. Leave affected(), neutralPaths and the impact data untouched (fact 7).

    h. Export classifySources and the name checker with the existing exports.

    rebind-gates.cjs (999.8c).

    i. judgeDocs reads the docs floor from FLOORS of `./check.cjs`. It keeps the exit check, then requires the line `PASS n/n selected obligations` with equal numbers (otherwise the reason keeps the word "missing"), then requires n to be at least the floor (otherwise the reason is "docs PASS n/n is below the floor F").

    j. Remove the unreachable launch precondition function, its call, its export and the `launched` fact of collectDocs: `child()` already throws GateFailure when the runner cannot start and runGate reports that as FAIL. Replace the comment above the docs section so it states the floor rule and where a spawn failure is reported. Do not leave a comment that names the removed function.

    k. bindings.test.cjs: rewrite the docs judge test to the behaviour above; build the stdout lines from the floor constant instead of a typed number; rename the test title to match.

    No C# file changes. Run the solution build only if a C# file changed, which this task must not do.
  </action>
  <verify>
    <automated>node --test src/godot-game/tools/game-tests/catalog.test.cjs src/godot-game/tools/game-tests/runner.test.cjs src/godot-game/tools/verification/bindings.test.cjs</automated>
    <automated>node -e "const c=require('./src/godot-game/tools/game-tests/catalog.cjs');const k=c.loadCatalog(process.cwd());const t='src/godot-game/tests/verification/';const v=f=>c.select(k,{mode:'phase-end',value:8,changes:[t+f]}).selected.filter(r=>r.adapter==='verification').map(r=>r.legacyId).join();const got=[v('EnforcementTests.cs'),v('SnapshotTests.cs'),v('ProofProtocol.cs'),v('RemovedTests.cs'),v('Phase07CampSeamTests.cs')].join('|');console.log(got);process.exit(got==='rules|state|rules,engine,runner,pins,docs,state|rules,engine,runner,pins,docs,state|'?0:1)"</automated>
  </verify>
  <acceptance_criteria>
    - Baseline at origin/dev 7639e7d7: the second command prints `||||` and exits 1 (no verification row is selected for any of the five paths), which is finding MD-03.
    - The first command reports 0 failed tests; the earlier catalog tests pass without an edit other than the verificationRows call.
    - The second command prints `rules|state|rules,engine,runner,pins,docs,state|rules,engine,runner,pins,docs,state|` and exits 0.
    - The docs judge test proves a pass below the floor fails, and the gates module exports no launch precondition.
    - `git status --porcelain` lists only the four task files.
  </acceptance_criteria>
  <done>Each verification row's inputs include the test sources that carry its Group trait, found by a scan; an unmapped or deleted source selects all six groups and a Tier-only test file selects none; catalog load fails when catalog rows, runner floors and source traits name different groups; the docs rebind gate enforces the docs floor. Committed as one task commit.</done>
</task>

<task type="auto">
  <name>Task 3: Documents, backlog removal and the final gate (999.8e, LO-06, creator roadmap instruction)</name>
  <files>docs/workflow/verification.md, docs/workflow/local-testing.md, .planning/ROADMAP.md</files>
  <read_first>
    docs/workflow/verification.md lines 21-35 (the runner paragraph and the selection paragraph);
    docs/workflow/local-testing.md line 33 (group selection);
    .planning/ROADMAP.md, section "Backlog" (17 entries; the three promoted ones sit between the entries 999.7 and 999.11);
    docs/workflow/cleanup.md (task-end cleanup rules).
  </read_first>
  <action>
    a. docs/workflow/verification.md (999.8e). In the runner paragraph replace the sentence that says no list of names, ids or counts lives in a second file and that a new test needs both traits or discovery fails. The new text states exactly what is checked after this change: no list of test names or ids lives in a second file; discovery reads one unfiltered listing; a test with a Case trait and no Group trait fails (DISCOVERY_GROUP); a test of a Group class without a Case trait fails (DISCOVERY_CASE) unless it carries a Check or a Tier trait, because a basic check runs it; a group name without a catalog row, or a catalog group without a case, fails (DISCOVERY_CATALOG); a group with fewer cases than its floor fails (DISCOVERY_FLOOR); the seven floors are the constant FLOORS in the runner, lowered only in the change that removes cases and raised when cases are added; a test with neither trait is not a runner case, and only the floor of its group notices a case that lost both traits. Add that `--list` applies the same checks. In the same paragraph say that basic.repository requires at least two tests tagged Check=repository. In the selection paragraph add the two new failures (a group below its floor, a group without a catalog row) to the list of failures before selection.

    b. docs/workflow/local-testing.md line 33 (LO-06 and 999.10). The sentence there makes the runner the owner of the declared inputs. Rewrite it to the per-group rule: a verification group is an affected regression only when the phase branch changed an input that this group declares. Name three kinds of input and take the first kind from `ruleInputs` in catalog.cjs as it stands after Task 2, not from memory: (1) the paths the catalog declares for the group (today: the analyzers, their tests and the `docs/code/` pages for rules; the proof scenes for engine and state; the runner tools for runner; the pin and package files for pins; the documentation checker and the two index pages for docs), (2) the test source files that carry the group's Group trait, found by a scan when the catalog loads, and (3) the shared build inputs (`.editorconfig`, the build properties and targets, the test project and its lock file). Then add: a changed or deleted file under `src/godot-game/tests/verification/` that belongs to no group selects all six groups, except a test file that carries only Tier traits, which `basic.pure` already runs at every phase end. Keep the closing sentence about the strict build.

    c. Search docs/ for a list that enumerates the runner's discovery diagnostics (search for DISCOVERY_DUPLICATE). Where such a list exists, add the two new diagnostics. Change nothing else there.

    d. .planning/ROADMAP.md (explicit creator instruction; it overrides the rule that quick tasks do not edit the roadmap). Use scoped edits only. In the Backlog remove the three whole sections numbered 999.8, 999.9 and 999.10, each from its heading through its "Plans:" list. Leave every other backlog entry, its number and its text unchanged, including 999.17. Do not renumber.

    e. Final gate, once, in this order, never two at a time (each verification run holds .local/locks/check.lock):
       1. `node --test src/godot-game/tools/verification/check.test.cjs src/godot-game/tools/game-tests/basic.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs src/godot-game/tools/game-tests/runner.test.cjs src/godot-game/tools/verification/bindings.test.cjs`
       2. `node src/godot-game/tools/verification/check.cjs --group runner` (expects `PASS 32/32 selected obligations`, or the measured runner count).
       3. `node src/godot-game/tools/verification/rebind-gates.cjs --base origin/dev docs` (runs the docs group through the changed gate; expects a line that starts with `PASS docs PASS 40/40`, or the measured docs count). If it fails, run `node src/godot-game/tools/verification/check.cjs --group docs` to read the failing case; a docs case that fails on the new wording is fixed in the wording, not in the test.
       4. `node src/godot-game/tools/game-tests/check.cjs --pr` (expects 4 of 4 passed; basic.repository now runs check.test.cjs and requires two Check=repository tests).
       Record each command, its summary line and its run id in the summary. No game window is opened in this task.

    f. Summary content. Repeat R1 to R5 from the plan context for the creator, the measured floors, and one note: backlog entry 999.17 item (3) (the local-testing.md wording, LO-06) is now done but the entry was left unchanged as instructed.

    g. Follow docs/workflow/cleanup.md for the outputs this task created under .local/ (dry run first), before the task is reported complete.
  </action>
  <verify>
    <automated>test "$(grep -cE '^### Phase 999\.(8|9|10):' .planning/ROADMAP.md)" = "0" && test "$(grep -c '^### Phase 999\.' .planning/ROADMAP.md)" = "14"</automated>
    <automated>test "$(grep -c 'DISCOVERY_FLOOR' docs/workflow/verification.md)" -ge 1 && test "$(grep -c 'DISCOVERY_CATALOG' docs/workflow/verification.md)" -ge 1 && test "$(grep -c "one of the runner's declared inputs" docs/workflow/local-testing.md)" = "0"</automated>
    <automated>node src/godot-game/tools/game-tests/check.cjs --pr</automated>
  </verify>
  <acceptance_criteria>
    - Baseline at origin/dev 7639e7d7: the heading counts are 3 and 17, verification.md names neither new diagnostic, and local-testing.md holds the old wording once. All three quick checks fail at the baseline.
    - After the task: the promoted headings count 0, the backlog headings count 14, and the entries 999.1 to 999.7 and 999.11 to 999.17 are byte-identical to the baseline (`git diff origin/dev -- .planning/ROADMAP.md` shows only removed lines of the three sections).
    - verification.md no longer says that a new test needs both traits or discovery fails; it names the four discovery failures, the Check or Tier exemption, the floors and their constant.
    - Final gate: step 1 reports 0 failed; step 2 prints `PASS n/n selected obligations` with n equal to the runner floor; step 3 prints a `PASS docs PASS n/n` line with n equal to the docs floor; step 4 passes 4 of 4.
    - `git diff --name-only origin/dev` lists only the eleven files of this plan, the summary and the quick-task records; no file under src/godot-game/game/, src/godot-game/core/ or src/godot-game/tests/ changed.
  </acceptance_criteria>
  <done>The two documents describe the checks as they now work, the backlog holds 14 entries without the three promoted ones, and the runner group, the docs group through the rebind gate, and `--pr` pass on the final tree. Committed as one task commit.</done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| test sources and built assembly -> verification runner | The runner trusts the assembly listing to define the required cases; a lost trait or removed test changes what "all" means |
| branch diff -> phase-end selection | The selection trusts declared inputs to decide which groups rerun |
| floors constant -> every guard | One edit to FLOORS lowers what every guard accepts |

## STRIDE Threat Register

No dependency is installed and no network, credential or user input is involved. ASVS level 1; block on high.

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-261217-01 | Tampering | check.cjs discover: a dropped Case trait, a lost Group or a removed test shrinks the set and the run prints PASS | high | mitigate | fromListing rejects Group-without-Case (DISCOVERY_CASE) and requireGroups enforces FLOORS (DISCOVERY_FLOOR) on every run and on --list; proofs in check.test.cjs run in every --pr |
| T-261217-02 | Tampering | A mistyped or new Group value runs under --all but under no catalog row | medium | mitigate | requireGroups compares discovered names with the floor keys (DISCOVERY_CATALOG); catalog load compares rows, floors and source traits (CATALOG_VERIFICATION_GROUPS) |
| T-261217-03 | Repudiation | A phase end skips a group whose members changed, so a broken case set is never run | medium | mitigate | Scanned Group-trait sources are inputs of their group; an unmapped or deleted source selects all six; selection tests in catalog.test.cjs |
| T-261217-04 | Tampering | FLOORS lowered without removing cases, or the Check or Tier exemption used to hide a lost Case | medium | accept | The seven numbers live in one constant in a reviewed file, so a lowering is one visible diff line; an exempt test that used to be a case still trips its group's floor |
| T-261217-05 | Denial of service | A slower discovery breaks the 5 second runner contract fixtures | low | mitigate | One unfiltered listing replaces the filtered one, no second process; Task 1 runs the timeout and repeat fixtures and Task 3 runs the whole runner group |
| T-261217-SC | Tampering | npm/pip/cargo installs | high | mitigate | No package install task exists in this plan; the package-legitimacy gate applies to any install added during execution |
</threat_model>

<verification>
Source coverage audit (every item is covered by a task; nothing is deferred):

| Source | Item | Task |
|--------|------|------|
| GOAL | Detect a shrinking set, tie groups to catalog rows, reselect a group when its test sources change | 1, 2, 3 |
| REQ | QUICK-261217-SJC | 1, 2, 3 |
| CONTEXT 999.8a | Group without Case fails (DISCOVERY_CASE), exemption refined by R1, listing refined by R2 | 1 |
| CONTEXT 999.8b | Seven measured floors in one constant, enforced in the runner (DISCOVERY_FLOOR), node proof | 1 |
| CONTEXT 999.8c | Docs rebind gate compares n with the docs floor; unreachable precondition removed; bindings test updated | 2 |
| CONTEXT 999.8d | basic.repository requires two tests; comment states filter agreement only | 1 |
| CONTEXT 999.8e | verification.md sentence corrected | 3 |
| CONTEXT 999.9 | Discovered groups equal catalog rows in both directions, distinct diagnostic, refined by R3 | 1 (runner), 2 (catalog) |
| CONTEXT 999.10 | Scan of Group traits into inputs, unmapped or deleted selects all six, bin and obj skipped, three named tests, refined by R4 | 2 |
| CONTEXT proof | Node tests for every pure function; C# cases unchanged because no existing assertion changes | 1, 2 |
| CONTEXT docs | verification.md and local-testing.md consistent, LO-06 fixed | 3 |
| CONTEXT roadmap | Backlog sections 999.8, 999.9, 999.10 removed, others unchanged | 3 |
| RESEARCH | None (no research phase) | - |

Out of scope and not planned: LO-02, LO-04, LO-05, backlog 999.14, any game runtime code.

Negative proof per guard, all with fabricated inputs and no edit of real test sources: DISCOVERY_CASE, DISCOVERY_CATALOG
(both directions) and DISCOVERY_FLOOR in check.test.cjs; REPOSITORY_TEST_FLOOR in basic.test.cjs;
CATALOG_VERIFICATION_GROUPS and the selection rules in catalog.test.cjs; the docs floor in bindings.test.cjs.

Run order: build once at the start of Task 1; the node tests of each task after that task; the full selection
(runner group, docs group through the rebind gate, `--pr`) once at the end of Task 3.
</verification>

<success_criteria>
- `node src/godot-game/tools/verification/check.cjs --list` exits 0 on the built tree and its per-group counts equal FLOORS.
- Fabricated listings prove that a Group test without Case, a group below its floor, an unknown group and a catalog group without a case each fail with their own diagnostic.
- `select` in phase-end mode returns verification.rules for EnforcementTests.cs, verification.state for SnapshotTests.cs, all six groups for an unmapped or deleted tests/verification file, and no verification row for a Tier-only test file.
- The docs rebind gate fails below the docs floor; basic.repository fails with fewer than two Check=repository tests.
- `check.cjs --group runner`, the docs group through `rebind-gates.cjs ... docs`, and `game-tests/check.cjs --pr` pass on the final tree.
- `.planning/ROADMAP.md` holds 14 backlog entries; 999.8, 999.9 and 999.10 are gone and the others are unchanged.
- No C# file and no file under src/godot-game/game/ or src/godot-game/core/ changed.
</success_criteria>

<output>
Create `.planning/quick/261217-sjc-guard-the-verification-case-set-detect-a/261217-sjc-SUMMARY.md` when done. It must
hold the measured floors, the five refinements R1 to R5, the final gate commands with their summary lines and run ids,
and the note about backlog entry 999.17 item (3).
</output>
