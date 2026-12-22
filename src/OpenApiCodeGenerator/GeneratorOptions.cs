namespace OpenApiCodeGenerator;

/// <summary>
/// Options controlling C# code generation from OpenAPI schemas.
/// </summary>
public sealed class GeneratorOptions
{
    public string Namespace { get; init; } = "GeneratedModels";

    public string? ModelPrefix { get; init; }

    public bool GenerateDocComments { get; init; } = true;

    public bool GenerateFileHeader { get; init; } = true;

    public bool DefaultNonNullable { get; init; } = true;

    public bool UseImmutableArrays { get; init; } = true;

    public bool UseImmutableDictionaries { get; init; } = true;

    public bool AddDefaultValuesToProperties { get; init; } = true;

    public IReadOnlyCollection<string>? IncludeSchemas { get; init; }

    public bool OmitJsonPropertyNameAttributes { get; init; }

    public bool InlinePrimitiveTypeAliases { get; init; }

    public bool EmitValidationAttributes { get; init; } = true;

    public bool EmitObsoleteAttribute { get; init; } = true;

    /// <summary>
    /// Validates the configured options before generation starts.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when a configured option is not a valid C# identifier shape.</exception>
    public void Validate()
    {
        ValidateNamespace(Namespace);

        if (!string.IsNullOrEmpty(ModelPrefix))
        {
            NameHelper.ValidateTypeNamePrefix(ModelPrefix);
        }

        if (IncludeSchemas is { Count: > 0 } includedSchemas)
        {
            foreach (string schemaName in includedSchemas)
            {
                if (!string.IsNullOrWhiteSpace(schemaName))
                {
                    continue;
                }

                throw new ArgumentException("IncludeSchemas must not contain null or blank schema names.", nameof(IncludeSchemas));
            }
        }
    }

    private static void ValidateNamespace(string? namespaceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(namespaceName);

        string[] segments = namespaceName.Split('.');
        if (segments.Any(segment => string.IsNullOrWhiteSpace(segment)))
        {
            throw new ArgumentException("Namespace must use dot-separated C# identifiers without empty segments.", nameof(namespaceName));
        }

        foreach (string segment in segments)
        {
            if (!NameHelper.IsIdentifierStart(segment[0]))
            {
                throw new ArgumentException($"Namespace segment '{segment}' must start with a letter or underscore.", nameof(namespaceName));
            }

            if (segment.Any(ch => !NameHelper.IsIdentifierPart(ch)))
            {
                throw new ArgumentException($"Namespace segment '{segment}' must contain only letters, digits, or underscores.", nameof(namespaceName));
            }

            if (NameHelper.CSharpKeywords.Contains(segment))
            {
                throw new ArgumentException($"Namespace segment '{segment}' cannot be a C# keyword.", nameof(namespaceName));
            }
        }
    }
}
