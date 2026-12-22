using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenApiCodeGenerator;

/// <summary>
/// Utilities for converting OpenAPI schema names into valid C# identifiers.
/// </summary>
internal static partial class NameHelper
{
    private const string UnknownTypeName = "UnknownType";
    private const string UnknownName = "Unknown";
    private static readonly ConcurrentDictionary<string, string> _validatedPrefixes = new();

    internal static HashSet<string> CSharpKeywords { get; } =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char",
        "checked", "class", "const", "continue", "decimal", "default", "delegate",
        "do", "double", "else", "enum", "event", "explicit", "extern", "false",
        "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit",
        "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
        "new", "null", "object", "operator", "out", "override", "params", "private",
        "protected", "public", "readonly", "record", "ref", "return", "sbyte",
        "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct",
        "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong",
        "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while"
    ];

    /// <summary>
    /// Convert an OpenAPI schema name to a valid C# type name (PascalCase)
    /// and optionally prepend a model prefix.
    /// </summary>
    public static string ToTypeName(string? schemaName, string? prefix)
    {
        if (string.IsNullOrWhiteSpace(schemaName))
        {
            return ApplyTypePrefix(UnknownTypeName, prefix);
        }

        if (schemaName.Contains('/', StringComparison.Ordinal))
        {
            schemaName = schemaName.Split('/')[^1];
        }

        string result = ToPascalCase(schemaName);
        result = InvalidIdentifierCharsRegex().Replace(result, "");

        if (result.Length == 0)
        {
            return ApplyTypePrefix(UnknownTypeName, prefix);
        }

        if (char.IsDigit(result[0]))
        {
            result = "_" + result;
        }

        return ApplyTypePrefix(EscapeKeyword(result), prefix);
    }

    /// <summary>
    /// Validates a model prefix before it is prepended to generated type names.
    /// </summary>
    public static string ValidateTypeNamePrefix(string prefix)
    {
        return _validatedPrefixes.GetOrAdd(prefix, validatedPrefix =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(validatedPrefix);

            if (!IsIdentifierStart(validatedPrefix[0]))
            {
                throw new ArgumentException("Model prefix must start with a letter or underscore.", nameof(prefix));
            }

            if (validatedPrefix.Any(ch => !IsIdentifierPart(ch)))
            {
                throw new ArgumentException("Model prefix must contain only letters, digits, or underscores.", nameof(prefix));
            }

            return validatedPrefix;
        });
    }

    /// <summary>
    /// Prepends a validated prefix to a generated type name.
    /// </summary>
    public static string ApplyTypePrefix(string typeName, string? prefix)
    {
        if (string.IsNullOrEmpty(prefix))
        {
            return typeName;
        }

        return ValidateTypeNamePrefix(prefix) + typeName;
    }

    private static readonly HashSet<string> _recordSynthesizedMemberNames =
    [
        "Clone",
        "Equals",
        "EqualityContract",
        "GetHashCode",
        "PrintMembers",
        "ToString"
    ];

    /// <summary>
    /// Convert an OpenAPI property name to a valid C# property name (PascalCase).
    /// </summary>
    /// <param name="propertyName">The original property name from the OpenAPI spec.</param>
    /// <param name="enclosingTypeName">The C# type name of the enclosing record/class, used to detect CS0542 collisions.</param>
    /// <param name="reservedNames">Additional member names that generated properties must not use.</param>
    public static string ToPropertyName(string propertyName, string? enclosingTypeName = null, IReadOnlySet<string>? reservedNames = null)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            return UnknownName;
        }

        string result = ToPascalCase(propertyName);
        result = InvalidIdentifierCharsRegex().Replace(result, "");

        if (result.Length == 0)
        {
            return UnknownName;
        }

        if (char.IsDigit(result[0]))
        {
            result = "_" + result;
        }

        result = EscapeKeyword(result);

        while (_recordSynthesizedMemberNames.Contains(result) ||
               (enclosingTypeName != null && result == enclosingTypeName) ||
               (reservedNames != null && reservedNames.Contains(result)))
        {
            result += "Value";
        }

        return result;
    }

    /// <summary>
    /// Convert an OpenAPI enum value to a valid C# enum member name.
    /// </summary>
    public static string ToEnumMemberName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return UnknownName;
        }

        string result = ToPascalCase(value);
        result = InvalidIdentifierCharsRegex().Replace(result, "");

        if (result.Length == 0)
        {
            return UnknownName;
        }

        if (char.IsDigit(result[0]))
        {
            result = "_" + result;
        }

        return EscapeKeyword(result);
    }

    /// <summary>
    /// Returns the JSON property name to use in <c>[JsonPropertyName]</c> attributes.
    /// Always returns the original name so JSON serialization uses the original casing.
    /// </summary>
    public static string? GetJsonPropertyName(string originalName, string propertyName)
    {
        return originalName;
    }

    private static string ToPascalCase(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        input = input.Replace("+", "Plus", StringComparison.Ordinal);
        input = LeadingMinusRegex().Replace(input, "Minus");

        string[] parts = [.. SplitWordsRegex().Split(input).Where(part => part.Length > 0)];

        if (parts.Length == 0)
        {
            return input;
        }

        return string.Concat(parts.Select(part =>
        {
            bool allUpper = part.All(char.IsUpper);
            string tail = allUpper ? LowercaseTail(part) : part[1..];
            return char.ToUpperInvariant(part[0]) + tail;
        }));
    }

    private static string LowercaseTail(string value)
    {
        if (value.Length <= 1)
        {
            return string.Empty;
        }

        char[] characters = value.ToCharArray(1, value.Length - 1);
        for (int i = 0; i < characters.Length; i++)
        {
            characters[i] = char.ToLowerInvariant(characters[i]);
        }

        return new string(characters);
    }

    /// <summary>
    /// Produces a differentiated C# name from an original name whose PascalCase form
    /// collides with another.
    /// </summary>
    /// <param name="originalName">The raw property/schema name from the OpenAPI spec.</param>
    /// <param name="basePascalName">The PascalCase name that collided.</param>
    /// <param name="existingNames">Already-used C# names; the result will not be in this set.</param>
    /// <returns>A unique, meaningful name that is not yet added to <paramref name="existingNames"/>.</returns>
    public static string ToDifferentiatedName(string originalName, string basePascalName, IReadOnlySet<string> existingNames)
    {
        string? expanded = ExpandSpecialPrefixes(originalName);
        if (expanded != null)
        {
            string candidate = ToPascalCase(expanded);
            candidate = InvalidIdentifierCharsRegex().Replace(candidate, "");
            if (candidate.Length > 0 && !existingNames.Contains(candidate) && candidate != basePascalName)
            {
                return EscapeKeyword(candidate);
            }
        }

        string fullyExpanded = ExpandAllSpecialCharacters(originalName);
        if (fullyExpanded != originalName)
        {
            string candidate = ToPascalCase(fullyExpanded);
            candidate = InvalidIdentifierCharsRegex().Replace(candidate, "");
            if (candidate.Length > 0 && !existingNames.Contains(candidate) && candidate != basePascalName)
            {
                return EscapeKeyword(candidate);
            }
        }

        string? styleSuffix = DetectNamingStyleSuffix(originalName);
        if (styleSuffix != null)
        {
            string candidate = basePascalName + styleSuffix;
            if (!existingNames.Contains(candidate))
            {
                return candidate;
            }
        }

        int suffix = 2;
        string fallback;
        do
        {
            fallback = basePascalName + suffix;
            suffix++;
        } while (existingNames.Contains(fallback));

        return fallback;
    }

    /// <summary>
    /// Computes a score for how naturally an original name maps to its PascalCase form.
    /// Lower scores mean the name is more natural.
    /// </summary>
    public static int NaturalnessScore(string originalName, string pascalName)
    {
        if (originalName == pascalName)
        {
            return 0;
        }

        if (string.Equals(originalName, pascalName, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        int specialCount = originalName.Count(ch => !char.IsLetterOrDigit(ch));
        if (specialCount > 0)
        {
            return 10 + specialCount;
        }

        return 2;
    }

    internal static bool IsIdentifierStart(char value)
    {
        return value == '_' || char.IsLetter(value);
    }

    internal static bool IsIdentifierPart(char value)
    {
        return value == '_' || char.IsLetterOrDigit(value);
    }

    private static string? ExpandSpecialPrefixes(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        var builder = new StringBuilder();
        int index = 0;
        bool anyExpanded = false;

        while (index < name.Length && !char.IsLetterOrDigit(name[index]))
        {
            string? word = CharToWord(name[index]);
            if (word != null)
            {
                builder.Append(word).Append(' ');
                anyExpanded = true;
            }

            index++;
        }

        if (!anyExpanded)
        {
            return null;
        }

        builder.Append(name[index..]);
        return builder.ToString();
    }

    private static string ExpandAllSpecialCharacters(string name)
    {
        var builder = new StringBuilder();
        foreach (char ch in name)
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
            }
            else
            {
                string? word = CharToWord(ch);
                if (word != null)
                {
                    builder.Append(' ').Append(word).Append(' ');
                }
                else
                {
                    builder.Append(' ');
                }
            }
        }

        return builder.ToString();
    }

    private static string? CharToWord(char ch)
    {
        return ch switch
        {
            '_' => "Underscore",
            '-' => "Dash",
            '.' => "Dot",
            '@' => "At",
            '#' => "Hash",
            '$' => "Dollar",
            '%' => "Percent",
            '&' => "And",
            '+' => "Plus",
            '~' => "Tilde",
            '!' => "Bang",
            '*' => "Star",
            '/' => "Slash",
            '\\' => "Backslash",
            ':' => "Colon",
            '^' => "Caret",
            '|' => "Pipe",
            _ => null
        };
    }

    private static string? DetectNamingStyleSuffix(string name)
    {
        if (name.Contains('_', StringComparison.Ordinal))
        {
            return "SnakeCase";
        }

        if (name.Contains('-', StringComparison.Ordinal))
        {
            return "KebabCase";
        }

        if (name.Contains('.', StringComparison.Ordinal))
        {
            return "DotNotation";
        }

        if (name.Length > 0 && char.IsLower(name[0]) && name.Any(char.IsUpper))
        {
            return "CamelCase";
        }

        if (name.Length > 0 && char.IsUpper(name[0]) && name.Any(char.IsLower))
        {
            return "PascalCase";
        }

        if (name.Length > 0 && name.All(ch => char.IsLower(ch) || !char.IsLetter(ch)))
        {
            return "Lowercase";
        }

        if (name.Length > 0 && name.All(ch => char.IsUpper(ch) || !char.IsLetter(ch)))
        {
            return "Uppercase";
        }

        return null;
    }

    private static string EscapeKeyword(string name)
    {
        return CSharpKeywords.Contains(name) ? "@" + name : name;
    }

    [GeneratedRegex(@"[^a-zA-Z0-9_]")]
    private static partial Regex InvalidIdentifierCharsRegex();

    [GeneratedRegex(@"[-_.\s]+|(?<=[a-z])(?=[A-Z])")]
    private static partial Regex SplitWordsRegex();

    [GeneratedRegex(@"(?:^|(?<=\s))-(?=\d)")]
    private static partial Regex LeadingMinusRegex();
}
