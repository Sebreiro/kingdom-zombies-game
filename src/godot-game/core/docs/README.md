# Core reference

Pure C# rules of the game: immutable state, ordinal identities, controlled elapsed time and randomness, and detached snapshots. This assembly contains no Godot objects or service providers.

[Project](../KingdomZombies.Core.csproj) · [Code index](../../../../docs/code/README.md)

## Zombie campaign

The rules of the campaign live in [campaign](../campaign/RunCampaign.cs), one folder for each subject. All of them are static rules over immutable state: they change nothing and return the next state. The rules of the list below take a frame and return a frame. The strikes, the shots, the movement and the work of a squad run before that list, and the two rally commands before their own settlement. They have the form of their caller. `definitions/` reads the tables.

| Folder | Subject | Start reading at |
| --- | --- | --- |
| `campaign/` | The state, the order of the rules, dusk and dawn, the checks of a saved campaign | [RunCampaign](../campaign/RunCampaign.cs), [CampaignFrame](../campaign/CampaignFrame.cs), [CampaignChecks](../campaign/CampaignChecks.cs) |
| `definitions/` | The tables of zombies, belongings, stages, portals and assaults | [RunCampaignDefinitions](../campaign/definitions/RunCampaignDefinitions.cs) |
| `portals/`, `waves/` | Damage and destruction of a portal, regular waves, defenders, retaliation, the release queue | [PortalDamage](../campaign/portals/PortalDamage.cs), [ReleaseQueue](../campaign/waves/ReleaseQueue.cs) |
| `loadout/` | What a new zombie carries | [ZombieBelongings](../campaign/loadout/ZombieBelongings.cs) |
| `zombies/` | Goal, movement, strikes, shots, places at a target, the way home at dawn | [ZombieTargets](../campaign/zombies/ZombieTargets.cs), [ContactSlots](../campaign/zombies/ContactSlots.cs) |
| `army/` | The side of each warrior, the offer of a rally, the squad on its way | [SideAllocation](../campaign/army/SideAllocation.cs), [RallyOffer](../campaign/army/RallyOffer.cs) |
| `discovery/`, `outcome/` | Explored ground and known portals; defeat, victory and the closed card | [ExploredGround](../campaign/discovery/ExploredGround.cs), [OutcomeRules](../campaign/outcome/OutcomeRules.cs) |

**Order.** [SessionRevisions](../session/SessionRevisions.cs) runs one step: movement and arrows, the camp tick, the strikes of the camp, the strikes of the zombies, deaths. After that `RunCampaign.Settle` runs the rules of the moment in this order:

1. Portal damage of the moment, then destroyed portals and the end of their waves.
2. Zombies that leave through a portal.
3. Each dusk and dawn inside the step: first the zombies that were due before it, then the rules of that boundary.
4. New defenders, then the retaliation for a destroyed portal.
5. The zombies that are due now.
6. Defeat, and only then victory.
7. Sides of the warriors, orders of the squads, explored ground, targets of the zombies. After a defeat this part does nothing.

A command settles the same rules with an empty interval.

**Owner of the state.** `RunPublication.Campaign` holds the campaign beside the camp, the people, the items and the fights. The host replaces the whole publication at once; nobody changes a part of it. A saved run holds the same state, and `CampaignChecks` refuses a damaged one as a whole.

**Randomness.** Only the type and the belongings of a new zombie are drawn. [SpawnRandom](../campaign/loadout/SpawnRandom.cs) gives each zombie its own stream, which starts from a SHA-256 of the secret of the campaign, the wave and the place in the wave. So a restored run draws the same zombie again, and the order of other events has no effect. Everybody sees the type and a part of the belongings of a zombie, but nobody can work out the secret or another zombie from them. The host draws a new secret for each run ([FoundationCoordinator](../../game/foundation/session/FoundationCoordinator.cs)), and the secret of the campaign and the seeds of the wildlife and of the succession follow from it. The campaign keeps a SHA-256 of the secret of the run with 64 hexadecimal digits. Only these three are saved, and nothing of it is sent. The two seeds have 32 bits and tell nothing about the zombies. The session ID is public, so nothing random follows from it. A fixture run takes the name of its fixture instead of a secret, so that a scenario repeats itself.

**What a guest never gets:** the secret and the seeds, waves and queues, the delay of the defenders, a retaliation, portals, zombies and arrows on unexplored ground. An arrow and its end also have no row in the last 1 u before the border, except the end at a target that has a row: the front of a hidden portal or zombie can stand there. The filter is in [CampaignProjections](../projections/CampaignProjections.cs) and [HostileProjections](../projections/HostileProjections.cs), before anything is written to the network. [CampaignAudit](../projections/CampaignAudit.cs) reads the hidden facts for tests. Only the owner of the session can call it, and a release build does not contain it.

## Reference declaration

The checked declaration lists this project's references and is compared with the references MSBuild evaluates. Production references are empty. The analyzer is a build tool with both metadata fields required; it is not an assembly dependency. The scoped friend test assembly grants inspection access without a Core-to-tests edge.

```project-policy
{"project":"src/godot-game/core/KingdomZombies.Core.csproj","productionReferences":[],"inspectionReferences":[],"analyzerReference":{"path":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","OutputItemType":"Analyzer","ReferenceOutputAssembly":"false"}}
```
