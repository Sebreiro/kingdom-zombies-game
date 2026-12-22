# Quick Task 261221-lln: Make world proportions realistic - Context

**Gathered:** 2026-12-21
**Status:** Ready for planning

<domain>
## Task Boundary

World proportions are not realistic: the main building is many times bigger than the character, and so is the chest next to it. Measure the drawn size of every world object against the character and rescale them so they look real.

</domain>

<decisions>
## Implementation Decisions

### Reference size
- The character stays exactly as it is now and is the reference (treated as an adult of about 1.75 m). Everything else is rescaled around it. Camera framing and combat feel stay unchanged.

### Strictness
- Real-world ratios with light stylizing for side-view readability: structures may be up to about 1.2x real size. Guides: a door about 1.2x character height (about 2.0-2.1 m), a storey about 2.7-3 m, a chest about knee-to-hip height (0.5-0.6 m tall, about 0.8-1.0 m wide).

### Footprint
- Collision, interaction areas and spacing follow the new drawn size. Positions stay anchored (ground line and placement point unchanged); the camp layout tightens where needed. Tests that pin old sizes are updated to the new sizes.

### Scope
- Every object drawn in the world: buildings and other structures, the chest and other containers, trees and props, zombies, animals, corpses, dropped items, weapons and tools in hand, projectiles. Each is measured against the character.

### Claude's Discretion
- Exact real-world target size per object, within the strictness rule above.
- Where sizes are defined (content data, code constants, generated art) and how the rescale is applied.
- Objects already within about 10% of their realistic size stay as they are.

</decisions>

<specifics>
## Specific Ideas

- Record a measured table: each object's current drawn height/width in world units, its ratio to the character, its real-world target, and the new size.

</specifics>

<canonical_refs>
## Canonical References

- specs/0.1/initial-spec.md (required game behavior)
- specs/0.1/assets-and-resources.md (asset plan)
- docs/workflow/local-testing.md, docs/workflow/verification.md (test selection)

</canonical_refs>
