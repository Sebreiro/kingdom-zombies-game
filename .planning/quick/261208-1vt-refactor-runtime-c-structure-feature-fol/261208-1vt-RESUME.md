# Resume point: quick task 261208-1vt (updated 2026-12-14)

Resumed 2026-12-13 after the pause. Rows 48, 49, 18, 50, 51, 52, 19, 53, 54, 55, 20, 56, 57, 58 and 59 are done; nothing is in flight when this was written.

## Where it stands

- Branch `feature/261208-1vt-code-structure-refactor`, draft PR #25 to `dev` (never merge; mark ready only at the end).
- Done and pushed: every master-plan row up to 18 and rows 43–53 and 19 (the whole `FoundationCampWindow` split; row 18 promoted the 25 camp model A nested types). Rows 60 and 61 (new, from the row 20 split: `FoundationInventoryWorkspace`), 21–26 and 27–29 remain.
- Last code commit: `96e27199` (plan 59, row 59: the workspace target inspection group moved into `InventoryPaneTarget` and the external session group into `InventoryPaneExternal`; the workspace has 45 methods, 14 fields in 3 partial parts of 572, 128 and 344 lines; plan 58 `c55be5ad`, row 58: the workspace bag window group moved into `InventoryPaneBags` and the pointer, drag and press group into `InventoryPanePointer`; the workspace has 63 methods, 26 fields in 3 partial parts of 566, 128 and 663 lines; plan 57 `6ff21895`, row 57: the workspace send and feedback group moved into `InventoryPaneSend` and the item menu and split dialog into `InventoryPaneMenu`; the workspace has 82 methods, 36 fields in 3 partial parts of 680, 421 and 662 lines; plan 56 `0b5c595f`, row 56: the private `Press` and `TargetRegion` records became `InventoryPanePress` and `InventoryPaneTargetRegion`, the workspace Layout part moved into `InventoryPaneLayout` and `InventoryPanePopup`; the workspace has 98 methods, 43 fields in 3 partial parts; plan 20 `4b637f79`: row 20: `FoundationInventoryInteraction` promoted to `InventoryModel*` and split into `InventoryInputRules`, `InventoryReadback`, `InventoryRequests`; `FoundationEquipmentProjection` promoted to `EquipmentProjection*`; plan 54, rows 54 and 55: the 11 nested `FoundationCampAudio` types became `CampAudio*`, the engine part became the unlinked `CampAudioPlayer`, the JSON reads became the static `CampAudioJson`; `FoundationCampAudio` is a static class of 15 methods, 348 lines; plan 53; `FoundationCampCopy` split into `CampCopyLoader`, `CampCopyReader`, `CampCopyFormat` after `Argument` and `Row` were promoted; the structure tool file `structure/Promote.cs` was patched by plan 53 and is committed; plan 19: `FoundationCampSites` split into `CampOrderReader` and `CampOrderLines` after 7 nested types became `CampOrder*`; plan 52 split `FoundationCampRoster` into `CampRosterReader` and `CampRosterWording`; plan 51 split `FoundationCampQuote` into `CampQuoteReader` and `CampQuoteViews`; plan 50 split `FoundationCampInteraction` into `CampWindowChrome`, `CampWindowSiteState`, `CampWindowRequests`; `FoundationCampWindow` has no violation left, at 18 methods, 15 of 15 fields, 483 lines).
- Measure after plan 59: totals SIZE_FILE_LINES/SIZE_TYPE_LINES/SIZE_METHODS/SIZE_FIELDS/PARTIAL/NESTED 16/17/15/11/2/10, 588 files, 641 types, 71 violations (the camp folder has none left). The structure tool file `structure/SymbolNames.cs` was patched by plan 18 (needed by every promotion of a linked source) and is committed.

## Next steps, in order

1. Rows 60 and 61 in order (row 60 first: the draw groups of the workspace External part into plain unlinked `InventoryPane*` classes that take the workspace as owner, then the External part is deleted; reach the helpers as `PaneLayout.X`, `PanePopup.X`, `PaneSend.X`, `PaneMenu.X`, `PaneBags.X`, `PanePointer.X`, `PaneExternal.X` and `PaneTarget.X`; the row texts in the master plan carry the notes from plans 56 to 59), then rows 21–26, then plans 27 and 28 (analyzers), then plan 29 (re-derive pins and run the full test proof once). Read the `261208-1vt-59-SUMMARY.md` and earlier "Next plan must know" sections first (the camp window is at 15 of 15 fields).
2. Final review: gsd-code-reviewer (`REVIEW.md`), gsd-verifier (`VERIFICATION.md`), STATE.md via `gsd-tools quick-tasks-append`, mark PR #25 ready, clean up the worktree.

## Standing rules

- Each plan runs in a fresh planner subagent, then a fresh executor subagent.
- Per plan: the strict build and static checks only. All tests run once, in plan 29 and the final review.
- Never create `partial` types except on GodotObject-derived types. Do not fix SCR0001–0003, SCR0008 or SCR0009.
- If a planner splits a row, insert the new rows (next free number: 62) after their parent row in `261208-1vt-PLAN.md`.
- Threat IDs continue from T-1vt-474.
- Commit messages end with the attribution line the session reminder gives for the current model (Sonnet 5.5 since 2026-12-13).
