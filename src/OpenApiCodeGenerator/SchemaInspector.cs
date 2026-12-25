using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Inspects and flattens OpenAPI schema structure for code generation passes.
/// </summary>
internal static class SchemaInspector
{
    public static Dictionary<string, IOpenApiSchema> CollectProperties(IOpenApiSchema schema)
    {
        var result = new Dictionary<string, IOpenApiSchema>();

        if (schema.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in schema.AllOf)
            {
                if (sub is OpenApiSchemaReference)
                {
                    continue;
                }

                if (sub.Properties != null)
                {
                    foreach ((string? name, IOpenApiSchema? prop) in sub.Properties)
                    {
                        result.TryAdd(name, prop);
                    }
                }
            }
        }

        if (schema.Properties != null)
        {
            foreach ((string? name, IOpenApiSchema? prop) in schema.Properties)
            {
                result.TryAdd(name, prop);
            }
        }

        return result;
    }

    public static IOpenApiSchema? ResolveAdditionalProperties(IOpenApiSchema schema)
    {
        if (schema.AdditionalProperties is { } additionalProperties)
        {
            return additionalProperties;
        }

        if (schema.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in schema.AllOf)
            {
                if (sub is OpenApiSchemaReference)
                {
                    continue;
                }

                if (sub.AdditionalProperties is { } subAdditionalProperties)
                {
                    return subAdditionalProperties;
                }
            }
        }

        return null;
    }

    public static HashSet<string> CollectRequired(IOpenApiSchema schema)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);

        if (schema.Required != null)
        {
            foreach (string required in schema.Required)
            {
                result.Add(required);
            }
        }

        if (schema.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in schema.AllOf)
            {
                if (sub.Required != null)
                {
                    foreach (string required in sub.Required)
                    {
                        result.Add(required);
                    }
                }
            }
        }

        return result;
    }

    public static void MergeReferencedPropertiesAndRequired(
        OpenApiSchemaReference schemaReference,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        Dictionary<string, IOpenApiSchema> properties,
        HashSet<string> required)
    {
        var visitedReferences = new HashSet<string>(StringComparer.Ordinal);
        MergeSchema(schemaReference, allSchemas, properties, required, visitedReferences);
    }

    private static void MergeSchema(
        IOpenApiSchema schema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        Dictionary<string, IOpenApiSchema> properties,
        HashSet<string> required,
        HashSet<string> visitedReferences)
    {
        if (schema is OpenApiSchemaReference schemaReference)
        {
            string? referenceId = schemaReference.Reference?.Id;
            if (string.IsNullOrEmpty(referenceId) ||
                !visitedReferences.Add(referenceId) ||
                !allSchemas.TryGetValue(referenceId, out IOpenApiSchema? resolvedSchema))
            {
                return;
            }

            MergeSchema(resolvedSchema, allSchemas, properties, required, visitedReferences);
            return;
        }

        if (schema.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema subSchema in schema.AllOf)
            {
                MergeSchema(subSchema, allSchemas, properties, required, visitedReferences);
            }
        }

        if (schema.Properties != null)
        {
            foreach ((string? name, IOpenApiSchema? prop) in schema.Properties)
            {
                properties.TryAdd(name, prop);
            }
        }

        if (schema.Required != null)
        {
            foreach (string requiredName in schema.Required)
            {
                required.Add(requiredName);
            }
        }
    }

    public static Dictionary<string, IOpenApiSchema> CollectBaseProperties(
        IOpenApiSchema baseSchema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas)
    {
        var result = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        CollectBasePropertiesCore(
            baseSchema,
            allSchemas,
            result,
            new HashSet<IOpenApiSchema>(ReferenceEqualityComparer.Instance));
        return result;
    }

    public static HashSet<string> CollectBaseRequired(
        IOpenApiSchema baseSchema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        CollectBaseRequiredCore(
            baseSchema,
            allSchemas,
            result,
            new HashSet<IOpenApiSchema>(ReferenceEqualityComparer.Instance));
        return result;
    }

    private static void CollectBasePropertiesCore(
        IOpenApiSchema baseSchema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        Dictionary<string, IOpenApiSchema> result,
        HashSet<IOpenApiSchema> visited)
    {
        IOpenApiSchema resolved = ResolveReference(baseSchema, allSchemas);
        if (!visited.Add(resolved))
        {
            return;
        }

        if (resolved.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in resolved.AllOf)
            {
                if (sub is OpenApiSchemaReference)
                {
                    CollectBasePropertiesCore(sub, allSchemas, result, visited);
                }
            }
        }

        foreach ((string name, IOpenApiSchema prop) in CollectProperties(resolved))
        {
            result[name] = prop;
        }
    }

    private static void CollectBaseRequiredCore(
        IOpenApiSchema baseSchema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        HashSet<string> result,
        HashSet<IOpenApiSchema> visited)
    {
        IOpenApiSchema resolved = ResolveReference(baseSchema, allSchemas);
        if (!visited.Add(resolved))
        {
            return;
        }

        foreach (string required in CollectRequired(resolved))
        {
            result.Add(required);
        }

        if (resolved.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in resolved.AllOf)
            {
                if (sub is OpenApiSchemaReference)
                {
                    CollectBaseRequiredCore(sub, allSchemas, result, visited);
                }
            }
        }
    }

    private static IOpenApiSchema ResolveReference(
        IOpenApiSchema schema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas)
    {
        IOpenApiSchema resolved = schema;
        var visitedIds = new HashSet<string>(StringComparer.Ordinal);

        while (resolved is OpenApiSchemaReference schemaRef
            && schemaRef.Reference?.Id is not null
            && visitedIds.Add(schemaRef.Reference.Id)
            && allSchemas.TryGetValue(schemaRef.Reference.Id, out IOpenApiSchema? lookedUp))
        {
            resolved = lookedUp;
        }

        return resolved;
    }

    public static List<string> ExtractEnumValues(IOpenApiSchema schema)
    {
        return [.. schema.Enum!
            .Where(value => value is null || !JsonNullSentinel.IsJsonNullSentinel(value))
            .Select(value =>
            {
                if (value is JsonValue jsonValue)
                {
                    if (jsonValue.TryGetValue(out string? stringValue))
                    {
                        return stringValue;
                    }

                    if (jsonValue.TryGetValue(out int intValue))
                    {
                        return intValue.ToString(CultureInfo.InvariantCulture);
                    }

                    if (jsonValue.TryGetValue(out long longValue))
                    {
                        return longValue.ToString(CultureInfo.InvariantCulture);
                    }

                    if (jsonValue.TryGetValue(out double doubleValue))
                    {
                        return doubleValue.ToString(CultureInfo.InvariantCulture);
                    }
                }

                return value?.ToString() ?? "Unknown";
            })];
    }
}
