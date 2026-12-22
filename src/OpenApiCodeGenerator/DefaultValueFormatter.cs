using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Converts OpenAPI default values into C# literal expressions.
/// </summary>
internal sealed class DefaultValueFormatter
{
    private readonly GeneratorOptions _options;
    private readonly HashSet<string> _enumTypeNames;

    public DefaultValueFormatter(
        GeneratorOptions options,
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        IReadOnlyDictionary<(string SchemaName, string PropertyName), string> inlineEnumMap)
    {
        _options = options;
        var enumTypeNames = new HashSet<string>(StringComparer.Ordinal);

        foreach ((string name, IOpenApiSchema schema) in allSchemas)
        {
            if (SchemaClassifier.IsEnum(schema))
            {
                enumTypeNames.Add(NameHelper.ToTypeName(name, options.ModelPrefix));
            }
        }

        foreach (string resolvedName in inlineEnumMap.Values)
        {
            enumTypeNames.Add(resolvedName);
        }

        _enumTypeNames = enumTypeNames;
    }

    public string? Format(IOpenApiSchema schema, string resolvedTypeName)
    {
        if (schema.Default is not JsonNode defaultNode)
        {
            return null;
        }

        if (!_options.AddDefaultValuesToProperties)
        {
            return "null!";
        }

        string baseTypeName = resolvedTypeName.TrimEnd('?');

        if (defaultNode is JsonValue jsonValue)
        {
            if (jsonValue.TryGetValue(out bool boolValue))
            {
                return boolValue ? "true" : "false";
            }

            if (jsonValue.TryGetValue(out string? stringValue))
            {
                if (SchemaClassifier.IsEnum(schema) || _enumTypeNames.Contains(baseTypeName))
                {
                    string memberName = NameHelper.ToEnumMemberName(stringValue);
                    return $"{_options.Namespace}.{baseTypeName}.{memberName}";
                }

                if (string.IsNullOrEmpty(schema.Format))
                {
                    return $"\"{CSharpEscaping.EscapeStringLiteral(stringValue)}\"";
                }

                if (schema.Format == "date-time" && DateTimeOffset.TryParse(
                        stringValue,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out DateTimeOffset dateTimeOffset))
                {
                    return $"DateTimeOffset.Parse(\"{dateTimeOffset.ToString("O", CultureInfo.InvariantCulture)}\", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)";
                }

                if (schema.Format == "date" && DateOnly.TryParse(
                        stringValue,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateOnly dateOnly))
                {
                    return $"DateOnly.ParseExact(\"{dateOnly:yyyy-MM-dd}\", \"yyyy-MM-dd\", CultureInfo.InvariantCulture)";
                }

                if (schema.Format == "time" && TimeOnly.TryParse(
                        stringValue,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out TimeOnly timeOnly))
                {
                    return $"TimeOnly.Parse(\"{timeOnly.ToString("O", CultureInfo.InvariantCulture)}\", CultureInfo.InvariantCulture)";
                }

                if (schema.Format == "uuid" && Guid.TryParse(stringValue, out Guid guid))
                {
                    return $"Guid.Parse(\"{guid}\")";
                }

                if (schema.Format == "uri" && Uri.TryCreate(stringValue, UriKind.Absolute, out Uri? uri))
                {
                    return $"new Uri(\"{CSharpEscaping.EscapeStringLiteral(uri.ToString())}\")";
                }

                return "null!";
            }

            if (jsonValue.TryGetValue(out int intValue))
            {
                return intValue.ToString(CultureInfo.InvariantCulture);
            }

            if (jsonValue.TryGetValue(out long longValue))
            {
                return baseTypeName switch
                {
                    "long" => longValue.ToString(CultureInfo.InvariantCulture) + "L",
                    _ => longValue.ToString(CultureInfo.InvariantCulture)
                };
            }

            if (jsonValue.TryGetValue(out double doubleValue))
            {
                return baseTypeName switch
                {
                    "float" => doubleValue.ToString(CultureInfo.InvariantCulture) + "f",
                    "decimal" => doubleValue.ToString(CultureInfo.InvariantCulture) + "m",
                    _ => doubleValue.ToString(CultureInfo.InvariantCulture) + "d"
                };
            }
        }

        if (defaultNode is JsonArray)
        {
            return "[]";
        }

        return null;
    }
}
