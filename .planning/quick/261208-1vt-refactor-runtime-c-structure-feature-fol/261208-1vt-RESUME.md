# Resume point: quick task 261208-1vt (updated 2026-12-13)

Resumed 2026-12-13 after the pause. Rows 48, 49, 18, 50, 51 and 52 are done; nothing is in flight when this was written.

## Where it stands

- Branch `feature/261208-1vt-code-structure-refactor`, draft PR #25 to `dev` (never merge; mark ready only at the end).
- Done and pushed: every master-plan row up to 18 and rows 43–52 (the whole `FoundationCampWindow` split; row 18 promoted the 25 camp model A nested types). Rows 19–26 and 27–29 remain.
- Last code commit: `f760562a` (plan 52; `FoundationCampRoster` split into `CampRosterReader` and `CampRosterWording`; plan 51 split `FoundationCampQuote` into `CampQuoteReader` and `CampQuoteViews`; plan 50 split `FoundationCampInteraction` into `CampWindowChrome`, `CampWindowSiteState`, `CampWindowRequests`; `FoundationCampWindow` has no violation left, at 18 methods, 15 of 15 fields, 483 lines).
- Measure after plan 52: totals SIZE_FILE_LINES/SIZE_TYPE_LINES/SIZE_METHODS/SIZE_FIELDS/PARTIAL/NESTED 22/21/19/12/5/41, 537 files, 623 types, 120 violations. The structure tool file `structure/SymbolNames.cs` was patched by plan 18 (needed by every promotion of a linked source) and is committed.

## Next steps, in order

1. Row 19 (camp model B: `FoundationCampSites`, `FoundationCampCopy`, `FoundationCampAudio`); read `261208-1vt-18-SUMMARY.md`, `261208-1vt-50-SUMMARY.md`, `261208-1vt-51-SUMMARY.md` and `261208-1vt-52-SUMMARY.md` "Next plan must know" and the row texts in the master plan first (the window is at 15 of 15 fields, so it must not gain a field), then rows 19–26, then plans 27 and 28 (analyzers), then plan 29 (re-derive pins and run the full test proof once).
2. Final review: gsd-code-reviewer (`REVIEW.md`), gsd-verifier (`VERIFICATION.md`), STATE.md via `gsd-tools quick-tasks-append`, mark PR #25 ready, clean up the worktree.

## Standing rules

- Each plan runs in a fresh planner subagent, then a fresh executor subagent.
- Per plan: the strict build and static checks only. All tests run once, in plan 29 and the final review.
- Never create `partial` types except on GodotObject-derived types. Do not fix SCR0001–0003, SCR0008 or SCR0009.
- If a planner splits a row, insert the new rows (next free number: 53) after their parent row in `261208-1vt-PLAN.md`.
- Threat IDs continue from T-1vt-365.
- Commit messages end with the attribution line the session reminder gives for the current model (Sonnet 5.5 since 2026-12-13).
