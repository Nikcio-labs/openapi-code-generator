using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Centralizes classification of OpenAPI schemas for naming, hoisting, and emission.
/// </summary>
internal static class SchemaClassifier
{
    public static JsonSchemaType? GetBaseType(IOpenApiSchema schema)
    {
        if (schema.Type is not { } type)
        {
            return InferEnumType(schema);
        }

        JsonSchemaType nonNull = type & ~JsonSchemaType.Null;
        return nonNull == 0 ? null : nonNull;
    }

    public static bool IsNullableType(IOpenApiSchema schema)
    {
        return schema.Type.HasValue && schema.Type.Value.HasFlag(JsonSchemaType.Null);
    }

    public static bool HasTypeFlag(IOpenApiSchema schema, JsonSchemaType flag)
    {
        return GetBaseType(schema) is { } type && (type & flag) == flag;
    }

    public static bool IsEnum(IOpenApiSchema schema)
    {
        JsonSchemaType? baseType = GetBaseType(schema);
        return schema.Enum is { Count: > 0 } &&
               baseType is JsonSchemaType.String or JsonSchemaType.Integer;
    }

    public static bool IsTypeAlias(IOpenApiSchema schema)
    {
        if (schema.Properties is { Count: > 0 })
        {
            return false;
        }

        if (schema.AllOf is { Count: > 0 })
        {
            return false;
        }

        if (schema.OneOf is { Count: > 0 })
        {
            return false;
        }

        if (schema.AnyOf is { Count: > 0 })
        {
            return false;
        }

        if (schema.Enum is { Count: > 0 })
        {
            return false;
        }

        JsonSchemaType? baseType = GetBaseType(schema);
        return baseType is JsonSchemaType.String or JsonSchemaType.Integer
            or JsonSchemaType.Number or JsonSchemaType.Boolean;
    }

    public static bool ShouldEmitAsRecord(IOpenApiSchema schema)
    {
        if (schema.Properties is { Count: > 0 })
        {
            return true;
        }

        if (schema.AllOf is { Count: > 0 })
        {
            foreach (IOpenApiSchema sub in schema.AllOf)
            {
                if (sub.Properties is { Count: > 0 })
                {
                    return true;
                }

                if (sub is OpenApiSchemaReference)
                {
                    return true;
                }
            }
        }

        if (HasTypeFlag(schema, JsonSchemaType.Object) && schema.AdditionalProperties != null)
        {
            return false;
        }

        if (HasTypeFlag(schema, JsonSchemaType.Object))
        {
            return true;
        }

        return false;
    }

    public static bool IsUnion(IOpenApiSchema schema)
    {
        if (schema.OneOf is not { Count: > 0 } && schema.AnyOf is not { Count: > 0 })
        {
            return false;
        }

        return !IsEnum(schema) && !ShouldEmitAsRecord(schema) && !IsTypeAlias(schema);
    }

    public static bool IsNullSchema(IOpenApiSchema schema)
    {
        return schema.Type.HasValue && schema.Type.Value == JsonSchemaType.Null;
    }

    public static bool IsInlineEnum(IOpenApiSchema schema, IReadOnlySet<IOpenApiSchema> knownSchemas)
    {
        return schema is not OpenApiSchemaReference &&
               IsEnum(schema) &&
               !knownSchemas.Contains(schema);
    }

    public static bool IsInlineObject(IOpenApiSchema schema, IReadOnlySet<IOpenApiSchema> knownSchemas)
    {
        if (schema is OpenApiSchemaReference)
        {
            return false;
        }

        if (knownSchemas.Contains(schema))
        {
            return false;
        }

        if (IsEnum(schema))
        {
            return false;
        }

        if (schema.AllOf is { Count: > 0 } ||
            schema.OneOf is { Count: > 0 } ||
            schema.AnyOf is { Count: > 0 })
        {
            return false;
        }

        return schema.Properties is { Count: > 0 };
    }

    public static bool IsInlineAllOfComposition(IOpenApiSchema schema, IReadOnlySet<IOpenApiSchema> knownSchemas)
    {
        if (schema is OpenApiSchemaReference)
        {
            return false;
        }

        if (knownSchemas.Contains(schema))
        {
            return false;
        }

        if (schema.AllOf is not { Count: > 0 })
        {
            return false;
        }

        if (schema.AllOf.OfType<OpenApiSchemaReference>().Any())
        {
            return false;
        }

        return schema.AllOf.Any(sub => sub.Properties is { Count: > 0 });
    }

    public static bool IsInlineRefUnion(IOpenApiSchema schema, IReadOnlySet<IOpenApiSchema> knownSchemas)
    {
        if (schema is OpenApiSchemaReference)
        {
            return false;
        }

        if (knownSchemas.Contains(schema))
        {
            return false;
        }

        IList<IOpenApiSchema>? variants = schema.OneOf ?? schema.AnyOf;
        if (variants is null or { Count: 0 })
        {
            return false;
        }

        if (schema.AnyOf is { } anyOf)
        {
            List<IOpenApiSchema> nonNull = [.. anyOf.Where(schemaItem => !IsNullSchema(schemaItem))];
            if (nonNull.Count == 1)
            {
                return false;
            }

            variants = nonNull;
        }

        if (variants.Count < 2)
        {
            return false;
        }

        return variants.All(variant => variant is OpenApiSchemaReference);
    }

    private static JsonSchemaType? InferEnumType(IOpenApiSchema schema)
    {
        if (schema.Enum is not { Count: > 0 } values)
        {
            return null;
        }

        JsonSchemaType? inferredType = null;
        foreach (JsonNode? value in values)
        {
            if (value is null || JsonNullSentinel.IsJsonNullSentinel(value))
            {
                continue;
            }

            JsonSchemaType? valueType = value.GetValueKind() switch
            {
                JsonValueKind.String => JsonSchemaType.String,
                JsonValueKind.Number when IsSupportedInteger(value.ToJsonString()) => JsonSchemaType.Integer,
                _ => null
            };

            if (valueType is null || inferredType is not null && inferredType != valueType)
            {
                return null;
            }

            inferredType = valueType;
        }

        return inferredType;
    }

    private static bool IsSupportedInteger(string value)
    {
        return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal number) &&
               decimal.Truncate(number) == number &&
               number is >= long.MinValue and <= long.MaxValue;
    }
}
