# Quick task 261230-0l7: decisions made without the creator

Run: the quick task started by hand on 2026-12-30 with the instruction to work autonomously until it is finished.
Rule: docs/workflow/unattended-decisions.md

## U-01: Built on the branch of pull request 63
- **Step:** plan
- **Kind:** scope
- **Question or problem:** Pull request 63 (a button for each hand, a shield) is ready to merge and not merged. It
  rewrites the attack code, the input, the HUD tiles and the network data that this task changes, and it replaces the
  one attack button that idea 15 ("hold the button for a stronger blow") was written for.
- **Options:** build on `origin/dev` alone and port everything when 63 is merged; wait for the creator to merge 63;
  branch from `origin/dev` and merge the branch of 63 into this branch first
- **Chosen:** Branch from `origin/dev` and merge the branch of 63 in. The task is then built and tested once, on
  the hand buttons it has to live with. Building on `dev` alone would mean a second port and a second full test run.
  Waiting would stop an autonomous run. Until 63 is merged, the pull request of this task also shows the changes of
  63, and it must be merged after 63.
- **Follow-up:** merge `origin/dev` into this branch when 63 or Phase 9 lands there, before the full tests

## U-02: A heavy blow is a held key plus the button of a hand
- **Step:** plan
- **Kind:** design
- **Question or problem:** Idea 15 said "hold the button for a stronger blow". With pull request 63 a held hand
  button strikes again and again, so holding can no longer mean a stronger blow.
- **Options:** a held key "Heavy blow" that turns the next press of a hand button into a heavy blow; one key that
  strikes heavily with a fixed hand; a long press that replaces the repeat
- **Chosen:** A held key, "Heavy blow" (Ctrl), together with the button of a hand. Each hand keeps its own button,
  as 63 decided, and the repeat of a held hand button stays.
- **Follow-up:** none

## U-03: One rule of force and weight for push, stagger and knockdown
- **Step:** plan
- **Kind:** design
- **Question or problem:** Ideas 8, 9, 11, 15 and 16 each name cases (a bat or a brute pushes, a knife does not, a
  heavy hit delays, a brute's blow throws down). The rules need numbers for every weapon and every body.
- **Options:** a table of cases for each effect; one force for each attack and one weight for each body
- **Chosen:** Force and weight. The cases the creator chose follow from it, a designer changes two columns, and a
  heavy blow with a heavy weapon also throws a light zombie down, so the player sees the falls of idea 11 in a
  normal fight and not only on survivors under a brute.
- **Follow-up:** none

## U-04: The amount of blood
- **Step:** plan
- **Kind:** design
- **Question or problem:** The creator chose idea 2 and did not say how much blood.
- **Options:** small sprays only; sprays, drops that stay and fade, and stains
- **Chosen:** All three, as idea 2 was written, with a switch in the settings that turns blood off. Limbs stay on:
  the content setting for dismemberment stays off.
- **Follow-up:** none

## U-05: The shove is a kick
- **Step:** plan
- **Kind:** design
- **Question or problem:** Idea 16 said "shove or kick". The hands of a player can hold weapons, a bow or a shield.
- **Options:** a push with a free hand; a kick
- **Chosen:** A kick. It needs no free hand, so it works with every combination in the hands, and it has its own
  key, "Shove" (F), its own wait and its own stamina price.
- **Follow-up:** none
