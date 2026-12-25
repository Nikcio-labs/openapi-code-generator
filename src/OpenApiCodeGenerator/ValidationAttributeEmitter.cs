using System.Globalization;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits System.ComponentModel.DataAnnotations attributes from OpenAPI validation constraints.
/// </summary>
internal sealed class ValidationAttributeEmitter
{
    private static readonly HashSet<string> _numericTypes = new(StringComparer.Ordinal)
    {
        "sbyte",
        "byte",
        "short",
        "ushort",
        "int",
        "uint",
        "long",
        "ulong",
        "float",
        "double",
        "decimal"
    };

    private static readonly string[] _collectionTypePrefixes =
    [
        FrameworkTypeNames.List + "<",
        FrameworkTypeNames.IReadOnlyList + "<",
        FrameworkTypeNames.Dictionary + "<",
        FrameworkTypeNames.IReadOnlyDictionary + "<",
        "global::System.Collections.Generic.ICollection<",
        "global::System.Collections.Generic.IReadOnlyCollection<",
        "global::System.Collections.Generic.IEnumerable<",
        "global::System.Collections.Generic.IDictionary<",
        "global::System.Collections.Generic.HashSet<",
        "global::System.Collections.Generic.ISet<",
        "global::System.Collections.Generic.IReadOnlySet<",
        "List<",
        "IReadOnlyList<",
        "ICollection<",
        "IReadOnlyCollection<",
        "IEnumerable<",
        "Dictionary<",
        "IReadOnlyDictionary<",
        "IDictionary<",
        "HashSet<",
        "ISet<",
        "IReadOnlySet<"
    ];

    private readonly GeneratorOptions _options;
    private readonly CodeWriter _writer;

    public ValidationAttributeEmitter(GeneratorOptions options, CodeWriter writer)
    {
        _options = options;
        _writer = writer;
    }

    public static bool HasValidationConstraints(IOpenApiSchema schema, string? resolvedType)
    {
        if (resolvedType is null)
        {
            return false;
        }

        return ClassifyType(resolvedType) switch
        {
            ResolvedTypeCategory.String => schema.MinLength.HasValue ||
                                           schema.MaxLength.HasValue ||
                                           !string.IsNullOrEmpty(schema.Pattern),
            ResolvedTypeCategory.Collection => schema.MinItems.HasValue || schema.MaxItems.HasValue,
            ResolvedTypeCategory.Numeric => !string.IsNullOrEmpty(schema.Minimum) || !string.IsNullOrEmpty(schema.Maximum),
            _ => false
        };
    }

    public void Emit(IOpenApiSchema schema, string resolvedType)
    {
        if (!_options.EmitValidationAttributes)
        {
            return;
        }

        switch (ClassifyType(resolvedType))
        {
            case ResolvedTypeCategory.String:
                EmitStringConstraints(schema);
                break;
            case ResolvedTypeCategory.Collection:
                EmitCollectionConstraints(schema);
                break;
            case ResolvedTypeCategory.Numeric:
                EmitNumericConstraints(schema, resolvedType);
                break;
        }
    }

    private void EmitStringConstraints(IOpenApiSchema schema)
    {
        int? minLength = schema.MinLength;
        int? maxLength = schema.MaxLength;

        if (minLength.HasValue || maxLength.HasValue)
        {
            if (minLength.HasValue && maxLength.HasValue)
            {
                _writer.AppendLine($"[{FrameworkTypeNames.StringLength}({maxLength.Value}, MinimumLength = {minLength.Value})]");
            }
            else if (maxLength.HasValue)
            {
                _writer.AppendLine($"[{FrameworkTypeNames.StringLength}({maxLength.Value})]");
            }
            else
            {
                _writer.AppendLine($"[{FrameworkTypeNames.MinLength}({minLength!.Value})]");
            }
        }

        if (!string.IsNullOrEmpty(schema.Pattern))
        {
            _writer.AppendLine($"[{FrameworkTypeNames.RegularExpression}(\"{CSharpEscaping.EscapeStringLiteral(schema.Pattern)}\")]");
        }
    }

    private void EmitCollectionConstraints(IOpenApiSchema schema)
    {
        if (schema.MinItems.HasValue)
        {
            _writer.AppendLine($"[{FrameworkTypeNames.MinLength}({schema.MinItems.Value})]");
        }

        if (schema.MaxItems.HasValue)
        {
            _writer.AppendLine($"[{FrameworkTypeNames.MaxLength}({schema.MaxItems.Value})]");
        }
    }

    private void EmitNumericConstraints(IOpenApiSchema schema, string resolvedType)
    {
        if (!string.IsNullOrEmpty(schema.Minimum) || !string.IsNullOrEmpty(schema.Maximum))
        {
            EmitNumericRange(schema, resolvedType);
        }
    }

    private static ResolvedTypeCategory ClassifyType(string resolvedType)
    {
        string type = resolvedType.Trim();
        if (type.EndsWith('?'))
        {
            type = type[..^1];
        }

        if (string.Equals(type, "string", StringComparison.Ordinal))
        {
            return ResolvedTypeCategory.String;
        }

        if (_numericTypes.Contains(type))
        {
            return ResolvedTypeCategory.Numeric;
        }

        if (IsCollectionType(type))
        {
            return ResolvedTypeCategory.Collection;
        }

        return ResolvedTypeCategory.Other;
    }

    private static bool IsCollectionType(string type)
    {
        if (type.EndsWith("[]", StringComparison.Ordinal))
        {
            return true;
        }

        foreach (string prefix in _collectionTypePrefixes)
        {
            if (type.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private void EmitNumericRange(IOpenApiSchema schema, string resolvedType)
    {
        switch (resolvedType.Trim().TrimEnd('?'))
        {
            case "sbyte":
                EmitIntegerRange(schema, "sbyte", sbyte.MinValue, sbyte.MaxValue);
                break;
            case "byte":
                EmitIntegerRange(schema, "byte", byte.MinValue, byte.MaxValue);
                break;
            case "short":
                EmitIntegerRange(schema, "short", short.MinValue, short.MaxValue);
                break;
            case "ushort":
                EmitIntegerRange(schema, "ushort", ushort.MinValue, ushort.MaxValue);
                break;
            case "int":
                EmitIntegerRange(schema, "int", int.MinValue, int.MaxValue);
                break;
            case "uint":
                EmitIntegerRange(schema, "uint", uint.MinValue, uint.MaxValue);
                break;
            case "long":
                EmitIntegerRange(schema, "long", long.MinValue, long.MaxValue);
                break;
            case "ulong":
                EmitIntegerRange(schema, "ulong", ulong.MinValue, ulong.MaxValue);
                break;
            case "decimal":
                EmitDecimalRange(schema);
                break;
            case "float":
                EmitFloatRange(schema);
                break;
            default:
                EmitDoubleRange(schema);
                break;
        }
    }

    private void EmitIntegerRange(IOpenApiSchema schema, string typeName, decimal minValue, decimal maxValue)
    {
        string min = string.IsNullOrEmpty(schema.Minimum)
            ? minValue.ToString("0", CultureInfo.InvariantCulture)
            : FormatIntegerBound(schema.Minimum, minValue, maxValue, isLowerBound: true);
        string max = string.IsNullOrEmpty(schema.Maximum)
            ? maxValue.ToString("0", CultureInfo.InvariantCulture)
            : FormatIntegerBound(schema.Maximum, minValue, maxValue, isLowerBound: false);
        EmitStringRange(typeName, min, max);
    }

    private void EmitDecimalRange(IOpenApiSchema schema)
    {
        string min = string.IsNullOrEmpty(schema.Minimum)
            ? decimal.MinValue.ToString(CultureInfo.InvariantCulture)
            : FormatDecimalBound(schema.Minimum);
        string max = string.IsNullOrEmpty(schema.Maximum)
            ? decimal.MaxValue.ToString(CultureInfo.InvariantCulture)
            : FormatDecimalBound(schema.Maximum);
        EmitStringRange("decimal", min, max);
    }

    private void EmitFloatRange(IOpenApiSchema schema)
    {
        string min = string.IsNullOrEmpty(schema.Minimum)
            ? float.MinValue.ToString("R", CultureInfo.InvariantCulture)
            : FormatFloatBound(schema.Minimum);
        string max = string.IsNullOrEmpty(schema.Maximum)
            ? float.MaxValue.ToString("R", CultureInfo.InvariantCulture)
            : FormatFloatBound(schema.Maximum);
        EmitStringRange("float", min, max);
    }

    private void EmitDoubleRange(IOpenApiSchema schema)
    {
        if (IsDecimalBound(schema.Minimum) && IsDecimalBound(schema.Maximum))
        {
            string min = string.IsNullOrEmpty(schema.Minimum) ? "double.MinValue" : FormatNumberLiteral(schema.Minimum);
            string max = string.IsNullOrEmpty(schema.Maximum) ? "double.MaxValue" : FormatNumberLiteral(schema.Maximum);
            _writer.AppendLine($"[{FrameworkTypeNames.Range}({min}, {max})]");
            return;
        }

        string minString = string.IsNullOrEmpty(schema.Minimum)
            ? double.MinValue.ToString("R", CultureInfo.InvariantCulture)
            : FormatDoubleBound(schema.Minimum);
        string maxString = string.IsNullOrEmpty(schema.Maximum)
            ? double.MaxValue.ToString("R", CultureInfo.InvariantCulture)
            : FormatDoubleBound(schema.Maximum);
        EmitStringRange("double", minString, maxString);
    }

    private void EmitStringRange(string typeName, string min, string max)
    {
        _writer.AppendLine($"[{FrameworkTypeNames.Range}(typeof({typeName}), \"{CSharpEscaping.EscapeStringLiteral(min)}\", \"{CSharpEscaping.EscapeStringLiteral(max)}\")]");
    }

    private static string FormatIntegerBound(string value, decimal minValue, decimal maxValue, bool isLowerBound)
    {
        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal parsed))
        {
            decimal rounded = isLowerBound ? decimal.Ceiling(parsed) : decimal.Floor(parsed);
            if (rounded <= minValue)
            {
                return minValue.ToString("0", CultureInfo.InvariantCulture);
            }

            if (rounded >= maxValue)
            {
                return maxValue.ToString("0", CultureInfo.InvariantCulture);
            }

            return rounded.ToString("0", CultureInfo.InvariantCulture);
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double fallback) &&
            !double.IsNaN(fallback))
        {
            return fallback < 0
                ? minValue.ToString("0", CultureInfo.InvariantCulture)
                : maxValue.ToString("0", CultureInfo.InvariantCulture);
        }

        return value;
    }

    private static string FormatDecimalBound(string value)
    {
        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal parsed))
        {
            return parsed == decimal.Zero ? "0" : parsed.ToString(CultureInfo.InvariantCulture);
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double fallback) &&
            !double.IsNaN(fallback))
        {
            return fallback < 0
                ? decimal.MinValue.ToString(CultureInfo.InvariantCulture)
                : decimal.MaxValue.ToString(CultureInfo.InvariantCulture);
        }

        return value;
    }

    private static string FormatFloatBound(string value)
    {
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
        {
            if (float.IsFinite(parsed))
            {
                return parsed == 0f ? "0" : parsed.ToString("R", CultureInfo.InvariantCulture);
            }

            return parsed < 0
                ? float.MinValue.ToString("R", CultureInfo.InvariantCulture)
                : float.MaxValue.ToString("R", CultureInfo.InvariantCulture);
        }

        return value;
    }

    private static string FormatDoubleBound(string value)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
        {
            if (double.IsFinite(parsed))
            {
                return parsed == 0d ? "0" : parsed.ToString("R", CultureInfo.InvariantCulture);
            }

            return parsed < 0
                ? double.MinValue.ToString("R", CultureInfo.InvariantCulture)
                : double.MaxValue.ToString("R", CultureInfo.InvariantCulture);
        }

        return value;
    }

    private static bool IsDecimalBound(string? value)
    {
        return string.IsNullOrEmpty(value) ||
               decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    private static string FormatNumberLiteral(string value)
    {
        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal dec))
        {
            if (dec == decimal.Truncate(dec))
            {
                return dec.ToString("0", CultureInfo.InvariantCulture) + "d";
            }

            return dec.ToString(CultureInfo.InvariantCulture) + "d";
        }

        return value;
    }

    private enum ResolvedTypeCategory
    {
        Other,
        String,
        Collection,
        Numeric
    }
}
