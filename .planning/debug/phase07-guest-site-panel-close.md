---
status: investigating
trigger: "07-27 finding 4: on a GUEST, the site panel closes with camp.access.site in the same frame an order on its site is Accepted and charged, so camp.success.order never shows; three frames later the site is back in reach. Host unaffected. Seen in phase07.headless.lan.orders (GUEST_SITE_PANEL_CLOSED) and the races row's losing guest."
created: 2026-12-02
updated: 2026-12-02
---

## Current Focus

bug_class: Bohrbug (deterministic ordering of private camp-scope vs public world publications on a guest)
hypothesis: FoundationCampSites.InReach drops a just-ordered Wall/Tower site for the frames between the guest's private camp-scope update (no camp-build row once an order exists) and the public world update (site still Unbuilt, not Frame), so ObserveSites returns AccessLost.
test: Tier-1 Phase07SitePanelTests.SiteReach_GuestScopeBeforeWorld_KeepsOrderedSiteOpen with a real host/guest Room: guest opens left.tower.1, submits camp-build, one Exchange (action result + private views, no public publication yet), then InReach + ObserveSites on the guest readback
expecting: RED = AccessLost with the public row Unbuilt and no camp-scope row for the tower
next_action: write the RED test (plus a no-op `open` parameter on InReach so it compiles), build, run Phase07SitePanelTests

candidate_causes:
  - "code (client view rule): InReach requires a row or a public Frame; frames carry no row (07-20), so any publication-order gap around X->Frame or Frame->X empties reach"
  - "environment (wire timing): CompleteRunAction sends action-result + private views immediately; BroadcastState sends the public world only on the 16 ms interval or after multi-part flushes"
  - "config: none (radius 3 u pinned to map-sites.json)"
and_gate: "yes - needs (a) the guest-only split of private/public publications AND (b) the client reach rule that has no row for a frame; the host reads both from one revision so (a) never holds there"

## Symptoms

expected: after a guest's Accepted site order, the site panel stays open on that site and shows camp.success.order for 2 s
actual: in the same frame the order is Accepted and charged, campWindow.Site and Reach go null, the camp.access.site notice shows; three frames (27 ms host time) later Reach lists the site again
errors: GUEST_SITE_PANEL_CLOSED (phase07.headless.lan.orders), races row's losing guest-1
reproduction: node src/godot-game/tools/game-tests/check.cjs --case phase07.headless.lan.orders (run 38e9b80a, eb17c6f4)
started: delivered 07-24 site panel behaviour, found by 07-27

## Eliminated

## Evidence

- timestamp: 2026-12-02
  checked: 07-27-SUMMARY finding 4 (run 38e9b80a)
  found: guest private camp scope revision 2302 arrives with no row for right.wall.1 while the guest's public world still shows the site Unbuilt; the Frame row arrives with the next public publication
  implication: candidate cause is the InReach rule (order row OR Frame within 3 u); neither holds in the gap
- timestamp: 2026-12-02
  checked: RunCampActions.Build.cs BuildEligibility/RebuildRows/UpgradeRows/RepairRows, RunCampSites.StartFrame/Rows, RunCampActions.Clear.cs ClearEligibility
  found: camp-build rows exist only for walls/towers without a Defense; rebuild rows only for a dead Defense; upgrade/repair rows only for a living completed Defense. StartFrame (Construction and Rebuild) adds a living, uncompleted Defense = public State Frame, which has no row at all. A cleared clearing has no row.
  implication: on a consistent readback a Wall/Tower within the 3 u reach has a row unless it is a Frame, so "row OR Frame within 3 u" equals the host's distance rule; any revision split between private scope and public world around X->Frame (build, rebuild accepted) or Frame->X (completion, frame death) breaks the equality
- timestamp: 2026-12-02
  checked: FoundationCoordinator.RunWire.cs CompleteRunAction/PublishPeerRunViews and FoundationCoordinator.cs Update/BroadcastState; FoundationCoordinator.GuestPublication.cs RefreshGuestReadback
  found: on an action the host sends action-result then the private views (correlation) at once; the public world goes out on the 16 ms broadcast (or queued multi-part flush). Private views otherwise refresh every 100 ms. A guest readback combines _remoteWorld (public revision) with _runInbox.Views (private revision) independently; the host ReadRunRender requires one revision
  implication: confirms the guest-only gap mechanism; host is immune
- timestamp: 2026-12-02
  checked: Phase07SitePanelTests.SiteReach_CampRows_ListNearestOpenableSites
  found: pins that an Unbuilt (left.wall.3) and a Completed (left.wall.2) wall at exactly 3 u with no row are NOT in reach, and the frame at 3.000 u in / 3.001 u out
  implication: an unconditional "any Wall/Tower within 3 u" rule would contradict a 07-24 claim; the fallback must be limited to the open site (a hold), leaving the E-open list unchanged
- timestamp: 2026-12-02
  checked: RED run of Phase07SitePanelTests with the two new tests (InReach takes an ignored `open` parameter)
  found: 21/23 pass; SiteReach_GuestScopeBeforeWorld_KeepsOrderedSiteOpen fails at line 354 (GuestObserve on the gap readback is AccessLost, expected None) after its preconditions held - public Tower row Unbuilt, no camp-scope row for the tower, InReach empty; SiteReach_OpenSiteWithoutRow_HoldsOnlyWithinThreeUnits fails at its first hold (expected [left.wall.1], got [])
  implication: hypothesis confirmed by a real host/guest wire reproduction (Bohrbug, deterministic); the existing 07-24 assertions still pass

## Resolution

root_cause:
fix:
verification:
files_changed: []
