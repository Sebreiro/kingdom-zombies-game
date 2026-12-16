# Code rules analyzer reference

Repository-configured Roslyn analyzers enforce fifteen syntax/style/structure contracts. The rules are reusable: nine of them skip generated code and six report in it, and no producer, path or span is pinned. This configured copy belongs in the game workspace. The analyzer has no product or test assembly dependencies and excludes its own shared analyzer edge.

The project inherits shared compiler/package policy from [the workspace](../../../README.md), as the other projects do. These settings create no runtime game dependency. Run direct .NET builds from that workspace to select its SDK pin.

[Project](../Sebreiro.CodeRules.Analyzers.csproj) · [Code index](../../../../../docs/code/README.md)

## Structure rules (SCR0013 to SCR0015)

Three rules limit the size and shape of runtime types. All three are errors, skip generated code and run only where the gate below is set.

### Gate and keys

A rule reports only for a file whose analyzer options set `sebreiro_structure_rules` to `true` (compared without regard to case). The runtime section of the root [.editorconfig](../../../../../.editorconfig) sets it for `core`, `game` and `multiplayer-abstractions`, so the test, tool and analyzer projects are outside. A project outside that section is silent. The same section holds the four limits. A missing key, a value that is not an integer and a value below 1 all fall back to the number in the last column.

| Key | Runtime value | Fallback |
| --- | --- | --- |
| `sebreiro_max_file_lines` | 500 | 500 |
| `sebreiro_max_type_lines` | 500 | 500 |
| `sebreiro_max_type_methods` | 20 | 20 |
| `sebreiro_max_type_fields` | 15 | 15 |

### SCR0013: size

A limit is exceeded when the count is above it.

- File lines are the line feeds of the file.
- Type lines run from the first token of the declaration, attributes included and the documentation comment excluded, to the closing brace. Nested types are inside the count. The hand-written parts of one type are summed.
- Methods are method, constructor, static constructor, finalizer, operator, conversion operator and explicit interface implementation declarations. A partial method counts once. Accessors, local functions, lambdas, implicit record members, primary constructors and the members of nested types never count.
- Fields are the declarators of field declarations, except `const` and `static readonly`. Field-like events and auto-property backing fields never count.
- Interfaces, enums and delegates are checked for lines only. Methods and fields are checked on classes, structs and records.

A type is reported once, on its identifier in the first hand-written part (files in ordinal path order, then position), and a type over several limits gets one diagnostic per limit. A nested type over a limit is reported itself and so is every container. A file is reported on its first token. The message forms are:

- `File 'CampBuildActions.cs' has 501 lines; the limit is 500`
- `Type 'CampBuildActions' has 501 lines; the limit is 500`, `Type 'CampBuildActions' has 21 methods; the limit is 20` and `Type 'CampBuildActions' has 16 fields; the limit is 15`

### SCR0014: partial

A type may be `partial` only when it derives from `Godot.GodotObject` or contains, at any depth, a nested type that does. The Godot source generator requires `partial` on a type that derives from `GodotObject` (GD0001) and on every container of such a type (GD0002). Every other `partial` keyword is reported on the keyword, once per part: `Type 'Report' is partial but neither derives from GodotObject nor contains a type that does`. The rule checks class, struct, interface, record and record struct declarations.

### SCR0015: nested types

A nested type must be private; every other nested class, struct, interface, enum, record, record struct or delegate is reported on its identifier: `Nested type 'Mode' is internal; a nested type must be private`. The accessibility text is `public`, `internal`, `protected`, `protected internal` or `private protected`; a member type of an interface has no modifier, is public and is reported.

The one allowed shape is a nested delegate that carries `Godot.SignalAttribute` (`[Signal]`) and sits directly in a type that derives from `Godot.GodotObject`, in any accessibility. Godot generates a public event of the delegate's type next to the delegate, and a private delegate stops the compiler with CS7025 (inconsistent accessibility). The same delegate in a type that does not derive from `GodotObject`, a delegate without the attribute, a lookalike `SignalAttribute` of another namespace and the attribute on a nested class are reported.

### Generated code and exemptions

Generated files are skipped with the test the compiler applies: the `generated_code` option, the file name suffixes `.g.cs`, `.g.i.cs`, `.designer.cs` and `.generated.cs`, and an auto-generated header comment. They are neither counted nor reported. An exemption is a `[SuppressMessage]` with a justification at the site or a comment beside the `.editorconfig` rule, as the [enforcement decision](../../../../../docs/architecture/decisions/0001-enforcement.md#exemptions) says. There is no list to edit.

### Where each rule is proven

- [SCR0013 source](../SizeLimitAnalyzer.cs) and [SizeLimitAnalyzerTests](../../../tests/verification/Analyzers/SizeLimitAnalyzerTests.cs)
- [SCR0014 source](../PartialTypeAnalyzer.cs) and [PartialTypeAnalyzerTests](../../../tests/verification/Analyzers/PartialTypeAnalyzerTests.cs)
- [SCR0015 source](../NestedTypeAnalyzer.cs) and [NestedTypeAnalyzerTests](../../../tests/verification/Analyzers/NestedTypeAnalyzerTests.cs)
- The shared helpers [StructureOptions](../StructureOptions.cs), [GodotTypes](../GodotTypes.cs) and [TypeCounts](../TypeCounts.cs)
- [StructureRuleBuildTests](../../../tests/verification/StructureRuleBuildTests.cs) builds a copy of the core project with violations of all three rules through the real `.editorconfig`, then the fixed source

## Complexity rules (CA1502, CA1505, CA1506)

Three code-metrics rules limit how branched, how hard to maintain and how coupled runtime code may be. They come from the code-metrics analyzers that ship with the .NET SDK and are not part of this analyzer project, so the count of custom analyzers stays fifteen. All three are errors.

### Limits and scope

| Rule | What it measures | Reported when |
| --- | --- | --- |
| CA1502 | Cyclomatic complexity of a method | The complexity is above 25; the diagnostic is on the method identifier |
| CA1505 | Maintainability index of a type or member | The index is below 10 |
| CA1506 | Class coupling, the unique type references | A type is above 95, or any other symbol is above 40 |

The severity lines sit in the runtime section of the root [.editorconfig](../../../../../.editorconfig), next to the structure keys. The limits are the documented defaults of the rules: no metrics config file exists and no threshold is typed anywhere in the repository. The section covers `core`, `game` and `multiplayer-abstractions`. The verification project compiles `game/foundation` sources by path, so those files are measured there too. Test, tool and analyzer files are outside the section and are not measured.

### Meeting the limits

Extract cohesive private methods or types that keep every condition, call and evaluation order of the original. Two members were split this way when the rules were switched on, and each is a worked example: `FoundationAutomation.Deliver` (complexity 28) now routes its debug-only actions through two helpers, and `FoundationDiagnostics.Observe` (complexity 29) builds the views of its record keys in small helpers. Their conditions, guards and record keys are unchanged.

### Exemptions

An exemption is a `[SuppressMessage]` with a justification at the site or a comment beside the `.editorconfig` rule, as the [enforcement decision](../../../../../docs/architecture/decisions/0001-enforcement.md#complexity-rules) says. None exists, and there is no list to edit.

### Where it is proven

- The strict build of the whole solution passes with the three rules at error.
- [ComplexityRuleBuildTests](../../../tests/verification/ComplexityRuleBuildTests.cs) builds a copy of the core project through the real `.editorconfig`: a method of complexity 26 fails with CA1502 and one of complexity 25 builds.

## Reference declaration

Production, inspection and analyzer project references are empty. Roslyn package dependencies are tooling inputs, not product references.

```project-policy
{"project":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","productionReferences":[],"inspectionReferences":[],"analyzerReference":null}
```
