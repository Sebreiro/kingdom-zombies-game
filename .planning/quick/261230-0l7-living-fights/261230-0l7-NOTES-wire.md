# Quick task 261230-0l7: notes of the public state step for the steps that draw it

All times are run time in milliseconds. The screen of the host reads the same encoded world as a guest, so every value
means the same on both. Nothing is drawn yet.

## What the client code reads for a character

`EquipmentProjectionSubject` (`game/foundation/inventory`) is the type for people and zombies. `Moved` keeps all of it.

| Member | Type | Shows | Meaning |
| --- | --- | --- | --- |
| `Hit` | `EquipmentProjectionHit?` | 1000 ms after the hit | `At` (double), `Kind` (string: `punch`, `thrust`, `swing`, `kick`, `arrow`, `spit`), `Heavy` (bool), `Side` (int: -1 it came from the left, 1 from the right), `Effect` (string: `none`, `stagger`, `down`), `Push` (int, tenths of a unit, away from `Side`), `Number` (int) |
| `Fall` | `EquipmentProjectionFall?` | from the throw until the body acts | `At`, `Until` (double: acts again), `Side` (int, side of the blow that threw it down) |
| `WindUp` | `EquipmentProjectionWindUp?` | from the beginning of the blow until its interval is over | `At`, `LandsAt` (double), `Hand` (`left`, `right`; null for a zombie) |
| `StrikeHeavy` | bool | with the shown strike | the strike in `StrikeAt` and `StrikeHand` is a heavy blow; always false for a zombie |
| `ShoveAt` | double? | until the survivor can kick again | when it kicked; always null for a zombie |
| `Hurt` | bool | always | health is at most `hurtHealthFraction` (0.35) of the maximum of its kind |

`FlinchAt` and all older members are as before.

### A new hit

- Keep the `Number` of the newest hit that you showed for each character. A hit is new when the number differs.
  `Hit.After(shown: number)` gives how many hits are new: 0, 1, or more when several came in one publication interval.
- `At` alone is not enough: two hands can hit at the same moment. Of several hits in one interval only the last one has
  its details. Of two at the same moment `Effect` is the stronger one.
- The count is in memory only. After a loaded run it starts again, and `After` then gives 1.
- A client that joins sees a hit that is up to 1 s old. Look at `At` before a sound or a splash.
- A lethal hit is not published: the body is no longer a living row. The death shows as before.
- Zombies far away in a crowd keep the priority of `CrowdBudget.Always` while they wind up, show a hit or lie down.

### A wind-up and its cancel

- `WindUp` has the same `At` and `LandsAt` before and after the landing. The pose follows from the time alone.
- `WindUp` that is gone while the same strike still shows (`StrikeAt` is unchanged and `StrikeUntil` is ahead) was
  cancelled. It is gone in the first state after the cancel and does not come back.
- A person: when `StrikeHeavy` is true, draw the blow from `WindUp` only. `StrikeHeavy` without `WindUp` is a cancelled
  heavy blow; do not draw it as a normal strike. The other hand can strike meanwhile: then `StrikeHand` names that hand,
  `StrikeHeavy` is false and `WindUp` still names the heavy hand.
- A zombie: a melee blow always has a `WindUp`. A strike without one is a spit or a cancelled blow.
- The running stagger of others is not published. `Hit.Effect` tells that one began. Its exact end is in the own HUD.

## The own HUD

`FoundationHudState.Fight` is a `HudStateFight` (`game/foundation/hud`), read from the private status only.

| Member | Type | Meaning |
| --- | --- | --- |
| `StaggerUntil` | decimal? | end of the running stagger; no attack begins until then |
| `Fall` | (decimal at, decimal until)? | thrown down at, acts again at |
| `Held` | bool | staggers or is down, so both hands wait |
| `Shove` | (decimal at, decimal ready)? | last kick and the end of its wait, which can be over |
| `ShoveShade` | decimal | what is left of that wait, 1 to 0 |
| `Heavy` | (string hand, decimal lands)? | the heavy blow in the air; null after the landing and after a cancel |
| `LeftWindUp`, `RightWindUp` | decimal | what is left of the wind-up of that hand, 1 to 0 |

The longer wait needs no new value: `LeftShade`, `RightShade`, `LeftStrike` and `RightStrike` already have the end of
the 1.5 intervals. The time of the state is `RunTime`.

## Where the host writes it and how it travels

| Datum | State | Person, row of `Actors` | Zombie, chunk of `Hostiles` |
| --- | --- | --- | --- |
| Hit | `RunSurvivor.LastHit`, and `Hits` counted in `RunImpact.Noted` | `Hit` `{At, Kind, Heavy, Side, Effect, Push, Number}` | `Hits` `[index, at, look, push, number]` |
| Fall | `DownAt`, `ActsAt`, `DownSide` | `Fall` `{At, Until, Side}` | `Falls` `[index, at, until, side]` |
| Wind-up | `LandsAt` in the air, `LandedAt` after the landing, both null after a cancel | `WindUp` `{Hand, At, LandsAt}` | `WindUps` `[index, at, landsAt]` |
| Heavy strike | `HandStrike.Heavy` | `StrikeHeavy` | none |
| Kick | `ShoveAt` | `ShoveAt` | none |
| Hurt | `Health` | `Hurt` | bit 512 of `Bits` |

- `core/projections/FightProjections.cs` has the rules for both. `look` is the kind (0 to 5) + 8 heavy + 16 right side +
  32 stagger or 64 down.
- A list of a fight is left out when no zombie of the chunk has a value. The chunk of idle zombies has the same text as
  before.
- 300 zombies in a fight with every value set, with 300 corpses and 100 survivors, need 6 of the 8 parts, 151,254 bytes.
- HUD of the status: `HeavyHand`, `HeavyLands`, `ShoveAt`, `ShoveReady`, `StaggerUntil`, `DownAt`, `DownUntil`, each
  null when there is nothing.
- Checks of arriving data: `ProtocolFights` and `EquipmentProjectionFights` (person), `HostileFights` (zombie),
  `ProtocolHud` (HUD).

## Requests of the input step

Both go through `FoundationCoordinator.SubmitRunAction(kind, request)`. A guest gets `Pending` first, and the answer
later in `RunActionFeedback`; the host gets the answer at once.

| Kind | Request | Answers |
| --- | --- | --- |
| `attack` | `{AimX, AimY, Hand: "left" or "right", Heavy: true}` | the combat statuses in the table of `261230-0l7-NOTES-core.md`; `InvalidAction` for `Heavy` without a hand |
| `shove` | `{AimX, AimY}` | `Accepted`, `Cooldown` (waits or staggers), `InsufficientStamina`, `Rejected` (down, inside), `InvalidAim`; `InvalidAction` for a wrong shape |

`FoundationHudState.BlockedNotice` has `Shove cooling down.` and `Not enough stamina to shove.`. A refused shove marks
no hand tile. A refused heavy blow uses the words of `attack`.

## Decisions

- The LAN protocol has version 11 and the search asks with `KZ11?`. A client with version 10 is refused.
- Hits have their own counter instead of a new field of `BodyHit`, so equal hits stay equal in the core.
- The side of the fall is its own datum, because a later hit on the lying body replaces the last hit.
- The landing time stays public after the landing, so a late state still shows the follow-through and a cancel is clear
  without a memory of older states.
- A hit shows for 1000 ms, which covers the longest stumble.
- `Hits`, `DownSide` and `LandedAt` are not saved, like the other states of a fight. After a load no old hit shows.
- `CrowdBudget` moves a fighting zombie in every frame.

## Tests changed

- Version 11 instead of 10: `CampWireTests`, `FoundationLanProtocolTests`, `HostileRowsTests` (hello),
  `SurvivorsPublicationTests.GameplayVersion_CurrentEpoch_IdentifiesScopedPublicationFrames`.
- `HostileRowsTests.HostileRows_StandInAndSurvivor_StayInTheirRows`: the six new members in the list of an actor row.
  Its row of forged `Bits`: 512 is legal now, so the first bad number is 1024.
- `ShieldViewTests.Zombie_ForgedShieldFlag_IsRefused`: 512 and 640 are legal now; 1024 and 1152 are the refused ones.
- `SurvivorsSnapshotTests.RunSnapshot_ActiveCues_PreserveAppearanceWithoutReplay`: the loaded run has no last hit;
  everything else is still compared exactly.
- `ImpactDefinitionTests`: the new number and three wrong tables. `FightDriver`: sets and clears the new state.
- `tests/scenarios/campaign-records.cjs`: the new public members.
- New: `FightViewTests`, `FightRowsTests` and their helper `FightSight`.

## For the checksum step

- `combat.json` `/impact/hurtHealthFraction`: number, 0 to 1, value 0.35. It needs its row in `docs/content/fields.md` and
  in `game/content/schema/fields-items-combat.json`, with the other rows of `/impact`.
- `specs/0.1/initial-spec.md`, the Network item: protocol version 11, `KZ11?`, the heavy flag of an attack request and
  the request `shove`.
