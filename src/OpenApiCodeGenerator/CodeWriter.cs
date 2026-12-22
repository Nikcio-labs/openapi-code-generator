using System.Text;

namespace OpenApiCodeGenerator;

/// <summary>
/// Accumulates generated C# source with indentation and block formatting.
/// </summary>
internal sealed class CodeWriter
{
    private readonly StringBuilder _builder = new();
    private int _indent;

    public void Clear()
    {
        _builder.Clear();
        _indent = 0;
    }

    public void AppendLine(string? text = null)
    {
        if (text == null)
        {
            _builder.AppendLine();
            return;
        }

        _builder.Append(new string(' ', _indent * 4));
        _builder.AppendLine(text);
    }

    public void Append(string text)
    {
        _builder.Append(new string(' ', _indent * 4));
        _builder.Append(text);
    }

    public void AppendLineRaw(string text)
    {
        _builder.AppendLine(text);
    }

    public void AppendBlock(string prefix, Action writeBody)
    {
        foreach (string line in prefix.Split('\n'))
        {
            AppendLine(line.TrimEnd('\r'));
        }

        AppendLine("{");
        _indent++;
        try
        {
            writeBody();
        }
        finally
        {
            _indent--;
        }

        AppendLine("}");
    }

    public override string ToString()
    {
        return _builder.ToString();
    }
}
