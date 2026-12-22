# 261208-1vt rendered phase-end evidence

Tested revision 61f0ba9b5f35211ab446726257619faf826060bf (reviewed clean: REVIEW.md, REVIEW-114.md and a review of 61f0ba9b). Development Windows PC, real windows, 1280x720 per game window. Invocation: `check.cjs --phase-end --review <clean-review.json>` (base origin/dev = 13a969f0), 192 selected, 2 h 21 min.

First run: 154 pass, 22 fail, 16 blocked. Two non-code causes: `node` not on PATH for tests that spawn plain `node` (7 runner/pins cases), and the desktop resolution seen by the LAN input driver was not 3840x2160 (`WINDOW_SLOT_DESKTOP`, blocked all rendered LAN groups and 6 UI-FORMS-CONTROLS cases). After fixing the environment (`--failed` rerun): all of those pass, including phase06.lan (3/3), lan-checks.rendered (walkers: host and guest both visible), phase07.lan sales/sites and the Inspection UI groups. `phase07.lan.purchase` and `lan-checks.rendered.browser` failed once in the rerun (`one Payment, one Recruited`; `RENDERED_DEADLINE`) and passed in an immediate isolated rerun of the same revision: treated as timing flakes, not proven.

Still failing, nine asset-pipeline cases, the same nine as at 13a969f0 in 261208-1vt-TRUE-BASELINE.md: export.layout, audio.feasibility, media.conversion, media.scale, bodies.b-wide, bodies.complete-fit, buildings.defense-state, export.profile, runner.prelaunch-source.

P1-P4 hub judgments stay pending-review. The resource hub title shows "KingdomZombies ù Resource inspection" (possible glyph substitution; not checked against the baseline).

Closed 2026-12-22 (quick task 261221-lnw, creator decision): the P1-P4 hub judgments are superseded. Their screenshots are gone, and the rendered runs of PRs 29-32 exercised the hub since. The title glyph is the console code page, not a game defect (quick task 261218-h68).
