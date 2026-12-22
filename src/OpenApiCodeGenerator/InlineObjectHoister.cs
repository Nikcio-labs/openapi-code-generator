using System.Collections.ObjectModel;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

internal sealed class InlineObjectHoistResult
{
    public required IReadOnlyDictionary<string, IOpenApiSchema> Schemas { get; init; }

    public required IReadOnlyDictionary<string, string> TypeNames { get; init; }

    public required IReadOnlyDictionary<IOpenApiSchema, string> InlineObjectTypes { get; init; }
}

/// <summary>
/// Discovers inline object, composition, and union schemas and hoists them into named declarations.
/// </summary>
internal static class InlineObjectHoister
{
    public static InlineObjectHoistResult Hoist(
        IReadOnlyDictionary<string, IOpenApiSchema> schemas,
        IReadOnlyDictionary<string, string> typeNames)
    {
        var allSchemas = new Dictionary<string, IOpenApiSchema>(schemas, StringComparer.Ordinal);
        var typeNameMap = new Dictionary<string, string>(typeNames, StringComparer.Ordinal);
        var inlineObjectTypes = new Dictionary<IOpenApiSchema, string>(ReferenceEqualityComparer.Instance);
        var knownSchemas = new HashSet<IOpenApiSchema>(allSchemas.Values, ReferenceEqualityComparer.Instance);
        var registry = new NameRegistry(typeNameMap.Values.Concat(allSchemas.Keys).Concat(GeneratedIdentifiers.ReservedTypeNames));
        var visited = new HashSet<IOpenApiSchema>(ReferenceEqualityComparer.Instance);
        List<string> originalKeys = [.. allSchemas.Keys];

        foreach (string schemaKey in originalKeys)
        {
            IOpenApiSchema schema = allSchemas[schemaKey];
            string enclosingTypeName = typeNameMap.GetValueOrDefault(schemaKey, schemaKey);
            DiscoverInlineObjects(
                schema,
                enclosingTypeName,
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes);
        }

        return new InlineObjectHoistResult
        {
            Schemas = new ReadOnlyDictionary<string, IOpenApiSchema>(allSchemas),
            TypeNames = new ReadOnlyDictionary<string, string>(typeNameMap),
            InlineObjectTypes = new ReadOnlyDictionary<IOpenApiSchema, string>(inlineObjectTypes),
        };
    }

    private static void DiscoverInlineObjects(
        IOpenApiSchema schema,
        string enclosingTypeName,
        Dictionary<string, IOpenApiSchema> allSchemas,
        Dictionary<string, string> typeNameMap,
        HashSet<IOpenApiSchema> knownSchemas,
        NameRegistry registry,
        HashSet<IOpenApiSchema> visited,
        Dictionary<IOpenApiSchema, string> inlineObjectTypes)
    {
        if (!visited.Add(schema))
        {
            return;
        }

        Dictionary<string, IOpenApiSchema> properties = SchemaInspector.CollectProperties(schema);

        foreach ((string propName, IOpenApiSchema propSchema) in properties)
        {
            string? hoistedName = TryHoistPropertySchema(
                propSchema,
                enclosingTypeName,
                propName,
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes);

            if (hoistedName == null)
            {
                if (SchemaClassifier.HasTypeFlag(propSchema, JsonSchemaType.Array) && propSchema.Items is { } items)
                {
                    TryHoistPropertySchema(
                        items,
                        enclosingTypeName,
                        propName,
                        allSchemas,
                        typeNameMap,
                        knownSchemas,
                        registry,
                        visited,
                        inlineObjectTypes);
                }

                if (propSchema.AdditionalProperties is { } additionalProperties)
                {
                    TryHoistPropertySchema(
                        additionalProperties,
                        enclosingTypeName,
                        propName,
                        allSchemas,
                        typeNameMap,
                        knownSchemas,
                        registry,
                        visited,
                        inlineObjectTypes);
                }
            }
        }

        if (schema.AdditionalProperties is { } ownAdditionalProperties
            && (schema.Properties == null || schema.Properties.Count == 0))
        {
            TryHoistPropertySchema(
                ownAdditionalProperties,
                enclosingTypeName,
                "Value",
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes);
        }
    }

    private static string? TryHoistPropertySchema(
        IOpenApiSchema propertySchema,
        string enclosingTypeName,
        string propertyName,
        Dictionary<string, IOpenApiSchema> allSchemas,
        Dictionary<string, string> typeNameMap,
        HashSet<IOpenApiSchema> knownSchemas,
        NameRegistry registry,
        HashSet<IOpenApiSchema> visited,
        Dictionary<IOpenApiSchema, string> inlineObjectTypes)
    {
        if (SchemaClassifier.IsInlineObject(propertySchema, knownSchemas))
        {
            return HoistAndDiscover(
                propertySchema,
                enclosingTypeName,
                propertyName,
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes,
                discoverChildren: true);
        }

        if (SchemaClassifier.IsInlineAllOfComposition(propertySchema, knownSchemas))
        {
            return HoistAndDiscover(
                propertySchema,
                enclosingTypeName,
                propertyName,
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes,
                discoverChildren: true);
        }

        if (SchemaClassifier.IsInlineRefUnion(propertySchema, knownSchemas))
        {
            return HoistAndDiscover(
                propertySchema,
                enclosingTypeName,
                propertyName,
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes,
                discoverChildren: false);
        }

        return null;
    }

    private static string HoistAndDiscover(
        IOpenApiSchema schema,
        string enclosingTypeName,
        string propertyName,
        Dictionary<string, IOpenApiSchema> allSchemas,
        Dictionary<string, string> typeNameMap,
        HashSet<IOpenApiSchema> knownSchemas,
        NameRegistry registry,
        HashSet<IOpenApiSchema> visited,
        Dictionary<IOpenApiSchema, string> inlineObjectTypes,
        bool discoverChildren)
    {
        string typeName = registry.ReserveUniqueName(enclosingTypeName + NameHelper.ToPropertyName(propertyName));
        inlineObjectTypes[schema] = typeName;
        allSchemas[typeName] = schema;
        knownSchemas.Add(schema);
        typeNameMap[typeName] = typeName;

        if (discoverChildren)
        {
            DiscoverInlineObjects(
                schema,
                typeName,
                allSchemas,
                typeNameMap,
                knownSchemas,
                registry,
                visited,
                inlineObjectTypes);
        }

        return typeName;
    }
}
