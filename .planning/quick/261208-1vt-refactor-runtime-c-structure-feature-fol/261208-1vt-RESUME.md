# Resume point: quick task 261208-1vt (updated 2026-12-14)

Resumed 2026-12-13 after the pause. Rows 48, 49, 18, 50, 51, 52, 19, 53, 54, 55 and 20 are done; nothing is in flight when this was written.

## Where it stands

- Branch `feature/261208-1vt-code-structure-refactor`, draft PR #25 to `dev` (never merge; mark ready only at the end).
- Done and pushed: every master-plan row up to 18 and rows 43–53 and 19 (the whole `FoundationCampWindow` split; row 18 promoted the 25 camp model A nested types). Rows 56–61 (new, from the row 20 split: `FoundationInventoryWorkspace`), 21–26 and 27–29 remain.
- Last code commit: `4b637f79` (plan 20, row 20: `FoundationInventoryInteraction` promoted to `InventoryModel*` and split into `InventoryInputRules`, `InventoryReadback`, `InventoryRequests`; `FoundationEquipmentProjection` promoted to `EquipmentProjection*`; plan 54, rows 54 and 55: the 11 nested `FoundationCampAudio` types became `CampAudio*`, the engine part became the unlinked `CampAudioPlayer`, the JSON reads became the static `CampAudioJson`; `FoundationCampAudio` is a static class of 15 methods, 348 lines; plan 53; `FoundationCampCopy` split into `CampCopyLoader`, `CampCopyReader`, `CampCopyFormat` after `Argument` and `Row` were promoted; the structure tool file `structure/Promote.cs` was patched by plan 53 and is committed; plan 19: `FoundationCampSites` split into `CampOrderReader` and `CampOrderLines` after 7 nested types became `CampOrder*`; plan 52 split `FoundationCampRoster` into `CampRosterReader` and `CampRosterWording`; plan 51 split `FoundationCampQuote` into `CampQuoteReader` and `CampQuoteViews`; plan 50 split `FoundationCampInteraction` into `CampWindowChrome`, `CampWindowSiteState`, `CampWindowRequests`; `FoundationCampWindow` has no violation left, at 18 methods, 15 of 15 fields, 483 lines).
- Measure after plan 20: totals SIZE_FILE_LINES/SIZE_TYPE_LINES/SIZE_METHODS/SIZE_FIELDS/PARTIAL/NESTED 18/17/15/12/2/10, 579 files, 633 types, 74 violations (the camp folder has none left). The structure tool file `structure/SymbolNames.cs` was patched by plan 18 (needed by every promotion of a linked source) and is committed.

## Next steps, in order

1. Rows 56–61 in order (row 56 first: `FoundationInventoryWorkspace`, split into plain unlinked `InventoryPane*` classes that take the workspace as owner; the row texts in the master plan list the groups and the text tests that follow the moved code), then rows 21–26, then plans 27 and 28 (analyzers), then plan 29 (re-derive pins and run the full test proof once). Read the `261208-1vt-20-SUMMARY.md` and earlier "Next plan must know" sections first (the camp window is at 15 of 15 fields).
2. Final review: gsd-code-reviewer (`REVIEW.md`), gsd-verifier (`VERIFICATION.md`), STATE.md via `gsd-tools quick-tasks-append`, mark PR #25 ready, clean up the worktree.

## Standing rules

- Each plan runs in a fresh planner subagent, then a fresh executor subagent.
- Per plan: the strict build and static checks only. All tests run once, in plan 29 and the final review.
- Never create `partial` types except on GodotObject-derived types. Do not fix SCR0001–0003, SCR0008 or SCR0009.
- If a planner splits a row, insert the new rows (next free number: 62) after their parent row in `261208-1vt-PLAN.md`.
- Threat IDs continue from T-1vt-425.
- Commit messages end with the attribution line the session reminder gives for the current model (Sonnet 5.5 since 2026-12-13).
