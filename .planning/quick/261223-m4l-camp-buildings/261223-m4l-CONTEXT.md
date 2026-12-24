# Quick Task 261223-m4l: Barracks, sawmill and workshop buildings with worker, lumberjack and workshop master jobs - Context

**Gathered:** 2026-12-23
**Status:** Ready for planning
**Revised:** 2026-12-23, after the creator read the plan (second round of answers, marked "round 2"; two more answers on 2026-12-24, marked "round 3")

<domain>
## Task Boundary

The creator's request, word for word:

> Need to add buildings:
>
> 1. Baraks - they give additional sleeping places for the ppl. For example, Basic main building has 6 places (including player character), and baraks gives 10 at first level.
>
> Main building gives 8 at second level and 10 at third level.
> Barack gives 20 at second and 30 at third. All numbers should be in configs.
> Place for the barracks should be left of the main building in the camp (predefined place).
> During the night, non guards go to the Main building or barracks for sleep. Buildings should show how many ppl inside.
>
> Also, main building should have option to ring a bell - when it rang - all non guards leaving building and going to defend the camp. they return when no threat.
>
> 2. Sawmill - allows to get wood. On first level 2 Lumberjacks. on second - 4 on third - 6 - they go inside in the morning and produce the wood during the day. Need to add sound and animation of it!
>
> Sawmill has own "inventory" where only food can be stashed. Inventory size increased with structure levels.
> In the evening they take wood and bring it to the main stash (main building).
>
> Also add job as a Worker - only workers could build and repair.
> Worker should take hammers from stash - so add multiple hammers.
>
> Also remove price for make someone unemployed.
>
> Also gatherers should gather not only berries - they should go outside the camp and search for something in the ground. they could bring in small amount: potatoes, arrows, metal scraps, wood
> We need it so gatherers have a job during the day when there is no berries
>
> Also add a workshop building that could be build from predefined place.
> This building consumes wood and produces Axes (required for Lumberjacks to work), Hammers, Bows, arrows, wooden weapons (for guards).
> workshop has 1 level (for now) and have a single worker.
> workshop has an interface where player could choose what to produce.
> Just click and it will be added to the queue.
> workshop master takes wood from the stash and puts it to the workshop when finished - going for the wood again.
> Working only during the day.
> Produced items appear in the workshop inventory and master brings them to the stash at the end of the day

One correction by the creator during the discussion: the sawmill's own store holds **wood**, not food.

</domain>

<decisions>
## Implementation Decisions

Decisions marked **(creator)** were answered by the creator on 2026-12-23 and are locked. The others are Claude's discretion and may be corrected in review.

### Places are a population limit
- **(creator)** "Cannot be more NPC than sleeping places. So 5 NPC and player at the beginning. Guards included too in this. It is not like sleeping places it is like a population." The places of the main building and the barracks limit the whole population: survivors of every job, guards included, plus the players.
- **(creator)** Main building: 6 / 8 / 10 places at levels 1 / 2 / 3. Barracks: 10 / 20 / 30. Every number is in the configuration.
- **(creator)** A new run starts with 5 survivors and the player.
- **(creator)** Each player in the game takes one place. The place is only reserved: players play the night as today and do not go inside.
- **(creator, round 2)** There is one limit only: people are never more than places. The separate fireside limit for unemployed survivors (8 / 12 / 16) is removed from the rules, the configuration and the interface. The creator's example: four workers, one workshop master and the player are the six people of a level 1 main building.
- **(creator, round 2)** The camp is full at the start: 6 people and 6 places. Nobody can be recruited until the main building is level 2 or a barracks stands. This is wanted.
- A player is never refused. When players join, or a building with places is destroyed, and the population is above the places, nobody is removed. Recruiting is blocked until a place is free.

### Night
- **(creator)** During the night, survivors who are not guards go to the main building or the barracks and stay inside. Each building shows how many people are inside.
- Inside means: not drawn in the world and not attackable. If the building is destroyed, everyone inside is put outside. Guards stay on duty as today. They come out at dawn.

### Bell
- **(creator)** The main building has an option to ring a bell. All survivors who are not guards leave the buildings and defend the camp. They return when there is no threat.
- **(creator)** Weapons: each takes a free club, or a bow with arrows, from the stash on the way out and puts it back when the threat is gone. If none is left, workers use the hammer, lumberjacks the axe and the others their fists.
- **(creator, round 2)** Hammer and axe have their own damage: hammer 14, axe 22 (fists 8, knife 10, wooden club 18, machete 26). The axe is a real weapon: it also counts as the weapon that the melee guard job needs.
- Follows from the two lines above (Claude): a survivor takes a stash weapon only when it is stronger than the tool carried. A lumberjack keeps the axe (22 against the club's 18); a worker swaps the hammer (14) for a club while one is free.
- Any player at the main building can ring it, at any time of day. The alarm ends by itself after a configured calm time with no hostile near the camp.

### Sawmill
- **(creator)** Stands inside the first wall, on the right side, further right than the workshop and before the tower. The exact place is set so that the drawings fit.
- **(creator)** Three levels with 2 / 4 / 6 lumberjacks. Lumberjacks need an axe. They go inside in the morning and produce wood during the day. The work has a sound and an animation.
- **(creator)** The sawmill has its own store that holds only wood. Its size grows with the level.
- **(creator)** In the evening the lumberjacks carry the wood to the main stash.

### Workshop
- **(creator)** Stands on a predefined place inside the first wall, right of the main building. One level, one worker (the master).
- **(creator)** It consumes wood and produces axes, hammers, bows, arrows and wooden weapons for guards.
- **(creator)** Its interface lists the products. One click adds a product to the queue.
- **(creator)** The master takes wood from the stash into the workshop and fetches more when it is used up. Work happens only during the day. Products stay in the workshop's inventory, and the master carries them to the stash at the end of the day.

### Worker job
- **(creator)** New job Worker. Only workers build and repair. A worker takes a hammer from the stash.
- **(creator)** A new run has 10 hammers and 10 axes in the stash.
- Workers also do the clearing work. Unemployed survivors keep the idle hauling.
- The setting that names the building job is in the old file `structures.json` (`construction.workerRole`). It changes there from `unassigned` to `worker`. Explained to the creator in round 2; no decision was needed.

### Unemployed
- **(creator)** Making someone unemployed costs nothing.
- **(creator, round 2)** It is never refused, because the fireside limit is gone.

### People tab
- **(creator, round 2)** "There will be way more jobs and ppl - so think about good UX solution." Chosen layout: a job list with minus and plus.
- Header: people and places ("People 6 / 6 places"), carried money, the recruit button with its price, one reason line.
- Left, scrolling: one row per job. First the unemployed row (the pool, no buttons), then every job. A job row shows the name, the count or count / limit (lumberjacks by sawmill level, one workshop master), a minus and a plus button, and a second line with the price and the needed tool with the number left in the stash, or the reason why plus is off (needs a sawmill, the job is full, nobody unemployed, not enough money). With no tool left in the stash plus stays on, as the host accepts such a change today: the row warns that the person will wait for a tool.
- Plus gives the job to one unemployed survivor. Minus makes one survivor of the job unemployed, for free.
- Right, scrolling: the people of the selected job row, each with name and present activity. A click selects a person. The game picks who gets or loses the job; a selected person goes first.
- The plus and minus buttons use the existing job change action for one survivor ID. The host checks it as today. No new host action is needed for the tab.
- Players and the survivors they control stay visible (as the "controlled by players" group is today).
- **(creator, round 3)** A job change works wherever the person is. Today the host refuses a survivor who does not stand at the main building (`CampEconomyActions.TargetStatus`, status `NotAtMainBuilding`); that check on the survivor is removed. The person then walks to the stash, swaps the tool and starts the new job. A survivor that a player controls still cannot be changed, and the acting player must still stand at the main building to use the tab.
- **(creator, round 3)** The developer inspection view has its own sample of the People tab in the old layout. This task redraws that sample as the new job list, as one more row.

### Item tooltip
- **(creator, round 3)** "add to items tooltip how much damage it deals (if it does) and how much armor it gives (if it does)." The item tooltip, and the same details shown for keyboard focus, gets one line with the damage when the item has an attack row and one line with the armor when it has an armor row. It covers every item, old and new. Armor is shown as a percentage of damage taken off.

### Zombies and the new buildings
- **(creator, round 2)** "Zombies attack buildings. They don't go inside." A zombie treats a barracks, sawmill or workshop as a target like a tower: it attacks the nearest person, tower or building it can see, and it can walk past a building. People inside are safe while the building stands.
- **(creator, round 2)** This is not built in this task. The code that chooses what a zombie attacks exists only on the Phase 8 branch (`core/campaign/zombies/ZombieTargets.cs`, `NearThreats.cs`), not on `dev`. The creator: "Add this to the backlog, so work could be done in parallel or even maybe faster than phase 8." It is backlog item 999.19 in `.planning/ROADMAP.md`.
- In this task the three buildings have health, damage states, repair and rebuild, and a destroyed building puts everyone outside. Until 999.19 only stray hostile arrows damage them.

### Start stash
- **(creator, round 2)** Besides 10 hammers and 10 axes, a new run has 5 wood, 5 potatoes and 5 metal scraps.

### Saved games, sounds, test runs
- **(creator, round 2)** Saved games made before this change need no support. Nothing converts them.
- **(creator, round 2)** The creator listens to the new sounds once, at the end, when the pull request is ready to merge. No hand-over of sound files before that.
- **(creator, round 2)** No early test run between the simulation rows and the interface rows. All tests run at the end.

### Gatherers
- **(creator)** Besides berries, gatherers go outside the camp and search the ground. They bring small amounts of potatoes, arrows, metal scraps and wood, so that they have work during the day when there are no berries.

### Claude's Discretion
- Morning is dawn. Evening is a configured time before nightfall, so that the carrying is done before the night.
- The stores of sawmill and workshop are simple counted stores shown in the building's panel. Goods become normal stash items when they are carried over.
- Prices, build times, health, production times, recipes, store sizes, foraging amounts and job prices: balanced by Claude and kept in the configuration.
- Barracks, sawmill and workshop are paid with money and built by workers, like walls and towers.
- Wood and metal scraps have no further use in this task than the ones named above. Potatoes are a food.
- The work is split into several plans that run one after another on one branch and one pull request.

</decisions>

<specifics>
## Specific Ideas

- The specification excludes crafting and raw material harvesting today (section 2) and says that clearing produces no wood and that unassigned survivors do the building. The change is written as a dated amendment in a new section. Sections 17.7 and 17.8 belong to Phase 8 (pull request 37), so this task takes **17.9**.
- Pictures, animations and sounds are generated in the repository by Claude, not taken from recordings or packs.
- Phase 8 (pull request 37) is changing these files at the same time: `game/foundation/camp/cues/FoundationCampWorld.cs`, `CampArtCatalog.cs`, `FoundationCampInteraction.cs`, `CampWindowSignal.cs`, `camp/tabs/FoundationCampWindow.cs`, `RootScene.cs`, `FoundationRoot.cs`, the HUD clock and vitals, `content/text/en.json` and `expanded.json` with their hash chain, and the specification. Keep changes in these files small and local.

</specifics>

<canonical_refs>
## Canonical References

- `specs/0.1/initial-spec.md`: sections 2, 3.1, 3.3, 5.3, 6.4, 7.1, 7.3, 8.2, A-12, A-17 and the amendment convention at the start of section 17
- `specs/0.1/assets-and-resources.md`: line 107, hammer and axe as drawn props only
- `.planning/PROJECT.md` and `.planning/REQUIREMENTS.md`: the same exclusions (BUILD-01, NPC-07)
- `docs/workflow/local-testing.md`, `docs/workflow/verification.md`, `docs/workflow/cleanup.md`

</canonical_refs>
