using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace OpenApiCodeGenerator;

/// <summary>
/// Main entry point for the C# code generator. Reads OpenAPI specifications
/// and produces C# source code with records, enums, and type aliases.
/// </summary>
public sealed class CSharpSchemaGenerator
{
    private readonly GeneratorOptions _options;

    public CSharpSchemaGenerator() : this(new GeneratorOptions()) { }

    public CSharpSchemaGenerator(GeneratorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        _options = options;
    }

    /// <summary>
    /// Generate C# code from an OpenAPI document provided as a <see cref="Stream"/>.
    /// Supports both JSON and YAML formats.
    /// </summary>
    public string GenerateFromStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var memStream = new MemoryStream();
        stream.CopyTo(memStream);
        memStream.Position = 0;

        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();

        ReadResult result = OpenApiDocument.Load(memStream, settings: settings);

        HandleDiagnostics(result);

        return GenerateParsedDocument(result);
    }

    /// <summary>
    /// Generate C# code from an OpenAPI specification provided as text.
    /// Supports both JSON and YAML formats.
    /// </summary>
    public string GenerateFromText(string openApiText)
    {
        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();

        ReadResult result = OpenApiDocument.Parse(openApiText, settings: settings);

        HandleDiagnostics(result);

        ArgumentNullException.ThrowIfNull(result.Document, "Failed to parse OpenAPI document.");

        return GenerateFromDocument(result.Document);
    }

    /// <summary>
    /// Generate C# code from an OpenAPI specification file (JSON or YAML).
    /// </summary>
    public string GenerateFromFile(string filePath)
    {
        using FileStream stream = File.OpenRead(filePath);
        return GenerateFromStream(stream);
    }

    /// <summary>
    /// Generate C# code from a parsed <see cref="OpenApiDocument"/>.
    /// </summary>
    public string GenerateFromDocument(OpenApiDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return GenerateFromSchemas(document.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>());
    }

    /// <summary>
    /// Generate C# code from a dictionary of named schemas.
    /// Useful for testing or when schemas are obtained independently.
    /// </summary>
    public string GenerateFromSchemas(IDictionary<string, IOpenApiSchema> schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);

        string[] nullSchemaNames =
        [
            .. schemas
                .Where(entry => entry.Value is null)
                .Select(entry => entry.Key)
                .OrderBy(name => name, StringComparer.Ordinal)
        ];

        if (nullSchemaNames.Length > 0)
        {
            string names = string.Join(", ", nullSchemaNames);
            throw new InvalidOperationException(
                $"OpenAPI specification contains unsupported schema(s) with no schema definition (for example boolean schemas): {names}");
        }

        IDictionary<string, IOpenApiSchema> selectedSchemas = SchemaSelector.Select(schemas, _options.IncludeSchemas);
        GenerationPlan plan = GenerationPlanner.Build(_options, selectedSchemas);
        var emitter = new CSharpCodeEmitter(plan);
        return emitter.Emit();
    }

    private string GenerateParsedDocument(ReadResult result)
    {
        if (result.Document is null)
        {
            throw new InvalidOperationException("Failed to parse OpenAPI document.");
        }

        return GenerateFromDocument(result.Document);
    }

    private static void HandleDiagnostics(ReadResult result)
    {
        if (result.Diagnostic?.Errors is { Count: > 0 } errors)
        {
            string messages = string.Join(Environment.NewLine,
                errors.Select(error => $"  - {error.Message}"));
            throw new InvalidOperationException($"OpenAPI specification has errors:{Environment.NewLine}{messages}");
        }
    }
}
