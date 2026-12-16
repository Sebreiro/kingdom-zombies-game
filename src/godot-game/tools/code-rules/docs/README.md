# Code rules analyzer reference

Repository-configured Roslyn analyzers enforce twelve syntax/style contracts. The rules are reusable: six of them skip generated code and six report in it, and no producer, path or span is pinned. This configured copy belongs in the game workspace. The analyzer has no product or test assembly dependencies and excludes its own shared analyzer edge.

The project inherits shared compiler/package policy from [the workspace](../../../README.md), as the other projects do. These settings create no runtime game dependency. Run direct .NET builds from that workspace to select its SDK pin.

[Project](../Sebreiro.CodeRules.Analyzers.csproj) · [Code index](../../../../../docs/code/README.md)

## Reference declaration

Production, inspection and analyzer project references are empty. Roslyn package dependencies are tooling inputs, not product references.

```project-policy
{"project":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","productionReferences":[],"inspectionReferences":[],"analyzerReference":null}
```
