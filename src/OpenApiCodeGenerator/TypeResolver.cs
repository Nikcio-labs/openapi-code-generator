using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Resolves OpenAPI schema types to C# type names.
/// </summary>
internal class TypeResolver
{
    private readonly GeneratorOptions _options;
    private readonly IReadOnlyDictionary<string, IOpenApiSchema> _allSchemas;
    private readonly IReadOnlyDictionary<IOpenApiSchema, string> _inlineObjectTypes;
    private readonly IReadOnlyDictionary<string, string> _typeNames;

    public TypeResolver(GeneratorOptions options, IReadOnlyDictionary<string, IOpenApiSchema> allSchemas)
        : this(options, allSchemas, null, null)
    {
    }

    public TypeResolver(
        GeneratorOptions options,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        IReadOnlyDictionary<IOpenApiSchema, string>? inlineObjectTypes)
        : this(options, allSchemas, inlineObjectTypes, null)
    {
    }

    public TypeResolver(
        GeneratorOptions options,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        IReadOnlyDictionary<IOpenApiSchema, string>? inlineObjectTypes,
        IReadOnlyDictionary<string, string>? typeNames)
    {
        _options = options;
        _allSchemas = allSchemas;
        _inlineObjectTypes = inlineObjectTypes
            ?? new Dictionary<IOpenApiSchema, string>(ReferenceEqualityComparer.Instance);
        _typeNames = typeNames ?? new Dictionary<string, string>(StringComparer.Ordinal);
    }

    public string Resolve(IOpenApiSchema schema)
    {
        return ResolveCore(schema, nullable: false);
    }

    public string ResolveUnderlyingType(IOpenApiSchema schema)
    {
        return ResolveCore(schema, nullable: false);
    }

    public string ResolveWithNullability(IOpenApiSchema schema, bool isRequired)
    {
        string baseType = ResolveCore(schema, nullable: false);
        bool hasNonNullDefault = _options.DefaultNonNullable && schema.Default is not null;
        bool isNullable = SchemaClassifier.IsNullableType(schema) || (!isRequired && !hasNonNullDefault);

        if (isNullable && !baseType.EndsWith('?'))
        {
            return baseType + "?";
        }

        return baseType;
    }

    public bool UsesGenericTypeAliasJsonConverter(IOpenApiSchema schema)
    {
        return SchemaClassifier.IsTypeAlias(schema, _allSchemas) && !IsBinaryStreamPropertyType(schema);
    }

    public bool IsBinaryStreamPropertyType(IOpenApiSchema schema)
    {
        string underlyingType = ResolveUnderlyingType(schema).TrimEnd('?');
        return string.Equals(underlyingType, FrameworkTypeNames.Stream, StringComparison.Ordinal);
    }

    public bool RequiresBinaryStreamCollectionConverter(IOpenApiSchema schema)
    {
        string underlyingType = ResolveUnderlyingType(schema).TrimEnd('?');
        if (string.Equals(underlyingType, FrameworkTypeNames.Stream, StringComparison.Ordinal))
        {
            return false;
        }

        return ContainsStreamTypeToken(underlyingType);
    }

    public bool ContainsBinaryStream(IOpenApiSchema schema)
    {
        var visitedSchemas = new HashSet<IOpenApiSchema>(ReferenceEqualityComparer.Instance);
        var visitedReferences = new HashSet<string>(StringComparer.Ordinal);
        return ContainsBinaryStreamCore(schema, visitedSchemas, visitedReferences);
    }

    private bool ContainsBinaryStreamCore(
        IOpenApiSchema schema,
        HashSet<IOpenApiSchema> visitedSchemas,
        HashSet<string> visitedReferences)
    {
        if (schema is OpenApiSchemaReference schemaRef)
        {
            string? referenceId = schemaRef.Reference?.Id;
            if (string.IsNullOrEmpty(referenceId) || !visitedReferences.Add(referenceId))
            {
                return false;
            }

            return _allSchemas.TryGetValue(referenceId, out IOpenApiSchema? referencedSchema)
                && ContainsBinaryStreamCore(referencedSchema, visitedSchemas, visitedReferences);
        }

        if (!visitedSchemas.Add(schema))
        {
            return false;
        }

        if (SchemaClassifier.GetBaseType(schema) is JsonSchemaType.String &&
            string.Equals(schema.Format, "binary", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (schema.AllOf is { Count: > 0 } &&
            schema.AllOf.Any(child => ContainsBinaryStreamCore(child, visitedSchemas, visitedReferences)))
        {
            return true;
        }

        if (schema.OneOf is { Count: > 0 } &&
            schema.OneOf.Any(child => ContainsBinaryStreamCore(child, visitedSchemas, visitedReferences)))
        {
            return true;
        }

        if (schema.AnyOf is { Count: > 0 } &&
            schema.AnyOf.Any(child => ContainsBinaryStreamCore(child, visitedSchemas, visitedReferences)))
        {
            return true;
        }

        if (schema.Items is { } items && ContainsBinaryStreamCore(items, visitedSchemas, visitedReferences))
        {
            return true;
        }

        if (schema.AdditionalProperties is { } additionalProperties &&
            ContainsBinaryStreamCore(additionalProperties, visitedSchemas, visitedReferences))
        {
            return true;
        }

        if (schema.Properties is { Count: > 0 })
        {
            foreach (IOpenApiSchema propertySchema in schema.Properties.Values)
            {
                if (ContainsBinaryStreamCore(propertySchema, visitedSchemas, visitedReferences))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool ContainsStreamTypeToken(string typeName)
    {
        if (!typeName.Contains('<', StringComparison.Ordinal))
        {
            return false;
        }

        const string token = "Stream";
        int index = 0;
        while ((index = typeName.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            bool startBoundary = index == 0 || !IsIdentifierCharacter(typeName[index - 1]);
            int end = index + token.Length;
            bool endBoundary = end == typeName.Length || !IsIdentifierCharacter(typeName[end]);
            if (startBoundary && endBoundary)
            {
                return true;
            }

            index = end;
        }

        return false;
    }

    private static bool IsIdentifierCharacter(char value)
    {
        return char.IsLetterOrDigit(value) || value == '_';
    }

    private string ResolveCore(IOpenApiSchema schema, bool nullable)
    {
        if (schema is OpenApiSchemaReference schemaRef)
        {
            return ResolveReferenceType(schemaRef.Reference.Id, nullable);
        }

        if (schema.AllOf is { Count: > 0 })
        {
            return ResolveAllOf(schema, nullable);
        }

        if (schema.OneOf is { Count: > 0 })
        {
            return ResolveOneOf(schema, nullable);
        }

        if (schema.AnyOf is { Count: > 0 })
        {
            return ResolveAnyOf(schema, nullable);
        }

        if (schema.Enum is { Count: > 0 } && SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.String))
        {
            return "string";
        }

        JsonSchemaType? baseType = SchemaClassifier.GetBaseType(schema);

        if (baseType is null && schema.Properties is { Count: > 0 })
        {
            baseType = JsonSchemaType.Object;
        }

        string type = baseType switch
        {
            JsonSchemaType.String => ResolveStringType(schema),
            JsonSchemaType.Integer => ResolveIntegerType(schema),
            JsonSchemaType.Number => ResolveNumberType(schema),
            JsonSchemaType.Boolean => "bool",
            JsonSchemaType.Array => ResolveArrayType(schema),
            JsonSchemaType.Object => ResolveObjectType(schema),
            _ => "object"
        };

        if ((nullable || SchemaClassifier.IsNullableType(schema)) && !type.EndsWith('?'))
        {
            type += "?";
        }

        return type;
    }

    private static string ResolveStringType(IOpenApiSchema schema)
    {
        string? format = schema.Format;
        if (string.Equals(format, "date-time", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.DateTimeOffset;
        }

        if (string.Equals(format, "date", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.DateOnly;
        }

        if (string.Equals(format, "time", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.TimeOnly;
        }

        if (string.Equals(format, "duration", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.TimeSpan;
        }

        if (string.Equals(format, "uuid", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.Guid;
        }

        if (string.Equals(format, "uri", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.Uri;
        }

        if (string.Equals(format, "byte", StringComparison.OrdinalIgnoreCase))
        {
            return "byte[]";
        }

        if (string.Equals(format, "binary", StringComparison.OrdinalIgnoreCase))
        {
            return FrameworkTypeNames.Stream;
        }

        return "string";
    }

    private static string ResolveIntegerType(IOpenApiSchema schema)
    {
        string? format = schema.Format;
        if (string.Equals(format, "int64", StringComparison.OrdinalIgnoreCase))
        {
            return "long";
        }

        return "int";
    }

    private static string ResolveNumberType(IOpenApiSchema schema)
    {
        string? format = schema.Format;
        if (string.Equals(format, "float", StringComparison.OrdinalIgnoreCase))
        {
            return "float";
        }

        if (string.Equals(format, "decimal", StringComparison.OrdinalIgnoreCase))
        {
            return "decimal";
        }

        return "double";
    }

    private string ResolveArrayType(IOpenApiSchema schema)
    {
        string itemType = schema.Items != null ? ResolveCore(schema.Items, nullable: false) : "object";
        string collectionType = _options.UseImmutableArrays ? FrameworkTypeNames.IReadOnlyList : FrameworkTypeNames.List;
        return $"{collectionType}<{itemType}>";
    }

    private string ResolveObjectType(IOpenApiSchema schema)
    {
        if (schema.AdditionalProperties != null && (schema.Properties == null || schema.Properties.Count == 0))
        {
            string valueType = ResolveCore(schema.AdditionalProperties, nullable: false);
            string dictType = _options.UseImmutableDictionaries ? FrameworkTypeNames.IReadOnlyDictionary : FrameworkTypeNames.Dictionary;
            return $"{dictType}<string, {valueType}>";
        }

        if (schema.Properties is { Count: > 0 })
        {
            if (_inlineObjectTypes.TryGetValue(schema, out string? inlineTypeName))
            {
                return inlineTypeName;
            }

            return "object";
        }

        string emptyDictType = _options.UseImmutableDictionaries ? FrameworkTypeNames.IReadOnlyDictionary : FrameworkTypeNames.Dictionary;
        return $"{emptyDictType}<string, object?>";
    }

    private string ResolveAllOf(IOpenApiSchema schema, bool nullable)
    {
        if (_inlineObjectTypes.TryGetValue(schema, out string? inlineTypeName))
        {
            return nullable ? inlineTypeName + "?" : inlineTypeName;
        }

        OpenApiSchemaReference? refSchema = schema.AllOf!.OfType<OpenApiSchemaReference>().FirstOrDefault();
        if (refSchema is null)
        {
            return "object";
        }

        if (refSchema.Reference?.Id is { } referenceId &&
            _allSchemas.TryGetValue(referenceId, out IOpenApiSchema? referencedSchema) &&
            SchemaClassifier.IsTypeAlias(referencedSchema, _allSchemas))
        {
            string underlyingType = ResolveUnderlyingType(referencedSchema);
            if (nullable && !underlyingType.EndsWith('?'))
            {
                underlyingType += "?";
            }

            return underlyingType;
        }

        return ResolveReferenceType(refSchema.Reference?.Id, nullable);
    }

    private string ResolveReferenceType(string? referenceId, bool nullable)
    {
        if (string.IsNullOrEmpty(referenceId))
        {
            string typeName = NameHelper.ToTypeName(referenceId, _options.ModelPrefix);
            return nullable ? typeName + "?" : typeName;
        }

        if (_options.InlinePrimitiveTypeAliases &&
            _allSchemas.TryGetValue(referenceId, out IOpenApiSchema? referencedSchema) &&
            SchemaClassifier.IsTypeAlias(referencedSchema, _allSchemas))
        {
            string inlineType = ResolveUnderlyingType(referencedSchema);
            if (nullable && !inlineType.EndsWith('?'))
            {
                inlineType += "?";
            }

            return inlineType;
        }

        string refTypeName = _typeNames.TryGetValue(referenceId, out string? resolvedTypeName)
            ? resolvedTypeName
            : NameHelper.ToTypeName(referenceId, _options.ModelPrefix);
        return nullable ? refTypeName + "?" : refTypeName;
    }

    private string ResolveOneOf(IOpenApiSchema schema, bool nullable)
    {
        if (_inlineObjectTypes.TryGetValue(schema, out string? inlineTypeName))
        {
            return nullable ? inlineTypeName + "?" : inlineTypeName;
        }

        if (schema.OneOf!.Count == 1)
        {
            return ResolveCore(schema.OneOf[0], nullable);
        }

        if (GetSingleNonNullVariant(schema.OneOf) is { } nonNull)
        {
            return ResolveCore(nonNull, nullable: true);
        }

        return "object";
    }

    private string ResolveAnyOf(IOpenApiSchema schema, bool nullable)
    {
        if (_inlineObjectTypes.TryGetValue(schema, out string? inlineTypeName))
        {
            return nullable ? inlineTypeName + "?" : inlineTypeName;
        }

        if (schema.AnyOf!.Count == 1)
        {
            return ResolveCore(schema.AnyOf[0], nullable);
        }

        if (GetSingleNonNullVariant(schema.AnyOf) is { } nonNull)
        {
            return ResolveCore(nonNull, nullable: true);
        }

        return "object";
    }

    private static IOpenApiSchema? GetSingleNonNullVariant(IList<IOpenApiSchema> variants)
    {
        List<IOpenApiSchema> nonNull = [.. variants.Where(schema => !SchemaClassifier.IsNullSchema(schema))];
        return nonNull.Count == 1 ? nonNull[0] : null;
    }
}
