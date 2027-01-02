# Verification test reference

C# tests inspect actual compiler/analyzer behavior, evaluated MSBuild references, compiled metadata/IL, strict state, native evidence and documentation. Node coordinates bounded processes and fresh reports. No test-only authority or inspection API is a gameplay feature.

[Project](../KingdomZombies.Verification.Tests.csproj) · [Verification](../../../../../docs/workflow/verification.md) · [Code index](../../../../../docs/code/README.md)

## Tests of the zombie campaign

Each class owns one subject.

| Subject | Classes |
| --- | --- |
| Tables, state, clock, saved runs | `CampaignDefinitionsTests`, `CampaignTableRuleTests`, `CampaignTableExtremesTests`, `CampaignRootTests`, `CampaignClockTests`, `CampaignCoherenceTests`, `SavedCounterTests` |
| Portals and waves | `PortalBarrierTests`, `PortalDefenseTests`, `RetaliationTests`, `RegularWaveTests`, `ReleaseQueueTests` |
| Zombies | `ZombieLoadoutTests`, `ZombieArchetypeTests`, `ZombieTargetTests`, `ZombieAmmunitionTests`, `ZombieRetreatTests`, `SpitAndAcidTests` |
| Warriors and squads | `WarriorAllocationTests`, `WarriorHaulTests`, `GuardErrandTests`, `RallyOrderTests`, `AssaultReturnTests` |
| Map and explored ground | `CampaignMapTests`, `ExplorationTests` |
| Victory and defeat | `CampVictoryTests`, `CampDefeatTests`, `OutcomePrecedenceTests` |
| Network and several players | `HostileRowsTests`, `CampaignWireTests`, `CampaignConvergenceTests` |
| Screen | `CampaignHudTests`, `CampaignSurfaceTests`, `ViewPlacesTests`, `MapViewTests`, `RallyPromptTests`, `OutcomeCardTests`, `HeldPressTests`, `PortalStageTests`, `EffectLedgerTests`, `CrowdBudgetTests`, `CrowdStepsTests`, `DrawnZombiesTests`, `CampaignSoundTests`, `EngineNoticeTests` |
| Helpers for tests stay out of a release | `CampaignFixtureTests` |
| Cost of a step | `CampaignCostTests`, `FarCrowdTests`; equal results of the faster rules: `CampaignCostTests`, `FreeCellTests`, `ContainerDepthTests`, `HaulPlanTests` |

**Edge cases.** A test named `Phase08_E001_...` to `Phase08_E164_...` proves one edge case of the specification, and each edge has exactly one. `node src/godot-game/tools/game-tests/edge-check.cjs 08` compares names and specification.

**Cost of a step.** `CampaignCostTests` plays large scenes. The regular run checks that a step stays far below its old cost. It also proves that the faster rules (index of the items, loot sources, haul board, stash, free cell) give the same results as a plain search. So the class is needed for more than speed. With `KZ_CAMPAIGN_COST` set to an absolute file path it plays the full scenes and writes the time of a step and a digest of the state into that file. Compare the digests before and after a change that should only be faster: no test does it. Exact times need a Release build.

**Prohibitions.** Eight things must never happen, for example a warning before defenders come or an unknown portal on a map. [campaign-prohibitions.cjs](../../scenarios/campaign-prohibitions.cjs) holds their judges, and the live scenarios use the same ones. Each judge has a good and a broken sample beside it. Run all of them:

```text
node --test src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs
```

To judge one sample, set `GSD_PROHIB_SUBJECT` to its file, for example `src/godot-game/tests/scenarios/campaign-prohibitions/death-loot.bad.json`, and run the same command.

## The first saves

[first-format.kzsave](../saves/first-format.kzsave) is a save of format 1 that the game itself wrote at the first dawn of a LAN run, and [FirstFormatTests](../FirstFormatTests.cs) opens it. The file stays for ever and is never written again, because every later release must open the saves of this one. [first-format-fight.kzsave](../saves/first-format-fight.kzsave) is a second save of format 1 and has the same rule. The game wrote it on day 3, in the middle of a fight at a portal, so it has the zombies, squads, dead and works that the first one lacks. [FirstFormatFightTests](../FirstFormatFightTests.cs) opens it. [saves.md](../../../../../docs/architecture/saves.md) names the lists that are empty in both. A second format adds files of its own beside them, written by the game that has this format, with test classes of their own.

## Reference declaration

The sole assembly reference is an internal Core inspection edge through the scoped friend assembly. Tests also load analyzer bytes, inspect built game/ports metadata and launch the real engine through bounded child processes; these are inspection/tool operations, not additional production ProjectReference edges. xUnit, Shouldly and Roslyn packages are test tools. The inherited analyzer edge retains both metadata values.

```project-policy
{"project":"src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj","productionReferences":[],"inspectionReferences":["src/godot-game/core/KingdomZombies.Core.csproj"],"analyzerReference":{"path":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","OutputItemType":"Analyzer","ReferenceOutputAssembly":"false"}}
```
