using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits wrapper record structs for OpenAPI primitive type aliases.
/// </summary>
internal sealed class TypeAliasEmitter
{
    private static readonly HashSet<string> _reservedTypeNames =
    [
        "Create",
        "Equals",
        "GetHashCode",
        "PrintMembers",
        "ToString",
        "Value"
    ];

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
                : $"{GeneratedIdentifiers.TypeAliasJsonConverter}<{typeName}, {resolvedType}>";

            _writer.AppendLine($"[{FrameworkTypeNames.JsonConverter}(typeof({converterType}))]");
        }

        if (_reservedTypeNames.Contains(typeName))
        {
            EmitSafeStruct(typeName, resolvedType);
            _writer.AppendLine();
            return;
        }

        _writer.AppendBlock(
            $"public readonly partial record struct {typeName}({resolvedType} Value) : {GeneratedIdentifiers.TypeAliasInterface}<{typeName}, {resolvedType}>",
            () => _writer.AppendLine($"public static {typeName} Create({resolvedType} value) => new(value);"));
        _writer.AppendLine();
    }

    private void EmitSafeStruct(string typeName, string resolvedType)
    {
        string interfaceName = $"{GeneratedIdentifiers.TypeAliasInterface}<{typeName}, {resolvedType}>";
        _writer.AppendLine("[global::System.Diagnostics.CodeAnalysis.SuppressMessage(\"Performance\", \"CA1815:Override equals and operator equals on value types\", Justification = \"Reserved member names conflict with generated equality members.\")]");
        _writer.AppendBlock(
            $"public readonly partial struct {typeName} : {interfaceName}",
            () =>
            {
                if (typeName == "Value")
                {
                    _writer.AppendLine($"private readonly {resolvedType} _value;");
                    _writer.AppendLine();
                    _writer.AppendBlock(
                        $"public {typeName}({resolvedType} value)",
                        () => _writer.AppendLine($"_value = value;"));
                    _writer.AppendLine();
                    _writer.AppendLine($"{resolvedType} {interfaceName}.Value => _value;");
                }
                else
                {
                    _writer.AppendBlock(
                        $"public {typeName}({resolvedType} value)",
                        () => _writer.AppendLine($"Value = value;"));
                    _writer.AppendLine();
                    _writer.AppendLine($"public {resolvedType} Value {{ get; }}");
                }

                _writer.AppendLine();

                string createMethod = $"Create({resolvedType} value) => new(value);";
                if (typeName == "Create")
                {
                    _writer.AppendLine($"static {typeName} {interfaceName}.{createMethod}");
                }
                else
                {
                    _writer.AppendLine($"public static {typeName} {createMethod}");
                }
            });
    }
}
