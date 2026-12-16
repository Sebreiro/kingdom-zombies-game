# Qualitative review checklist

Status: Pending. Machine passes establish the linked structural contracts; human judgment remains a separate required review.

| Review obligation | Evidence to inspect |
| --- | --- |
| Names, cohesion, API need, invariants and comments explain intent | [Fourteen human components](review.md), changed C# definitions and their positive/negative proofs |
| Adaptations of the inherited source rules match the Godot need | [Baseline decision](../architecture/decisions/0001-development-baseline.md), [enforcement decision](../architecture/decisions/0001-enforcement.md#amendment-2026-12-15) |
| Dependency directions and decisions match actual responsibilities | [Architecture decisions](../architecture/README.md), evaluated and compiled proof reports |
| State, identity, time and randomness preserve intended game compatibility without implementing later features | [State and engine decision](../architecture/decisions/0003-state-and-engine.md), Core source and native assertions |
| Focused indexes are concise and lead to the appropriate authority | [Agent guide](../../AGENTS.md), [code index](README.md), [verification reference](../workflow/verification.md) |

The [exact per-rule checklist](review.md) identifies all fourteen qualitative components. Record reviewer, date, changed revision, evidence and explicit outcome in the linked phase-end human-check artifact when review occurs. No qualitative component is marked passed by its existence or by an automated/AI result.
