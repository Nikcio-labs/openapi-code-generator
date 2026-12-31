namespace OpenApiCodeGenerator;

/// <summary>
/// Fixed identifiers emitted into generated source that must not collide with user types.
/// </summary>
internal static class GeneratedIdentifiers
{
    public const string TypeAliasInterface = "IOpenApiGeneratedTypeAlias";
    public const string BinaryStreamJsonConverter = "OpenApiGeneratedBinaryStreamJsonConverter";
    public const string TypeAliasJsonConverter = "OpenApiGeneratedTypeAliasJsonConverter";
    public const string BinaryStreamTypeAliasJsonConverter = "OpenApiGeneratedBinaryStreamTypeAliasJsonConverter";
    public const string DurationJsonConverter = "OpenApiGeneratedDurationJsonConverter";
    public const string DurationTypeAliasJsonConverter = "OpenApiGeneratedDurationTypeAliasJsonConverter";

    public static IReadOnlySet<string> ReservedTypeNames { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        TypeAliasInterface,
        BinaryStreamJsonConverter,
        TypeAliasJsonConverter,
        BinaryStreamTypeAliasJsonConverter,
        DurationJsonConverter,
        DurationTypeAliasJsonConverter,
    };
}
