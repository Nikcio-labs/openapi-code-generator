using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits wrapper record structs for OpenAPI primitive type aliases.
/// </summary>
internal sealed class TypeAliasEmitter
{
    private readonly GeneratorOptions _options;
    private readonly CodeWriter _writer;
    private readonly TypeResolver _typeResolver;
    private readonly DocCommentEmitter _docComments;

    public TypeAliasEmitter(
        GeneratorOptions options,
        CodeWriter writer,
        TypeResolver typeResolver,
        DocCommentEmitter docComments)
    {
        _options = options;
        _writer = writer;
        _typeResolver = typeResolver;
        _docComments = docComments;
    }

    public void Emit(IOpenApiSchema schema, string typeName)
    {
        string resolvedType = _typeResolver.ResolveUnderlyingType(schema);

        _docComments.Emit(schema.Description);
        _writer.AppendLine("/// <summary>");
        _writer.AppendLine($"/// Type alias for {resolvedType}.");
        _writer.AppendLine("/// </summary>");
        _docComments.EmitObsolete(schema);

        if (!_options.InlinePrimitiveTypeAliases)
        {
            string converterType = _typeResolver.IsBinaryStreamPropertyType(schema)
                ? $"{GeneratedIdentifiers.BinaryStreamTypeAliasJsonConverter}<{typeName}, {resolvedType}>"
                : _typeResolver.IsDurationPropertyType(schema)
                    ? $"{GeneratedIdentifiers.DurationTypeAliasJsonConverter}<{typeName}, {resolvedType}>"
                    : $"{GeneratedIdentifiers.TypeAliasJsonConverter}<{typeName}, {resolvedType}>";

            _writer.AppendLine($"[{FrameworkTypeNames.JsonConverter}(typeof({converterType}))]");
        }

        _writer.AppendBlock(
            $"public readonly partial record struct {typeName}({resolvedType} Value) : {GeneratedIdentifiers.TypeAliasInterface}<{typeName}, {resolvedType}>",
            () => _writer.AppendLine($"public static {typeName} Create({resolvedType} value) => new(value);"));
        _writer.AppendLine();
    }
}
