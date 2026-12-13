# Resume point: quick task 261208-1vt (updated 2026-12-13)

Resumed 2026-12-13 after the pause. Rows 48, 49 and 18 are done; nothing is in flight when this was written.

## Where it stands

- Branch `feature/261208-1vt-code-structure-refactor`, draft PR #25 to `dev` (never merge; mark ready only at the end).
- Done and pushed: every master-plan row up to 18 and rows 43–49 (the whole `FoundationCampWindow` split; row 18 promoted the 25 camp model A nested types). Rows 50–52 (new, from the row 18 split), 19–26 and 27–29 remain.
- Last code commit: `e92e79e1` (plan 18 task 2; the 25 camp model A types are top-level; `FoundationCampWindow` has no violation left, at 18 methods, 15 of 15 fields, 481 lines).
- Measure after plan 18: totals SIZE_FILE_LINES/SIZE_TYPE_LINES/SIZE_METHODS/SIZE_FIELDS/PARTIAL/NESTED 25/22/22/12/5/41, 526 files, 616 types, 127 violations. The structure tool file `structure/SymbolNames.cs` was patched by plan 18 (needed by every promotion of a linked source) and is committed with the SUMMARY.

## Next steps, in order

1. Row 50 (split `FoundationCampInteraction`), then 51 (`FoundationCampQuote`), then 52 (`FoundationCampRoster`); read `261208-1vt-18-SUMMARY.md` "Next plan must know" and the row texts in the master plan first (the window is at 15 of 15 fields, so it must not gain a field), then rows 19–26, then plans 27 and 28 (analyzers), then plan 29 (re-derive pins and run the full test proof once).
2. Final review: gsd-code-reviewer (`REVIEW.md`), gsd-verifier (`VERIFICATION.md`), STATE.md via `gsd-tools quick-tasks-append`, mark PR #25 ready, clean up the worktree.

## Standing rules

- Each plan runs in a fresh planner subagent, then a fresh executor subagent.
- Per plan: the strict build and static checks only. All tests run once, in plan 29 and the final review.
- Never create `partial` types except on GodotObject-derived types. Do not fix SCR0001–0003, SCR0008 or SCR0009.
- If a planner splits a row, insert the new rows (next free number: 53) after their parent row in `261208-1vt-PLAN.md`.
- Threat IDs continue from T-1vt-328.
- Commit messages end with the attribution line the session reminder gives for the current model (Sonnet 5.5 since 2026-12-13).
