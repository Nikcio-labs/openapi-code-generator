using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Immutable description of the types and infrastructure that should be emitted.
/// </summary>
internal sealed class GenerationPlan
{
    public required GeneratorOptions Options { get; init; }

    public required IReadOnlyDictionary<string, IOpenApiSchema> Schemas { get; init; }

    public required IReadOnlyDictionary<string, string> TypeNames { get; init; }

    public required IReadOnlySet<IOpenApiSchema> KnownSchemas { get; init; }

    public required IReadOnlySet<string> EnumTypeNames { get; init; }

    public required InlineEnumPlan InlineEnums { get; init; }

    public required UnionInheritancePlan UnionInheritance { get; init; }

    public required TypeResolver TypeResolver { get; init; }

    public required bool EmitGenericTypeAliasConverters { get; init; }

    public required bool EmitBinaryStreamTypeAliasConverters { get; init; }

    public required bool EmitBinaryStreamJsonConverter { get; init; }

    public required bool EmitBinaryStreamCollectionJsonConverter { get; init; }

    public required bool EmitValidationAttributes { get; init; }
}
