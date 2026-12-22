using OpenApiCodeGenerator.Cli;

namespace OpenApiCodeGenerator.Tests;

public class CliArgumentParserTests
{
    [Fact]
    public void Parse_NoArguments_RequestsUsageWithFailureExitCode()
    {
        CliParseResult result = CliArgumentParser.Parse([]);

        Assert.True(result.WriteUsage);
        Assert.Equal(1, result.ExitCode);
        Assert.Null(result.Invocation);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Parse_HelpArgument_RequestsUsageWithSuccessExitCode(string argument)
    {
        CliParseResult result = CliArgumentParser.Parse([argument]);

        Assert.True(result.WriteUsage);
        Assert.Equal(0, result.ExitCode);
    }

    [Theory]
    [InlineData("--version")]
    [InlineData("-v")]
    public void Parse_VersionArgument_RequestsVersionWithSuccessExitCode(string argument)
    {
        CliParseResult result = CliArgumentParser.Parse([argument]);

        Assert.True(result.WriteVersion);
        Assert.Equal(0, result.ExitCode);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public void Parse_HelpAsOutputOptionValue_IsNotTreatedAsHelp(string value)
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "-o", value]);

        Assert.False(result.WriteUsage);
        Assert.False(result.WriteVersion);
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal(value, result.Invocation.OutputPath);
    }

    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public void Parse_VersionAsOutputOptionValue_IsNotTreatedAsVersion(string value)
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "-o", value]);

        Assert.False(result.WriteUsage);
        Assert.False(result.WriteVersion);
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal(value, result.Invocation.OutputPath);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    [InlineData("-v")]
    [InlineData("--version")]
    public void Parse_HelpOrVersionAsInputOptionValue_IsTreatedAsPath(string value)
    {
        CliParseResult result = CliArgumentParser.Parse(["-i", value]);

        Assert.False(result.WriteUsage);
        Assert.False(result.WriteVersion);
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal(value, result.Invocation.InputPath);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    [InlineData("-v")]
    [InlineData("--version")]
    public void Parse_EndOfOptionsSeparator_TreatsHelpOrVersionAsPositionalInput(string value)
    {
        CliParseResult result = CliArgumentParser.Parse(["--", value]);

        Assert.False(result.WriteUsage);
        Assert.False(result.WriteVersion);
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal(value, result.Invocation.InputPath);
    }

    [Fact]
    public void Parse_EndOfOptionsSeparator_TreatsSubsequentTokensAsPositionalPaths()
    {
        CliParseResult result = CliArgumentParser.Parse(["--", "-h", "-v"]);

        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal("-h", result.Invocation.InputPath);
        Assert.Equal("-v", result.Invocation.OutputPath);
    }

    [Fact]
    public void Parse_PositionalArguments_CreatesInvocationWithDefaults()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "Models.cs"]);

        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal("spec.yaml", result.Invocation.InputPath);
        Assert.Equal("Models.cs", result.Invocation.OutputPath);
        GeneratorOptions options = result.Invocation.Options;
        Assert.Equal("GeneratedModels", options.Namespace);
        Assert.Null(options.ModelPrefix);
        Assert.True(options.GenerateDocComments);
        Assert.True(options.GenerateFileHeader);
        Assert.True(options.DefaultNonNullable);
        Assert.True(options.UseImmutableArrays);
        Assert.True(options.UseImmutableDictionaries);
        Assert.True(options.AddDefaultValuesToProperties);
        Assert.False(options.OmitJsonPropertyNameAttributes);
        Assert.False(options.InlinePrimitiveTypeAliases);
        Assert.True(options.EmitValidationAttributes);
        Assert.True(options.EmitObsoleteAttribute);
    }

    [Fact]
    public void Parse_AllOptions_PopulatesGeneratorOptions()
    {
        string[] arguments =
        [
            "--input", "spec.yaml",
            "--output", "Models.cs",
            "--namespace", "MyApp.Models",
            "--model-prefix", "Api",
            "--include-schema", "User",
            "--include-schema", "Address",
            "--no-doc-comments",
            "--no-header",
            "--no-default-non-nullable",
            "--no-add-default-values",
            "--mutable-arrays",
            "--mutable-dictionaries",
            "--omit-json-attributes",
            "--inline-type-aliases",
            "--no-validation-attributes",
            "--no-deprecated-attributes",
        ];

        CliParseResult result = CliArgumentParser.Parse(arguments);

        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        GeneratorOptions options = result.Invocation.Options;
        Assert.Equal("spec.yaml", result.Invocation.InputPath);
        Assert.Equal("Models.cs", result.Invocation.OutputPath);
        Assert.Equal("MyApp.Models", options.Namespace);
        Assert.Equal("Api", options.ModelPrefix);
        Assert.Equal(["User", "Address"], options.IncludeSchemas);
        Assert.False(options.GenerateDocComments);
        Assert.False(options.GenerateFileHeader);
        Assert.False(options.DefaultNonNullable);
        Assert.False(options.AddDefaultValuesToProperties);
        Assert.False(options.UseImmutableArrays);
        Assert.False(options.UseImmutableDictionaries);
        Assert.True(options.OmitJsonPropertyNameAttributes);
        Assert.True(options.InlinePrimitiveTypeAliases);
        Assert.False(options.EmitValidationAttributes);
        Assert.False(options.EmitObsoleteAttribute);
    }

    [Fact]
    public void Parse_ShortAliases_PopulateValues()
    {
        CliParseResult result = CliArgumentParser.Parse(["-i", "input.json", "-o", "Output.cs", "-n", "Models"]);

        Assert.NotNull(result.Invocation);
        Assert.Equal("input.json", result.Invocation.InputPath);
        Assert.Equal("Output.cs", result.Invocation.OutputPath);
        Assert.Equal("Models", result.Invocation.Options.Namespace);
    }

    [Fact]
    public void Parse_MissingOptionValue_ReturnsErrorWithUsageHint()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "--namespace"]);

        Assert.Equal(1, result.ExitCode);
        Assert.True(result.IncludeUsageHint);
        Assert.Equal("Error: Missing value for --namespace", result.ErrorMessage);
    }

    [Fact]
    public void Parse_MissingInput_ReturnsErrorWithUsageHint()
    {
        CliParseResult result = CliArgumentParser.Parse(["--no-header"]);

        Assert.Equal(1, result.ExitCode);
        Assert.True(result.IncludeUsageHint);
        Assert.Equal("Error: No input file specified.", result.ErrorMessage);
    }

    [Fact]
    public void Parse_TooManyPositionalArguments_ReturnsUnknownArgumentError()
    {
        CliParseResult result = CliArgumentParser.Parse(["input.yaml", "output.cs", "extra"]);

        Assert.Equal(1, result.ExitCode);
        Assert.False(result.IncludeUsageHint);
        Assert.Equal("Unknown argument: extra", result.ErrorMessage);
    }

    [Fact]
    public void Parse_InvalidNamespace_ReturnsValidationErrorWithoutUsageHint()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "--namespace", "Invalid-Namespace"]);

        Assert.Equal(1, result.ExitCode);
        Assert.False(result.IncludeUsageHint);
        Assert.NotNull(result.ErrorMessage);
        Assert.StartsWith("Error:", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_InvalidModelPrefix_ReturnsValidationError()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "--model-prefix", "1Invalid"]);

        Assert.Equal(1, result.ExitCode);
        Assert.False(result.IncludeUsageHint);
        Assert.NotNull(result.ErrorMessage);
        Assert.StartsWith("Error:", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_MissingIncludeSchemaValue_ReturnsErrorWithUsageHint()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "--include-schema"]);

        Assert.Equal(1, result.ExitCode);
        Assert.True(result.IncludeUsageHint);
        Assert.Equal("Error: Missing value for --include-schema", result.ErrorMessage);
    }

    [Fact]
    public void Parse_UnknownOptionBeforeInput_ReturnsUnknownOptionError()
    {
        CliParseResult result = CliArgumentParser.Parse(["--bogus", "spec.yaml"]);

        Assert.Equal(1, result.ExitCode);
        Assert.True(result.IncludeUsageHint);
        Assert.Equal("Error: Unknown option: --bogus", result.ErrorMessage);
        Assert.Null(result.Invocation);
    }

    [Fact]
    public void Parse_UnknownOptionAfterInput_ReturnsUnknownOptionError()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "--no-doc-coments"]);

        Assert.Equal(1, result.ExitCode);
        Assert.True(result.IncludeUsageHint);
        Assert.Equal("Error: Unknown option: --no-doc-coments", result.ErrorMessage);
        Assert.Null(result.Invocation);
    }

    [Fact]
    public void Parse_UnknownOptionAfterOutput_ReturnsUnknownOptionError()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "Models.cs", "--bogus"]);

        Assert.Equal(1, result.ExitCode);
        Assert.True(result.IncludeUsageHint);
        Assert.Equal("Error: Unknown option: --bogus", result.ErrorMessage);
        Assert.Null(result.Invocation);
    }

    [Fact]
    public void Parse_DashPrefixedOptionValue_IsConsumedAsValue()
    {
        CliParseResult result = CliArgumentParser.Parse(["spec.yaml", "-o", "-weird"]);

        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.Invocation);
        Assert.Equal("spec.yaml", result.Invocation.InputPath);
        Assert.Equal("-weird", result.Invocation.OutputPath);
    }
}
