# Phase 9 decisions made without the creator

Run: `/gsd-autonomous --only 9`, started 2026-12-29. Rule: docs/workflow/unattended-decisions.md

## U-01: Use the existing specification and context
- **Step:** discuss
- **Kind:** scope
- **Question or problem:** The creator settled `09-SPEC.md` and `09-CONTEXT.md` (D-01 to D-16) on 2026-12-28, before this run started. The run would otherwise discuss the phase again.
- **Options:** use both documents as they are; discuss the phase again
- **Chosen:** Use both. They are one day old and match `dev` at `1b3b3f0e`. Where D-01 and D-05 narrow a sentence of the specification, the context is the creator's later word, and the edits of the specification are part of the phase.
- **Follow-up:** none

## U-02: No AI design contract
- **Step:** plan
- **Kind:** scope
- **Question or problem:** The planning step offers a design contract for phases that build an AI system. The hook is active for every phase.
- **Options:** run it; skip it
- **Chosen:** Skip it. The phase builds saves, sessions and screens and contains no AI model or AI service.
- **Follow-up:** none

## U-03: Retaliation still gets no warning
- **Step:** plan (UI contract)
- **Kind:** scope
- **Question or problem:** R25, its acceptance line and E-53 of `09-SPEC.md` (2026-12-28) name four warnings, retaliation among them. Section 17.7 of the 0.1 specification (creator decision of 2026-12-22), scenario A-46 and a rule of Phase 8 with its own test say that retaliation has no warning.
- **Options:** show a retaliation notice; keep retaliation silent and prove three warnings
- **Chosen:** Keep it silent. R25 repeats an old sentence of section 13.1 that 17.7 had already replaced, and neither interview of 2026-12-28 asked about it. The three warnings are damage, approaching night and disconnection. R25, the acceptance line, E-53 and the old sentence of 13.1 are corrected with the document work of R27. If the creator wants the warning after all, it is one more notice.
- **Follow-up:** creator review at phase end

## U-04: Ranges of the values on the run settings screen
- **Step:** plan (UI contract and research)
- **Kind:** design
- **Question or problem:** The context leaves the ranges of the two wave percentages open. The file check allows a day of at most 10 minutes, which is also the shipped value, so the host could only make the day shorter. A night below 90 seconds drops zombies that were not released yet.
- **Options:** percentages 10 to 200 % or 25 to 300 %; day up to 10 minutes, or a limit of its own up to 30 minutes; night from 1.5 or from 2 minutes
- **Chosen:** Percentages 10 to 200 % in steps of 10, typed values may be any whole percent, rounded to the nearest whole number and never below 1. With 200 % the largest night stays inside the tested world of 300 zombies. Day 1 to 30 minutes and night 2 to 30 minutes in half-minute steps. The two phase lengths get a limit of their own (1800 s); the general limit of 600 s for other durations stays. Start night and days between stages 1 to 30. The ranges are documented fields of `session-save.json`, so a change needs no code. A valid file value outside the screen range is accepted while the host does not touch it.
- **Follow-up:** one existing test pins 600.001 s as refused for a phase; it changes on purpose in the same plan

## U-05: When the recovery line goes away
- **Step:** plan (UI contract)
- **Kind:** design
- **Question or problem:** D-16 leaves open how long the line about a run that did not end normally stays.
- **Options:** after loading the run once; after dismissing it; both
- **Chosen:** It goes away after its run is started, after Dismiss, or after another run is started. It loads the run in the mode it had, solo or hosted.
- **Follow-up:** none
