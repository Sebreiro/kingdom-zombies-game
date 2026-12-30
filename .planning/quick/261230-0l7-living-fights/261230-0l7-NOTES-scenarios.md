# Quick task 261230-0l7: notes of the scenario step

Step 9b: scenarios of the real game for the new fights, the fight page of the inspection hub, and two driver tests that
failed. All paths without a longer prefix are below `src/godot-game`.

## Done later: one red unit test, which needed files of the other step

The five wraps were added after the merge (commit `1df44b3f`), and the test passes. The text below is the state at the end of this step.

`HubResourceRetentionTests.Load_GameClassesThatTheHubUses_AreRetainedForTheSession` fails. The fight page is the first
page that uses `FoundationAppearance`, so the hub now reaches five loads that are not kept for its session. The files
belong to the rig and the appearance, which this step must not touch. Wrap each call as `CampaignArt` does it, with
`HubResources.Keep(resource: ResourceLoader.Load<…>(…))`:

- `game/foundation/rig/RigLibrary.cs`: the arrow texture in the property, and the scene in `Instantiate`
- `game/foundation/world/FoundationAppearanceAssets.cs`: `Part`
- `game/foundation/world/FoundationGroundItemArt.cs`: the constructor
- `game/foundation/world/FoundationStuckArrows.cs`: `Create`

Outside a hub `Keep` does nothing. The list of expected places in the test already has the five, so the test turns green
with the wraps alone. Without them the known engine defect of reused wrappers can hit the page.

## Headless cases

Drivers in `tests/scenarios/survivors-fights.cjs`, joined in `tests/scenarios/survivors-headless.cjs`. Each case ran
alone and passed.

| Case | What it proves | Result |
| --- | --- | --- |
| `survivors.headless.zombie-blow` | A brute's blow lands after 0.7 s. A survivor who steps out of its reach is missed. The next blow throws the survivor down for 1.4 s; a click and a jump do nothing, and a held key walks on after the rise. | pass |
| `survivors.headless.weapon-force` | The bat pushes a shambler and makes it stagger. The knife does neither. | pass |
| `survivors.headless.heavy-blow` | The stamina goes at once. The blow lands 0.4 s later with 1.5 times the damage and throws a shambler down. A stagger ends the blow in the air. | pass |
| `survivors.headless.shove` | No loss of health, three of four bodies pushed, a zombie's blow in the air ends, own wait. | pass |
| `survivors.headless.lan-fight` | A guest does a heavy blow and a shove. Both peers show the same fight state, and the guest has its own fight HUD. | pass |

`survivors.headless.lan-fight` failed twice before it passed. The first time the test read the private HUD of the guest
in the frame of the world, but it comes a few frames later; the test now looks for it over the frames. The second time
the host did not answer a key within the limit (`SUBJECT_TIMEOUT input ack host key`), about five seconds after its
start. Its frames show a normal start and then no answer. The cause is not known. The next run of the same files passed.
Look at it again if it comes back.

`survivors.headless.shove` failed once: a frame before the request had the same time as the hit, and the test took it.
The game was right in both of these test errors.

Fixtures in `core/combat/FightFixture.cs`: `fight-brute`, `fight-group` and `fight-club`.

## Window case, written and not run

`survivors.solo.fight` in `tests/scenarios/survivors-solo.cjs`, last of the solo cases. It saves five pictures:

- `fight-ready`: the group on the right and the lone shambler on the left.
- `fight-heavy`: the bat is raised, and nobody is hit yet.
- `fight-down`: the shambler lies or falls. Look for blood here.
- `fight-shove`: the kick, with pushed bodies.
- `fight-wind-up`: the raised arm of the lone shambler.

The draw record has a new entry `FightEffects` (`game/foundation/automation/FoundationDrawFigures.cs`). The case waits
for it at `fight-down`. The layer exists only after an effect started, so **the case fails before the merge of the effect
wiring**. The record does not say that the layer holds blood: only the picture shows that.

## Fight page of the hub

Resource `world.fights` in the category `Buildings/world`: `game/inspection/FightPreview.cs` and
`game/inspection/fight/`. It has 29 situations: the wind-up of each kind, three heavy blows, the shove, five hit
reactions, three staggers, five falls with their rises, a kill, a blow on plate and on a helmet, a hurt zombie and a hurt
survivor. A chosen situation plays again and again; Pause, Step 0.05 s, Reset and three speeds help to look closely. The
status line names the wind-up, the effect and the push. Music and outdoor sounds are silent while the page is open.

The page gives a public world made by hand to the real `FoundationAppearance`, `FightEffects` and `GameSound`. All
numbers come from `combat.json` and `zombies.json`.

Proof: `tests/verification/FightHubTests.cs` (26 tests) and a run of the hub without a window in a copy of the project.
There every situation showed its figures and played its sounds without an error, the page closed cleanly, and the five
world views passed the checks of the census driver. Nobody has looked at the page with a window yet.

After the merge of the effect wiring:

- `FoundationAppearance` gets a third argument. In `FightStage.Open` pass `fight: _effects`, else the build stops.
- Set `_sound.FallClip = subject => _appearance?.FallClip(subject: subject);` there too.
- Look at blood at `Heavy blow: swing` and `Kill`, sparks at `Blow on plate armor`, stains on the weapon and the body,
  the hit pause and the kick of the picture. A replay must start clean.
- A helmet takes only a third of the blows by chance, so `Blow on a helmet` rings only in some of its turns.

## The two failing driver tests

One cause, commit `88ae3b94`: the rig generator now cuts clothing only where there is art, so the places on the sheet can
lie between pixels. The driver of the packaged game compared whole pixels. It now compares hundredths of a pixel.
`StartingSurvivors_OfRunJson…` is only the parent of the failing subtest.

## Bugs of the game

None found. The timeout above is unexplained and is not counted as one.

## For the checksum step

- The hub shows `Error` for `world.fights` until `content/pack-index.json` has the new checksums of `combat.json` and
  `zombies.json`. In a copy with fresh checksums it showed `Partial`, as the other views.
- `tools/game-tests/catalog.json` has six new cases: refresh the required cases and whatever binds the catalog.
- Changed bound tools: `tools/asset-pipeline/check.cjs`, `cases/census.cjs`, `hub-smoke.cjs`. The hub category now has 44
  rows, and the census has five world views.
- The game guide `game/docs/README.md` does not name the page yet.
- `06-SCENARIOS.md` of Phase 6 already has the six cases.
- `content.census` and the hub smoke were not run as cases.

## Decisions

- The page is a world view with an ID of its own and not one of the 180 obligations, so no obligation changes.
- The page uses a state made by hand, because the hub cannot reach the rules of the core.
- A picked situation starts at once; the page itself opens paused, so that it is silent.
- The lone shambler stands on the other side of the group, so one fixture serves four cases.
- The red test above stays red instead of an exemption.
- `WorldInspectorTests` has two tests that need a report of a native run; they fail when the class runs alone.
