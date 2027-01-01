# Changelog

## [1.6.5](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.6.4...v1.6.5) (2027-01-01)


### Fixed

* avoid hoisted schema names overwriting prefixed components ([#307](https://github.com/Nikcio-labs/openapi-code-generator/issues/307)) ([4dd6a6b](https://github.com/Nikcio-labs/openapi-code-generator/commit/4dd6a6ba6fd9ce6cb83d8d5a8ccaa912af42b64a))
* avoid inheriting sealed allOf targets ([#329](https://github.com/Nikcio-labs/openapi-code-generator/issues/329)) ([e344315](https://github.com/Nikcio-labs/openapi-code-generator/commit/e3443156a20fcdf1a8a0139c2535a0312968b1ad))
* avoid member name collisions in generated records and aliases ([#319](https://github.com/Nikcio-labs/openapi-code-generator/issues/319)) ([6faeea7](https://github.com/Nikcio-labs/openapi-code-generator/commit/6faeea7df460e6874447ef690af1231b1357516d))
* avoid null! initializer for disabled default values ([#311](https://github.com/Nikcio-labs/openapi-code-generator/issues/311)) ([04a86a7](https://github.com/Nikcio-labs/openapi-code-generator/commit/04a86a772ca0ea04472140eac00363800b43f730))
* cast integer enum defaults to enum type ([#313](https://github.com/Nikcio-labs/openapi-code-generator/issues/313)) ([1b6daeb](https://github.com/Nikcio-labs/openapi-code-generator/commit/1b6daeb49018c61430dc3d2d48200318108eeaf0))
* **cli:** handle expected input and output errors cleanly ([#289](https://github.com/Nikcio-labs/openapi-code-generator/issues/289)) ([c9109a2](https://github.com/Nikcio-labs/openapi-code-generator/commit/c9109a29c9603a87893b2d6a3dc70a9f52fad417))
* **cli:** only treat help and version as options ([#288](https://github.com/Nikcio-labs/openapi-code-generator/issues/288)) ([595dd07](https://github.com/Nikcio-labs/openapi-code-generator/commit/595dd07358f14a89f6a3df4c3955a41ad6df74f6))
* **cli:** reject unknown options ([#287](https://github.com/Nikcio-labs/openapi-code-generator/issues/287)) ([1b2c66c](https://github.com/Nikcio-labs/openapi-code-generator/commit/1b2c66c326c5729f592e0d67e1e41bccd32002b3))
* **cli:** report CLI assembly version for --version ([#286](https://github.com/Nikcio-labs/openapi-code-generator/issues/286)) ([63db2cf](https://github.com/Nikcio-labs/openapi-code-generator/commit/63db2cf33b12bac25b4a640d1691124705fff78a))
* emit extension data for allOf schemas ([#308](https://github.com/Nikcio-labs/openapi-code-generator/issues/308)) ([0c47859](https://github.com/Nikcio-labs/openapi-code-generator/commit/0c4785964ccab4ecd978c382c8834e00a30a65fd))
* emit supported extension data dictionary type ([#326](https://github.com/Nikcio-labs/openapi-code-generator/issues/326)) ([df28805](https://github.com/Nikcio-labs/openapi-code-generator/commit/df2880549726df3959707455bc8a7652e3050985))
* emit validation attributes only for compatible CLR types ([#317](https://github.com/Nikcio-labs/openapi-code-generator/issues/317)) ([9025264](https://github.com/Nikcio-labs/openapi-code-generator/commit/9025264c50804487199460ad451f97e2f941b9aa))
* emit values for non-empty array defaults ([#306](https://github.com/Nikcio-labs/openapi-code-generator/issues/306)) ([8d0234c](https://github.com/Nikcio-labs/openapi-code-generator/commit/8d0234c519c6b99503eadc3c7041dccf3d03b0f1))
* escape discriminator literals in generated attributes ([#305](https://github.com/Nikcio-labs/openapi-code-generator/issues/305)) ([e9aed97](https://github.com/Nikcio-labs/openapi-code-generator/commit/e9aed9732a1b2bcabc4b6699b63315f5788bd58d))
* fully qualify framework types in generated code ([#331](https://github.com/Nikcio-labs/openapi-code-generator/issues/331)) ([4333c9a](https://github.com/Nikcio-labs/openapi-code-generator/commit/4333c9a6aec34722ed099a913ffb252abb17e945))
* handle formatted string defaults safely ([#315](https://github.com/Nikcio-labs/openapi-code-generator/issues/315)) ([9904bd4](https://github.com/Nikcio-labs/openapi-code-generator/commit/9904bd434c1ed0975ed30415ebaa3b61f55f4212))
* make name collision resolution order independent ([#332](https://github.com/Nikcio-labs/openapi-code-generator/issues/332)) ([1694612](https://github.com/Nikcio-labs/openapi-code-generator/commit/16946121f91440723311ef2bb9501b9de889c8f6))
* make union variants derive from union base ([#330](https://github.com/Nikcio-labs/openapi-code-generator/issues/330)) ([ac80bec](https://github.com/Nikcio-labs/openapi-code-generator/commit/ac80bece1f9c1733dace6f3d5cd1fd01d141b5d7))
* parameterize binary stream alias converter value type ([#304](https://github.com/Nikcio-labs/openapi-code-generator/issues/304)) ([a4ab80a](https://github.com/Nikcio-labs/openapi-code-generator/commit/a4ab80aff291b5df8c29235a35b4abd9d19884ba))
* redeclare inherited properties made required by allOf ([#324](https://github.com/Nikcio-labs/openapi-code-generator/issues/324)) ([589709c](https://github.com/Nikcio-labs/openapi-code-generator/commit/589709c9201d6ecbe23df7728a072fef73fb8941))
* reject boolean schemas cleanly instead of crashing ([#310](https://github.com/Nikcio-labs/openapi-code-generator/issues/310)) ([512051e](https://github.com/Nikcio-labs/openapi-code-generator/commit/512051ea2823952a4fd33cd458ce650b88c9682f))
* report OpenAPI parse diagnostics with schemas present ([#290](https://github.com/Nikcio-labs/openapi-code-generator/issues/290)) ([f3b5579](https://github.com/Nikcio-labs/openapi-code-generator/commit/f3b5579a86f1d5d0017d0485d22e52fdbce79aa7))
* reserve generated helper type names ([#314](https://github.com/Nikcio-labs/openapi-code-generator/issues/314)) ([820bcdd](https://github.com/Nikcio-labs/openapi-code-generator/commit/820bcdd0c8692fd23d7d437bf8fd829666cd24cf))
* resolve schema references through collision-resolved type names ([#325](https://github.com/Nikcio-labs/openapi-code-generator/issues/325)) ([325bebe](https://github.com/Nikcio-labs/openapi-code-generator/commit/325bebe293c99d88dab3679835dfb01e88c06d76))
* split doc comments on unicode line separators ([#303](https://github.com/Nikcio-labs/openapi-code-generator/issues/303)) ([fa98e20](https://github.com/Nikcio-labs/openapi-code-generator/commit/fa98e202228d35e829724c99660b3e0baea39572))
* suppress obsolete-reference warnings in generated code ([#312](https://github.com/Nikcio-labs/openapi-code-generator/issues/312)) ([5df9489](https://github.com/Nikcio-labs/openapi-code-generator/commit/5df9489d5e4a6cd9470557b4b3df13625af62b66))
* use long underlying type for int64 enums ([#309](https://github.com/Nikcio-labs/openapi-code-generator/issues/309)) ([b80f1ee](https://github.com/Nikcio-labs/openapi-code-generator/commit/b80f1ee375878edc606558aa8e37a916034d0a95))

## [1.6.4](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.6.3...v1.6.4) (2026-11-14)


### Fixed

* **deps:** lockfile violates minimumReleaseAge policy; add CI check ([#244](https://github.com/Nikcio-labs/openapi-code-generator/issues/244)) ([d89ad37](https://github.com/Nikcio-labs/openapi-code-generator/commit/d89ad371d9258532f12d66d92ab4d167b283f734))
* resolve nullable oneOf to the referenced type ([#246](https://github.com/Nikcio-labs/openapi-code-generator/issues/246)) ([aebd044](https://github.com/Nikcio-labs/openapi-code-generator/commit/aebd044bf21835568d08686e12cf50b6134514e5))

## [1.6.3](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.6.2...v1.6.3) (2026-11-03)


### Fixed

* **ci:** point Dependabot npm ecosystem at pnpm workspace root ([#235](https://github.com/Nikcio-labs/openapi-code-generator/issues/235)) ([152086a](https://github.com/Nikcio-labs/openapi-code-generator/commit/152086a066b9373c26db2e1f3c44315e0a182a9f))

## [1.6.2](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.6.1...v1.6.2) (2026-09-06)


### Fixed

* infer omitted enum schema types ([#191](https://github.com/Nikcio-labs/openapi-code-generator/issues/191)) ([e356447](https://github.com/Nikcio-labs/openapi-code-generator/commit/e356447ee03b47e09caf5eee8a14021379248330))

## [1.6.1](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.6.0...v1.6.1) (2026-09-05)


### Fixed

* reuse referenced enum component types ([#189](https://github.com/Nikcio-labs/openapi-code-generator/issues/189)) ([b251aee](https://github.com/Nikcio-labs/openapi-code-generator/commit/b251aeee8eae1051317344cebaa43512ae3af5f8))

## [1.6.0](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.5.0...v1.6.0) (2026-09-03)


### Added

* add browser playground app to the docs site ([#180](https://github.com/Nikcio-labs/openapi-code-generator/issues/180)) ([f022f6b](https://github.com/Nikcio-labs/openapi-code-generator/commit/f022f6b156160a201418da80da61f75c7eac5901))
* enable Native AOT compatibility ([#179](https://github.com/Nikcio-labs/openapi-code-generator/issues/179)) ([6fa7e8a](https://github.com/Nikcio-labs/openapi-code-generator/commit/6fa7e8aa99366741d4281249985ded76839df207))


### Fixed

* guard null discriminator mapping references ([#173](https://github.com/Nikcio-labs/openapi-code-generator/issues/173)) ([3716994](https://github.com/Nikcio-labs/openapi-code-generator/commit/3716994639d43d2c4be74cac0188f11f53b837fb))
* handle missing values for CLI options ([#170](https://github.com/Nikcio-labs/openapi-code-generator/issues/170)) ([34b81fc](https://github.com/Nikcio-labs/openapi-code-generator/commit/34b81fca5a82e97d2a6591f994a1bbca70f663d7))
* throw InvalidOperationException when OpenAPI document fails to parse ([#169](https://github.com/Nikcio-labs/openapi-code-generator/issues/169)) ([360967d](https://github.com/Nikcio-labs/openapi-code-generator/commit/360967dfbc0b9fd91f3c769bcce39948b2a2a292))


### Changed

* remove dead branch in ResolveAllOf ([#175](https://github.com/Nikcio-labs/openapi-code-generator/issues/175)) ([210dc37](https://github.com/Nikcio-labs/openapi-code-generator/commit/210dc3754922de053266b7f80553474a4629db63))
* reuse ExtractEnumValues in EmitEnum ([#174](https://github.com/Nikcio-labs/openapi-code-generator/issues/174)) ([bf8f36b](https://github.com/Nikcio-labs/openapi-code-generator/commit/bf8f36b60282088473c8458124961b3f41352468))

## [1.5.0](https://github.com/Nikcio-labs/openapi-code-generator/compare/v1.4.0...v1.5.0) (2026-08-26)


### Added

* Emit [Obsolete] attribute on deprecated schemas and properties ([#144](https://github.com/Nikcio-labs/openapi-code-generator/issues/144)) ([1e25d83](https://github.com/Nikcio-labs/openapi-code-generator/commit/1e25d832855714196fa04ffc6fb65616ed8e067d))
* Emit validation attributes from OpenAPI constraints ([#145](https://github.com/Nikcio-labs/openapi-code-generator/issues/145)) ([cf0082d](https://github.com/Nikcio-labs/openapi-code-generator/commit/cf0082dcb3c829274ed6abd8a9de30ce5b86c823))

## [1.4.0] (2026-08-26)

### Added

- Hoist inline object schemas into named C# records (nested objects, `allOf` compositions, and `oneOf`/`anyOf` unions of `$ref`s)
- Empty `type: object` schemas now resolve to `IReadOnlyDictionary<string, object?>` instead of `object` (per OpenAPI 3.0 where `additionalProperties` defaults to `true`)

## [1.3.0] (2026-08-23)

### Added

- Emit records and aliases as `partial` to support extending generated types

### Changed

- Use `JsonStringEnumConverter<>` instead of `JsonStringEnumConverter` in generated code
- Bumps Microsoft.OpenApi from 3.5.2 to 3.10.2
- Bumps Microsoft.OpenApi.YamlReader from 3.5.2 to 3.10.2
- Migrate test projects to Microsoft Testing Platform (MTP) mode
- Bumps xunit.v3 from 3.2.2 to 4.0.0

### Fixed

- Filter `JsonNullSentinel` values from nullable enum emission (introduced by Microsoft.OpenApi 3.8.0)

## [1.2.0] (2026-04-20)

### Added

- Support `--include-schema` and `GeneratorOptions.IncludeSchemas` to generate only selected component schemas and their referenced dependencies
- Support `--omit-json-attributes` and `GeneratorOptions.OmitJsonPropertyNameAttributes` to omit generated `[JsonPropertyName]` attributes when serializer naming policies are preferred
- Support `string`/`binary` schema properties as `Stream`, including generated JSON converters for direct property serialization

### Changed

- Bumps Microsoft.OpenApi from 3.5.1 to 3.5.2
- Bumps Microsoft.OpenApi.YamlReader from 3.5.1 to 3.5.2

## [1.1.0] (2026-04-02)

### Added

- Support `--model-prefix` and `GeneratorOptions.ModelPrefix` to prefix every generated model type name
- Support generator option validation for invalid namespaces and model prefixes before generation starts
- Support `--inline-type-aliases` and `GeneratorOptions.InlinePrimitiveTypeAliases` to inline primitive aliases at usage sites
- Support `string`/`binary` component aliases as `Stream`, including generated JSON converters for wrapper aliases

### Changed

- Bumps Microsoft.OpenApi from 3.4.0 to 3.5.1
- Bumps Microsoft.OpenApi.YamlReader from 3.4.0 to 3.5.1

### Fixed

- Fixes default value handling for date-based properties
- Fixes stream alias detection during code generation

## [1.0.1] (2026-03-14)

### Changes

- Bumps Microsoft.OpenApi from 3.3.1 to 3.4.0
- Bumps Microsoft.OpenApi.YamlReader from 3.3.1 to 3.4.0

## [1.0.0] (2026-02-21)

### Added

- Initial release of OpenAPI Code Generator
- C# code generation from OpenAPI 3.x specifications (JSON and YAML)
- `record` type generation with init-only properties
- Enum generation with string-backed `[JsonStringEnumConverter]` support
- Type alias generation for simple schemas
- `allOf`, `oneOf`, and `anyOf` composition support
- Nullable reference type support with `#nullable enable`
- `System.Text.Json` serialization attributes (`[JsonPropertyName]`, `[JsonConverter]`)
- Immutable collection types (`IReadOnlyList<T>`, `IReadOnlyDictionary<string, T>`)
- XML documentation comment generation from OpenAPI descriptions
- Auto-generated file header
- CLI tool (`openapi-codegen`) installable via `dotnet tool install`
- URL input support for remote OpenAPI specifications
- Configurable generation options (namespace, enums, nullable, collections, etc.)

[1.4.0]: https://github.com/Nikcio-labs/openapi-code-generator/releases/tag/v1.4.0
[1.3.0]: https://github.com/Nikcio-labs/openapi-code-generator/releases/tag/v1.3.0
[1.2.0]: https://github.com/Nikcio-labs/openapi-code-generator/releases/tag/v1.2.0
[1.1.0]: https://github.com/Nikcio-labs/openapi-code-generator/releases/tag/v1.1.0
[1.0.1]: https://github.com/Nikcio-labs/openapi-code-generator/releases/tag/v1.0.1
[1.0.0]: https://github.com/Nikcio-labs/openapi-code-generator/releases/tag/v1.0.0
