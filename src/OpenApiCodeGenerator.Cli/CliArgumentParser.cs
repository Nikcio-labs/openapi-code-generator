using OpenApiCodeGenerator;

namespace OpenApiCodeGenerator.Cli;

internal sealed record CliInvocation(string InputPath, string? OutputPath, GeneratorOptions Options);

internal sealed class CliParseResult
{
    public int? ExitCode { get; init; }

    public bool WriteUsage { get; init; }

    public bool WriteVersion { get; init; }

    public string? ErrorMessage { get; init; }

    public bool IncludeUsageHint { get; init; }

    public CliInvocation? Invocation { get; init; }
}

/// <summary>
/// Parses command-line arguments into a validated CLI invocation.
/// </summary>
internal static class CliArgumentParser
{
    public const string Usage = """
        openapi-codegen - C# code generator for OpenAPI specifications

        USAGE:
            openapi-codegen [OPTIONS] <input> [output]
            openapi-codegen --input <file-or-url> --output <file>

        ARGUMENTS:
            <input>     Path or URL to an OpenAPI specification (JSON or YAML)
            [output]    Output file path (defaults to stdout)

        OPTIONS:
            -i, --input <path>          Input OpenAPI spec file or URL
            -o, --output <path>         Output C# file path
            -n, --namespace <name>      C# namespace (default: GeneratedModels)
                --model-prefix <prefix> Prefix every generated model type name
                --include-schema <name> Include only the named schema and its dependencies (repeatable)
                --no-doc-comments       Disable XML doc comment generation
                --no-header             Disable auto-generated file header
                --no-default-non-nullable  Don't treat defaults as non-nullable
                --no-add-default-values     Don't add default values from OpenAPI to properties
                --mutable-arrays        Use List<T> instead of IReadOnlyList<T>
                --mutable-dictionaries  Use Dictionary<K,V> instead of IReadOnlyDictionary<K,V>
                --omit-json-attributes  Skip [JsonPropertyName] on generated properties
                --inline-type-aliases   Inline primitive aliases instead of emitting wrapper types
                --no-validation-attributes  Skip validation attributes from OpenAPI constraints
                --no-deprecated-attributes  Skip [Obsolete] on deprecated schemas and properties
            -v, --version               Show version information
            -h, --help                  Show this help message

        EXAMPLES:
            openapi-codegen petstore.yaml -o Models.cs
            openapi-codegen https://petstore3.swagger.io/api/v3/openapi.json -o PetStore.cs -n MyApp.Models --model-prefix PetStore
            openapi-codegen spec.yaml -o Models.cs --include-schema User --include-schema Address
            openapi-codegen spec.yaml --mutable-arrays --mutable-dictionaries
            openapi-codegen spec.yaml --inline-type-aliases
        """;

    public static CliParseResult Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length == 0)
        {
            return new CliParseResult { ExitCode = 1, WriteUsage = true };
        }

        string? inputPath = null;
        string? outputPath = null;
        string namespaceName = "GeneratedModels";
        string? modelPrefix = null;
        bool docComments = true;
        bool fileHeader = true;
        bool defaultNonNullable = true;
        bool addDefaultValuesToProperties = true;
        bool immutableArrays = true;
        bool immutableDictionaries = true;
        var includeSchemas = new List<string>();
        bool omitJsonPropertyNameAttributes = false;
        bool inlinePrimitiveTypeAliases = false;
        bool emitValidationAttributes = true;
        bool emitObsoleteAttribute = true;
        bool endOfOptions = false;

        for (int i = 0; i < args.Length; i++)
        {
            try
            {
                if (!endOfOptions && args[i] == "--")
                {
                    endOfOptions = true;
                    continue;
                }

                if (endOfOptions)
                {
                    if (inputPath == null)
                    {
                        inputPath = args[i];
                    }
                    else if (outputPath == null)
                    {
                        outputPath = args[i];
                    }
                    else
                    {
                        return new CliParseResult
                        {
                            ExitCode = 1,
                            ErrorMessage = $"Unknown argument: {args[i]}",
                        };
                    }

                    continue;
                }

                switch (args[i])
                {
                    case "--help" or "-h":
                        return new CliParseResult { ExitCode = 0, WriteUsage = true };
                    case "--version" or "-v":
                        return new CliParseResult { ExitCode = 0, WriteVersion = true };
                    case "--input" or "-i":
                        inputPath = GetNextArg(args, ref i, "--input");
                        break;
                    case "--output" or "-o":
                        outputPath = GetNextArg(args, ref i, "--output");
                        break;
                    case "--namespace" or "-n":
                        namespaceName = GetNextArg(args, ref i, "--namespace");
                        break;
                    case "--model-prefix":
                        modelPrefix = GetNextArg(args, ref i, "--model-prefix");
                        break;
                    case "--include-schema":
                        includeSchemas.Add(GetNextArg(args, ref i, "--include-schema"));
                        break;
                    case "--no-doc-comments":
                        docComments = false;
                        break;
                    case "--no-header":
                        fileHeader = false;
                        break;
                    case "--no-default-non-nullable":
                        defaultNonNullable = false;
                        break;
                    case "--no-add-default-values":
                        addDefaultValuesToProperties = false;
                        break;
                    case "--mutable-arrays":
                        immutableArrays = false;
                        break;
                    case "--mutable-dictionaries":
                        immutableDictionaries = false;
                        break;
                    case "--omit-json-attributes":
                        omitJsonPropertyNameAttributes = true;
                        break;
                    case "--inline-type-aliases":
                        inlinePrimitiveTypeAliases = true;
                        break;
                    case "--no-validation-attributes":
                        emitValidationAttributes = false;
                        break;
                    case "--no-deprecated-attributes":
                        emitObsoleteAttribute = false;
                        break;
                    default:
                        if (args[i].StartsWith('-'))
                        {
                            return new CliParseResult
                            {
                                ExitCode = 1,
                                ErrorMessage = $"Error: Unknown option: {args[i]}",
                                IncludeUsageHint = true,
                            };
                        }

                        if (inputPath == null)
                        {
                            inputPath = args[i];
                        }
                        else if (outputPath == null)
                        {
                            outputPath = args[i];
                        }
                        else
                        {
                            return new CliParseResult
                            {
                                ExitCode = 1,
                                ErrorMessage = $"Unknown argument: {args[i]}",
                            };
                        }

                        break;
                }
            }
            catch (InvalidOperationException exception)
            {
                return new CliParseResult
                {
                    ExitCode = 1,
                    ErrorMessage = $"Error: {exception.Message}",
                    IncludeUsageHint = true,
                };
            }
        }

        if (inputPath == null)
        {
            return new CliParseResult
            {
                ExitCode = 1,
                ErrorMessage = "Error: No input file specified.",
                IncludeUsageHint = true,
            };
        }

        var options = new GeneratorOptions
        {
            Namespace = namespaceName,
            GenerateDocComments = docComments,
            GenerateFileHeader = fileHeader,
            ModelPrefix = modelPrefix,
            DefaultNonNullable = defaultNonNullable,
            UseImmutableArrays = immutableArrays,
            UseImmutableDictionaries = immutableDictionaries,
            AddDefaultValuesToProperties = addDefaultValuesToProperties,
            IncludeSchemas = includeSchemas,
            OmitJsonPropertyNameAttributes = omitJsonPropertyNameAttributes,
            InlinePrimitiveTypeAliases = inlinePrimitiveTypeAliases,
            EmitValidationAttributes = emitValidationAttributes,
            EmitObsoleteAttribute = emitObsoleteAttribute,
        };

        try
        {
            options.Validate();
        }
        catch (ArgumentException exception)
        {
            return new CliParseResult
            {
                ExitCode = 1,
                ErrorMessage = $"Error: {exception.Message}",
            };
        }

        return new CliParseResult
        {
            Invocation = new CliInvocation(inputPath, outputPath, options),
        };
    }

    private static string GetNextArg(string[] args, ref int index, string flag)
    {
        if (index + 1 >= args.Length)
        {
            throw new InvalidOperationException($"Missing value for {flag}");
        }

        return args[++index];
    }
}
