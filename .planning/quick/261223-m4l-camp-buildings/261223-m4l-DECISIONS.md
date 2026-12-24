# Quick task 261223-m4l decisions made without the creator

Run: `/gsd-quick --full`, started 2026-12-23. On 2026-12-24 the creator wrote: "continue autonomously till PR is ready to merge". From that message on, this task follows the rule in docs/workflow/unattended-decisions.md.

## U-01: Planner choices inside the creator's answers
- **Step:** plan
- **Kind:** design
- **Question or problem:** The creator's answers of rounds 2 and 3 leave details open: the durability of hammer and axe, the place of the axe in the guards' weapon order, bell borrowing at equal damage, how the fireside limit is removed, the frames and the pick order of the People tab, what happens to running work on a job change, the samples of the inspection hub, the lines of the item tooltip, and the id of `buildings.json`.
- **Options:** ask the creator about each detail, or decide inside the answers.
- **Chosen:** Decided inside the answers. The sixteen choices are listed in the `open_points` block of `261223-m4l-PLAN.md` under "Choices of this plan inside those answers". Each follows from a locked answer or from a rule the code already enforces, and each is a configuration value or a small rule that is easy to change later.
- **Follow-up:** none. The consequences for play are listed for the creator in the pull request description.
