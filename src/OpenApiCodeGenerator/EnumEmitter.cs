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

        if (SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.String))
        {
            _writer.AppendLine($"[JsonConverter(typeof(JsonStringEnumConverter<{typeName}>))]");
        }

        _writer.AppendBlock($"public enum {typeName}", () =>
        {
            List<string> enumValues = SchemaInspector.ExtractEnumValues(schema);
            string[] memberNames = new string[enumValues.Count];
            var usedMemberNames = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < enumValues.Count; i++)
            {
                string baseName = NameHelper.ToEnumMemberName(enumValues[i]);
                string memberName = baseName;
                int suffix = 2;

                while (usedMemberNames.Contains(memberName))
                {
                    memberName = baseName + suffix;
                    suffix++;
                }

                usedMemberNames.Add(memberName);
                memberNames[i] = memberName;
            }

            for (int i = 0; i < enumValues.Count; i++)
            {
                string rawValue = enumValues[i];
                string memberName = memberNames[i];
                bool isLast = i == enumValues.Count - 1;

                if (SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.String))
                {
                    _writer.AppendLine($"[JsonStringEnumMemberName(\"{CSharpEscaping.EscapeStringLiteral(rawValue)}\")]");
                }

                if ((SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Integer) || SchemaClassifier.HasTypeFlag(schema, JsonSchemaType.Number))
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
}
