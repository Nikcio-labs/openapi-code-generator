using System.Collections.ObjectModel;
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

        var allSchemas = new Dictionary<string, IOpenApiSchema>(schemas, StringComparer.Ordinal);
        Dictionary<string, string> typeNames = NameCollisionResolver.ResolveTypeNames(allSchemas.Keys, options.ModelPrefix);
        Dictionary<IOpenApiSchema, string> inlineObjectTypes = InlineObjectHoister.Hoist(allSchemas, typeNames);
        var readOnlySchemas = new ReadOnlyDictionary<string, IOpenApiSchema>(allSchemas);
        var readOnlyTypeNames = new ReadOnlyDictionary<string, string>(typeNames);
        var typeResolver = new TypeResolver(options, readOnlySchemas, inlineObjectTypes);
        var knownSchemas = new HashSet<IOpenApiSchema>(readOnlySchemas.Values, ReferenceEqualityComparer.Instance);
        InlineEnumPlan inlineEnums = InlineEnumResolver.Resolve(readOnlySchemas, knownSchemas, readOnlyTypeNames, options);
        FeatureFlags flags = DetectFeatures(options, readOnlySchemas, typeResolver);

        return new GenerationPlan
        {
            Options = options,
            Schemas = readOnlySchemas,
            TypeNames = readOnlyTypeNames,
            InlineEnums = inlineEnums,
            TypeResolver = typeResolver,
            EmitGenericTypeAliasConverters = flags.EmitGenericTypeAliasConverters,
            EmitBinaryStreamTypeAliasConverters = flags.EmitBinaryStreamTypeAliasConverters,
            EmitBinaryStreamJsonConverter = flags.EmitBinaryStreamJsonConverter,
            EmitValidationAttributes = flags.EmitValidationAttributes,
        };
    }

    private static FeatureFlags DetectFeatures(
        GeneratorOptions options,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        TypeResolver typeResolver)
    {
        bool hasTypeAliasConverter = false;
        bool hasBinaryTypeAliasConverter = false;
        bool hasBinaryStreamProperty = false;
        bool hasValidationConstraints = false;

        foreach (IOpenApiSchema schema in allSchemas.Values)
        {
            if (!options.InlinePrimitiveTypeAliases)
            {
                if (typeResolver.UsesGenericTypeAliasJsonConverter(schema))
                {
                    hasTypeAliasConverter = true;
                }

                if (SchemaClassifier.IsTypeAlias(schema) && typeResolver.IsBinaryStreamPropertyType(schema))
                {
                    hasBinaryTypeAliasConverter = true;
                }
            }

            foreach (IOpenApiSchema propertySchema in SchemaInspector.CollectProperties(schema).Values)
            {
                if (typeResolver.IsBinaryStreamPropertyType(propertySchema))
                {
                    hasBinaryStreamProperty = true;
                }

                if (options.EmitValidationAttributes && ValidationAttributeEmitter.HasValidationConstraints(propertySchema))
                {
                    hasValidationConstraints = true;
                }
            }
        }

        return new FeatureFlags
        {
            EmitGenericTypeAliasConverters = hasTypeAliasConverter,
            EmitBinaryStreamTypeAliasConverters = hasBinaryTypeAliasConverter,
            EmitBinaryStreamJsonConverter = hasBinaryStreamProperty || hasBinaryTypeAliasConverter,
            EmitValidationAttributes = hasValidationConstraints,
        };
    }

    private sealed class FeatureFlags
    {
        public required bool EmitGenericTypeAliasConverters { get; init; }

        public required bool EmitBinaryStreamTypeAliasConverters { get; init; }

        public required bool EmitBinaryStreamJsonConverter { get; init; }

        public required bool EmitValidationAttributes { get; init; }
    }
}
