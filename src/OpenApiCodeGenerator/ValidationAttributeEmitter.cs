using System.Globalization;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits System.ComponentModel.DataAnnotations attributes from OpenAPI validation constraints.
/// </summary>
internal sealed class ValidationAttributeEmitter
{
    private readonly GeneratorOptions _options;
    private readonly CodeWriter _writer;

    public ValidationAttributeEmitter(GeneratorOptions options, CodeWriter writer)
    {
        _options = options;
        _writer = writer;
    }

    public static bool HasValidationConstraints(IOpenApiSchema schema)
    {
        return schema.MinLength.HasValue ||
               schema.MaxLength.HasValue ||
               !string.IsNullOrEmpty(schema.Pattern) ||
               !string.IsNullOrEmpty(schema.Minimum) ||
               !string.IsNullOrEmpty(schema.Maximum) ||
               schema.MinItems.HasValue ||
               schema.MaxItems.HasValue;
    }

    public void Emit(IOpenApiSchema schema)
    {
        if (!_options.EmitValidationAttributes)
        {
            return;
        }

        bool isString = SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.String);
        bool isArray = SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Array);
        bool isNumber = SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Number) || SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Integer);

        if (isString)
        {
            int? minLength = schema.MinLength;
            int? maxLength = schema.MaxLength;

            if (minLength.HasValue || maxLength.HasValue)
            {
                if (minLength.HasValue && maxLength.HasValue)
                {
                    _writer.AppendLine($"[StringLength({maxLength.Value}, MinimumLength = {minLength.Value})]");
                }
                else if (maxLength.HasValue)
                {
                    _writer.AppendLine($"[StringLength({maxLength.Value})]");
                }
                else
                {
                    _writer.AppendLine($"[MinLength({minLength!.Value})]");
                }
            }
        }
        else if (isArray)
        {
            if (schema.MinItems.HasValue)
            {
                _writer.AppendLine($"[MinLength({schema.MinItems.Value})]");
            }

            if (schema.MaxItems.HasValue)
            {
                _writer.AppendLine($"[MaxLength({schema.MaxItems.Value})]");
            }
        }

        if (isString && !string.IsNullOrEmpty(schema.Pattern))
        {
            _writer.AppendLine($"[RegularExpression(\"{CSharpEscaping.EscapeStringLiteral(schema.Pattern)}\")]");
        }

        if (isNumber && (!string.IsNullOrEmpty(schema.Minimum) || !string.IsNullOrEmpty(schema.Maximum)))
        {
            string min = !string.IsNullOrEmpty(schema.Minimum) ? FormatNumberLiteral(schema.Minimum) : "double.MinValue";
            string max = !string.IsNullOrEmpty(schema.Maximum) ? FormatNumberLiteral(schema.Maximum) : "double.MaxValue";
            _writer.AppendLine($"[Range({min}, {max})]");
        }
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
}
