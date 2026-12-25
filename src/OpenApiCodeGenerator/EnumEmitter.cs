using System.Globalization;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits C# enum declarations for OpenAPI enum schemas.
/// </summary>
internal sealed class EnumEmitter
{
    private readonly CodeWriter _writer;
    private readonly DocCommentEmitter _docComments;

    public EnumEmitter(CodeWriter writer, DocCommentEmitter docComments)
    {
        _writer = writer;
        _docComments = docComments;
    }

    public void Emit(IOpenApiSchema schema, string typeName)
    {
        _docComments.Emit(schema.Description);
        _docComments.EmitObsolete(schema);

        bool isStringEnum = SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.String);
        bool isIntegerEnum = SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Integer);
        List<string> enumValues = SchemaInspector.ExtractEnumValues(schema);
        string underlyingType = isIntegerEnum ? ResolveIntegerUnderlyingType(schema, enumValues) : "";

        if (isStringEnum)
        {
            _writer.AppendLine($"[{FrameworkTypeNames.JsonConverter}(typeof({FrameworkTypeNames.JsonStringEnumConverter}<{typeName}>))]");
        }

        _writer.AppendBlock($"public enum {typeName}{underlyingType}", () =>
        {
            string[] memberNames = new string[enumValues.Count];
            var usedMemberNames = new NameRegistry();

            for (int i = 0; i < enumValues.Count; i++)
            {
                string baseName = NameHelper.ToEnumMemberName(enumValues[i]);
                memberNames[i] = usedMemberNames.ReserveUniqueName(baseName);
            }

            for (int i = 0; i < enumValues.Count; i++)
            {
                string rawValue = enumValues[i];
                string memberName = memberNames[i];
                bool isLast = i == enumValues.Count - 1;

                if (isStringEnum)
                {
                    _writer.AppendLine($"[{FrameworkTypeNames.JsonStringEnumMemberName}(\"{CSharpEscaping.EscapeStringLiteral(rawValue)}\")]");
                }

                if (isIntegerEnum && long.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    _writer.Append($"{memberName} = {rawValue}");
                }
                else if (SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Number)
                    && double.TryParse(rawValue, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                {
                    _writer.Append($"{memberName} = {rawValue}");
                }
                else
                {
                    _writer.Append(memberName);
                }

                _writer.AppendLineRaw(isLast ? "" : ",");
            }
        });
        _writer.AppendLine();
    }

    private static string ResolveIntegerUnderlyingType(IOpenApiSchema schema, List<string> enumValues)
    {
        if (string.Equals(schema.Format, "int64", StringComparison.OrdinalIgnoreCase))
        {
            return " : long";
        }

        foreach (string value in enumValues)
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)
                || parsed is < int.MinValue or > int.MaxValue)
            {
                return " : long";
            }
        }

        return "";
    }
}
