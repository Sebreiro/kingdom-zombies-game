# Resume point: quick task 261208-1vt (paused 2026-12-10)

Paused by the creator until the weekly token refresh. Nothing is in flight.

## Where it stands

- Branch `feature/261208-1vt-code-structure-refactor`, draft PR #25 to `dev` (never merge; mark ready only at the end).
- Done and pushed: every master-plan row up to 47 in table order, except rows 18–29 and 48–49.
- Last code commit: `93c4d8d8` (plan 47, `CampFoodTab`; `FoundationCampWindow` no longer partial).
- Measure after plan 47: totals SIZE_FILE_LINES/SIZE_TYPE_LINES/SIZE_METHODS/SIZE_FIELDS/PARTIAL/NESTED 26/25/23/13/5/66, 498 files, 613 types, 158 violations.

## Next steps, in order

1. Row 48 (camp site flow and notice): planner, then commit the plan, executor, summary commit, push, PR body update. Read `261208-1vt-47-SUMMARY.md` "Next plan must know" first: `OpenSite` writes the window's `_art`; `CampFeedback` is also used by `Refresh`; `Phase07WorldCueTests` needs at least 4 `Sounds.Add` calls left in the window file.
2. Row 49 (tab layer; window within limits), then rows 18–26, then plans 27 and 28 (analyzers), then plan 29 (re-derive pins and run the full test proof once).
3. Final review: gsd-code-reviewer (`REVIEW.md`), gsd-verifier (`VERIFICATION.md`), STATE.md via `gsd-tools quick-tasks-append`, mark PR #25 ready, clean up the worktree.

## Standing rules

- Each plan runs in a fresh planner subagent, then a fresh executor subagent.
- Per plan: the strict build and static checks only. All tests run once, in plan 29 and the final review.
- Never create `partial` types except on GodotObject-derived types. Do not fix SCR0001–0003, SCR0008 or SCR0009.
- If a planner splits a row, insert the new rows (next free number: 50) after their parent row in `261208-1vt-PLAN.md`.
- Threat IDs continue from T-1vt-297.
