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
    private readonly IReadOnlySet<string> _enumTypeNames;
    private readonly IReadOnlyDictionary<string, IOpenApiSchema> _primitiveAliasSchemas;
    private readonly TypeResolver _typeResolver;

    public DefaultValueFormatter(
        GeneratorOptions options,
        IReadOnlySet<string> enumTypeNames,
        IReadOnlyDictionary<string, IOpenApiSchema> primitiveAliasSchemas,
        TypeResolver typeResolver)
    {
        _options = options;
        _enumTypeNames = enumTypeNames;
        _primitiveAliasSchemas = primitiveAliasSchemas;
        _typeResolver = typeResolver;
    }

    public string? Format(IOpenApiSchema schema, string resolvedTypeName)
    {
        if (schema.Default is not JsonNode defaultNode)
        {
            return null;
        }

        if (!_options.AddDefaultValuesToProperties)
        {
            return "default!";
        }

        if (defaultNode is JsonArray array)
        {
            return FormatArray(array, schema, resolvedTypeName);
        }

        if (defaultNode is JsonValue jsonValue)
        {
            string baseTypeName = resolvedTypeName.TrimEnd('?');
            if (_primitiveAliasSchemas.TryGetValue(baseTypeName, out IOpenApiSchema? aliasSchema))
            {
                string underlyingTypeName = _typeResolver.ResolveUnderlyingType(aliasSchema).TrimEnd('?');
                string? aliasLiteral = FormatScalar(
                    jsonValue,
                    aliasSchema,
                    underlyingTypeName,
                    allowNullFallback: true,
                    validateType: false);

                return aliasLiteral is null or "null!"
                    ? aliasLiteral
                    : $"{baseTypeName}.Create({aliasLiteral})";
            }

            return FormatScalar(jsonValue, schema, resolvedTypeName, allowNullFallback: true, validateType: false);
        }

        return null;
    }

    private string? FormatArray(JsonArray array, IOpenApiSchema? schema, string resolvedTypeName)
    {
        if (array.Count == 0)
        {
            return "[]";
        }

        string? itemTypeName = TryGetCollectionItemTypeName(resolvedTypeName);
        if (itemTypeName is null)
        {
            return null;
        }

        IOpenApiSchema? itemSchema = schema?.Items;
        var elements = new List<string>(array.Count);
        foreach (JsonNode? element in array)
        {
            string? formatted = FormatElement(element, itemSchema, itemTypeName);
            if (formatted is null)
            {
                return null;
            }

            elements.Add(formatted);
        }

        return $"[{string.Join(", ", elements)}]";
    }

    private string? FormatElement(JsonNode? element, IOpenApiSchema? schema, string resolvedTypeName)
    {
        if (element is null || JsonNullSentinel.IsJsonNullSentinel(element))
        {
            return resolvedTypeName.EndsWith('?') ? "null" : null;
        }

        if (element is JsonArray nestedArray)
        {
            return FormatArray(nestedArray, schema, resolvedTypeName);
        }

        if (element is JsonValue jsonValue)
        {
            return FormatScalar(jsonValue, schema, resolvedTypeName, allowNullFallback: false, validateType: true);
        }

        return null;
    }

    private string? FormatScalar(
        JsonValue jsonValue,
        IOpenApiSchema? schema,
        string resolvedTypeName,
        bool allowNullFallback,
        bool validateType)
    {
        string baseTypeName = resolvedTypeName.TrimEnd('?');

        if (jsonValue.TryGetValue(out bool boolValue))
        {
            if (validateType && baseTypeName is not ("bool" or "object"))
            {
                return null;
            }

            return boolValue ? "true" : "false";
        }

        if (jsonValue.TryGetValue(out string? stringValue))
        {
            bool isEnum = IsEnumType(schema, baseTypeName, validateType);
            if (validateType && !isEnum && !IsStringCompatibleType(baseTypeName))
            {
                return null;
            }

            if (isEnum)
            {
                string memberName = NameHelper.ToEnumMemberName(stringValue);
                return $"{_options.Namespace}.{baseTypeName}.{memberName}";
            }

            string? format = schema?.Format;
            if (string.IsNullOrEmpty(format))
            {
                return QuoteString(stringValue);
            }

            if (MatchesFormat(format, "date-time") && DateTimeOffset.TryParse(
                    stringValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTimeOffset dateTimeOffset))
            {
                return $"{FrameworkTypeNames.DateTimeOffset}.Parse(\"{dateTimeOffset.ToString("O", CultureInfo.InvariantCulture)}\", {FrameworkTypeNames.CultureInfo}.InvariantCulture, {FrameworkTypeNames.DateTimeStyles}.RoundtripKind)";
            }

            if (MatchesFormat(format, "date") && DateOnly.TryParse(
                    stringValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly dateOnly))
            {
                return $"{FrameworkTypeNames.DateOnly}.ParseExact(\"{dateOnly:yyyy-MM-dd}\", \"yyyy-MM-dd\", {FrameworkTypeNames.CultureInfo}.InvariantCulture)";
            }

            if (MatchesFormat(format, "time") && TimeOnly.TryParse(
                    stringValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out TimeOnly timeOnly))
            {
                return $"{FrameworkTypeNames.TimeOnly}.Parse(\"{timeOnly.ToString("O", CultureInfo.InvariantCulture)}\", {FrameworkTypeNames.CultureInfo}.InvariantCulture)";
            }

            if (MatchesFormat(format, "uuid") && Guid.TryParse(stringValue, out Guid guid))
            {
                return $"{FrameworkTypeNames.Guid}.Parse(\"{guid}\")";
            }

            if (MatchesFormat(format, "duration") && TryParseDuration(stringValue))
            {
                return $"global::System.Xml.XmlConvert.ToTimeSpan(\"{CSharpEscaping.EscapeStringLiteral(stringValue)}\")";
            }

            if (MatchesFormat(format, "byte") && IsValidBase64(stringValue))
            {
                return $"{FrameworkTypeNames.Convert}.FromBase64String(\"{CSharpEscaping.EscapeStringLiteral(stringValue)}\")";
            }

            if (MatchesFormat(format, "uri") && Uri.TryCreate(stringValue, UriKind.Absolute, out Uri? uri))
            {
                return $"new {FrameworkTypeNames.Uri}(\"{CSharpEscaping.EscapeStringLiteral(uri.ToString())}\")";
            }

            if (string.Equals(baseTypeName, "string", StringComparison.Ordinal))
            {
                return QuoteString(stringValue);
            }

            if (string.Equals(baseTypeName, "byte[]", StringComparison.Ordinal))
            {
                return "[]";
            }

            if (IsValueType(baseTypeName))
            {
                return null;
            }

            return allowNullFallback ? "null!" : null;
        }

        if (jsonValue.TryGetValue(out int intValue))
        {
            bool isEnum = IsEnumType(schema, baseTypeName, validateType);
            if (validateType && !isEnum && !IsNumericType(baseTypeName) && baseTypeName != "object")
            {
                return null;
            }

            return FormatIntegerLiteral(intValue, baseTypeName, isEnum, forceLongSuffix: false);
        }

        if (jsonValue.TryGetValue(out long longValue))
        {
            bool isEnum = IsEnumType(schema, baseTypeName, validateType);
            if (validateType && !isEnum && !IsNumericType(baseTypeName) && baseTypeName != "object")
            {
                return null;
            }

            if (validateType && !isEnum && baseTypeName == "int" && (longValue < int.MinValue || longValue > int.MaxValue))
            {
                return null;
            }

            return FormatIntegerLiteral(longValue, baseTypeName, isEnum, forceLongSuffix: isEnum);
        }

        if (jsonValue.TryGetValue(out double doubleValue))
        {
            if (validateType && !IsFloatingPointType(baseTypeName) && baseTypeName != "object")
            {
                return null;
            }

            string formatted = doubleValue.ToString(CultureInfo.InvariantCulture);
            return baseTypeName switch
            {
                "float" => formatted + "f",
                "decimal" => formatted + "m",
                _ => formatted + "d"
            };
        }

        return null;
    }

    private bool IsEnumType(IOpenApiSchema? schema, string baseTypeName, bool validateType)
    {
        return _enumTypeNames.Contains(baseTypeName) ||
            (!validateType && schema is not null && SchemaClassifier.IsEnum(schema));
    }

    private static string FormatIntegerLiteral(long value, string baseTypeName, bool isEnum, bool forceLongSuffix)
    {
        string formatted = value.ToString(CultureInfo.InvariantCulture);
        if (isEnum)
        {
            return forceLongSuffix
                ? $"({baseTypeName}){formatted}L"
                : $"({baseTypeName}){formatted}";
        }

        return baseTypeName == "long" ? formatted + "L" : formatted;
    }

    private static string? TryGetCollectionItemTypeName(string resolvedTypeName)
    {
        string trimmed = resolvedTypeName.TrimEnd('?');
        int openIndex = trimmed.IndexOf('<', StringComparison.Ordinal);
        if (openIndex < 0 || !trimmed.EndsWith('>'))
        {
            return null;
        }

        return trimmed[(openIndex + 1)..^1];
    }

    private static bool IsStringCompatibleType(string baseTypeName)
    {
        return baseTypeName is "string" or "object"
            || baseTypeName == FrameworkTypeNames.DateTimeOffset
            || baseTypeName == FrameworkTypeNames.DateOnly
            || baseTypeName == FrameworkTypeNames.TimeOnly
            || baseTypeName == FrameworkTypeNames.Guid
            || baseTypeName == FrameworkTypeNames.Uri
            || baseTypeName == FrameworkTypeNames.TimeSpan;
    }

    private static bool IsNumericType(string baseTypeName)
    {
        return baseTypeName is "int" or "long" or "float" or "double" or "decimal";
    }

    private static bool IsFloatingPointType(string baseTypeName)
    {
        return baseTypeName is "float" or "double" or "decimal";
    }

    private static string QuoteString(string value)
    {
        return $"\"{CSharpEscaping.EscapeStringLiteral(value)}\"";
    }

    private static bool MatchesFormat(string? format, string expected)
    {
        return string.Equals(format, expected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseDuration(string value)
    {
        try
        {
            _ = global::System.Xml.XmlConvert.ToTimeSpan(value);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsValidBase64(string value)
    {
        try
        {
            _ = Convert.FromBase64String(value);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsValueType(string baseTypeName)
    {
        return baseTypeName is "bool" or "byte" or "sbyte" or "short" or "ushort"
            or "int" or "uint" or "long" or "ulong" or "float" or "double"
            or "decimal" or "char"
            || baseTypeName == FrameworkTypeNames.DateTimeOffset
            || baseTypeName == FrameworkTypeNames.DateOnly
            || baseTypeName == FrameworkTypeNames.TimeOnly
            || baseTypeName == FrameworkTypeNames.TimeSpan
            || baseTypeName == FrameworkTypeNames.Guid;
    }
}
