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
    private readonly IReadOnlyDictionary<string, string> _typeNames;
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
        IReadOnlyDictionary<string, string> typeNames,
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
        _typeNames = typeNames;
        _knownSchemas = knownSchemas;
        _inlineEnumMap = inlineEnumMap;
        _docComments = docComments;
        _validationAttributes = validationAttributes;
        _defaultValues = defaultValues;
    }

    public void Emit(
        string schemaName,
        IOpenApiSchema schema,
        string typeName,
        string? unionBaseType,
        string? discriminatorProperty)
    {
        Dictionary<string, IOpenApiSchema> properties = SchemaInspector.CollectProperties(schema);
        HashSet<string> requiredProperties = SchemaInspector.CollectRequired(schema);
        string? baseType = null;
        string? baseSchemaName = null;
        Dictionary<string, IOpenApiSchema>? baseProperties = null;
        HashSet<string>? baseRequiredProperties = null;

        if (schema.AllOf is { Count: > 0 })
        {
            OpenApiSchemaReference? refSchema = schema.AllOf
                .OfType<OpenApiSchemaReference>()
                .FirstOrDefault(candidate => SchemaClassifier.CanInheritFrom(candidate, _allSchemas));
            if (refSchema?.Reference?.Id != null)
            {
                baseSchemaName = refSchema.Reference.Id;
                baseType = ResolveTypeName(baseSchemaName);
                baseProperties = SchemaInspector.CollectBaseProperties(refSchema, _allSchemas);
                baseRequiredProperties = SchemaInspector.CollectBaseRequired(refSchema, _allSchemas);
            }
        }

        baseType ??= unionBaseType;

        _docComments.Emit(schema.Description);
        _docComments.EmitObsolete(schema);

        string declaration = baseType != null
            ? $"public partial record {typeName} : {baseType}"
            : $"public partial record {typeName}";

        _writer.AppendBlock(declaration, () =>
        {
            if (discriminatorProperty != null)
            {
                properties.Remove(discriminatorProperty);
                requiredProperties.Remove(discriminatorProperty);
            }

            HashSet<string> basePropertyNames = baseProperties != null
                ? [.. baseProperties.Keys]
                : [];
            List<(string PropertyName, IOpenApiSchema PropertySchema, bool IsRequired, bool IsNew, string EnumSchemaName)> propertyEntries = [];

            foreach ((string propertyName, IOpenApiSchema propertySchema) in properties)
            {
                if (baseProperties != null && basePropertyNames.Contains(propertyName))
                {
                    if (baseRequiredProperties!.Contains(propertyName))
                    {
                        continue;
                    }

                    bool isRequired = requiredProperties.Contains(propertyName);
                    if (!isRequired
                        && baseProperties.TryGetValue(propertyName, out IOpenApiSchema? basePropertySchema)
                        && string.Equals(
                            _typeResolver.ResolveWithNullability(propertySchema, isRequired: false),
                            _typeResolver.ResolveWithNullability(basePropertySchema, isRequired: false),
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    propertyEntries.Add((propertyName, propertySchema, isRequired, true, schemaName));
                    continue;
                }

                propertyEntries.Add((propertyName, propertySchema, requiredProperties.Contains(propertyName), false, schemaName));
            }

            if (baseProperties != null && baseRequiredProperties != null)
            {
                foreach ((string propertyName, IOpenApiSchema basePropertySchema) in baseProperties)
                {
                    if (properties.ContainsKey(propertyName)
                        || baseRequiredProperties.Contains(propertyName)
                        || !requiredProperties.Contains(propertyName))
                    {
                        continue;
                    }

                    propertyEntries.Add((propertyName, basePropertySchema, true, true, baseSchemaName ?? schemaName));
                }
            }

            Dictionary<string, string> propertyNameMap = NameCollisionResolver.ResolvePropertyNames(
                propertyEntries
                    .Where(entry => !basePropertyNames.Contains(entry.PropertyName))
                    .Select(entry => entry.PropertyName),
                typeName);
            Dictionary<string, string> basePropertyNameMap = baseProperties != null && baseType != null
                ? NameCollisionResolver.ResolvePropertyNames(baseProperties.Keys, baseType)
                : [];

            foreach ((string propertyName, IOpenApiSchema propertySchema, bool isRequired, bool isNew, string enumSchemaName) in propertyEntries)
            {
                string csharpPropertyName = isNew
                    ? basePropertyNameMap[propertyName]
                    : propertyNameMap[propertyName];
                EmitProperty(
                    propertyName,
                    propertySchema,
                    isRequired,
                    isNew,
                    enumSchemaName,
                    csharpPropertyName);
            }

            if (SchemaInspector.ResolveAdditionalProperties(schema) is { } additionalProperties &&
                (properties.Count > 0 || baseType != null))
            {
                string valueType = _typeResolver.Resolve(additionalProperties);
                string dictionaryType = _options.UseImmutableDictionaries ? FrameworkTypeNames.IReadOnlyDictionary : FrameworkTypeNames.Dictionary;
                _writer.AppendLine();
                _writer.AppendLine($"[{FrameworkTypeNames.JsonExtensionData}]");
                if (_typeResolver.IsBinaryStreamPropertyType(additionalProperties) ||
                    _typeResolver.RequiresBinaryStreamCollectionConverter(additionalProperties))
                {
                    _writer.AppendLine($"[{FrameworkTypeNames.JsonConverter}(typeof({GeneratedIdentifiers.BinaryStreamCollectionJsonConverterFactory}))]");
                }

                _writer.AppendLine($"public {dictionaryType}<string, {valueType}>? AdditionalProperties {{ get; init; }}");
            }
        });
        _writer.AppendLine();
    }

    private string ResolveTypeName(string? referenceId)
    {
        if (referenceId != null && _typeNames.TryGetValue(referenceId, out string? resolvedTypeName))
        {
            return resolvedTypeName;
        }

        return NameHelper.ToTypeName(referenceId, _options.ModelPrefix);
    }

    private void EmitProperty(
        string propertyName,
        IOpenApiSchema propertySchema,
        bool isRequired,
        bool isNew,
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
            _writer.AppendLine($"[{FrameworkTypeNames.JsonPropertyName}(\"{CSharpEscaping.EscapeStringLiteral(jsonName)}\")]");
        }

        if (_typeResolver.IsBinaryStreamPropertyType(propertySchema))
        {
            _writer.AppendLine($"[{FrameworkTypeNames.JsonConverter}(typeof({GeneratedIdentifiers.BinaryStreamJsonConverter}))]");
        }
        else if (_typeResolver.RequiresBinaryStreamCollectionConverter(propertySchema))
        {
            _writer.AppendLine($"[{FrameworkTypeNames.JsonConverter}(typeof({GeneratedIdentifiers.BinaryStreamCollectionJsonConverterFactory}))]");
        }

        string? defaultLiteral = _defaultValues.Format(propertySchema, typeName);
        string defaultSuffix = defaultLiteral != null ? $" = {defaultLiteral};" : "";

        string newModifier = isNew ? "new " : "";

        if (isRequired)
        {
            _writer.AppendLine($"public {newModifier}required {typeName} {csharpPropertyName} {{ get; init; }}{defaultSuffix}");
        }
        else
        {
            _writer.AppendLine($"public {newModifier}{typeName} {csharpPropertyName} {{ get; init; }}{defaultSuffix}");
        }

        _writer.AppendLine();
    }
}
