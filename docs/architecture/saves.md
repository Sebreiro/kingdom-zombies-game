# Saves of older releases

Every older save stays loadable (decision D-06 of [Phase 9](../../.planning/phases/09-persistence-and-complete-player-experience/09-CONTEXT.md)). This page says what a save is, what an old one depends on, and what you must do when you change one of these things. The [specification](../../specs/0.1/initial-spec.md) says what a player sees.

## 1. What a save is

A save is one file. Its parts stand in this order:

| Part | Content |
| --- | --- |
| Mark | The eight characters `KZSAVE01` |
| Length | The size of the header, four bytes, the lowest first |
| Header | JSON with the facts for the list: `format`, `compatibility`, `release`, the run, the day, how long the run was played (`elapsed`, not there in saves from before the release), the kind, the size and the check sum of the body |
| Header check | SHA-256 of the header |
| Body | Packed with gzip. JSON with `documents` (the 17 configuration files of the run), `settings` and `run` |

The files lie in the folder `saves` of the user data. Each run has a folder with its ID, and each save is named by its number and kind, for example `00000001-manual.kzsave`. The next save gets the number after the highest one. When somebody has put a file with the last number, 99999999, into the folder, the saves go on behind the highest number that has a free one after it. No save ever takes the name of a file that is there.

A save is written under a temporary name, flushed, read back with every check, and then renamed. After that the file is flushed once more under its last name, and only then older files go. The usual file systems (NTFS, ext4, XFS, Btrfs) keep the new name with this flush. On another disk, for example FAT or a network folder, a power cut in the seconds after "Saved" can lose the newest save, never an older one. A temporary file that a killed game left goes with the next save, when it is older than ten minutes.

A new exit save takes away every exit save of its run that is not further in the run. Day, night and `elapsed` of the header tell which one is further, never the number and never the clock of the computer. In normal play a run has one exit save. It has more after somebody left on day 12, loaded a save of day 4 and left again. The later one goes when the run has passed it. A damaged exit save counts as older.

| Class | Owns |
| --- | --- |
| [SaveContainer](../../src/godot-game/core/saves/SaveContainer.cs) | The form of the file and all its checks |
| [SaveHeaderText](../../src/godot-game/core/saves/SaveHeaderText.cs) | The names and limits of the header fields |
| [SavedRun](../../src/godot-game/core/saves/SavedRun.cs) | The form of the body |
| [RunSnapshotCodec](../../src/godot-game/core/snapshot/RunSnapshotCodec.cs) | The form and the checks of `run` |
| [SaveConversions](../../src/godot-game/core/saves/SaveConversions.cs) | The steps from an older format to the present one |
| [SaveFolder](../../src/godot-game/game/foundation/saves/SaveFolder.cs), [SaveStore](../../src/godot-game/game/foundation/saves/SaveStore.cs) | The names in the folder; writing, listing, reading and deleting |

No number of rows is refused, because a long run really has many. So the checks of a load never compare each row of one list with each row of another: use a set or a table. [SaveSizeTests](../../src/godot-game/tests/verification/SaveSizeTests.cs) loads 100,000 piles, 50,000 people and 40,000 dead.

A run plays by the 17 files of its save, not by those of the installed game. So a new number in a configuration file reaches an old run only when a step puts it there.

## 2. What never changes

- The mark, the length field and the header check.
- The names of the header fields and their meaning. A new header field may only be added, and an older game ignores it. The reader must accept an older header without the new field, as it does with `elapsed`: a step cannot add it, because a step sees only the body.
- The meaning of `format` and `compatibility`.
- A load never writes to the file. An older save has the same bytes after it was opened, and only the next save of the run has the present format.

## 3. The four numbers

| Number | Meaning |
| --- | --- |
| `format` | Which steps the content needs. Raise it by one for each change that an old save does not survive |
| `compatibility` | 1 until the creator approves a break. Another number is refused as another release, before any step is looked for |
| `release` | Shown to the player only. No code decides by it |
| `Version` in `run` | The form of the run part. It changes only together with `format` |

A format that is too new is refused as another release. A format that is too old has all its steps or is refused as damaged. A refused save stays in the list, and no load deletes it. The rules for dawn saves and exit saves count it like any other save, so a later save of the run can remove it.

## 4. When you change something

The content has no optional field that a reader fills by itself, because all its readers are strict. For a new field of the header section 2 counts. This is the way for a new required field in a configuration file, a new or changed member of the run part, a new item size and a lower maximum:

1. Raise `format` in `SaveContainer` by one.
2. Write one step in `SaveConversions` that reads the format before. It adds what is new and gives it the value that an old run had without it.
3. When the run part changed, raise its version in `RunSnapshotCodec` and let the step write the new `Version`.
4. Bring every value that is now illegal inside its limits within the step, for example a durability above a lower maximum. The strict readers check the result of the step like any other save. They do not refuse a forgotten best durability of an item, so the test of the step must check it. For a new item size the step changes only the text of `items.json` in `documents`, see section 5.
5. Keep one real save of every released format as a tracked test file, and open it in a test. Write it with the released game, not with the new code. Format 1 has two: [FirstFormatTests](../../src/godot-game/tests/verification/FirstFormatTests.cs) opens the one of a quiet first dawn with changed settings, and [FirstFormatFightTests](../../src/godot-game/tests/verification/FirstFormatFightTests.cs) the one from the middle of a fight on day 3.
6. Extend the test `Format_OfToday_IsPinned` in [SaveFileTests](../../src/godot-game/tests/verification/SaveFileTests.cs). It pins the pair of `format` and inner version, and the list of the files. [SavedRunShapeTests](../../src/godot-game/tests/verification/SavedRunShapeTests.cs) pins the name of every field of the run. A field that is new, renamed or gone turns it red, so it reminds you of the steps above.

[SaveConversionTests](../../src/godot-game/tests/verification/SaveConversionTests.cs) shows a whole step with a made-up older format.

### What an old save depends on

| Dependency | Why an old save breaks | What a change needs |
| --- | --- | --- |
| The .NET runtime: [ReplayRandom](../../src/godot-game/core/ReplayRandom.cs) | The text `PinnedRuntimeContract` is stored as `RuntimeContract` in [Succession](../../src/godot-game/core/snapshot/SnapshotSuccessionData.cs), [Camp.Resources](../../src/godot-game/core/camp/resources/CampResourcesData.cs) and [Campaign](../../src/godot-game/core/campaign/CampaignData.cs). Three checks refuse any other text, and `ReplayRandom` compares the version of the running .NET too | A proof that both runtimes draw equal numbers: a list of draws for several seeds, written with the old runtime and kept as a test. Then the new text, a higher format, and a step that rewrites the three texts. When the draws differ, the old way of drawing stays in our own code |
| Numbers of the stored enums: [SaveEnumTests](../../src/godot-game/tests/verification/SaveEnumTests.cs) | An enum is stored as its number | New enum values go to the end. A removed one keeps its place. The test pins them. A higher format when a released game could meet the new value |
| Names that the code fixes and a save stores: [equipment slots](../../src/godot-game/core/content/RunDefinitions.cs), [dawn events](../../src/godot-game/core/camp/clock/RunCampClock.cs), [rally places](../../src/godot-game/core/campaign/army/RallyOffer.cs), kinds of camp orders, roles and zombie kinds | The checks and the rules look for the new name | A step that renames them |
| The forms of the IDs that the code makes: [zombies, waves and orders](../../src/godot-game/core/campaign/CampaignChecks.cs), [corpses and piles](../../src/godot-game/core/snapshot/SnapshotHistoryValidation.cs), [animals](../../src/godot-game/core/camp/resources/RunCampResources.cs), people | A check writes the ID again from its number and compares it | A step that rewrites the ID in every place that names it |
| The readers of the [17 files](../../src/godot-game/core/content/RunDocuments.cs) | The files of a save pass the readers of today. A new field, a removed field, a narrower range or an 18th file refuses them | A step that changes the texts in `documents` |
| The agreement of the run part with its files | The checks compare both: each plant, animal zone, building place, portal, role and item of the run must be in the files, and each plant of the files must be in the run | A step that changes the files also changes the run part |
| Values of the world that stand twice: the ranges, the origin and the main building in `World` of the run part, and the same in the files | The run plays by the values in `World`. No check compares them, so a step that changes only the files has no effect on an old run | A step that changes both |
| The times of a fall, a stagger and a blow: [the state of a fight](../../src/godot-game/core/snapshot/SnapshotFightRecords.cs) | `ActsAt`, `StaggerUntil` and `LandsAt` must agree with the times in `combat.json` and `zombies.json` of the save. `ActsAt` stays after the fall, so this counts for everybody who ever fell | A step that changes these times writes the values of the run again |
| Fixed counts: [six portals and one weight for each zombie kind](../../src/godot-game/core/campaign/CampaignChecks.cs) | A run with another count is refused | A step that adds or removes the rows |
| The checks and limits of the run part: [population](../../src/godot-game/core/snapshot/SnapshotPopulationValidation.cs), [history and counters](../../src/godot-game/core/snapshot/SnapshotHistoryValidation.cs), [people of the camp](../../src/godot-game/core/camp/people/CampPeopleValidation.cs), [buildings](../../src/godot-game/core/camp/sites/CampSiteValidation.cs), [campaign](../../src/godot-game/core/campaign/CampaignChecks.cs) | A new check or a lower limit refuses a state that was legal, for example the travel limit, the draw position, 64 links, or the length of an ID | A step that brings the state inside, or no new check for old states |
| The container | SHA-256, gzip, JSON depth 64, 32 MB for the file and 64 MB for the content | The limits only rise. A release refuses a save above its own limits as another release, not as damaged. The rest is fixed by section 2 |

What this table forgets is caught by the kept saves of the released formats when they have the state, so their tests are never removed. The fight save of format 1 has zombies, a wave, warriors, a squad order, dead with goods, a flying arrow, a hit, a building in work, workers with cargo, a harvest, a bench with orders and products, tower guards, a quick slot, a link of a guest who was away, and the receipts of a meal, an attack and a camp order. Its test pins the number of rows and a few values: the building in work, the living zombie, and how many people, items and finished buildings there are. Both runs that it compares come after the step, so the test of a step must itself check every other value that the step writes. These lists are empty in both files, so a step that touches one of them needs a test of its own:

| List | When it has a row |
| --- | --- |
| `World.Blockers` | Never in a normal run. Only test scenes add one |
| `Succession.Waiting` | A player waits for a free survivor, after a death or as a new guest. The row of a guest who never had a survivor has the epoch 0 |
| `RespawnReceipts` | A dead player asked for another survivor, also when it was too early or nobody was free |
| `Camp.People.Reservations` | A worker has reserved goods that it will carry, or the meat of a hunt |
| `Camp.Guards.Attackers` | A living zombie has hit a tower or the main building, and the building still stands |
| `Camp.Works.Borrowers` | Workers took weapons at the alarm bell and have not given them back, also long after the alarm |
| `Camp.Works.Trips` | A worker is on a trip for food |

These single values are null in both files, so a step that touches one of them needs a test of its own too:

| Part | Values |
| --- | --- |
| `Population.Survivors` | `JumpStartedAt`, `SprintFence`, `RightStrike`, and in `Fight` the times `DownAt`, `ActsAt`, `LandsAt` and `ShoveAt`. Only `StaggerUntil` has a value there |
| `Loot.Deaths` | `Lease`, which only the death of a player has |
| `ItemReceipts` | `StashEffect` |
| `Camp` | `Works.Alarm`, `Order` of a clearing, `TargetId` of a tower guard |
| `Campaign` | `DestinationId` and `StopX` of a zombie, `DestroyedAt` of a portal, `VictoryAt` and `VictoryDay`. `DefeatAt` and `DefeatDay` are null in every save, because a lost run is not saved |

[SavedDaysTests](../../src/godot-game/tests/verification/SavedDaysTests.cs) saves and opens most fights of three days, but only in the present format.

## 5. Old layouts

After a step changed an item, some things of the run may no longer fit: a longer bow at the edge of a page, a stack above a lower limit, a full backpack that is smaller now. Such a thing keeps the rule of its save until somebody touches it. Then it takes the present rules, part by part. Nothing is moved, split or thrown away at the load.

- The one place for this is `RunInventory.WithItems`. It calls [RunSavedLayout](../../src/godot-game/core/inventory/RunSavedLayout.cs), which judges each edit by the present rules. Every edit of the items must go through it.
- Ask [InventoryCellSearch](../../src/godot-game/core/inventory/InventoryCellSearch.cs) for the free room of a container or of the stash, never the saved size itself.
- A search that finds no place leaves the thing where it is. A worker keeps it and goes on.
- When the last old thing is gone, the run is an ordinary one.
- The best durability of an item is part of its old rule too. An item whose durability is above the present maximum keeps its old maximum, so a step that lowers the maximum must cut the value itself.
- The last answer to each player can name cells of a stash page. They are compared with the largest grid that a file can give, 64 by 64, so an older answer never stops a save after the grid got smaller.

## 6. A break

No plan and no agent may raise `compatibility`. It would make the saves of all players useless, so it needs the creator (D-06), who is asked before it is planned.
