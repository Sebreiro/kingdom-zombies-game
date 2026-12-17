# Quick Task 261217-wdh: Add a focused first run before the full selected-set run; retire backlog 999.6 - Context

**Gathered:** 2026-12-17
**Status:** Ready for planning

<domain>
## Task Boundary

Change the phase workflow in `docs/workflow/local-testing.md` so that, after the selection is declared (step 3) and before the first run of the selected set, a new focused step runs the tests for the new or changed code first. Remove roadmap backlog item 999.6 from `.planning/ROADMAP.md`: this task delivers the only part the creator keeps, and every other part of 999.6 (in particular its part (2), running earlier phases' no-window checks during step 1) is discarded.

</domain>

<decisions>
## Implementation Decisions

### Numbering and structure
- The focused run becomes a **new step 4** with two sub-steps; old steps 4–7 become 5–8.
- **4a:** run the tests without a game window (headless checks and unit/pure tests) that relate to the code the phase changed or added, and the new or changed tests themselves.
- **4b:** run the selected game-window cases that are new or changed in the phase, in their run groups, with the review file.
- Fix and rerun in step 4 until every step 4 case passes or each remaining failure has a recorded cause.
- If a fix made during step 4 changes code that an already-passed step 4 case covers, rerun that case in step 4. Step 4 ends only when every step 4 case passes on the current code.
- Steps 1 and 2 stay unchanged: no game window opens before the phase is implemented and reviewed.

### The full run (new step 5)
- The first run of the selected set **skips the cases that already passed in step 4**; it runs the rest of the selected set.

### The final rerun after repairs (new step 8, old step 7)
- After repairs, the final pass first runs the cases affected by the repairs; only when those pass does it run all the other selected cases (the step 4 cases included).
- The rule "when the initial selected-set run passes without repairs, it already supplies the final pass" must be restated so it stays correct now that the first full run skips step 4 cases (step 4 passes plus a clean full run together supply the final pass).

### No amendment note
- Do **not** add a dated amendment paragraph. Edit the workflow text directly so later agents read one correct, complete set of steps.
- Existing references to step numbers (for example the 2026-11-28 D-49 amendment's "Where step 4 …" and the 2026-11-30 amendment's "The amended passages are step 6") must point at the right step after renumbering, in `local-testing.md` and anywhere else in the repository that cites these steps.

### Roadmap
- Delete the whole `### Phase 999.6` section from `.planning/ROADMAP.md`. Do not renumber other backlog items.

### Claude's Discretion
- Exact wording of steps 4, 4a, 4b, 5 and 8 and of the "no repairs" paragraph, in the document's existing plain style.
- How "related to the changed code" is phrased for 4a, reusing the selection vocabulary already in the document (new or changed cases, affected regressions, verification group inputs).

</decisions>

<specifics>
## Specific Ideas

- Origin: proposal P-05 of the Phase 7 session analysis (quick task 261206-qdh, report section 7). Evidence: none of the 23 model-caused failing cases of Phase 7 Run 1 had run before Run 1; 14 needed a game window and their five run groups took about 14 minutes.
- The creator's chosen version differs from P-05: P-05 ran the step 4 cases again in the full run; here the full run skips them.

</specifics>

<canonical_refs>
## Canonical References

- `docs/workflow/local-testing.md` — the phase workflow being changed
- `.planning/ROADMAP.md` — backlog item 999.6 to delete
- `.planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-REPORT.md` section 7 — proposal P-05

</canonical_refs>
