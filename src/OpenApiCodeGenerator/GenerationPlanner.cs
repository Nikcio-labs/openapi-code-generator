using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Performs the analysis phase and produces an immutable generation plan.
/// </summary>
internal static class GenerationPlanner
{
    public static GenerationPlan Build(GeneratorOptions options, IDictionary<string, IOpenApiSchema> schemas)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(schemas);

        var initialSchemas = new Dictionary<string, IOpenApiSchema>(schemas, StringComparer.Ordinal);
        Dictionary<string, string> initialTypeNames = NameCollisionResolver.ResolveTypeNames(initialSchemas.Keys, options.ModelPrefix);
        InlineObjectHoistResult hoistResult = InlineObjectHoister.Hoist(initialSchemas, initialTypeNames);
        var typeResolver = new TypeResolver(options, hoistResult.Schemas, hoistResult.InlineObjectTypes, hoistResult.TypeNames);
        var knownSchemas = new HashSet<IOpenApiSchema>(hoistResult.Schemas.Values, ReferenceEqualityComparer.Instance);
        InlineEnumPlan inlineEnums = InlineEnumResolver.Resolve(hoistResult.Schemas, knownSchemas, hoistResult.TypeNames, options);
        UnionInheritancePlan unionInheritance = UnionInheritancePlanner.Build(hoistResult.Schemas, hoistResult.TypeNames);
        HashSet<string> enumTypeNames = CollectEnumTypeNames(hoistResult.Schemas, inlineEnums.Map, hoistResult.TypeNames);
        FeatureFlags flags = DetectFeatures(options, hoistResult.Schemas, typeResolver, knownSchemas, inlineEnums.Map);

        return new GenerationPlan
        {
            Options = options,
            Schemas = hoistResult.Schemas,
            TypeNames = hoistResult.TypeNames,
            KnownSchemas = knownSchemas,
            EnumTypeNames = enumTypeNames,
            InlineEnums = inlineEnums,
            UnionInheritance = unionInheritance,
            TypeResolver = typeResolver,
            EmitGenericTypeAliasConverters = flags.EmitGenericTypeAliasConverters,
            EmitBinaryStreamTypeAliasConverters = flags.EmitBinaryStreamTypeAliasConverters,
            EmitBinaryStreamJsonConverter = flags.EmitBinaryStreamJsonConverter,
            EmitBinaryStreamCollectionJsonConverter = flags.EmitBinaryStreamCollectionJsonConverter,
            EmitValidationAttributes = flags.EmitValidationAttributes,
        };
    }

    private static HashSet<string> CollectEnumTypeNames(
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        IReadOnlyDictionary<(string SchemaName, string PropertyName), string> inlineEnumMap,
        IReadOnlyDictionary<string, string> typeNames)
    {
        var enumTypeNames = new HashSet<string>(StringComparer.Ordinal);

        foreach ((string name, IOpenApiSchema schema) in allSchemas)
        {
            if (SchemaClassifier.IsEnum(schema))
            {
                enumTypeNames.Add(typeNames[name]);
            }
        }

        foreach (string resolvedName in inlineEnumMap.Values)
        {
            enumTypeNames.Add(resolvedName);
        }

        return enumTypeNames;
    }

    private static FeatureFlags DetectFeatures(
        GeneratorOptions options,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        TypeResolver typeResolver,
        IReadOnlySet<IOpenApiSchema> knownSchemas,
        IReadOnlyDictionary<(string SchemaName, string PropertyName), string> inlineEnumMap)
    {
        bool hasTypeAliasConverter = false;
        bool hasBinaryTypeAliasConverter = false;
        bool hasBinaryStreamProperty = false;
        bool hasBinaryStreamCollection = false;
        bool hasValidationConstraints = false;

        foreach ((string schemaName, IOpenApiSchema schema) in allSchemas)
        {
            if (!options.InlinePrimitiveTypeAliases)
            {
                if (!hasTypeAliasConverter && typeResolver.UsesGenericTypeAliasJsonConverter(schema))
                {
                    hasTypeAliasConverter = true;
                }

                if (!hasBinaryTypeAliasConverter && SchemaClassifier.IsTypeAlias(schema, allSchemas) && typeResolver.IsBinaryStreamPropertyType(schema))
                {
                    hasBinaryTypeAliasConverter = true;
                }
            }

            if (!hasBinaryStreamProperty &&
                !(options.InlinePrimitiveTypeAliases && SchemaClassifier.IsTypeAlias(schema)) &&
                typeResolver.ContainsBinaryStream(schema))
            {
                hasBinaryStreamProperty = true;
            }

            if (!hasBinaryStreamCollection && typeResolver.RequiresBinaryStreamCollectionConverter(schema))
            {
                hasBinaryStreamCollection = true;
            }

            if (!hasBinaryStreamProperty || !hasBinaryStreamCollection || (options.EmitValidationAttributes && !hasValidationConstraints))
            {
                foreach ((string propertyName, IOpenApiSchema propertySchema) in SchemaInspector.CollectProperties(schema))
                {
                    if (!hasBinaryStreamProperty && typeResolver.ContainsBinaryStream(propertySchema))
                    {
                        hasBinaryStreamProperty = true;
                    }

                    if (!hasBinaryStreamCollection && typeResolver.RequiresBinaryStreamCollectionConverter(propertySchema))
                    {
                        hasBinaryStreamCollection = true;
                    }

                    if (options.EmitValidationAttributes && !hasValidationConstraints)
                    {
                        string? resolvedType = SchemaClassifier.IsInlineEnum(propertySchema, knownSchemas)
                            ? inlineEnumMap.GetValueOrDefault((schemaName, propertyName))
                            : typeResolver.Resolve(propertySchema);
                        if (ValidationAttributeEmitter.HasValidationConstraints(propertySchema, resolvedType))
                        {
                            hasValidationConstraints = true;
                        }
                    }

                    if (hasBinaryStreamProperty && hasBinaryStreamCollection && (!options.EmitValidationAttributes || hasValidationConstraints))
                    {
                        break;
                    }
                }
            }

            if (SchemaInspector.ResolveAdditionalProperties(schema) is { } additionalProperties)
            {
                if (!hasBinaryStreamProperty && typeResolver.ContainsBinaryStream(additionalProperties))
                {
                    hasBinaryStreamProperty = true;
                }

                if (!hasBinaryStreamCollection &&
                    (typeResolver.IsBinaryStreamPropertyType(additionalProperties) ||
                     typeResolver.RequiresBinaryStreamCollectionConverter(additionalProperties)))
                {
                    hasBinaryStreamCollection = true;
                }
            }
        }

        return new FeatureFlags
        {
            EmitGenericTypeAliasConverters = hasTypeAliasConverter,
            EmitBinaryStreamTypeAliasConverters = hasBinaryTypeAliasConverter,
            EmitBinaryStreamJsonConverter = hasBinaryStreamProperty || hasBinaryTypeAliasConverter || hasBinaryStreamCollection,
            EmitBinaryStreamCollectionJsonConverter = hasBinaryStreamCollection,
            EmitValidationAttributes = hasValidationConstraints,
        };
    }

    private sealed class FeatureFlags
    {
        public required bool EmitGenericTypeAliasConverters { get; init; }

        public required bool EmitBinaryStreamTypeAliasConverters { get; init; }

        public required bool EmitBinaryStreamJsonConverter { get; init; }

        public required bool EmitBinaryStreamCollectionJsonConverter { get; init; }

        public required bool EmitValidationAttributes { get; init; }
    }
}
