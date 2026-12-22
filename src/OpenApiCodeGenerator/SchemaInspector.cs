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

    public static HashSet<string> CollectBasePropertyNames(
        IOpenApiSchema baseSchema,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        IOpenApiSchema resolved = baseSchema;

        if (baseSchema is OpenApiSchemaReference schemaRef
            && schemaRef.Reference?.Id is not null
            && allSchemas.TryGetValue(schemaRef.Reference.Id, out IOpenApiSchema? lookedUp))
        {
            resolved = lookedUp;
        }

        if (resolved.Properties != null)
        {
            foreach (string name in resolved.Properties.Keys)
            {
                names.Add(name);
            }
        }

        if (resolved.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in resolved.AllOf)
            {
                if (sub.Properties != null)
                {
                    foreach (string name in sub.Properties.Keys)
                    {
                        names.Add(name);
                    }
                }

                if (sub is OpenApiSchemaReference)
                {
                    foreach (string name in CollectBasePropertyNames(sub, allSchemas))
                    {
                        names.Add(name);
                    }
                }
            }
        }

        return names;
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
