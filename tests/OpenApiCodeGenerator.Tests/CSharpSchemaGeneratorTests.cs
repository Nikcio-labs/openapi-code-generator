using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator.Tests;

/// <summary>
/// Integration tests for <see cref="CSharpSchemaGenerator"/> — testing end-to-end generation
/// from OpenAPI specification files (JSON fixtures).
/// </summary>
public class CSharpSchemaGeneratorTests
{
    private static string GetFixturePath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
    }

    private static async Task<string[]> GetSerializationLinesAsync(
        string generatedCode,
        string programSource,
        bool implicitUsings = true,
        bool treatWarningsAsErrors = false)
    {
        string tempRoot = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "TestResults",
            "GeneratedCodeSerialization",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(tempRoot);

        try
        {
            string generatedPath = Path.Combine(tempRoot, "Generated.cs");
            string programPath = Path.Combine(tempRoot, "Program.cs");
            string projectPath = Path.Combine(tempRoot, "SerializationHarness.csproj");

            await File.WriteAllTextAsync(generatedPath, generatedCode).ConfigureAwait(false);
            await File.WriteAllTextAsync(programPath, programSource).ConfigureAwait(false);
            await File.WriteAllTextAsync(projectPath, $$"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net10.0</TargetFramework>
                    <ImplicitUsings>{{(implicitUsings ? "enable" : "disable")}}</ImplicitUsings>
                    <Nullable>enable</Nullable>
                    <TreatWarningsAsErrors>{{(treatWarningsAsErrors ? "true" : "false")}}</TreatWarningsAsErrors>
                    <CodeAnalysisTreatWarningsAsErrors>{{(treatWarningsAsErrors ? "true" : "false")}}</CodeAnalysisTreatWarningsAsErrors>
                    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>
                  </PropertyGroup>
                </Project>
                """).ConfigureAwait(false);

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"run --project \"{projectPath}\" -v q --nologo",
                    WorkingDirectory = tempRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }
            };

            process.Start();

            Task<string> standardOutputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> standardErrorTask = process.StandardError.ReadToEndAsync();

            await Task.WhenAll(
                standardOutputTask,
                standardErrorTask,
                process.WaitForExitAsync()).ConfigureAwait(false);

            string standardOutput = await standardOutputTask.ConfigureAwait(false);
            string standardError = await standardErrorTask.ConfigureAwait(false);

            Assert.True(
                process.ExitCode == 0,
                $"Generated serialization harness failed with exit code {process.ExitCode}.{Environment.NewLine}STDOUT:{Environment.NewLine}{standardOutput}{Environment.NewLine}STDERR:{Environment.NewLine}{standardError}");

            return standardOutput
                .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static async Task AssertGeneratedCodeCompilesAsync(string generatedCode, bool implicitUsings, bool treatWarningsAsErrors = false)
    {
        string tempRoot = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "TestResults",
            "GeneratedCodeCompilation",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(tempRoot);

        try
        {
            string generatedPath = Path.Combine(tempRoot, "Generated.cs");
            string projectPath = Path.Combine(tempRoot, "CompilationHarness.csproj");

            await File.WriteAllTextAsync(generatedPath, generatedCode).ConfigureAwait(false);
            await File.WriteAllTextAsync(projectPath, $$"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <ImplicitUsings>{{(implicitUsings ? "enable" : "disable")}}</ImplicitUsings>
                    <Nullable>enable</Nullable>
                    <TreatWarningsAsErrors>{{(treatWarningsAsErrors ? "true" : "false")}}</TreatWarningsAsErrors>
                    <CodeAnalysisTreatWarningsAsErrors>{{(treatWarningsAsErrors ? "true" : "false")}}</CodeAnalysisTreatWarningsAsErrors>
                    <AnalysisMode>All</AnalysisMode>
                    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>
                  </PropertyGroup>
                </Project>
                """).ConfigureAwait(false);

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"build \"{projectPath}\" -v q --nologo",
                    WorkingDirectory = tempRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }
            };

            process.Start();

            Task<string> standardOutputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> standardErrorTask = process.StandardError.ReadToEndAsync();

            await Task.WhenAll(
                standardOutputTask,
                standardErrorTask,
                process.WaitForExitAsync()).ConfigureAwait(false);

            string standardOutput = await standardOutputTask.ConfigureAwait(false);
            string standardError = await standardErrorTask.ConfigureAwait(false);

            Assert.True(
                process.ExitCode == 0,
                $"Generated code failed to compile with ImplicitUsings={(implicitUsings ? "enable" : "disable")}, TreatWarningsAsErrors={(treatWarningsAsErrors ? "true" : "false")}.{Environment.NewLine}STDOUT:{Environment.NewLine}{standardOutput}{Environment.NewLine}STDERR:{Environment.NewLine}{standardError}");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    #region Comprehensive API Fixture

    [Fact]
    public void Generate_ComprehensiveApi_DoesNotThrow()
    {
        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public void Generate_ComprehensiveApi_ContainsAllSchemas()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "ComprehensiveApi"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public partial record User", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Address", result, StringComparison.Ordinal);
        Assert.Contains("public partial record PaginatedResponse", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ErrorResponse", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ValidationError", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Circle", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Rectangle", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Triangle", result, StringComparison.Ordinal);
        Assert.Contains("public partial record EmailNotification", result, StringComparison.Ordinal);
        Assert.Contains("public partial record SmsNotification", result, StringComparison.Ordinal);
        Assert.Contains("public partial record FileUpload", result, StringComparison.Ordinal);
        Assert.Contains("public partial record NullableFields", result, StringComparison.Ordinal);
        Assert.Contains("public partial record StringFormats", result, StringComparison.Ordinal);
        Assert.Contains("public partial record NumericTypes", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ArrayTypes", result, StringComparison.Ordinal);
        Assert.Contains("public partial record DictionaryTypes", result, StringComparison.Ordinal);

        Assert.Contains("public enum UserStatus", result, StringComparison.Ordinal);
        Assert.Contains("public enum Priority", result, StringComparison.Ordinal);
        Assert.Contains("public enum HttpStatusCode", result, StringComparison.Ordinal);

        Assert.Contains("public partial record Cat : Pet", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Dog : Pet", result, StringComparison.Ordinal);

        Assert.Contains("public abstract partial record Shape", result, StringComparison.Ordinal);

        Assert.Contains("namespace ComprehensiveApi;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_RequiredProperties_MarkedCorrectly()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public required int Id { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required string Name { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required string Email { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public int? Age { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_NullableFieldsSchema_HandledCorrectly()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public required string? RequiredNullable { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public required string RequiredNonNullable { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_WithOmitJsonPropertyNameAttributes_UsesSerializerNamingPolicy()
    {
        const string openApi = """
            {
              "openapi": "3.0.1",
              "info": {
                "title": "Test",
                "version": "1.0.0"
              },
              "paths": {},
              "components": {
                "schemas": {
                  "User": {
                    "type": "object",
                    "properties": {
                      "firstName": { "type": "string" },
                      "email": { "type": "string" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test",
            OmitJsonPropertyNameAttributes = true
        });

        string result = generator.GenerateFromStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(openApi)));

        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(", result, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(
            result,
            """
            using System.Text.Json;
            using Test;

            var user = new User
            {
                FirstName = "Ada",
                Email = "ada@example.com"
            };

            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            Console.WriteLine(JsonSerializer.Serialize(user, options));
            """
        );

        Assert.Contains("""{"firstName":"Ada","email":"ada@example.com"}""", lines);
    }

    [Fact]
    public void Generate_ComprehensiveApi_StringFormats_MappedCorrectly()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public required global::System.DateTimeOffset DateTime { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.DateOnly Date { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Guid Uuid { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Uri Uri { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_NumericTypes_MappedCorrectly()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public required int Int32Value { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required long Int64Value { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required float FloatValue { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required double DoubleValue { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_ArrayTypes_MappedCorrectly()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyList<string> StringArray { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyList<int> IntArray { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_EnumStringValues_Generated()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(global::System.Text.Json.Serialization.JsonStringEnumConverter<UserStatus>))]", result, StringComparison.Ordinal);
        Assert.Contains("public enum UserStatus", result, StringComparison.Ordinal);
        Assert.Contains("Active", result, StringComparison.Ordinal);
        Assert.Contains("Inactive", result, StringComparison.Ordinal);
        Assert.Contains("Banned", result, StringComparison.Ordinal);
        Assert.Contains("Pending", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_ShapeDiscriminator_Generated()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public abstract partial record Shape", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Circle : Shape", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Rectangle : Shape", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Triangle : Shape", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Rectangle), \"rectangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Triangle), \"triangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"shapeType\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"shapeType\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_DiscriminatorWithQuotedLiterals_CompilesSuccessfully()
    {
        string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "T", "version": "1" },
              "components": {
                "schemas": {
                  "Circle": {
                    "type": "object",
                    "required": ["kind\"Name"],
                    "properties": {
                      "radius": { "type": "number" },
                      "kind\"Name": { "type": "string" }
                    }
                  },
                  "Rectangle": {
                    "type": "object",
                    "required": ["kind\"Name"],
                    "properties": {
                      "width": { "type": "number" },
                      "kind\"Name": { "type": "string" }
                    }
                  },
                  "Shape": {
                    "oneOf": [
                      { "$ref": "#/components/schemas/Circle" },
                      { "$ref": "#/components/schemas/Rectangle" }
                    ],
                    "discriminator": {
                      "propertyName": "kind\"Name",
                      "mapping": {
                        "circle\"kind": "#/components/schemas/Circle",
                        "rectangle": "#/components/schemas/Rectangle"
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\\\"kind\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Rectangle), \"rectangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\\\"Name\")]", result, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
    }

    [Fact]
    public async Task Generate_DiscriminatorWithBackslashAndNewlineLiterals_CompilesSuccessfully()
    {
        string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "T", "version": "1" },
              "components": {
                "schemas": {
                  "Circle": {
                    "type": "object",
                    "required": ["kind\\Name\nLine"],
                    "properties": {
                      "radius": { "type": "number" },
                      "kind\\Name\nLine": { "type": "string" }
                    }
                  },
                  "Rectangle": {
                    "type": "object",
                    "required": ["kind\\Name\nLine"],
                    "properties": {
                      "width": { "type": "number" },
                      "kind\\Name\nLine": { "type": "string" }
                    }
                  },
                  "Shape": {
                    "oneOf": [
                      { "$ref": "#/components/schemas/Circle" },
                      { "$ref": "#/components/schemas/Rectangle" }
                    ],
                    "discriminator": {
                      "propertyName": "kind\\Name\nLine",
                      "mapping": {
                        "circle\\kind\nnew": "#/components/schemas/Circle",
                        "rectangle": "#/components/schemas/Rectangle"
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\\\\kind\\nnew\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Rectangle), \"rectangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\\\\Name\\nLine\")]", result, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
    }

    [Fact]
    public void Generate_ComprehensiveApi_TypeAlias_Generated()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedTypeAliasJsonConverter<ObjectId, global::System.Guid>))]", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct ObjectId(global::System.Guid Value) : IOpenApiGeneratedTypeAlias<ObjectId, global::System.Guid>", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_FromText_TypeAliasWrapper_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Alias Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "AlertCreatedAt": {
                                        "type": "string",
                                        "format": "date-time"
                                    },
                                    "Alert": {
                                        "type": "object",
                                        "required": ["createdAt"],
                                        "properties": {
                                            "createdAt": {
                                                "$ref": "#/components/schemas/AlertCreatedAt"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Alert? alert = JsonSerializer.Deserialize<Alert>("{\"createdAt\":\"2024-01-02T03:04:05Z\"}");
                Console.WriteLine(alert?.CreatedAt.Value.ToString("O"));
                Console.WriteLine(JsonSerializer.Serialize(alert));
                """);

        Assert.Equal("2024-01-02T03:04:05.0000000+00:00", lines[^2]);
        Assert.Equal("{\"createdAt\":\"2024-01-02T03:04:05+00:00\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_AllOfReferencingPrimitiveTypeAliasOrEnum_CompilesWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Id": { "type": "string", "format": "uuid" },
                                    "ConstrainedId": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Id" },
                                            { "type": "string", "minLength": 5 }
                                        ]
                                    },
                                    "Status": { "type": "string", "enum": ["a", "b"] },
                                    "StatusAlias": { "allOf": [{ "$ref": "#/components/schemas/Status" }] }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.DoesNotContain("ConstrainedId : Id", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("StatusAlias : Status", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct ConstrainedId(global::System.Guid Value)", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct StatusAlias(Status Value)", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_AllOfReferencingPrimitiveTypeAliasOrEnum_WithInlinePrimitiveTypeAliases_CompilesWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Id": { "type": "string", "format": "uuid" },
                                    "ConstrainedId": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Id" },
                                            { "type": "string", "minLength": 5 }
                                        ]
                                    },
                                    "Status": { "type": "string", "enum": ["a", "b"] },
                                    "StatusAlias": { "allOf": [{ "$ref": "#/components/schemas/Status" }] }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            InlinePrimitiveTypeAliases = true
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.DoesNotContain("ConstrainedId : Id", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("StatusAlias : Status", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("record struct Id", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("record struct ConstrainedId", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("record struct StatusAlias", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_AllOfPrimitiveAliasAndEnumReferences_WithInlinePrimitiveTypeAliases_ResolvesUnderlyingTypes()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Id": { "type": "string", "format": "uuid" },
                                    "ConstrainedId": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Id" },
                                            { "type": "string", "minLength": 5 }
                                        ]
                                    },
                                    "Status": { "type": "string", "enum": ["a", "b"] },
                                    "StatusAlias": { "allOf": [{ "$ref": "#/components/schemas/Status" }] },
                                    "Holder": {
                                        "type": "object",
                                        "required": ["id", "status"],
                                        "properties": {
                                            "id": { "$ref": "#/components/schemas/ConstrainedId" },
                                            "status": { "$ref": "#/components/schemas/StatusAlias" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            InlinePrimitiveTypeAliases = true
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public required global::System.Guid Id { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required Status Status { get; init; }", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_AllOfReferencingPrimitiveTypeAliasOrEnum_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Id": { "type": "string", "format": "uuid" },
                                    "ConstrainedId": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Id" },
                                            { "type": "string", "minLength": 5 }
                                        ]
                                    },
                                    "Status": { "type": "string", "enum": ["a", "b"] },
                                    "StatusAlias": { "allOf": [{ "$ref": "#/components/schemas/Status" }] }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                ConstrainedId constrainedId = JsonSerializer.Deserialize<ConstrainedId>("\"123e4567-e89b-12d3-a456-426614174000\"");
                StatusAlias statusAlias = JsonSerializer.Deserialize<StatusAlias>("\"a\"");
                Console.WriteLine(constrainedId.Value);
                Console.WriteLine(statusAlias.Value);
                Console.WriteLine(JsonSerializer.Serialize(constrainedId));
                Console.WriteLine(JsonSerializer.Serialize(statusAlias));
                """);

        Assert.Equal("123e4567-e89b-12d3-a456-426614174000", lines[^4]);
        Assert.Equal("A", lines[^3]);
        Assert.Equal("\"123e4567-e89b-12d3-a456-426614174000\"", lines[^2]);
        Assert.Equal("\"a\"", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_StringTypeAlias_RootNull_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Nullable Alias Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Tag": {
                                        "type": "string"
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Tag tag = JsonSerializer.Deserialize<Tag>("null");
                Console.WriteLine(tag.Value is null ? "<null>" : tag.Value);
                Console.WriteLine(JsonSerializer.Serialize(tag));
                """);

        Assert.Equal("<null>", lines[^2]);
        Assert.Equal("null", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_RecordAndEnum_RoundTripWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Record Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "UserStatus": {
                                        "type": "string",
                                        "enum": ["active", "inactive"]
                                    },
                                    "User": {
                                        "type": "object",
                                        "required": ["id", "name", "status"],
                                        "properties": {
                                            "id": { "type": "integer", "format": "int32" },
                                            "name": { "type": "string" },
                                            "status": { "$ref": "#/components/schemas/UserStatus" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                User? user = JsonSerializer.Deserialize<User>("{\"id\":7,\"name\":\"Ada\",\"status\":\"active\"}");
                Console.WriteLine($"{user?.Id}|{user?.Name}|{user?.Status}");
                Console.WriteLine(JsonSerializer.Serialize(user));
                """);

        Assert.Equal("7|Ada|Active", lines[^2]);
        Assert.Equal("{\"id\":7,\"name\":\"Ada\",\"status\":\"active\"}", lines[^1]);
    }

    [Fact]
    public void Generate_FromText_ReferencedEnumWithMatchingPropertyName_EmitsReferencedEnumOnce()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "Referenced Enum Test", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "MessageType": {
                    "type": "string",
                    "enum": ["info", "warning", "error"]
                  },
                  "SystemMessage": {
                    "type": "object",
                    "required": ["messageType"],
                    "properties": {
                      "messageType": { "$ref": "#/components/schemas/MessageType" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Equal(1, generatedCode.Split("public enum MessageType", StringSplitOptions.None).Length - 1);
        Assert.DoesNotContain("public enum MessageType2", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required MessageType MessageType { get; init; }", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_FromText_StringEnumWithoutType_InfersStringEnum()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "Typeless Enum Test", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "MessageType": {
                    "enum": ["info", "warning", "error"]
                  },
                  "SystemMessage": {
                    "type": "object",
                    "required": ["messageType"],
                    "properties": {
                      "messageType": { "$ref": "#/components/schemas/MessageType" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(global::System.Text.Json.Serialization.JsonStringEnumConverter<MessageType>))]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public enum MessageType", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"info\")]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required MessageType MessageType { get; init; }", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_FromText_IntegerEnumWithoutType_InfersIntegerEnum()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "Typeless Integer Enum Test", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "HttpStatusCode": {
                    "enum": [200, 404, 500]
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public enum HttpStatusCode", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public enum HttpStatusCode :", generatedCode, StringComparison.Ordinal);
        Assert.Contains("_200 = 200", generatedCode, StringComparison.Ordinal);
        Assert.Contains("_404 = 404", generatedCode, StringComparison.Ordinal);
        Assert.Contains("_500 = 500", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_FromText_Int64IntegerEnumOutsideIntRange_Compiles()
    {
        const string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "T", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "BigEnum": {
                    "type": "integer",
                    "format": "int64",
                    "enum": [2147483648]
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public enum BigEnum : long", generatedCode, StringComparison.Ordinal);
        Assert.Contains("_2147483648 = 2147483648", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true);
    }

    [Fact]
    public async Task Generate_FromText_Int64AndOutOfIntEnums_Compile()
    {
        const string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "T", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "NegativeEnum": {
                    "type": "integer",
                    "format": "int64",
                    "enum": [-2147483649]
                  },
                  "NoFormatEnum": {
                    "type": "integer",
                    "enum": [2147483648, -2147483649]
                  },
                  "Container": {
                    "type": "object",
                    "properties": {
                      "BigValue": {
                        "type": "integer",
                        "format": "int64",
                        "enum": [2147483648]
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public enum NegativeEnum : long", generatedCode, StringComparison.Ordinal);
        Assert.Contains("Minus2147483649 = -2147483649", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public enum NoFormatEnum : long", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public enum BigValue : long", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true);
    }

    [Fact]
    public async Task Generate_FromText_IntegerEnumDefault_CompilesAndRoundTrips()
    {
        const string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "T", "version": "1.0.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "Config": {
                    "type": "object",
                    "properties": {
                      "level": { "type": "integer", "enum": [1, 2], "default": 1 }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public Level? Level { get; init; } = (Level)1;", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("= 1;", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                var config = new Config();
                Console.WriteLine((int)(config.Level ?? 0));
                Console.WriteLine(JsonSerializer.Serialize(config));
                Config? deserialized = JsonSerializer.Deserialize<Config>("{\"level\":2}");
                Console.WriteLine((int)(deserialized?.Level ?? 0));
                """);

        Assert.Equal("1", lines[^3]);
        Assert.Equal("{\"level\":1}", lines[^2]);
        Assert.Equal("2", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_PropertyNameWithBackslash_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Escaped Property Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Payload": {
                                        "type": "object",
                                        "required": ["bad\\q"],
                                        "properties": {
                                            "bad\\q": { "type": "string" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Payload? payload = JsonSerializer.Deserialize<Payload>("{\"bad\\\\q\":\"hello\"}");
                Console.WriteLine(payload?.Badq);
                Console.WriteLine(JsonSerializer.Serialize(payload));
                """);

        Assert.Equal("hello", lines[^2]);
        Assert.Equal("{\"bad\\\\q\":\"hello\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_EnumValueWithBackslash_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Escaped Enum Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Status": {
                                        "type": "string",
                                        "enum": ["bad\\q"]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Status value = JsonSerializer.Deserialize<Status>("\"bad\\\\q\"");
                Console.WriteLine(value);
                Console.WriteLine(JsonSerializer.Serialize(value));
                """);

        Assert.Equal("Badq", lines[^2]);
        Assert.Equal("\"bad\\\\q\"", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_StringDefaultWithBackslash_PreservesDefaultValue()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Escaped Default Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Payload": {
                                        "type": "object",
                                        "properties": {
                                            "content": {
                                                "type": "string",
                                                "default": "bad\\q"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                var payload = new Payload();
                Console.WriteLine(payload.Content);
                Console.WriteLine(JsonSerializer.Serialize(payload));
                """);

        Assert.Equal("bad\\q", lines[^2]);
        Assert.Equal("{\"content\":\"bad\\\\q\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_BinaryTypeAlias_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Binary Alias Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "FileContent": {
                                        "type": "string",
                                        "format": "binary"
                                    },
                                    "Attachment": {
                                        "type": "object",
                                        "required": ["content"],
                                        "properties": {
                                            "content": {
                                                "$ref": "#/components/schemas/FileContent"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using GeneratedModels;

            Attachment? attachment = JsonSerializer.Deserialize<Attachment>("{\"content\":\"aGVsbG8=\"}");
            using var reader = new StreamReader(attachment!.Content.Value, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            Console.WriteLine(reader.ReadToEnd());
            Console.WriteLine(JsonSerializer.Serialize(attachment));
            """);

        Assert.Equal("hello", lines[^2]);
        Assert.Equal("{\"content\":\"aGVsbG8=\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_BinaryTypeAlias_RootNull_DeserializesAsEmptyStream()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Binary Alias Null Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "FileContent": {
                                        "type": "string",
                                        "format": "binary"
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            FileContent content = JsonSerializer.Deserialize<FileContent>("null");
            Console.WriteLine(content.Value.GetType().Name);
            Console.WriteLine(content.Value.Length);
            Console.WriteLine(JsonSerializer.Serialize(content));
            """);

        Assert.Equal("MemoryStream", lines[^3]);
        Assert.Equal("0", lines[^2]);
        Assert.Equal("\"\"", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromSchemas_NullableBinaryTypeAlias_RoundTripsWithSystemTextJsonDefaults()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["NullableFileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
                Format = "binary"
            },
            ["Attachment"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "content" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["content"] = new OpenApiSchemaReference("NullableFileContent")
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromSchemas(schemas);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using GeneratedModels;

            Attachment? attachment = JsonSerializer.Deserialize<Attachment>("{\"content\":\"aGVsbG8=\"}");
            using var reader = new StreamReader(attachment!.Content.Value!, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            Console.WriteLine(reader.ReadToEnd());
            Console.WriteLine(JsonSerializer.Serialize(attachment));
            """);

        Assert.Equal("hello", lines[^2]);
        Assert.Equal("{\"content\":\"aGVsbG8=\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromSchemas_NullableBinaryTypeAlias_RoundTripsNullWithSystemTextJsonDefaults()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["NullableFileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
                Format = "binary"
            },
            ["Attachment"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["content"] = new OpenApiSchemaReference("NullableFileContent")
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromSchemas(schemas);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            Attachment? attachment = JsonSerializer.Deserialize<Attachment>("{\"content\":null}");
            Console.WriteLine(attachment?.Content is null ? "<null>" : "<value>");
            Console.WriteLine(JsonSerializer.Serialize(attachment));
            """);

        Assert.Equal("<null>", lines[^2]);
        Assert.Equal("{\"content\":null}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromSchemas_NullableAndNonNullableBinaryTypeAliases_CompileWithWarningsAsErrors()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["NullableFileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
                Format = "binary"
            },
            ["FileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "binary"
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromSchemas(schemas);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_BinaryStreamArray_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Holder": {
                                        "type": "object",
                                        "properties": {
                                            "files": {
                                                "type": "array",
                                                "items": { "type": "string", "format": "binary" }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("using System.IO;", generatedCode, StringComparison.Ordinal);
        Assert.Contains("using System.Text.Json;", generatedCode, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory : global::System.Text.Json.Serialization.JsonConverterFactory", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>? Files { get; init; }", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System;
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using GeneratedModels;

            Holder? holder = JsonSerializer.Deserialize<Holder>("{\"files\":[\"aGVsbG8=\"]}");
            using var reader = new StreamReader(holder!.Files![0], Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            Console.WriteLine(reader.ReadToEnd());
            Console.WriteLine(JsonSerializer.Serialize(holder));
            """, implicitUsings: false, treatWarningsAsErrors: true);

        Assert.Equal("hello", lines[^2]);
        Assert.Equal("{\"files\":[\"aGVsbG8=\"]}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_BinaryStreamDictionaryAndNestedCollections_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Holder": {
                                        "type": "object",
                                        "properties": {
                                            "dict": {
                                                "type": "object",
                                                "additionalProperties": { "type": "string", "format": "binary" }
                                            },
                                            "matrix": {
                                                "type": "array",
                                                "items": {
                                                    "type": "array",
                                                    "items": { "type": "string", "format": "binary" }
                                                }
                                            },
                                            "nested": {
                                                "type": "array",
                                                "items": {
                                                    "type": "object",
                                                    "additionalProperties": {
                                                        "type": "array",
                                                        "items": { "type": "string", "format": "binary" }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public global::System.Collections.Generic.IReadOnlyDictionary<string, global::System.IO.Stream>? Dict { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>>? Matrix { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.Collections.Generic.IReadOnlyDictionary<string, global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>>>? Nested { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System;
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using GeneratedModels;

            static string ReadStream(Stream stream)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
                return reader.ReadToEnd();
            }

            Holder? holder = JsonSerializer.Deserialize<Holder>("{\"dict\":{\"a\":\"aGVsbG8=\"},\"matrix\":[[\"d29ybGQ=\"]],\"nested\":[{\"x\":[\"IQ==\"]}]}");
            Console.WriteLine(ReadStream(holder!.Dict!["a"]));
            Console.WriteLine(ReadStream(holder.Matrix![0][0]));
            Console.WriteLine(ReadStream(holder.Nested![0]["x"][0]));
            Console.WriteLine(JsonSerializer.Serialize(holder));
            """, implicitUsings: false, treatWarningsAsErrors: true);

        Assert.Equal("hello", lines[^4]);
        Assert.Equal("world", lines[^3]);
        Assert.Equal("!", lines[^2]);
        Assert.Equal("{\"dict\":{\"a\":\"aGVsbG8=\"},\"matrix\":[[\"d29ybGQ=\"]],\"nested\":[{\"x\":[\"IQ==\"]}]}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_BinaryStreamMutableCollections_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Holder": {
                                        "type": "object",
                                        "properties": {
                                            "files": {
                                                "type": "array",
                                                "items": { "type": "string", "format": "binary" }
                                            },
                                            "lookup": {
                                                "type": "object",
                                                "additionalProperties": { "type": "string", "format": "binary" }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            UseImmutableArrays = false,
            UseImmutableDictionaries = false
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public global::System.Collections.Generic.List<global::System.IO.Stream>? Files { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.Dictionary<string, global::System.IO.Stream>? Lookup { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System;
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using GeneratedModels;

            static string ReadStream(Stream stream)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
                return reader.ReadToEnd();
            }

            Holder? holder = JsonSerializer.Deserialize<Holder>("{\"files\":[\"aGVsbG8=\"],\"lookup\":{\"key\":\"d29ybGQ=\"}}");
            Console.WriteLine(ReadStream(holder!.Files![0]));
            Console.WriteLine(ReadStream(holder.Lookup!["key"]));
            Console.WriteLine(JsonSerializer.Serialize(holder));
            """, implicitUsings: false, treatWarningsAsErrors: true);

        Assert.Equal("hello", lines[^3]);
        Assert.Equal("world", lines[^2]);
        Assert.Equal("{\"files\":[\"aGVsbG8=\"],\"lookup\":{\"key\":\"d29ybGQ=\"}}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_BinaryStreamInlineAliasArray_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "FileContent": {
                                        "type": "string",
                                        "format": "binary"
                                    },
                                    "Holder": {
                                        "type": "object",
                                        "properties": {
                                            "files": {
                                                "type": "array",
                                                "items": { "$ref": "#/components/schemas/FileContent" }
                                            },
                                            "direct": { "$ref": "#/components/schemas/FileContent" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            InlinePrimitiveTypeAliases = true
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.DoesNotContain("record struct FileContent", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>? Files { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamJsonConverter))]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System;
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using GeneratedModels;

            static string ReadStream(Stream stream)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
                return reader.ReadToEnd();
            }

            Holder? holder = JsonSerializer.Deserialize<Holder>("{\"files\":[\"aGVsbG8=\"],\"direct\":\"d29ybGQ=\"}");
            Console.WriteLine(ReadStream(holder!.Files![0]));
            Console.WriteLine(ReadStream(holder.Direct!));
            Console.WriteLine(JsonSerializer.Serialize(holder));
            """, implicitUsings: false, treatWarningsAsErrors: true);

        Assert.Equal("hello", lines[^3]);
        Assert.Equal("world", lines[^2]);
        Assert.Equal("{\"files\":[\"aGVsbG8=\"],\"direct\":\"d29ybGQ=\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_BinaryStreamAdditionalProperties_CompilesWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Holder": {
                                        "type": "object",
                                        "required": ["name"],
                                        "properties": {
                                            "name": { "type": "string" }
                                        },
                                        "additionalProperties": {
                                            "type": "array",
                                            "items": { "type": "string", "format": "binary" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonExtensionData]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyDictionary<string, global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>>? AdditionalProperties { get; init; }", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromSchemas_WithIncludedSchemas_EmitsRequestedSchemasAndDependencies()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Pet"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Cat"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchemaReference("Pet"),
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["lives"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                        }
                    }
                ]
            },
            ["Address"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["city"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            IncludeSchemas = ["Cat"]
        });

        string generatedCode = generator.GenerateFromSchemas(schemas);

        Assert.Contains("public partial record Pet", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Cat : Pet", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public partial record Address", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true);
    }

    [Fact]
    public async Task Generate_FromSchemas_WithIncludedSchemas_EmitsPropertyReferenceDependencies()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["address"] = new OpenApiSchemaReference("Address")
                }
            },
            ["Address"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["city"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Scope"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Product"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            IncludeSchemas = ["User", "Scope"]
        });

        string generatedCode = generator.GenerateFromSchemas(schemas);

        Assert.Contains("public partial record User", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Address", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Scope", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public partial record Product", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true);
    }

    [Fact]
    public void Generate_FromSchemas_WithUnknownIncludedSchema_ThrowsClearError()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            IncludeSchemas = ["MissingSchema"]
        });

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateFromSchemas(schemas));

        Assert.Contains("IncludeSchemas references schema(s) not found in the provided schemas", exception.Message, StringComparison.Ordinal);
        Assert.Contains("MissingSchema", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_FromText_NullableDirectBinaryStreamProperty_RoundTripsNullWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Binary Property Null Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Attachment": {
                                        "type": "object",
                                        "properties": {
                                            "content": {
                                                "type": "string",
                                                "format": "binary",
                                                "nullable": true
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            Attachment? attachment = JsonSerializer.Deserialize<Attachment>("{\"content\":null}");
            Console.WriteLine(attachment?.Content is null ? "<null>" : "<value>");
            Console.WriteLine(JsonSerializer.Serialize(attachment));
            """);

        Assert.Equal("<null>", lines[^2]);
        Assert.Equal("{\"content\":null}", lines[^1]);
    }

    [Fact]
    public async Task Generate_ComprehensiveApi_AllOfDerivedRecord_RoundTripsWithSystemTextJsonDefaults()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Cat? cat = JsonSerializer.Deserialize<Cat>("{\"name\":\"Milo\",\"petType\":\"cat\",\"indoor\":true,\"declawed\":false}");
                Console.WriteLine($"{cat?.Name}|{cat?.PetType}|{cat?.Indoor}|{cat?.Declawed}");
                Console.WriteLine(JsonSerializer.Serialize(cat));
                """);

        Assert.Equal("Milo|cat|True|False", lines[^2]);
        Assert.Equal("{\"indoor\":true,\"declawed\":false,\"name\":\"Milo\",\"petType\":\"cat\"}", lines[^1]);
    }

    [Fact]
    public async Task Generate_ComprehensiveApi_OneOfDiscriminatedUnion_DefaultSystemTextJsonRoundTripsDerivedType()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));
        Assert.Contains("public partial record Circle : Shape", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System;
                using System.Text.Json;
                using GeneratedModels;

                Shape? shape = JsonSerializer.Deserialize<Shape>("{\"shapeType\":\"circle\",\"radius\":2.5}");
                Console.WriteLine(shape?.GetType().Name ?? "<null>");
                Console.WriteLine((shape as Circle)?.Radius);
                Console.WriteLine(JsonSerializer.Serialize(shape));
                """);

        Assert.Equal("Circle", lines[^3]);
        Assert.Equal("2.5", lines[^2]);
        Assert.Equal("{\"shapeType\":\"circle\",\"radius\":2.5}", lines[^1]);
    }

    [Fact]
    public async Task Generate_ComprehensiveApi_AnyOfUnion_DefaultSystemTextJsonRoundTripsConcreteVariant()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));
        Assert.Contains("public partial record EmailNotification : NotificationPreference", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(EmailNotification)", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System;
                using System.Text.Json;
                using GeneratedModels;

                NotificationPreference preference = new EmailNotification { EmailAddress = "ada@example.com", HtmlFormat = true };
                Console.WriteLine(preference is EmailNotification);
                EmailNotification? email = JsonSerializer.Deserialize<EmailNotification>("{\"emailAddress\":\"ada@example.com\",\"htmlFormat\":true}");
                Console.WriteLine($"{email?.EmailAddress}|{email?.HtmlFormat}|{email is NotificationPreference}");
                Console.WriteLine(JsonSerializer.Serialize(email));
                """);

        Assert.Equal("True", lines[^3]);
        Assert.Equal("ada@example.com|True|True", lines[^2]);
        Assert.Equal("{\"emailAddress\":\"ada@example.com\",\"htmlFormat\":true}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_DiscriminatedUnionVariantWithDiscriminatorProperty_RoundTrips()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Shape": {
                                        "oneOf": [{ "$ref": "#/components/schemas/Circle" }],
                                        "discriminator": {
                                            "propertyName": "kind",
                                            "mapping": { "circle": "#/components/schemas/Circle" }
                                        }
                                    },
                                    "Circle": {
                                        "type": "object",
                                        "required": ["kind", "radius"],
                                        "properties": {
                                            "kind": { "type": "string" },
                                            "radius": { "type": "number" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public abstract partial record Shape", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Circle : Shape", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\")]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\")]", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"kind\")]", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System;
                using System.Text.Json;
                using GeneratedModels;

                Shape? shape = JsonSerializer.Deserialize<Shape>("{\"kind\":\"circle\",\"radius\":2}");
                Console.WriteLine($"{shape?.GetType().Name}|{(shape as Circle)?.Radius}|{shape is Circle}");
                Console.WriteLine(JsonSerializer.Serialize(shape));
                """);

        Assert.Equal("Circle|2|True", lines[^2]);
        Assert.Equal("{\"kind\":\"circle\",\"radius\":2}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_NoDiscriminatorUnion_DoesNotEmitInvalidPolymorphicMetadata()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Value": {
                                        "oneOf": [
                                            { "$ref": "#/components/schemas/A" },
                                            { "$ref": "#/components/schemas/B" }
                                        ]
                                    },
                                    "A": {
                                        "type": "object",
                                        "required": ["x"],
                                        "properties": {
                                            "x": { "type": "string" }
                                        }
                                    },
                                    "B": {
                                        "type": "object",
                                        "required": ["y"],
                                        "properties": {
                                            "y": { "type": "string" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public abstract partial record Value", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record A : Value", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record B : Value", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPolymorphic(", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System;
                using System.Text.Json;
                using GeneratedModels;

                Value value = new A { X = "hello" };
                Console.WriteLine(value is A { X: "hello" });
                A? variant = JsonSerializer.Deserialize<A>("{\"x\":\"hello\"}");
                Console.WriteLine($"{variant?.X}|{variant is Value}");
                try
                {
                    JsonSerializer.Deserialize<Value>("{\"x\":\"hello\"}");
                    Console.WriteLine("none");
                }
                catch (Exception ex)
                {
                    bool unsupported = ex is InvalidOperationException && ex.Message.Contains("not a supported derived type");
                    Console.WriteLine($"{ex.GetType().Name}|{unsupported}");
                }
                """);

        Assert.Equal("True", lines[^3]);
        Assert.Equal("hello|True", lines[^2]);
        Assert.Equal("NotSupportedException|False", lines[^1]);
    }

    [Fact]
    public void Generate_FromText_WithInlinePrimitiveTypeAliases_InlinesAliasReferences()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Alias Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "AlertCreatedAt": {
                                        "type": "string",
                                        "format": "date-time"
                                    },
                                    "Alert": {
                                        "type": "object",
                                        "required": ["createdAt"],
                                        "properties": {
                                            "createdAt": {
                                                "$ref": "#/components/schemas/AlertCreatedAt"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test",
            InlinePrimitiveTypeAliases = true,
        });

        string result = generator.GenerateFromText(spec);

        Assert.DoesNotContain("public record struct AlertCreatedAt(global::System.DateTimeOffset Value)", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.DateTimeOffset CreatedAt { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_ComprehensiveApi_ProducesValidCSharpStructure()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "ValidCSharp"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("#nullable enable", result, StringComparison.Ordinal);
        Assert.Contains("using System.Text.Json.Serialization;", result, StringComparison.Ordinal);
        Assert.Contains("namespace ValidCSharp;", result, StringComparison.Ordinal);

        int openBraces = result.Count(c => c == '{');
        int closeBraces = result.Count(c => c == '}');
        Assert.Equal(openBraces, closeBraces);
    }

    [Fact]
    public async Task Generate_ComprehensiveApi_CompilesWithoutImplicitUsings()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "ValidCSharp"
        });

        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
    }

    [Fact]
    public async Task Generate_FormattedStringDefaults_Compiles()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "Formatted Defaults Test", "version": "1.0.0" },
                            "paths": {},
                            "components": {
                                "schemas": {
                                    "Job": {
                                        "type": "object",
                                        "required": ["timeout"],
                                        "properties": {
                                            "timeout": {
                                                "type": "string",
                                                "format": "duration",
                                                "default": "PT30S"
                                            },
                                            "retention": {
                                                "type": "string",
                                                "format": "duration",
                                                "default": "P1D"
                                            },
                                            "malformed": {
                                                "type": "string",
                                                "format": "duration",
                                                "default": "not-a-duration"
                                            },
                                            "createdAt": {
                                                "type": "string",
                                                "format": "DATE-TIME",
                                                "default": "2025-01-15T10:30:00Z"
                                            },
                                            "payload": {
                                                "type": "string",
                                                "format": "byte",
                                                "default": "aGVsbG8="
                                            },
                                            "email": {
                                                "type": "string",
                                                "format": "email",
                                                "default": "a@b.com"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });

        string result = generator.GenerateFromText(spec);

        Assert.Contains("global::System.Xml.XmlConvert.ToTimeSpan(\"PT30S\")", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Xml.XmlConvert.ToTimeSpan(\"P1D\")", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Convert.FromBase64String(\"aGVsbG8=\")", result, StringComparison.Ordinal);
        Assert.Contains("= \"a@b.com\";", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
    }

    [Fact]
    public async Task Generate_ComprehensiveApi_CompilesWithImplicitUsingsWhenWarningsAreErrors()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "ValidCSharp"
        });

        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_ComprehensiveApi_CompilesWithoutImplicitUsingsWhenWarningsAreErrors()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "ValidCSharp"
        });

        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_AddDefaultValuesDisabled_ValueTypeDefaults_CompilesWithWarningsAsErrors()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Mode"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = [(JsonNode)"fast", (JsonNode)"slow"]
            },
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Default = JsonValue.Create("hello")
                    },
                    ["retries"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Default = JsonValue.Create(3)
                    },
                    ["enabled"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Boolean,
                        Default = JsonValue.Create(true)
                    },
                    ["ratio"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Number,
                        Default = JsonValue.Create(1.5)
                    },
                    ["mode"] = new OpenApiSchemaReference("Mode")
                    {
                        Default = JsonValue.Create("fast")
                    },
                    ["createdAt"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date-time",
                        Default = JsonValue.Create("2025-01-15T10:30:00Z")
                    },
                    ["date"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date",
                        Default = JsonValue.Create("2025-06-15")
                    },
                    ["time"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "time",
                        Default = JsonValue.Create("12:30:00")
                    },
                    ["id"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "uuid",
                        Default = JsonValue.Create("550e8400-e29b-41d4-a716-446655440000")
                    }
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "GeneratedModels",
            AddDefaultValuesToProperties = false
        });

        string result = generator.GenerateFromSchemas(schemas);

        Assert.Contains("= default!;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Fact]
    public void Generate_ComprehensiveApi_WithModelPrefix_PrefixesGeneratedTypes()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Prefixed",
            ModelPrefix = "Api"
        });
        string result = generator.GenerateFromFile(GetFixturePath("comprehensive-api.json"));

        Assert.Contains("public partial record ApiUser", result, StringComparison.Ordinal);
        Assert.Contains("public enum ApiUserStatus", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiCat : ApiPet", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiAddress", result, StringComparison.Ordinal);
    }

    #endregion

    #region Umbraco Management API Fixture

    [Fact]
    public void Generate_UmbracoApi_DoesNotThrow()
    {
        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromFile(GetFixturePath("umbraco-management-api.json"));

        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public void Generate_UmbracoApi_ContainsAllSchemas()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "Umbraco.Api.Models"
        });
        string result = generator.GenerateFromFile(GetFixturePath("umbraco-management-api.json"));

        Assert.Contains("public partial record ContentItemResponseModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ContentTypeReferenceModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ContentValueModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ContentVariantModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ContentUrlModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record CreateContentRequestModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record UpdateContentRequestModel", result, StringComparison.Ordinal);

        Assert.Contains("public partial record MediaItemResponseModel", result, StringComparison.Ordinal);

        Assert.Contains("public partial record ContentTypeResponseModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record PropertyTypeModel", result, StringComparison.Ordinal);

        Assert.Contains("public partial record UserResponseModel", result, StringComparison.Ordinal);

        Assert.Contains("public enum ContentVariantState", result, StringComparison.Ordinal);
        Assert.Contains("public enum CompositionType", result, StringComparison.Ordinal);
        Assert.Contains("public enum PropertyGroupType", result, StringComparison.Ordinal);
        Assert.Contains("public enum UserState", result, StringComparison.Ordinal);
        Assert.Contains("public enum RuntimeMode", result, StringComparison.Ordinal);
        Assert.Contains("public enum ServerStatus", result, StringComparison.Ordinal);
        Assert.Contains("public enum HealthCheckResultType", result, StringComparison.Ordinal);

        Assert.Contains("public partial record HealthCheckGroupResponseModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record HealthCheckModel", result, StringComparison.Ordinal);
        Assert.Contains("public partial record HealthCheckResultResponseModel", result, StringComparison.Ordinal);

        Assert.Contains("public partial record ProblemDetails", result, StringComparison.Ordinal);

        Assert.Contains("namespace Umbraco.Api.Models;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_UmbracoApi_ContentItemResponseModel_HasCorrectProperties()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("umbraco-management-api.json"));

        Assert.Contains("public required global::System.Guid Id { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public required ContentTypeReferenceModel ContentType { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_UmbracoApi_NullableProperties_HandledCorrectly()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("umbraco-management-api.json"));

        Assert.Contains("Culture", result, StringComparison.Ordinal);
        Assert.Contains("Segment", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_UmbracoApi_EnumValues_CorrectlyGenerated()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });
        string result = generator.GenerateFromFile(GetFixturePath("umbraco-management-api.json"));

        Assert.Contains("Draft", result, StringComparison.Ordinal);
        Assert.Contains("Published", result, StringComparison.Ordinal);
        Assert.Contains("PublishedPendingChanges", result, StringComparison.Ordinal);
        Assert.Contains("NotCreated", result, StringComparison.Ordinal);

        Assert.Contains("Active", result, StringComparison.Ordinal);
        Assert.Contains("Disabled", result, StringComparison.Ordinal);
        Assert.Contains("LockedOut", result, StringComparison.Ordinal);
        Assert.Contains("Invited", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_UmbracoApi_BracesBalanced()
    {
        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            Namespace = "Umbraco"
        });
        string result = generator.GenerateFromFile(GetFixturePath("umbraco-management-api.json"));

        int openBraces = result.Count(c => c == '{');
        int closeBraces = result.Count(c => c == '}');
        Assert.Equal(openBraces, closeBraces);
    }

    #endregion

    #region Generator from Text

    [Fact]
    public void GenerateFromText_MinimalSpec_Works()
    {
        string spec = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Test", "version": "1.0" },
          "paths": {},
          "components": {
            "schemas": {
              "Item": {
                "type": "object",
                "required": ["id", "name"],
                "properties": {
                  "id": { "type": "integer", "format": "int32" },
                  "name": { "type": "string" }
                }
              }
            }
          }
        }
        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });

        string result = generator.GenerateFromText(spec);

        Assert.Contains("public partial record Item", result, StringComparison.Ordinal);
        Assert.Contains("public required int Id { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required string Name { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateFromText_EmptySchemas_DoesNotThrow()
    {
        string spec = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Test", "version": "1.0" },
          "paths": {}
        }
        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        });

        string result = generator.GenerateFromText(spec);

        Assert.NotNull(result);
        Assert.Contains("namespace Test;", result, StringComparison.Ordinal);
    }

    #endregion

    #region Options

    [Fact]
    public void Generate_WithMutableCollections_UsesListAndDictionary()
    {
        string spec = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Test", "version": "1.0" },
          "paths": {},
          "components": {
            "schemas": {
              "Container": {
                "type": "object",
                "required": ["items"],
                "properties": {
                  "items": {
                    "type": "array",
                    "items": { "type": "string" }
                  }
                }
              }
            }
          }
        }
        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            UseImmutableArrays = false,
            UseImmutableDictionaries = false,
            Namespace = "Test"
        });

        string result = generator.GenerateFromText(spec);

        Assert.Contains("global::System.Collections.Generic.List<string>", result, StringComparison.Ordinal);
        Assert.DoesNotContain("IReadOnlyList", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_CustomNamespace_Applied()
    {
        string spec = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Test", "version": "1.0" },
          "paths": {},
          "components": {
            "schemas": {
              "Item": { "type": "object" }
            }
          }
        }
        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "My.Custom.Namespace"
        });

        string result = generator.GenerateFromText(spec);
        Assert.Contains("namespace My.Custom.Namespace;", result, StringComparison.Ordinal);
    }

    #endregion

    #region Nullable Enum (JsonNullSentinel filtering)

    [Fact]
    public void Generate_FromText_NullableEnum_DoesNotEmitNullSentinelMember()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Nullable Enum Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "secret-scanning-alert-resolution": {
                                        "type": "string",
                                        "description": "**Required when the `state` is `resolved`.** The reason for resolving the alert.",
                                        "nullable": true,
                                        "enum": [null, "false_positive", "wont_fix", "revoked", "used_in_tests"]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.DoesNotContain("openapi-json-null-sentinel", generatedCode, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("OpenapiJsonNullSentinel", generatedCode, StringComparison.Ordinal);
        Assert.Contains("FalsePositive", generatedCode, StringComparison.Ordinal);
        Assert.Contains("WontFix", generatedCode, StringComparison.Ordinal);
        Assert.Contains("Revoked", generatedCode, StringComparison.Ordinal);
        Assert.Contains("UsedInTests", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_FromText_NullableEnum_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Nullable Enum Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "secret-scanning-alert-resolution": {
                                        "type": "string",
                                        "description": "**Required when the `state` is `resolved`.** The reason for resolving the alert.",
                                        "nullable": true,
                                        "enum": [null, "false_positive", "wont_fix", "revoked", "used_in_tests"]
                                    },
                                    "Alert": {
                                        "type": "object",
                                        "required": ["id"],
                                        "properties": {
                                            "id": { "type": "integer", "format": "int32" },
                                            "resolution": { "$ref": "#/components/schemas/secret-scanning-alert-resolution" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.DoesNotContain("openapi-json-null-sentinel", generatedCode, StringComparison.OrdinalIgnoreCase);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                // Non-null enum value round-trips
                Alert? alert = JsonSerializer.Deserialize<Alert>("{\"id\":1,\"resolution\":\"wont_fix\"}");
                Console.WriteLine($"{alert?.Id}|{alert?.Resolution}");
                Console.WriteLine(JsonSerializer.Serialize(alert));

                // Null enum value round-trips
                Alert? nullAlert = JsonSerializer.Deserialize<Alert>("{\"id\":2,\"resolution\":null}");
                Console.WriteLine($"{nullAlert?.Id}|{nullAlert?.Resolution}");
                Console.WriteLine(JsonSerializer.Serialize(nullAlert));
                """);

        Assert.Equal("1|WontFix", lines[^4]);
        Assert.Equal("{\"id\":1,\"resolution\":\"wont_fix\"}", lines[^3]);
        Assert.Equal("2|", lines[^2]);
        Assert.Equal("{\"id\":2,\"resolution\":null}", lines[^1]);
    }

    #endregion

    #region Inline Object Hoisting

    [Fact]
    public async Task Generate_FromText_InlineObjectProperty_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Inline Object Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Integration": {
                                        "type": "object",
                                        "required": ["id", "permissions"],
                                        "properties": {
                                            "id": { "type": "integer", "format": "int32" },
                                            "permissions": {
                                                "type": "object",
                                                "properties": {
                                                    "issues": { "type": "boolean" },
                                                    "pullRequests": { "type": "boolean" }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record IntegrationPermissions", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required IntegrationPermissions Permissions { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Permissions", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Integration? integration = JsonSerializer.Deserialize<Integration>("{\"id\":7,\"permissions\":{\"issues\":true,\"pullRequests\":false}}");
                Console.WriteLine($"{integration?.Id}|{integration?.Permissions.Issues}|{integration?.Permissions.PullRequests}");
                Console.WriteLine(JsonSerializer.Serialize(integration));
                """);

        Assert.Equal("7|True|False", lines[^2]);
        Assert.Equal("""{"id":7,"permissions":{"issues":true,"pullRequests":false}}""", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_NestedInlineObjects_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Nested Inline Object Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "App": {
                                        "type": "object",
                                        "required": ["config"],
                                        "properties": {
                                            "config": {
                                                "type": "object",
                                                "required": ["database"],
                                                "properties": {
                                                    "database": {
                                                        "type": "object",
                                                        "required": ["host"],
                                                        "properties": {
                                                            "host": { "type": "string" },
                                                            "port": { "type": "integer", "format": "int32" }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record AppConfig", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record AppConfigDatabase", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                App? app = JsonSerializer.Deserialize<App>("{\"config\":{\"database\":{\"host\":\"localhost\",\"port\":5432}}}");
                Console.WriteLine($"{app?.Config.Database.Host}:{app?.Config.Database.Port}");
                Console.WriteLine(JsonSerializer.Serialize(app));
                """);

        Assert.Equal("localhost:5432", lines[^2]);
        Assert.Equal("""{"config":{"database":{"host":"localhost","port":5432}}}""", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_InlineObjectInArray_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Array Inline Object Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Repository": {
                                        "type": "object",
                                        "required": ["webhooks"],
                                        "properties": {
                                            "webhooks": {
                                                "type": "array",
                                                "items": {
                                                    "type": "object",
                                                    "required": ["url"],
                                                    "properties": {
                                                        "url": { "type": "string" },
                                                        "active": { "type": "boolean" }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record RepositoryWebhooks", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyList<RepositoryWebhooks> Webhooks { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Repository? repo = JsonSerializer.Deserialize<Repository>("{\"webhooks\":[{\"url\":\"https://example.com/hook\",\"active\":true}]}");
                Console.WriteLine($"{repo?.Webhooks[0].Url}|{repo?.Webhooks[0].Active}");
                Console.WriteLine(JsonSerializer.Serialize(repo));
                """);

        Assert.Equal("https://example.com/hook|True", lines[^2]);
        Assert.Equal("""{"webhooks":[{"url":"https://example.com/hook","active":true}]}""", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_InlineObjectWithRefProperty_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Inline Object With Ref Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Address": {
                                        "type": "object",
                                        "required": ["city"],
                                        "properties": {
                                            "city": { "type": "string" }
                                        }
                                    },
                                    "User": {
                                        "type": "object",
                                        "required": ["id", "profile"],
                                        "properties": {
                                            "id": { "type": "integer", "format": "int32" },
                                            "profile": {
                                                "type": "object",
                                                "required": ["address"],
                                                "properties": {
                                                    "address": { "$ref": "#/components/schemas/Address" }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record UserProfile", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required UserProfile Profile { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required Address Address { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                User? user = JsonSerializer.Deserialize<User>("{\"id\":1,\"profile\":{\"address\":{\"city\":\"London\"}}}");
                Console.WriteLine($"{user?.Id}|{user?.Profile.Address.City}");
                Console.WriteLine(JsonSerializer.Serialize(user));
                """);

        Assert.Equal("1|London", lines[^2]);
        Assert.Equal("""{"id":1,"profile":{"address":{"city":"London"}}}""", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_InlineObject_CompilesWithImplicitUsingsAndWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Compile Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Webhook": {
                                        "type": "object",
                                        "required": ["config"],
                                        "properties": {
                                            "config": {
                                                "type": "object",
                                                "required": ["url"],
                                                "properties": {
                                                    "url": { "type": "string" },
                                                    "contentType": { "type": "string" }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_PrefixedComponentAndHoistedInlineObject_CompilesWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "Hoist Collision Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Foo": {
                                        "type": "object",
                                        "properties": {
                                            "bar": {
                                                "type": "object",
                                                "properties": {
                                                    "x": { "type": "string" }
                                                }
                                            }
                                        }
                                    },
                                    "ApiFooBar": {
                                        "type": "object",
                                        "properties": {
                                            "original": { "type": "string" }
                                        }
                                    },
                                    "Holder": {
                                        "type": "object",
                                        "properties": {
                                            "orig": { "$ref": "#/components/schemas/ApiFooBar" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            ModelPrefix = "Api"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record ApiFooBar2", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiApiFooBar", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public ApiApiFooBar? Orig { get; init; }", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_ReferenceToCollisionDifferentiatedSchema_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Collision Reference Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "foo": {
                                        "type": "object",
                                        "properties": {
                                            "a": { "type": "string" }
                                        }
                                    },
                                    "Foo": {
                                        "type": "object",
                                        "properties": {
                                            "b": { "type": "string" }
                                        }
                                    },
                                    "Holder": {
                                        "type": "object",
                                        "properties": {
                                            "target": { "$ref": "#/components/schemas/foo" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record FooLowercase", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Foo", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public FooLowercase? Target { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Holder? holder = JsonSerializer.Deserialize<Holder>("{\"target\":{\"a\":\"hello\"}}");
                Console.WriteLine(holder?.Target is null ? "<null>" : holder.Target.GetType().Name);
                Console.WriteLine(holder?.Target?.A ?? "<null>");
                Console.WriteLine(JsonSerializer.Serialize(holder));
                """);

        Assert.Equal("FooLowercase", lines[^3]);
        Assert.Equal("hello", lines[^2]);
        Assert.Equal("{\"target\":{\"a\":\"hello\"}}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_CollisionDifferentiatedReferencesInAllOfAndUnions_CompileWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Collision Composition Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "foo": {
                                        "type": "object",
                                        "required": ["kind"],
                                        "properties": {
                                            "kind": { "type": "string" },
                                            "a": { "type": "string" }
                                        }
                                    },
                                    "Foo": {
                                        "type": "object",
                                        "required": ["kind"],
                                        "properties": {
                                            "kind": { "type": "string" },
                                            "b": { "type": "string" }
                                        }
                                    },
                                    "Derived": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/foo" },
                                            {
                                                "type": "object",
                                                "properties": {
                                                    "extra": { "type": "string" }
                                                }
                                            }
                                        ]
                                    },
                                    "Shape": {
                                        "oneOf": [
                                            { "$ref": "#/components/schemas/foo" },
                                            { "$ref": "#/components/schemas/Foo" }
                                        ],
                                        "discriminator": {
                                            "propertyName": "kind",
                                            "mapping": {
                                                "lower": "#/components/schemas/foo",
                                                "upper": "#/components/schemas/Foo"
                                            }
                                        }
                                    },
                                    "Choice": {
                                        "oneOf": [
                                            { "$ref": "#/components/schemas/foo" },
                                            { "$ref": "#/components/schemas/Foo" }
                                        ]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record Derived : FooLowercase", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(FooLowercase), \"lower\")]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Foo), \"upper\")]", generatedCode, StringComparison.Ordinal);
        Assert.Contains("Union of: FooLowercase | Foo", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_InlineObject_CompilesWithoutImplicitUsings()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Compile Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Webhook": {
                                        "type": "object",
                                        "required": ["config"],
                                        "properties": {
                                            "config": {
                                                "type": "object",
                                                "required": ["url"],
                                                "properties": {
                                                    "url": { "type": "string" },
                                                    "contentType": { "type": "string" }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false);
    }

    #endregion

    #region Inline allOf / oneOf / anyOf Hoisting

    [Fact]
    public async Task Generate_FromText_OneOfNullAndRef_GeneratesNullableReference()
    {
        const string spec = """
                        {
                            "openapi": "3.1.1",
                            "info": { "title": "Nullable Ref Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Order": {
                                        "type": "object",
                                        "properties": {
                                            "customer": {
                                                "oneOf": [
                                                    { "type": "null" },
                                                    {
                                                        "description": "The customer, if any.",
                                                        "$ref": "#/components/schemas/Customer"
                                                    }
                                                ]
                                            }
                                        }
                                    },
                                    "Customer": {
                                        "type": "object",
                                        "required": ["name"],
                                        "properties": {
                                            "name": { "type": "string" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public Customer? Customer { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("object? Customer", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("OrderCustomer", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_InlineOneOfAllRefs_CompilesAndGeneratesCorrectStructure()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Union Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Integration": {
                                        "type": "object",
                                        "required": ["id", "owner"],
                                        "properties": {
                                            "id": { "type": "integer", "format": "int32" },
                                            "owner": {
                                                "oneOf": [
                                                    { "$ref": "#/components/schemas/SimpleUser" },
                                                    { "$ref": "#/components/schemas/Enterprise" }
                                                ]
                                            }
                                        }
                                    },
                                    "SimpleUser": {
                                        "type": "object",
                                        "required": ["login"],
                                        "properties": {
                                            "login": { "type": "string" }
                                        }
                                    },
                                    "Enterprise": {
                                        "type": "object",
                                        "required": ["slug"],
                                        "properties": {
                                            "slug": { "type": "string" }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public abstract partial record IntegrationOwner", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record SimpleUser : IntegrationOwner", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Enterprise : IntegrationOwner", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required IntegrationOwner Owner { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Owner", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_InlineAllOfWithoutRef_RoundTripsWithSystemTextJsonDefaults()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "AllOf Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Webhook": {
                                        "type": "object",
                                        "required": ["forkee"],
                                        "properties": {
                                            "forkee": {
                                                "allOf": [
                                                    {
                                                        "type": "object",
                                                        "required": ["id"],
                                                        "properties": {
                                                            "id": { "type": "integer", "format": "int32" },
                                                            "name": { "type": "string" }
                                                        }
                                                    }
                                                ]
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record WebhookForkee", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public required WebhookForkee Forkee { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using GeneratedModels;

                Webhook? webhook = JsonSerializer.Deserialize<Webhook>("{\"forkee\":{\"id\":42,\"name\":\"repo\"}}");
                Console.WriteLine($"{webhook?.Forkee.Id}|{webhook?.Forkee.Name}");
                Console.WriteLine(JsonSerializer.Serialize(webhook));
                """);

        Assert.Equal("42|repo", lines[^2]);
        Assert.Equal("""{"forkee":{"id":42,"name":"repo"}}""", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_EmptyObjectProperty_RoundTripsAsDictionary()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Empty Object Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Webhook": {
                                        "type": "object",
                                        "required": ["payload"],
                                        "properties": {
                                            "payload": {
                                                "type": "object",
                                                "additionalProperties": true
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyDictionary<string, object?> Payload { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
                using System.Text.Json;
                using System.Text.Json.Nodes;
                using GeneratedModels;

                Webhook? webhook = JsonSerializer.Deserialize<Webhook>("{\"payload\":{\"action\":\"opened\",\"number\":42}}");
                Console.WriteLine(webhook?.Payload?["action"]);
                Console.WriteLine(JsonSerializer.Serialize(webhook));
                """);

        Assert.Equal("opened", lines[^2]);
        Assert.Equal("""{"payload":{"action":"opened","number":42}}""", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_InlineAllOfAndOneOf_CompilesWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Compile Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Container": {
                                        "type": "object",
                                        "required": ["union", "composed"],
                                        "properties": {
                                            "union": {
                                                "oneOf": [
                                                    { "$ref": "#/components/schemas/Cat" },
                                                    { "$ref": "#/components/schemas/Dog" }
                                                ]
                                            },
                                            "composed": {
                                                "allOf": [
                                                    {
                                                        "type": "object",
                                                        "required": ["name"],
                                                        "properties": {
                                                            "name": { "type": "string" }
                                                        }
                                                    }
                                                ]
                                            }
                                        }
                                    },
                                    "Cat": {
                                        "type": "object",
                                        "properties": { "meow": { "type": "string" } }
                                    },
                                    "Dog": {
                                        "type": "object",
                                        "properties": { "bark": { "type": "string" } }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_UnionInheritanceConflicts_CompilesWithWarningsAsErrors()
    {
        const string spec = """
                        {
                            "openapi": "3.0.3",
                            "info": { "title": "Conflict Test", "version": "1.0.0" },
                            "components": {
                                "schemas": {
                                    "Pet": {
                                        "type": "object",
                                        "required": ["kind", "name"],
                                        "properties": {
                                            "kind": { "type": "string" },
                                            "name": { "type": "string" }
                                        }
                                    },
                                    "Cat": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Pet" },
                                            {
                                                "type": "object",
                                                "properties": {
                                                    "meow": { "type": "string" }
                                                }
                                            }
                                        ]
                                    },
                                    "Circle": {
                                        "type": "object",
                                        "required": ["kind", "radius"],
                                        "properties": {
                                            "kind": { "type": "string" },
                                            "radius": { "type": "number" }
                                        }
                                    },
                                    "Other": {
                                        "type": "object",
                                        "required": ["kind"],
                                        "properties": {
                                            "kind": { "type": "string" },
                                            "label": { "type": "string" }
                                        }
                                    },
                                    "Shape": {
                                        "oneOf": [
                                            { "$ref": "#/components/schemas/Cat" },
                                            { "$ref": "#/components/schemas/Circle" }
                                        ],
                                        "discriminator": {
                                            "propertyName": "kind",
                                            "mapping": {
                                                "cat": "#/components/schemas/Cat",
                                                "circle": "#/components/schemas/Circle"
                                            }
                                        }
                                    },
                                    "Alternative": {
                                        "oneOf": [
                                            { "$ref": "#/components/schemas/Circle" },
                                            { "$ref": "#/components/schemas/Other" }
                                        ],
                                        "discriminator": {
                                            "propertyName": "kind",
                                            "mapping": {
                                                "circleAlt": "#/components/schemas/Circle",
                                                "other": "#/components/schemas/Other"
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record Cat : Pet", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Circle : Shape", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record Other : Alternative", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public partial record Cat : Shape", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("public partial record Circle : Alternative", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Cat)", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circleAlt\")]", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    #endregion

    #region allOf Required Propagation

    [Fact]
    public async Task Generate_FromText_AllOfRequiredRefinement_RedeclaresInheritedProperty()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Base": { "type": "object", "properties": { "name": { "type": "string" } } },
                                    "Derived": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Base" },
                                            { "required": ["name"] }
                                        ]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        int derivedStart = generatedCode.IndexOf("public partial record Derived : Base", StringComparison.Ordinal);
        Assert.True(derivedStart >= 0, "Expected Derived record to inherit from Base.");
        string baseSection = generatedCode[..derivedStart];
        string derivedSection = generatedCode[derivedStart..];
        string derivedBody = derivedSection[..(derivedSection.IndexOf('}', StringComparison.Ordinal) + 1)];

        Assert.Contains("public string? Name { get; init; }", baseSection, StringComparison.Ordinal);
        Assert.DoesNotContain("new required", baseSection, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"name\")]", derivedBody, StringComparison.Ordinal);
        Assert.Contains("public new required string Name { get; init; }", derivedBody, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            Derived? derived = JsonSerializer.Deserialize<Derived>("{\"name\":\"x\"}");
            Console.WriteLine($"{derived?.Name}|{JsonSerializer.Serialize(derived)}");
            Base? optionalBase = JsonSerializer.Deserialize<Base>("{}");
            Console.WriteLine(optionalBase?.Name ?? "<null>");
            """);

        Assert.Equal("x|{\"name\":\"x\"}", lines[^2]);
        Assert.Equal("<null>", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_AllOfRequiredRefinement_BaseAlreadyRequired_DoesNotRedeclare()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Base": {
                                        "type": "object",
                                        "required": ["name"],
                                        "properties": { "name": { "type": "string" } }
                                    },
                                    "Derived": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Base" },
                                            { "required": ["name"] }
                                        ]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        int derivedStart = generatedCode.IndexOf("public partial record Derived : Base", StringComparison.Ordinal);
        Assert.True(derivedStart >= 0, "Expected Derived record to inherit from Base.");
        string baseSection = generatedCode[..derivedStart];
        string derivedSection = generatedCode[derivedStart..];
        string derivedBody = derivedSection[..(derivedSection.IndexOf('}', StringComparison.Ordinal) + 1)];

        Assert.Contains("public required string Name { get; init; }", baseSection, StringComparison.Ordinal);
        Assert.DoesNotContain("new required", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("Name", derivedBody, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_AllOfRequiredRefinement_UsesInlineOverrideSchema()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Base": { "type": "object", "properties": { "name": { "type": "string" } } },
                                    "Derived": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Base" },
                                            {
                                                "required": ["name"],
                                                "properties": { "name": { "type": "integer", "format": "int32" } }
                                            }
                                        ]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        int derivedStart = generatedCode.IndexOf("public partial record Derived : Base", StringComparison.Ordinal);
        Assert.True(derivedStart >= 0, "Expected Derived record to inherit from Base.");
        string baseSection = generatedCode[..derivedStart];
        string derivedSection = generatedCode[derivedStart..];
        string derivedBody = derivedSection[..(derivedSection.IndexOf('}', StringComparison.Ordinal) + 1)];

        Assert.Contains("public string? Name { get; init; }", baseSection, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"name\")]", derivedBody, StringComparison.Ordinal);
        Assert.Contains("public new required int Name { get; init; }", derivedBody, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            Derived? derived = JsonSerializer.Deserialize<Derived>("{\"name\":42}");
            Console.WriteLine($"{derived?.Name}|{JsonSerializer.Serialize(derived)}");
            """);

        Assert.Equal("42|{\"name\":42}", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_AllOfInlineOverride_ChangesInheritedPropertyType()
    {
        const string spec = """
                        {
                            "openapi": "3.1.0",
                            "info": { "title": "t", "version": "1" },
                            "components": {
                                "schemas": {
                                    "Base": { "type": "object", "properties": { "name": { "type": "string" } } },
                                    "Derived": {
                                        "allOf": [
                                            { "$ref": "#/components/schemas/Base" },
                                            {
                                                "properties": { "name": { "type": "integer", "format": "int32" } }
                                            }
                                        ]
                                    }
                                }
                            }
                        }
                        """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        int derivedStart = generatedCode.IndexOf("public partial record Derived : Base", StringComparison.Ordinal);
        Assert.True(derivedStart >= 0, "Expected Derived record to inherit from Base.");
        string derivedSection = generatedCode[derivedStart..];
        string derivedBody = derivedSection[..(derivedSection.IndexOf('}', StringComparison.Ordinal) + 1)];

        Assert.Contains("public new int? Name { get; init; }", derivedBody, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    #endregion

    #region HandleDiagnostics

    [Fact]
    public void GenerateFromText_InvalidSpecWithNoSchemas_Throws()
    {
        string spec = "{ \"not\": \"openapi\" }";

        var generator = new CSharpSchemaGenerator();

        Assert.Throws<InvalidOperationException>(() => generator.GenerateFromText(spec));
    }

    [Fact]
    public void GenerateFromText_InvalidSpecWithSchemas_Throws()
    {
        string spec = """
            openapi: 3.0.3
            info: {title: T, version: "1"}
            components:
              schemas:
                A: &base
                  type: object
                  properties:
                    x: {type: string}
                B:
                  <<: *base
                  properties:
                    y: {type: integer}
            """;

        var generator = new CSharpSchemaGenerator();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateFromText(spec));

        Assert.Contains("OpenAPI specification has errors:", exception.Message, StringComparison.Ordinal);
        Assert.Contains("<< is not a valid property at #/components/schemas/B", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("true", "Anything")]
    [InlineData("false", "Nothing")]
    public void GenerateFromText_BooleanSchema_ThrowsCleanError(string booleanLiteral, string schemaName)
    {
        string spec = $$"""
            {
              "openapi": "3.1.0",
              "info": { "title": "Bool schema", "version": "1.0.0" },
              "components": {
                "schemas": {
                  "{{schemaName}}": {{booleanLiteral}}
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateFromText(spec));

        Assert.Contains(schemaName, exception.Message, StringComparison.Ordinal);
        Assert.Contains("boolean", exception.Message, StringComparison.Ordinal);
        Assert.Contains("unsupported", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("NullReferenceException", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateFromText_MixedBooleanAndValidSchemas_ThrowsCleanError()
    {
        string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "Mixed schema", "version": "1.0.0" },
              "components": {
                "schemas": {
                  "Good": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" }
                    }
                  },
                  "Anything": true
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateFromText(spec));

        Assert.Contains("Anything", exception.Message, StringComparison.Ordinal);
        Assert.Contains("boolean", exception.Message, StringComparison.Ordinal);
        Assert.Contains("unsupported", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("NullReferenceException", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateFromSchemas_NullSchemaEntry_ThrowsCleanError()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Anything"] = null!
        };

        var generator = new CSharpSchemaGenerator();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => generator.GenerateFromSchemas(schemas));

        Assert.Contains("Anything", exception.Message, StringComparison.Ordinal);
        Assert.Contains("boolean", exception.Message, StringComparison.Ordinal);
        Assert.Contains("unsupported", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("NullReferenceException", exception.ToString(), StringComparison.Ordinal);
    }

    #endregion
    #region Circular References

    [Fact]
    public void Generate_SelfReferencingSchema_DoesNotInfiniteLoop()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "TreeNode": {
                    "type": "object",
                    "properties": {
                      "value": { "type": "string" },
                      "children": {
                        "type": "array",
                        "items": { "$ref": "#/components/schemas/TreeNode" }
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        Assert.Contains("public partial record TreeNode", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Collections.Generic.IReadOnlyList<TreeNode>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_MutuallyReferencingSchemas_DoesNotInfiniteLoop()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "A": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "b": { "$ref": "#/components/schemas/B" }
                    }
                  },
                  "B": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "a": { "$ref": "#/components/schemas/A" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        Assert.Contains("public partial record A", result, StringComparison.Ordinal);
        Assert.Contains("public partial record B", result, StringComparison.Ordinal);
        Assert.Contains("public B? B { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public A? A { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_SelfReferencingSchema_CompilesSuccessfully()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "TreeNode": {
                    "type": "object",
                    "properties": {
                      "value": { "type": "string" },
                      "children": {
                        "type": "array",
                        "items": { "$ref": "#/components/schemas/TreeNode" }
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_MutuallyReferencingSchemas_CompilesSuccessfully()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "A": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "b": { "$ref": "#/components/schemas/B" }
                    }
                  },
                  "B": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "a": { "$ref": "#/components/schemas/A" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public void Generate_CircularReference_WithIncludeSchemas_DoesNotInfiniteLoop()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "A": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "b": { "$ref": "#/components/schemas/B" }
                    }
                  },
                  "B": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "a": { "$ref": "#/components/schemas/A" }
                    }
                  },
                  "C": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            IncludeSchemas = ["A"]
        });
        string result = generator.GenerateFromText(spec);

        Assert.Contains("public partial record A", result, StringComparison.Ordinal);
        Assert.Contains("public partial record B", result, StringComparison.Ordinal);

        Assert.DoesNotContain("public partial record C", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_CircularReference_SerializationRoundTrip()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "TreeNode": {
                    "type": "object",
                    "properties": {
                      "value": { "type": "string" },
                      "children": {
                        "type": "array",
                        "items": { "$ref": "#/components/schemas/TreeNode" }
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string generatedCode = generator.GenerateFromText(spec);

        string programSource = """
            using System.Text.Json;
            using GeneratedModels;

            var node = new TreeNode
            {
                Value = "root",
                Children =
                [
                    new TreeNode { Value = "child1" },
                    new TreeNode { Value = "child2", Children = [new TreeNode { Value = "grandchild" }] }
                ]
            };

            string json = JsonSerializer.Serialize(node);
            TreeNode? deserialized = JsonSerializer.Deserialize<TreeNode>(json);

            Console.WriteLine(deserialized!.Value);
            Console.WriteLine(deserialized.Children![0].Value);
            Console.WriteLine(deserialized.Children[1].Value);
            Console.WriteLine(deserialized.Children[1].Children![0].Value);
            """;

        string[] lines = await GetSerializationLinesAsync(generatedCode, programSource);

        Assert.Equal("root", lines[0]);
        Assert.Equal("child1", lines[1]);
        Assert.Equal("child2", lines[2]);
        Assert.Equal("grandchild", lines[3]);
    }

    #endregion
    #region Validation Attributes

    [Fact]
    public async Task Generate_FormattedStringValidationConstraints_DoesNotThrowAtRuntime()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 1,
                        MaxLength = 20,
                        Pattern = @"^[a-z]+$"
                    },
                    ["at"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date-time",
                        MinLength = 10,
                        MaxLength = 40,
                        Pattern = @"^2025-"
                    },
                    ["day"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date",
                        MinLength = 10,
                        MaxLength = 10,
                        Pattern = @"^2025-"
                    },
                    ["clock"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "time",
                        MinLength = 5,
                        MaxLength = 8,
                        Pattern = @"^12:"
                    },
                    ["id"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "uuid",
                        MinLength = 36,
                        MaxLength = 36,
                        Pattern = @"^[0-9a-f-]+$"
                    },
                    ["url"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "uri",
                        MinLength = 1,
                        MaxLength = 100,
                        Pattern = @"^https://"
                    },
                    ["duration"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "duration",
                        MinLength = 1,
                        MaxLength = 30,
                        Pattern = @"^PT"
                    },
                    ["bytes"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "byte",
                        MinLength = 1,
                        MaxLength = 10,
                        Pattern = @"^.+$"
                    },
                    ["payload"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "binary",
                        MinLength = 1,
                        MaxLength = 10,
                        Pattern = @"^.+$"
                    },
                    ["age"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Minimum = "0",
                        Maximum = "150"
                    },
                    ["tags"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String },
                        MinItems = 0,
                        MaxItems = 5
                    }
                }
            }
        };

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromSchemas(schemas);
        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.ComponentModel.DataAnnotations;
            using System.IO;
            using GeneratedModels;

            var model = new Event
            {
                Name = "alice",
                At = DateTimeOffset.Parse("2025-01-01T00:00:00Z"),
                Day = new DateOnly(2025, 1, 1),
                Clock = new TimeOnly(12, 0),
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Url = new Uri("https://example.com"),
                Duration = TimeSpan.FromMinutes(1),
                Bytes = [1, 2, 3],
                Payload = new MemoryStream(new byte[] { 1, 2, 3 }),
                Age = 30,
                Tags = ["one"]
            };
            var results = new List<ValidationResult>();
            bool isValid = Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            Console.WriteLine($"VALID={isValid}");
            """);

        Assert.Equal("VALID=True", lines[^1]);
    }

    #endregion

    #region Deprecated / Obsolete

    [Fact]
    public void Generate_DeprecatedSchema_EmitsObsoleteAttribute()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "OldModel": {
                    "type": "object",
                    "deprecated": true,
                    "properties": {
                      "name": { "type": "string" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
        Assert.Contains("public partial record OldModel", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_DeprecatedProperty_EmitsObsoleteAttribute()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "User": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "oldField": { "type": "string", "deprecated": true }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Generate_DeprecatedSchema_CompilesSuccessfully()
    {
        string spec = """
            {
              "openapi": "3.0.0",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "OldModel": {
                    "type": "object",
                    "deprecated": true,
                    "properties": {
                      "name": { "type": "string" }
                    }
                  },
                  "NewModel": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false);
    }

    [Fact]
    public async Task Generate_NonDeprecatedSchemaReferencingDeprecatedSchema_CompilesWithWarningsAsErrors()
    {
        string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "Test", "version": "1.0" },
              "paths": {},
              "components": {
                "schemas": {
                  "OldThing": {
                    "type": "object",
                    "deprecated": true,
                    "properties": {
                      "x": { "type": "string" }
                    }
                  },
                  "Holder": {
                    "type": "object",
                    "properties": {
                      "oldDirect": { "$ref": "#/components/schemas/OldThing" },
                      "oldList": {
                        "type": "array",
                        "items": { "$ref": "#/components/schemas/OldThing" }
                      },
                      "oldMap": {
                        "type": "object",
                        "additionalProperties": { "$ref": "#/components/schemas/OldThing" }
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator();
        string result = generator.GenerateFromText(spec);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Collections.Generic.IReadOnlyList<OldThing>", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Collections.Generic.IReadOnlyDictionary<string, OldThing>", result, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(result, implicitUsings: false, treatWarningsAsErrors: true);
    }

    #endregion

    #region F8-10 generated helper identifier collisions

    [Fact]
    public async Task Generate_FromText_SchemaNameMatchingBinaryStreamHelper_CompilesWithWarningsAsErrors()
    {
        const string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "t", "version": "1" },
              "components": {
                "schemas": {
                  "OpenApiGeneratedBinaryStreamJsonConverter": { "type": "integer" },
                  "M": {
                    "type": "object",
                    "properties": {
                      "b": { "type": "string", "format": "binary" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });
        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamJsonConverter : global::System.Text.Json.Serialization.JsonConverter<global::System.IO.Stream>", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct OpenApiGeneratedBinaryStreamJsonConverter2(int Value)", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Theory]
    [InlineData("IOpenApiGeneratedTypeAlias")]
    [InlineData("OpenApiGeneratedBinaryStreamJsonConverter")]
    [InlineData("OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory")]
    [InlineData("OpenApiGeneratedBinaryStreamListJsonConverter")]
    [InlineData("OpenApiGeneratedBinaryStreamDictionaryJsonConverter")]
    [InlineData("OpenApiGeneratedTypeAliasJsonConverter")]
    [InlineData("OpenApiGeneratedBinaryStreamTypeAliasJsonConverter")]
    public async Task Generate_FromText_SchemaNameMatchingGeneratedHelper_CompilesWithWarningsAsErrors(string helperName)
    {
        string spec = $$"""
            {
              "openapi": "3.1.0",
              "info": { "title": "t", "version": "1" },
              "components": {
                "schemas": {
                  "{{helperName}}": { "type": "integer" },
                  "M": {
                    "type": "object",
                    "properties": {
                      "b": { "type": "string", "format": "binary" }
                    }
                  },
                  "FileContent": { "type": "string", "format": "binary" }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });
        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains($"public readonly partial record struct {helperName}2(int Value)", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_ModelPrefixFinalNameMatchingBinaryStreamHelper_CompilesWithWarningsAsErrors()
    {
        const string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "t", "version": "1" },
              "components": {
                "schemas": {
                  "BinaryStreamJsonConverter": { "type": "integer" },
                  "M": {
                    "type": "object",
                    "properties": {
                      "b": { "type": "string", "format": "binary" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels",
            ModelPrefix = "OpenApiGenerated"
        });
        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamJsonConverter : global::System.Text.Json.Serialization.JsonConverter<global::System.IO.Stream>", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct OpenApiGeneratedBinaryStreamJsonConverter2(int Value)", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    #endregion

    #region Framework Type Name Shadowing

    [Fact]
    public async Task Generate_FromText_GuidSchemaWithUuidDefault_UsesSystemGuid()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "T", "version": "1" },
              "components": {
                "schemas": {
                  "Guid": {
                    "type": "object",
                    "properties": { "x": { "type": "string" } }
                  },
                  "Holder": {
                    "type": "object",
                    "properties": {
                      "id": {
                        "type": "string",
                        "format": "uuid",
                        "default": "00000000-0000-0000-0000-000000000000"
                      }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record Guid", generatedCode, StringComparison.Ordinal);
        Assert.Contains(
            "public global::System.Guid Id { get; init; } = global::System.Guid.Parse(\"00000000-0000-0000-0000-000000000000\");",
            generatedCode,
            StringComparison.Ordinal);
        Assert.DoesNotContain("= Guid.Parse(", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            Console.WriteLine(JsonSerializer.Serialize(new Holder()));
            Console.WriteLine(JsonSerializer.Deserialize<Holder>("{\"id\":\"11111111-1111-1111-1111-111111111111\"}")?.Id);
            """);

        Assert.Equal("{\"id\":\"00000000-0000-0000-0000-000000000000\"}", lines[^2]);
        Assert.Equal("11111111-1111-1111-1111-111111111111", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_GuidSchemaWithoutDefault_UsesSystemGuidProperty()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "T", "version": "1" },
              "components": {
                "schemas": {
                  "Guid": {
                    "type": "object",
                    "properties": { "x": { "type": "string" } }
                  },
                  "Holder": {
                    "type": "object",
                    "required": ["id"],
                    "properties": {
                      "id": { "type": "string", "format": "uuid" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public required global::System.Guid Id { get; init; }", generatedCode, StringComparison.Ordinal);

        string[] lines = await GetSerializationLinesAsync(generatedCode, """
            using System.Text.Json;
            using GeneratedModels;

            Console.WriteLine(typeof(Holder).GetProperty(nameof(Holder.Id))!.PropertyType.FullName);
            var holder = new Holder { Id = new global::System.Guid("11111111-1111-1111-1111-111111111111") };
            Console.WriteLine(JsonSerializer.Serialize(holder));
            var roundTrip = JsonSerializer.Deserialize<Holder>("{\"id\":\"11111111-1111-1111-1111-111111111111\"}");
            Console.WriteLine(roundTrip?.Id);
            """);

        Assert.Equal("System.Guid", lines[^3]);
        Assert.Equal("{\"id\":\"11111111-1111-1111-1111-111111111111\"}", lines[^2]);
        Assert.Equal("11111111-1111-1111-1111-111111111111", lines[^1]);
    }

    [Fact]
    public async Task Generate_FromText_StreamSchemaWithBinaryProperty_Compiles()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "T", "version": "1" },
              "components": {
                "schemas": {
                  "Stream": {
                    "type": "object",
                    "properties": { "x": { "type": "string" } }
                  },
                  "Attachment": {
                    "type": "object",
                    "required": ["content"],
                    "properties": {
                      "content": { "type": "string", "format": "binary" }
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record Stream", generatedCode, StringComparison.Ordinal);
        Assert.Contains(
            "file sealed class OpenApiGeneratedBinaryStreamJsonConverter : global::System.Text.Json.Serialization.JsonConverter<global::System.IO.Stream>",
            generatedCode,
            StringComparison.Ordinal);
        Assert.Contains("public required global::System.IO.Stream Content { get; init; }", generatedCode, StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Fact]
    public async Task Generate_FromText_JsonPolymorphicAttributeSchemaWithOneOf_Compiles()
    {
        const string spec = """
            {
              "openapi": "3.0.3",
              "info": { "title": "T", "version": "1" },
              "components": {
                "schemas": {
                  "JsonPolymorphicAttribute": {
                    "type": "object",
                    "properties": { "x": { "type": "string" } }
                  },
                  "Cat": {
                    "type": "object",
                    "properties": { "kind": { "type": "string" }, "meow": { "type": "string" } }
                  },
                  "Dog": {
                    "type": "object",
                    "properties": { "kind": { "type": "string" }, "bark": { "type": "string" } }
                  },
                  "Pet": {
                    "oneOf": [
                      { "$ref": "#/components/schemas/Cat" },
                      { "$ref": "#/components/schemas/Dog" }
                    ],
                    "discriminator": {
                      "propertyName": "kind"
                    }
                  }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });

        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record JsonPolymorphicAttribute", generatedCode, StringComparison.Ordinal);
        Assert.Contains(
            "[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\")]",
            generatedCode,
            StringComparison.Ordinal);

        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    #endregion

    #region F8-03 order-independent name collision resolution

    [Fact]
    public async Task Generate_FromText_DifferentiatedNamesMatchingNaturalNames_CompilesWithWarningsAsErrors()
    {
        const string spec = """
            {
              "openapi": "3.1.0",
              "info": { "title": "t", "version": "1" },
              "components": {
                "schemas": {
                  "M": {
                    "type": "object",
                    "properties": {
                      "fooBar": { "type": "string" },
                      "FooBar": { "type": "string" },
                      "FooBarCamelCase": { "type": "string" }
                    }
                  },
                  "fooBar": { "type": "object" },
                  "FooBar": { "type": "object" },
                  "FooBarCamelCase": { "type": "string" }
                }
              }
            }
            """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });
        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public partial record FooBar", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public partial record FooBar2", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct FooBarCamelCase(string Value) : IOpenApiGeneratedTypeAlias<FooBarCamelCase, string>", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("FooBarCamelCase2", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public string? FooBar { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public string? FooBar2 { get; init; }", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public string? FooBarCamelCase { get; init; }", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Generate_FromText_FooFooFooLowercase_CompilesWithWarningsAsErrors(bool reversed)
    {
        string spec = reversed
            ? """
              {
                "openapi": "3.0.3",
                "info": { "title": "T", "version": "1" },
                "components": {
                  "schemas": {
                    "FooLowercase": { "type": "string" },
                    "Foo": { "type": "string" },
                    "foo": { "type": "string" }
                  }
                }
              }
              """
            : """
              {
                "openapi": "3.0.3",
                "info": { "title": "T", "version": "1" },
                "components": {
                  "schemas": {
                    "foo": { "type": "string" },
                    "Foo": { "type": "string" },
                    "FooLowercase": { "type": "string" }
                  }
                }
              }
              """;

        var generator = new CSharpSchemaGenerator(new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "GeneratedModels"
        });
        string generatedCode = generator.GenerateFromText(spec);

        Assert.Contains("public readonly partial record struct Foo(string Value) : IOpenApiGeneratedTypeAlias<Foo, string>", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct Foo2(string Value) : IOpenApiGeneratedTypeAlias<Foo2, string>", generatedCode, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct FooLowercase(string Value) : IOpenApiGeneratedTypeAlias<FooLowercase, string>", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("FooLowercase2", generatedCode, StringComparison.Ordinal);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: true, treatWarningsAsErrors: true);
        await AssertGeneratedCodeCompilesAsync(generatedCode, implicitUsings: false, treatWarningsAsErrors: true);
    }

    #endregion
}
