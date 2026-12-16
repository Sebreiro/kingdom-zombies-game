# Core reference

Pure C# proof state, ordinal identities, controlled elapsed time/randomness and detached snapshots. This assembly contains no Godot objects or service providers. Production gameplay remains later work.

[Project](../KingdomZombies.Core.csproj) · [Code index](../../../../docs/code/README.md)

## Reference declaration

The checked declaration lists this project's references and is compared with the references MSBuild evaluates. Production references are empty. The analyzer is a build tool with both metadata fields required; it is not an assembly dependency. The scoped friend test assembly grants inspection access without a Core-to-tests edge.

```project-policy
{"project":"src/godot-game/core/KingdomZombies.Core.csproj","productionReferences":[],"inspectionReferences":[],"analyzerReference":{"path":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","OutputItemType":"Analyzer","ReferenceOutputAssembly":"false"}}
```
