namespace OpenApiCodeGenerator;

/// <summary>
/// Fixed identifiers emitted into generated source that must not collide with user types.
/// </summary>
internal static class GeneratedIdentifiers
{
    public const string TypeAliasInterface = "IOpenApiGeneratedTypeAlias";
    public const string BinaryStreamJsonConverter = "OpenApiGeneratedBinaryStreamJsonConverter";
    public const string BinaryStreamCollectionJsonConverterFactory = "OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory";
    public const string BinaryStreamListJsonConverter = "OpenApiGeneratedBinaryStreamListJsonConverter";
    public const string BinaryStreamDictionaryJsonConverter = "OpenApiGeneratedBinaryStreamDictionaryJsonConverter";
    public const string TypeAliasJsonConverter = "OpenApiGeneratedTypeAliasJsonConverter";
    public const string BinaryStreamTypeAliasJsonConverter = "OpenApiGeneratedBinaryStreamTypeAliasJsonConverter";

    public static IReadOnlySet<string> ReservedTypeNames { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        TypeAliasInterface,
        BinaryStreamJsonConverter,
        BinaryStreamCollectionJsonConverterFactory,
        BinaryStreamListJsonConverter,
        BinaryStreamDictionaryJsonConverter,
        TypeAliasJsonConverter,
        BinaryStreamTypeAliasJsonConverter,
    };
}
