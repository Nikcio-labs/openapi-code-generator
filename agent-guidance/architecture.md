# Architecture

## Generation Pipeline

```
CSharpSchemaGenerator (facade)
  ├─ SchemaSelector ─────────────── include-schema closure
  └─ GenerationPlanner ──────────── analysis phase
       ├─ NameCollisionResolver ─── type and property names
       ├─ InlineObjectHoister ───── hoists inline objects and unions
       ├─ TypeResolver ──────────── schema type to C# type mapping
       └─ InlineEnumResolver ────── inline enum deduplication
            │
            ▼ produces
       GenerationPlan ───────────── immutable analysis result
            │
            ▼ rendered by
       CSharpCodeEmitter ────────── rendering phase
            ├─ Docs/Validation/DefaultValue formatters
            ├─ Enum/Record/TypeAlias/Union/Converter emitters
            └─ CodeWriter ───────── indentation and block formatting
```


**CSharpSchemaGenerator** (`src/OpenApiCodeGenerator/CSharpSchemaGenerator.cs`) — public entry point. Reads an OpenAPI spec from file path, stream, text, or `OpenApiDocument`, selects schemas through `SchemaSelector`, builds a `GenerationPlan`, and renders it with `CSharpCodeEmitter`.

**GenerationPlanner** (`src/OpenApiCodeGenerator/GenerationPlanner.cs`) — single analysis pass that resolves schema names, hoists inline objects/unions, creates the immutable `TypeResolver`, resolves inline enums, and detects converter/validation infrastructure needs. It produces an immutable `GenerationPlan` without mutating the input schemas.

**SchemaClassifier / SchemaInspector** — shared schema classification and flattening helpers used by the planner, resolver, hoister, and emitters.

**TypeResolver** (`src/OpenApiCodeGenerator/TypeResolver.cs`) — resolves OpenAPI schema types to C# type strings. Uses the planner-provided hoist map rather than mutable registration state.

**CSharpCodeEmitter** (`src/OpenApiCodeGenerator/CSharpCodeEmitter.cs`) — renders a `GenerationPlan` through focused collaborators: `RecordEmitter`, `EnumEmitter`, `TypeAliasEmitter`, `UnionEmitter`, `ConverterEmitter`, `DocCommentEmitter`, `ValidationAttributeEmitter`, `DefaultValueFormatter`, and `CodeWriter`. Emission is repeatable and does not mutate the plan.

**NameHelper / NameCollisionResolver / NameRegistry** — OpenAPI name conversion plus shared collision resolution and unique-name allocation.

**CLI** (`src/OpenApiCodeGenerator.Cli/`) — `CliArgumentParser` parses and validates arguments into a `CliInvocation`; `CliApplication` handles URL/file input, generation, and output. Published as `Nikcio.OpenApiCodeGen` dotnet tool (`openapi-codegen`).

**WASM** (`src/OpenApiCodeGenerator.Wasm/`) — browser interop with `WasmOptionsMapper` translating the JSON DTO into `GeneratorOptions`.

## Design Decisions

- **Two-layer design**: core library is separate from CLI, enabling programmatic usage without the CLI overhead.
- **Analysis/render separation**: planning produces an immutable `GenerationPlan`; rendering has no back-references or phase-order mutation.
- **Strict build hygiene**: `Directory.Build.props` enables recommended analyzers, code-style enforcement in build, and warnings as errors, backed by `.editorconfig`.
- **No handwritten code comments or warning pragmas**: only XML documentation comments on classes, methods, and public API properties are used in handwritten C# source; analyzer relaxations are scoped in `.editorconfig`. Generated files retain the consumer-facing `#pragma warning disable CA1041, CA1711, CA1720, CS0612, CS0618, CS8019, CS9042` directive.
