# Resume point: quick task 261208-1vt (updated 2026-12-16)

**Amended by the creator on 2026-12-15.** The hand-maintained policy layer (engine-access keys and mirrors, generated-code span pins, linked-source lists, type lists, test catalogs, hash chains) is dropped in a new stage S before the remaining splits. The amendment sections of `261208-1vt-CONTEXT.md` and `261208-1vt-PLAN.md` override older plans and summaries.

## Where it stands

- Branch `feature/261208-1vt-code-structure-refactor`, draft PR #25 to `dev` (never merge; mark ready only at the end). Nothing is in flight.
- Done: plans 01 to 91, 100, 101 (code 12742bbf, 2c73648f) 105 (code eba58325, cb284b18, 7e9d4e11) 106 (code 57c8d5a5, 21b2764a, 4fd991ff) 107 (code 378d83d0, 29a070ae, 9022e179) 102 (code e4476cbe, ef9a1a04, 8bc70043) 103 (code 62d67a95, 47b26892, 10681fb5) 108 (code 9c6d5783, bbf0e916, ca4412c3) 109 (code 23ffb454, 0bbaf7ce), 110 (code 8b00e1c0, cbcf153c, de2e9595) and 104 (code 72611646, 4bf707db, bdafb166). Row 103 and its splits are finished. Plans 108, 109 and 110 (the rest of the old row 103) are written and checked; plan 103 SUMMARY holds their hand-offs. Feature folders and namespaces, the game `.editorconfig` correction and IDE0130, the promotion of nested types, and every split except the four presenter classes below. The last code commit is `f639498b` (plan 91).
- Measure after plan 91: 654 files, 699 types, 14 violations. They are in `AudioPreview`, `BuildingPreview`, `CampLayouts`, `SessionLayouts` and the fixture type `LifecycleFixture+PulseEventHandler` (a `[Signal]` delegate that SCR0015 must allow).
- The whole test suite has not run since plan 01. The `phase1-baseline-mtp` pin is known to be stale, so some policy tests fail today.
- Remaining: rows 92 to 99, 27, 28, 29 (rows 27 and 28 must also amend 0001-enforcement.md for size limits, partial, nested types, complexity warnings), then the final review.

## Next steps, in order

1. Row 100 is DONE (commit bddc6b0a). The creator approved the drop map on 2026-12-16 and answered all 13 questions one by one; the section "Creator's decisions of 2026-12-16" at the top of `261208-1vt-DROP-MAP.md` overrides the map lists where they differ (register.json, rule-matrix.md, provenance files, the project graph and projects.json, and Phase07WorldTests are deleted too; the --pr repository row keeps only the documentation tests). The baseline run of row 100 is in `261208-1vt-100-RUN.json`: one NEW failure, FoundationLanRunnerTests.Evidence_MalformedSubjects_AreRejected (CHILD_TIMEOUT), uninvestigated.
2. Plan 111 is DONE (code d7bc2511, 91ac86b4, 59717c59; REQUIREMENTS.md RULE-02/RULE-03 reworded with an "Amended by the creator on 2026-12-15" note, for the creator to look at). Stage S is finished. Row 104 is DONE (code 72611646, 4bf707db, bdafb166; whole-repository link scan clean, six documentation tests pass). Next: rows 92 to 99 (item 3). Plan 29 reruns doc-counts.cjs --check, case-ids-probe.cjs and doc-links.cjs --stale (counts are typed in verification.md, foundation-checks.md, lan-foundation-checks.md); the 104 SUMMARY holds the hand-off with the stale-hit pages); after any edit of a guide page run asset-bindings.cjs --write (stage S). Never mix --filter-method and --filter-class in one proof-gate focus call (the host ANDs them): run them as two calls. Each SUMMARY has a "Next plan must know" section; master plan rows 105 to 107 and 102 carry the split. Row 102 is done, so rows 92 to 99 may run after 103 and 104.
3. Rows 92 to 99: the remaining presenter splits. A planner may batch them per class. Row 26's notes still apply: `ResourceLibrary` calls `CampLayouts`, `SessionLayouts`, `InventoryLayouts` and `IdentityKit` by simple name, so their top-level names and signatures stay.
4. Rows 27 and 28 (analyzers), then row 29 (final proof). The next free row number is 112.
5. Final review: gsd-code-reviewer (`REVIEW.md`), gsd-verifier (`VERIFICATION.md`), STATE.md via `gsd-tools quick-tasks-append`, mark PR #25 ready, clean up the worktree. At the very end the orchestrator itself deletes the leftover planner scratch folders on drive D (`D:\scr*` folders and `D:\scr*.log` files); the creator approved this, and the safety check refuses subagents.

## Standing rules

- Each plan runs in a fresh planner subagent, then the gsd-plan-checker (max 2 revisions), then a fresh executor subagent (gsd-quick --full flow, resumed by hand; the creator wants it to continue without asking, stopping only on real blockers).
- Per plan: the strict build and the checks its row names. The whole test suite runs in row 100 and in row 29; stage S plans also run the behavior tests of the area they touch.
- Never create `partial` types except on GodotObject-derived types. Do not fix SCR0001–0003, SCR0008 or SCR0009.
- If a planner splits a row, insert the new rows (next free number: 112) after their parent row in `261208-1vt-PLAN.md`.
- Plans, summaries and this note carry no SHA-256 pins of source files.
- Until row 101 lands, the engine-access keys and generated-output rules still hold for any code change; until row 102 lands, so do the linked-source lists.
- Threat IDs continue from T-1vt-1061 (plans 104 and 111 hold T-1vt-1050..1060).
- Commit messages end with the attribution line the session reminder gives for the current model.