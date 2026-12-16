# Project boundary reference

The allowed edges are the `ProjectReference` items of the five project files. Each checked module page declares its edges, and the [module page check](../../src/godot-game/tests/verification/DocumentationProjects.cs) compares that declaration with the references MSBuild evaluates. [TypeBoundaryScanner](../../src/godot-game/tests/verification/TypeBoundaryScanner.cs) inspects actual compiled metadata/IL, including generated bodies. Missing selectors and subjects fail. [ArchitecturePolicy](../../src/godot-game/tests/verification/ArchitecturePolicy.cs) owns structural type, mapping, enum and version checks.

| Responsibility | Project reference |
| --- | --- |
| Pure state/identity/time/random/snapshot contracts | [Core](../../src/godot-game/core/docs/README.md) |
| Independent replaceable service contracts | [Multiplayer ports](../../src/godot-game/multiplayer-abstractions/docs/README.md) |
| Engine ownership and Core/ports composition | [Godot integration](../../src/godot-game/game/docs/README.md) |
| Product-independent Roslyn enforcement | [Code rules](../../src/godot-game/tools/code-rules/docs/README.md) |
| Actual compiled/native/document proof inspection | [Phase 1 tests](../../src/godot-game/tests/verification/docs/README.md) |

The checked module declarations separate direct production references, the test-only internal Core inspection edge, and analyzer-only build metadata. Both `OutputItemType=Analyzer` and `ReferenceOutputAssembly=false` are required. Loading analyzer bytes, inspecting built assemblies and starting native processes are test tooling operations; they create no reverse production dependency. Core and ports remain independent of Godot/concrete services; providers must consume ports rather than put implementations inside the contract assembly. No sixth project, LAN provider or gameplay system is introduced.

Public API necessity remains a Pending human judgment (row R-34 of the [qualitative review](../code/review.md)).

[Boundary decision](decisions/0002-boundaries.md), [baseline decision](decisions/0001-development-baseline.md) and [qualitative review](../code/review.md) provide rationale and separate judgments. Commands live in [verification](../workflow/verification.md).
