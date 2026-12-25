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
                EmitNumericConstraints(schema);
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

    private void EmitNumericConstraints(IOpenApiSchema schema)
    {
        if (!string.IsNullOrEmpty(schema.Minimum) || !string.IsNullOrEmpty(schema.Maximum))
        {
            string min = !string.IsNullOrEmpty(schema.Minimum) ? FormatNumberLiteral(schema.Minimum) : "double.MinValue";
            string max = !string.IsNullOrEmpty(schema.Maximum) ? FormatNumberLiteral(schema.Maximum) : "double.MaxValue";
            _writer.AppendLine($"[{FrameworkTypeNames.Range}({min}, {max})]");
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

    private static string FormatNumberLiteral(string value)
    {
        if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal dec))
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
