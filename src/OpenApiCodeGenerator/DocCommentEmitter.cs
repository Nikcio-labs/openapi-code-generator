using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits XML documentation comments from OpenAPI descriptions.
/// </summary>
internal sealed class DocCommentEmitter
{
    private readonly GeneratorOptions _options;
    private readonly CodeWriter _writer;

    public DocCommentEmitter(GeneratorOptions options, CodeWriter writer)
    {
        _options = options;
        _writer = writer;
    }

    public void Emit(string? description)
    {
        if (!_options.GenerateDocComments || string.IsNullOrWhiteSpace(description))
        {
            return;
        }

        string[] lines = description.Split(["\r\n", "\r", "\n", "\u0085", "\u2028", "\u2029"], StringSplitOptions.None);
        _writer.AppendLine("/// <summary>");
        foreach (string line in lines)
        {
            _writer.AppendLine($"/// {CSharpEscaping.EscapeXmlDocComment(line)}");
        }

        _writer.AppendLine("/// </summary>");
    }

    public void EmitObsolete(IOpenApiSchema schema)
    {
        if (_options.EmitObsoleteAttribute && schema.Deprecated)
        {
            _writer.AppendLine($"[{FrameworkTypeNames.Obsolete}]");
        }
    }
}
