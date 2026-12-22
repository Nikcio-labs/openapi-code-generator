using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits C# record declarations and their properties.
/// </summary>
internal sealed class RecordEmitter
{
    private readonly GeneratorOptions _options;
    private readonly CodeWriter _writer;
    private readonly TypeResolver _typeResolver;
    private readonly IReadOnlyDictionary<string, IOpenApiSchema> _allSchemas;
    private readonly IReadOnlySet<IOpenApiSchema> _knownSchemas;
    private readonly IReadOnlyDictionary<(string SchemaName, string PropertyName), string> _inlineEnumMap;
    private readonly DocCommentEmitter _docComments;
    private readonly ValidationAttributeEmitter _validationAttributes;
    private readonly DefaultValueFormatter _defaultValues;

    public RecordEmitter(
        GeneratorOptions options,
        CodeWriter writer,
        TypeResolver typeResolver,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        IReadOnlySet<IOpenApiSchema> knownSchemas,
        IReadOnlyDictionary<(string SchemaName, string PropertyName), string> inlineEnumMap,
        DocCommentEmitter docComments,
        ValidationAttributeEmitter validationAttributes,
        DefaultValueFormatter defaultValues)
    {
        _options = options;
        _writer = writer;
        _typeResolver = typeResolver;
        _allSchemas = allSchemas;
        _knownSchemas = knownSchemas;
        _inlineEnumMap = inlineEnumMap;
        _docComments = docComments;
        _validationAttributes = validationAttributes;
        _defaultValues = defaultValues;
    }

    public void Emit(string schemaName, IOpenApiSchema schema, string typeName)
    {
        Dictionary<string, IOpenApiSchema> properties = SchemaInspector.CollectProperties(schema);
        HashSet<string> requiredProperties = SchemaInspector.CollectRequired(schema);
        string? baseType = null;
        HashSet<string>? basePropertyNames = null;

        if (schema.AllOf is { Count: > 0 })
        {
            OpenApiSchemaReference? refSchema = schema.AllOf.OfType<OpenApiSchemaReference>().FirstOrDefault();
            if (refSchema?.Reference?.Id != null)
            {
                baseType = NameHelper.ToTypeName(refSchema.Reference.Id, _options.ModelPrefix);
                basePropertyNames = SchemaInspector.CollectBasePropertyNames(refSchema, _allSchemas);
            }
        }

        _docComments.Emit(schema.Description);
        _docComments.EmitObsolete(schema);

        string declaration = baseType != null
            ? $"public partial record {typeName} : {baseType}"
            : $"public partial record {typeName}";

        _writer.AppendBlock(declaration, () =>
        {
            List<KeyValuePair<string, IOpenApiSchema>> filteredProperties = [.. properties.Where(property => basePropertyNames == null || !basePropertyNames.Contains(property.Key))];
            Dictionary<string, string> propertyNameMap = NameCollisionResolver.ResolvePropertyNames(
                filteredProperties.Select(property => property.Key),
                typeName);

            foreach ((string propertyName, IOpenApiSchema propertySchema) in filteredProperties)
            {
                EmitProperty(
                    propertyName,
                    propertySchema,
                    requiredProperties.Contains(propertyName),
                    schemaName,
                    propertyNameMap[propertyName]);
            }

            if (SchemaInspector.ResolveAdditionalProperties(schema) is { } additionalProperties &&
                (properties.Count > 0 || baseType != null))
            {
                string valueType = _typeResolver.Resolve(additionalProperties);
                string dictionaryType = _options.UseImmutableDictionaries ? "IReadOnlyDictionary" : "Dictionary";
                _writer.AppendLine();
                _writer.AppendLine("[JsonExtensionData]");
                _writer.AppendLine($"public {dictionaryType}<string, {valueType}>? AdditionalProperties {{ get; init; }}");
            }
        });
        _writer.AppendLine();
    }

    private void EmitProperty(
        string propertyName,
        IOpenApiSchema propertySchema,
        bool isRequired,
        string schemaName,
        string csharpPropertyName)
    {
        _docComments.Emit(propertySchema.Description);
        _docComments.EmitObsolete(propertySchema);

        string? jsonName = NameHelper.GetJsonPropertyName(propertyName, csharpPropertyName);

        string typeName;
        if (SchemaClassifier.IsInlineEnum(propertySchema, _knownSchemas))
        {
            string enumTypeName = csharpPropertyName;
            if (_inlineEnumMap.TryGetValue((schemaName, propertyName), out string? resolved))
            {
                enumTypeName = resolved;
            }

            typeName = isRequired ? enumTypeName : enumTypeName + "?";
        }
        else
        {
            typeName = _typeResolver.ResolveWithNullability(propertySchema, isRequired);
        }

        _validationAttributes.Emit(propertySchema, typeName);

        if (!_options.OmitJsonPropertyNameAttributes && jsonName != null)
        {
            _writer.AppendLine($"[JsonPropertyName(\"{CSharpEscaping.EscapeStringLiteral(jsonName)}\")]");
        }

        if (_typeResolver.IsBinaryStreamPropertyType(propertySchema))
        {
            _writer.AppendLine($"[JsonConverter(typeof({GeneratedIdentifiers.BinaryStreamJsonConverter}))]");
        }
        else if (_typeResolver.IsDurationPropertyType(propertySchema))
        {
            _writer.AppendLine($"[JsonConverter(typeof({GeneratedIdentifiers.DurationJsonConverter}))]");
        }

        string? defaultLiteral = _defaultValues.Format(propertySchema, typeName);
        string defaultSuffix = defaultLiteral != null ? $" = {defaultLiteral};" : "";

        if (isRequired)
        {
            _writer.AppendLine($"public required {typeName} {csharpPropertyName} {{ get; init; }}{defaultSuffix}");
        }
        else
        {
            _writer.AppendLine($"public {typeName} {csharpPropertyName} {{ get; init; }}{defaultSuffix}");
        }

        _writer.AppendLine();
    }
}
