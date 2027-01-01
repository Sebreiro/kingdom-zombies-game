---
status: testing
phase: 09-persistence-and-complete-player-experience
source: [09-VERIFICATION.md]
started: 2027-01-01T19:26:25.114Z
updated: 2027-01-01T19:26:25.114Z
---

# Phase 9: checks for a person

Seven checks are open. The run without the creator marked none of them. `/gsd-verify-work 9` goes through them one by one.

## Current Test

number: 1
name: Warnings with muted sound, and the silent portal
expected: |
  The first three show a clear warning. The portal shows none, as decided (R25, U-03). Decide whether this silence is right.
awaiting: user response

## Tests

### 1. Warnings with muted sound, and the silent portal
steps: Mute the sound in Settings. Start a run and open the inventory. Take damage, and wait until evening. In a hosted run let a guest lose the connection. Then destroy a portal and wait for the answer of the zombies.
expected: The first three show a clear warning. The portal shows none, as decided (R25, U-03). Decide whether this silence is right.
result: [pending]

### 2. How the screens feel
steps: Start a run with changed values, save, leave, load it, and join it. A second game on the same PC is enough. The join from a second computer can wait for phase 10.
expected: The screens are clear, calm and readable (UX-01, UX-05).
result: [pending]

### 3. P1 of the hub navigation
steps: Open the inspection hub and look at the source route and the pending status.
expected: The actual source route and the pending status are shown.
result: [pending]

### 4. P2 of the hub navigation
steps: Stay in the hub.
expected: The KingdomZombies title and the visual identity are kept.
result: [pending]

### 5. P3 of the hub navigation
steps: Use the inspection controls in the hub.
expected: The controls and the presentation of the mechanics are truthful.
result: [pending]

### 6. P4 of the hub navigation
steps: Look at death and blood effects in the hub.
expected: They are restrained and free of dismemberment.
result: [pending]

### 7. Five views that no picture shows
steps: Look at: "Autosaved" at dawn; a failed search for LAN games (network off); an error of a profile or a setting that was not kept; "Not saved" below "Save game" in the run menu; "Dismiss" of the line in the main menu after a crash.
expected: Each text is readable, has the right colour and covers no button (U-209).
result: [pending]

## Summary

total: 7
passed: 0
issues: 0
pending: 7
skipped: 0
blocked: 0

## Gaps
