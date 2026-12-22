using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator.Tests;

/// <summary>
/// Tests for <see cref="CSharpCodeEmitter"/> — verifying the generated C# code structure and content.
/// </summary>
public class CSharpCodeEmitterTests
{
    private static string Generate(IDictionary<string, IOpenApiSchema> schemas, GeneratorOptions? options = null)
    {
        GeneratorOptions opts = options ?? new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels"
        };
        GenerationPlan plan = GenerationPlanner.Build(opts, schemas);
        var emitter = new CSharpCodeEmitter(plan);
        return emitter.Emit();
    }

    #region Record Generation

    [Fact]
    public void Emit_SimpleRecord_GeneratesCorrectCode()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = "A user",
                Required = new HashSet<string> { "name", "email" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "The user's name" },
                    ["email"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "The user's email" },
                    ["age"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record User", result, StringComparison.Ordinal);

        Assert.Contains("public required string Name { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required string Email { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public int? Age { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"name\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"email\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"age\")]", result, StringComparison.Ordinal);

        Assert.Contains("/// <summary>", result, StringComparison.Ordinal);
        Assert.Contains("/// A user", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_RecordWithNullableProperties_HandlesNullability()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Item"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "requiredNullable", "requiredNonNull" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["requiredNullable"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                    ["requiredNonNull"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["optionalField"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["optionalNullable"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required string? RequiredNullable { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public required string RequiredNonNull { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public string? OptionalField { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public string? OptionalNullable { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_WithOmitJsonPropertyNameAttributes_SkipsPropertyAttributes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["firstName"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["email"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas, new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            OmitJsonPropertyNameAttributes = true
        });

        Assert.Contains("public string? FirstName { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public string? Email { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"firstName\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"email\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_RecordWithDateTimeFormats_MapsCorrectly()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Timestamps"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "createdAt", "date", "id" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["createdAt"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date-time" },
                    ["date"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date" },
                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
                    ["optionalUri"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri" }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required global::System.DateTimeOffset CreatedAt { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.DateOnly Date { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Guid Id { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Uri? OptionalUri { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_RecordWithArrayProperties_GeneratesCorrectTypes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Container"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "items" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["items"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String }
                    },
                    ["numbers"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyList<string> Items { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<int>? Numbers { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_RecordWithRefProperty_GeneratesCorrectType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Person"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "address" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["address"] = new OpenApiSchemaReference("Address"),
                    ["alternativeAddress"] = new OpenApiSchemaReference("Address")
                }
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

        string result = Generate(schemas);

        Assert.Contains("public required Address Address { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public Address? AlternativeAddress { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_WithModelPrefix_PrefixesGeneratedTypeDeclarationsAndReferences()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Order"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "status", "address" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"pending",
                            (JsonNode)"complete"
                        ]
                    },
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
            }
        };

        string result = Generate(schemas, new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            ModelPrefix = "Api"
        });

        Assert.Contains("public enum ApiStatus", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiOrder", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiAddress", result, StringComparison.Ordinal);
        Assert.Contains("public required ApiStatus Status { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required ApiAddress Address { get; init; }", result, StringComparison.Ordinal);
    }

    #endregion

    #region Enum Generation

    [Fact]
    public void Emit_StringEnum_GeneratesCorrectCode()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Status"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Description = "Status values",
                Enum =
                [
                    (JsonNode)"active",
                    (JsonNode)"inactive",
                    (JsonNode)"banned"
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum Status", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(global::System.Text.Json.Serialization.JsonStringEnumConverter<Status>))]", result, StringComparison.Ordinal);
        Assert.Contains("Active", result, StringComparison.Ordinal);
        Assert.Contains("Inactive", result, StringComparison.Ordinal);
        Assert.Contains("Banned", result, StringComparison.Ordinal);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"active\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"inactive\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"banned\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"active\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_EnumWithDuplicateMemberNames_DeduplicatesWithSuffixes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Relationship"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum =
                [
                    (JsonNode)"unknown",
                    (JsonNode)"direct",
                    (JsonNode)"transitive",
                    (JsonNode)"inconclusive",
                    (JsonNode)""
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum Relationship", result, StringComparison.Ordinal);

        Assert.Contains("Unknown,", result, StringComparison.Ordinal);

        Assert.Contains("Unknown2", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"unknown\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_IntegerEnum_GeneratesCorrectCode()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["HttpStatusCode"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Enum =
                [
                    (JsonNode)200,
                    (JsonNode)404,
                    (JsonNode)500
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum HttpStatusCode", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public enum HttpStatusCode :", result, StringComparison.Ordinal);
        Assert.Contains("_200 = 200", result, StringComparison.Ordinal);
        Assert.Contains("_404 = 404", result, StringComparison.Ordinal);
        Assert.Contains("_500 = 500", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_Int64IntegerEnum_WithPositiveOutOfIntValue_UsesLongUnderlyingType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["BigEnum"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Format = "int64",
                Enum =
                [
                    (JsonNode)2147483648L
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum BigEnum : long", result, StringComparison.Ordinal);
        Assert.Contains("_2147483648 = 2147483648", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_Int64IntegerEnum_WithNegativeOutOfIntValue_UsesLongUnderlyingType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["BigEnum"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Format = "int64",
                Enum =
                [
                    (JsonNode)(-2147483649L)
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum BigEnum : long", result, StringComparison.Ordinal);
        Assert.Contains("Minus2147483649 = -2147483649", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_IntegerEnum_WithValueOutsideIntRangeWithoutInt64Format_UsesLongUnderlyingType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["BigEnum"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Enum =
                [
                    (JsonNode)2147483648L,
                    (JsonNode)(-2147483649L)
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum BigEnum : long", result, StringComparison.Ordinal);
        Assert.Contains("_2147483648 = 2147483648", result, StringComparison.Ordinal);
        Assert.Contains("Minus2147483649 = -2147483649", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineInt64IntegerEnum_WithOutOfIntValue_UsesLongUnderlyingType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Entry"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["BigValue"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Format = "INT64",
                        Enum =
                        [
                            (JsonNode)2147483648L
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Entry", result, StringComparison.Ordinal);
        Assert.Contains("public enum BigValue : long", result, StringComparison.Ordinal);
        Assert.Contains("public BigValue? BigValue { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("_2147483648 = 2147483648", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_IntegerEnum_WithValueOutsideLongRange_OmitsOutOfRangeInitializer()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["HugeEnum"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Format = "int64",
                Enum =
                [
                    JsonNode.Parse("9223372036854775808")!
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public enum HugeEnum : long", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= ", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_Inline_StringEnum_GeneratesCorrectCode()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Entry"] = new OpenApiSchema
            {
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["Status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"active",
                            (JsonNode)"inactive",
                            (JsonNode)"banned"
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Entry", result, StringComparison.Ordinal);

        Assert.Contains("public enum Status", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(global::System.Text.Json.Serialization.JsonStringEnumConverter<Status>))]", result, StringComparison.Ordinal);
        Assert.Contains("Active", result, StringComparison.Ordinal);
        Assert.Contains("Inactive", result, StringComparison.Ordinal);
        Assert.Contains("Banned", result, StringComparison.Ordinal);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"active\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"inactive\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"banned\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"active\")]", result, StringComparison.Ordinal);
    }

    #endregion

    #region Composition (allOf)

    [Fact]
    public void Emit_AllOfInheritance_GeneratesRecordWithBase()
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
                        Required = new HashSet<string> { "indoor" },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["indoor"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                            ["declawed"] = new OpenApiSchema { Type = JsonSchemaType.Boolean }
                        }
                    }
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Cat : Pet", result, StringComparison.Ordinal);

        Assert.Contains("public required bool Indoor { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public bool? Declawed { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_AllOfReferencingTypeAliasOrEnum_DoesNotEmitInheritance()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Id"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uuid"
            },
            ["ConstrainedId"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchemaReference("Id"),
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 5
                    }
                ]
            },
            ["Status"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = [JsonValue.Create("a"), JsonValue.Create("b")]
            },
            ["StatusAlias"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchemaReference("Status")
                ]
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain("ConstrainedId : Id", result, StringComparison.Ordinal);
        Assert.DoesNotContain("StatusAlias : Status", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct ConstrainedId(global::System.Guid Value)", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct StatusAlias(Status Value)", result, StringComparison.Ordinal);
    }

    #endregion

    #region Union Types (oneOf)

    [Fact]
    public void Emit_OneOfWithDiscriminator_GeneratesAbstractRecordWithAttributes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Circle"),
                    new OpenApiSchemaReference("Rectangle")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "shapeType",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["circle"] = new OpenApiSchemaReference("Circle"),
                        ["rectangle"] = new OpenApiSchemaReference("Rectangle")
                    }
                }
            },
            ["Circle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["radius"] = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "double" }
                }
            },
            ["Rectangle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["width"] = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "double" },
                    ["height"] = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "double" }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record Shape", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Circle : Shape", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Rectangle : Shape", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Rectangle), \"rectangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"shapeType\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfWithDiscriminator_EscapesQuotedMappingKeysAndPropertyName()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Circle"),
                    new OpenApiSchemaReference("Rectangle")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind\"Name",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["circle\"kind"] = new OpenApiSchemaReference("Circle"),
                        ["rectangle"] = new OpenApiSchemaReference("Rectangle")
                    }
                }
            },
            ["Circle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object
            },
            ["Rectangle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\\\"kind\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Rectangle), \"rectangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\\\"Name\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("\"circle\"kind\"", result, StringComparison.Ordinal);
        Assert.DoesNotContain("\"kind\"Name\"", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfWithDiscriminator_EscapesBackslashAndNewlineMappingKeysAndPropertyName()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Circle"),
                    new OpenApiSchemaReference("Rectangle")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind\\Name\nLine",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["circle\\kind\nnew"] = new OpenApiSchemaReference("Circle"),
                        ["rectangle"] = new OpenApiSchemaReference("Rectangle")
                    }
                }
            },
            ["Circle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object
            },
            ["Rectangle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\\\\kind\\nnew\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Rectangle), \"rectangle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\\\\Name\\nLine\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("circle\\kind\nnew", result, StringComparison.Ordinal);
        Assert.DoesNotContain("kind\\Name\nLine", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfWithDiscriminator_OmitsVariantDiscriminatorProperty()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Circle")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["circle"] = new OpenApiSchemaReference("Circle")
                    }
                }
            },
            ["Circle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "kind", "radius" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["kind"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["radius"] = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "double" }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Circle : Shape", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"radius\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPropertyName(\"kind\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public required string Kind", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfVariantReferencedByMultipleUnions_DerivesOnlyFirstUnion()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["First"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Shared"),
                    new OpenApiSchemaReference("OnlyFirst")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["shared"] = new OpenApiSchemaReference("Shared"),
                        ["onlyFirst"] = new OpenApiSchemaReference("OnlyFirst")
                    }
                }
            },
            ["Second"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Shared"),
                    new OpenApiSchemaReference("OnlySecond")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["sharedSecond"] = new OpenApiSchemaReference("Shared"),
                        ["onlySecond"] = new OpenApiSchemaReference("OnlySecond")
                    }
                }
            },
            ["Shared"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["kind"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["value"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["OnlyFirst"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["first"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["OnlySecond"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["second"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Shared : First", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public partial record Shared : Second", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Shared), \"shared\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Shared), \"sharedSecond\")]", result, StringComparison.Ordinal);
        Assert.Equal(1, result.Split("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Shared),").Length - 1);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(OnlyFirst), \"onlyFirst\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(OnlySecond), \"onlySecond\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfVariantWithAllOfBase_SkipsUnionDerivation()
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
                            ["meow"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                ]
            },
            ["Circle"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["radius"] = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "double" }
                }
            },
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Cat"),
                    new OpenApiSchemaReference("Circle")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["cat"] = new OpenApiSchemaReference("Cat"),
                        ["circle"] = new OpenApiSchemaReference("Circle")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Cat : Pet", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Circle : Shape", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public partial record Cat : Shape", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Cat)", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), \"circle\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPolymorphic(TypeDiscriminatorPropertyName = \"kind\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfWithoutDiscriminator_GeneratesAbstractRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Result"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("SuccessResult"),
                    new OpenApiSchemaReference("ErrorResult")
                ]
            },
            ["SuccessResult"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["data"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["ErrorResult"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["error"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record Result", result, StringComparison.Ordinal);
        Assert.Contains("public partial record SuccessResult : Result", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ErrorResult : Result", result, StringComparison.Ordinal);
        Assert.Contains("Union of: SuccessResult | ErrorResult", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPolymorphic(", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_OneOfWithoutDiscriminator_EscapesVariantReferenceIds()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Result"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("Alpha\"One"),
                    new OpenApiSchemaReference("Beta\\Two\nLine")
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record Result", result, StringComparison.Ordinal);
        Assert.Contains("Union of: AlphaOne | BetaTwoLine", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonPolymorphic(", result, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Alpha\"One\"", result, StringComparison.Ordinal);
        Assert.DoesNotContain("Beta\\Two\nLine", result, StringComparison.Ordinal);
    }

    #endregion

    #region Type Aliases

    [Fact]
    public void Emit_TypeAlias_GeneratesRecordStruct()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["ObjectId"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uuid",
                Description = "A UUID identifier"
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedTypeAliasJsonConverter<ObjectId, global::System.Guid>))]", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct ObjectId(global::System.Guid Value) : IOpenApiGeneratedTypeAlias<ObjectId, global::System.Guid>", result, StringComparison.Ordinal);
        Assert.Contains("public static ObjectId Create(global::System.Guid value) => new(value);", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_TypeAlias_GeneratesConverterInfrastructure()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["ObjectId"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uuid"
            }
        };

        string result = Generate(schemas);

        Assert.Contains("using System.Text.Json;", result, StringComparison.Ordinal);
        Assert.Contains("file interface IOpenApiGeneratedTypeAlias<TSelf, TValue>", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedTypeAliasJsonConverter<TAlias, TValue> : global::System.Text.Json.Serialization.JsonConverter<TAlias>", result, StringComparison.Ordinal);
        Assert.Contains("where TAlias : struct, IOpenApiGeneratedTypeAlias<TAlias, TValue>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_BinaryTypeAlias_UsesSpecializedStreamConverter()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["FileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "binary"
            }
        };

        string result = Generate(schemas);

        Assert.Contains("using System;", result, StringComparison.Ordinal);
        Assert.Contains("using System.IO;", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamTypeAliasJsonConverter<TAlias, TValue> : global::System.Text.Json.Serialization.JsonConverter<TAlias>", result, StringComparison.Ordinal);
        Assert.Contains("where TAlias : struct, IOpenApiGeneratedTypeAlias<TAlias, TValue>", result, StringComparison.Ordinal);
        Assert.Contains("where TValue : global::System.IO.Stream?", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamTypeAliasJsonConverter<FileContent, global::System.IO.Stream>))]", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct FileContent(global::System.IO.Stream Value) : IOpenApiGeneratedTypeAlias<FileContent, global::System.IO.Stream>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NullableBinaryTypeAlias_UsesNullableStreamConverterArgument()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["NullableFileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
                Format = "binary"
            }
        };

        string result = Generate(schemas);

        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamTypeAliasJsonConverter<TAlias, TValue> : global::System.Text.Json.Serialization.JsonConverter<TAlias>", result, StringComparison.Ordinal);
        Assert.Contains("where TAlias : struct, IOpenApiGeneratedTypeAlias<TAlias, TValue>", result, StringComparison.Ordinal);
        Assert.Contains("where TValue : global::System.IO.Stream?", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamTypeAliasJsonConverter<NullableFileContent, global::System.IO.Stream?>))]", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct NullableFileContent(global::System.IO.Stream? Value) : IOpenApiGeneratedTypeAlias<NullableFileContent, global::System.IO.Stream?>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DirectBinaryStreamProperty_UsesSharedStreamConverter()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Attachment"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "content" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["content"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "binary"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("using System.Text.Json;", result, StringComparison.Ordinal);
        Assert.Contains("using System;", result, StringComparison.Ordinal);
        Assert.Contains("using System.IO;", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamJsonConverter : global::System.Text.Json.Serialization.JsonConverter<global::System.IO.Stream>", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamJsonConverter))]", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.IO.Stream Content { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DirectBinaryStreamProperty_GeneratesNullHandlingBranches()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Attachment"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["content"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "binary"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null)", result, StringComparison.Ordinal);
        Assert.Contains("return null;", result, StringComparison.Ordinal);
        Assert.Contains("if (value is null)", result, StringComparison.Ordinal);
        Assert.Contains("writer.WriteNullValue();", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_BinaryStreamArrayProperty_UsesCollectionConverterFactory()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["files"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("using System.IO;", result, StringComparison.Ordinal);
        Assert.Contains("using System.Text.Json;", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamJsonConverter : global::System.Text.Json.Serialization.JsonConverter<global::System.IO.Stream>", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory : global::System.Text.Json.Serialization.JsonConverterFactory", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamListJsonConverter<TCollection, TElement> : global::System.Text.Json.Serialization.JsonConverter<TCollection>", result, StringComparison.Ordinal);
        Assert.Contains("file sealed class OpenApiGeneratedBinaryStreamDictionaryJsonConverter<TCollection, TValue> : global::System.Text.Json.Serialization.JsonConverter<TCollection>", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>? Files { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_BinaryStreamDictionaryProperty_UsesCollectionConverterFactory()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["files"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyDictionary<string, global::System.IO.Stream>? Files { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_BinaryStreamExtensionData_UsesCollectionConverterFactory()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                },
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains(
            """
                [global::System.Text.Json.Serialization.JsonExtensionData]
                [global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]
                public global::System.Collections.Generic.IReadOnlyDictionary<string, global::System.Collections.Generic.IReadOnlyList<global::System.IO.Stream>>? AdditionalProperties { get; init; }
            """,
            result,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_ModelPropertyContainingStream_DoesNotUseCollectionConverter()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Nested"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["files"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                    }
                }
            },
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["nested"] = new OpenApiSchemaReference("Nested")
                }
            }
        };

        string result = Generate(schemas);

        const string attribute = "[global::System.Text.Json.Serialization.JsonConverter(typeof(OpenApiGeneratedBinaryStreamCollectionJsonConverterFactory))]";
        int occurrences = result.Split(attribute, StringSplitOptions.None).Length - 1;
        Assert.Equal(1, occurrences);
        Assert.Contains("public Nested? Nested { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_WithInlinePrimitiveTypeAliases_InlinesAliasUsagesAndSkipsWrapperType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["AlertCreatedAt"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "date-time"
            },
            ["Alert"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "createdAt" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["createdAt"] = new OpenApiSchemaReference("AlertCreatedAt")
                }
            }
        };

        string result = Generate(schemas, new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            InlinePrimitiveTypeAliases = true
        });

        Assert.DoesNotContain("public record struct AlertCreatedAt(global::System.DateTimeOffset Value)", result, StringComparison.Ordinal);
        Assert.DoesNotContain("IOpenApiGeneratedTypeAlias<", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.DateTimeOffset CreatedAt { get; init; }", result, StringComparison.Ordinal);
    }

    #endregion

    #region File Structure

    [Fact]
    public void Emit_WithFileHeader_IncludesAutoGenComment()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Empty"] = new OpenApiSchema { Type = JsonSchemaType.Object }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = true,
            Namespace = "Test"
        };

        string result = Generate(schemas, options);

        Assert.Contains("// <auto-generated>", result, StringComparison.Ordinal);
        Assert.Contains("// This file was auto-generated by OpenApiCodeGenerator.", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_WithNullableEnabled_IncludesDirective()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Empty"] = new OpenApiSchema { Type = JsonSchemaType.Object }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        };

        string result = Generate(schemas, options);

        Assert.Contains("#nullable enable", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_IncludesSuppressionForUnusedUsings()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Empty"] = new OpenApiSchema { Type = JsonSchemaType.Object }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        };

        string result = Generate(schemas, options);

        Assert.Contains("#pragma warning disable CA1041, CA1711, CA1720, CS0612, CS0618, CS8019, CS9042", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_WithJsonAttributes_IncludesUsingStatement()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Empty"] = new OpenApiSchema { Type = JsonSchemaType.Object }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "Test"
        };

        string result = Generate(schemas, options);

        Assert.Contains("using System.Text.Json.Serialization;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_SetsNamespace()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Empty"] = new OpenApiSchema { Type = JsonSchemaType.Object }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "MyApp.Models"
        };

        string result = Generate(schemas, options);

        Assert.Contains("namespace MyApp.Models;", result, StringComparison.Ordinal);
    }

    #endregion

    #region Empty Object

    [Fact]
    public void Emit_EmptyObject_GeneratesEmptyRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["EmptyObject"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = "An empty object"
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record EmptyObject", result, StringComparison.Ordinal);
    }

    #endregion

    #region Unicode line separators in doc comments

    [Theory]
    [InlineData("\u0085")]
    [InlineData("\u2028")]
    [InlineData("\u2029")]
    public void Emit_SchemaDescriptionWithUnicodeLineSeparator_SplitsDocCommentLines(string separator)
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Thing"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = $"before{separator}after",
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain(separator, result, StringComparison.Ordinal);
        Assert.Contains("/// before", result, StringComparison.Ordinal);
        Assert.Contains("/// after", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\u0085")]
    [InlineData("\u2028")]
    [InlineData("\u2029")]
    public void Emit_PropertyDescriptionWithUnicodeLineSeparator_SplitsDocCommentLines(string separator)
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Thing"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Description = $"before{separator}after"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain(separator, result, StringComparison.Ordinal);
        Assert.Contains("/// before", result, StringComparison.Ordinal);
        Assert.Contains("/// after", result, StringComparison.Ordinal);
    }

    #endregion

    #region Without Doc Comments

    [Fact]
    public void Emit_WithoutDocComments_DoesNotIncludeSummary()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = "A user",
                Required = new HashSet<string> { "name" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Description = "The name"
                    }
                }
            }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            GenerateDocComments = false,
            Namespace = "Test"
        };

        string result = Generate(schemas, options);

        Assert.DoesNotContain("/// <summary>", result, StringComparison.Ordinal);
        Assert.DoesNotContain("/// A user", result, StringComparison.Ordinal);
    }

    #endregion

    #region CS9031: Required member hiding in inheritance

    [Fact]
    public void Emit_DerivedRecord_DoesNotRedeclareBaseProperties()
    {
        var sharedProperties = new Dictionary<string, IOpenApiSchema>
        {
            ["@odata.type"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["id"] = new OpenApiSchema { Type = JsonSchemaType.String }
        };

        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Entity"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "@odata.type" },
                Properties = sharedProperties
            },
            ["WorkbookTable"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchemaReference("Entity"),
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> { "@odata.type" },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["@odata.type"] = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["id"] = new OpenApiSchema { Type = JsonSchemaType.String },

                            ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record WorkbookTable : Entity", result, StringComparison.Ordinal);

        Assert.Contains("public string? Name { get; init; }", result, StringComparison.Ordinal);

        string workbookSection = result.Substring(result.IndexOf("public partial record WorkbookTable", StringComparison.Ordinal));
        string workbookBody = workbookSection.Substring(0, workbookSection.IndexOf('}', StringComparison.Ordinal) + 1);

        Assert.DoesNotContain("odataType", workbookBody, StringComparison.Ordinal);

        Assert.DoesNotContain("public string? Id", workbookBody, StringComparison.Ordinal);
    }

    #endregion

    #region CS0102: Duplicate property names after PascalCase conversion

    [Fact]
    public void Emit_DuplicatePropertyNamesAfterPascalCase_DifferentiatesMeaningfully()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Asset"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["_id"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Asset", result, StringComparison.Ordinal);

        Assert.Contains("public string? Name { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public string? Id { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"id\")]", result, StringComparison.Ordinal);

        Assert.Contains("public string? UnderscoreId { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"_id\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_TripleDuplicatePropertyNames_DifferentiatesMeaningfully()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Widget"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["_name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["Name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public string? Name { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"Name\")]", result, StringComparison.Ordinal);

        Assert.Contains("public string? UnderscoreName { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"_name\")]", result, StringComparison.Ordinal);

        Assert.Contains("public string? NameLowercase { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"name\")]", result, StringComparison.Ordinal);
    }

    #endregion

    #region CS8863: Duplicate type names from different schemas

    [Fact]
    public void Emit_SchemasWithSameTypeName_EmitsBothWithDifferentiatedNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["my_string"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["myString"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public readonly partial record struct MyString(string Value) : IOpenApiGeneratedTypeAlias<MyString, string>", result, StringComparison.Ordinal);

        Assert.Contains("public readonly partial record struct MyUnderscoreString(string Value) : IOpenApiGeneratedTypeAlias<MyUnderscoreString, string>", result, StringComparison.Ordinal);

        Assert.Contains("public partial record User", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_SchemasWithDifferentCasingProducingSameTypeName_EmitsBothWithDifferentiatedNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["myType"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["MyType"] = new OpenApiSchema { Type = JsonSchemaType.String },
        };

        string result = Generate(schemas);

        Assert.Contains("public readonly partial record struct MyType(string Value) : IOpenApiGeneratedTypeAlias<MyType, string>", result, StringComparison.Ordinal);

        Assert.Contains("public readonly partial record struct MyTypeCamelCase(string Value) : IOpenApiGeneratedTypeAlias<MyTypeCamelCase, string>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_ReferenceToCollisionDifferentiatedSchema_ResolvesToDifferentiatedTypeName()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["a"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["b"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["target"] = new OpenApiSchemaReference("foo")
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record FooLowercase", result, StringComparison.Ordinal);
        Assert.Contains("public string? A { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Foo", result, StringComparison.Ordinal);
        Assert.Contains("public string? B { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public FooLowercase? Target { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public Foo? Target { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_AllOfDerivedFromCollisionDifferentiatedSchema_UsesDifferentiatedBaseType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["a"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["b"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Derived"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchemaReference("foo"),
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["extra"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Derived : FooLowercase", result, StringComparison.Ordinal);
        Assert.Contains("public string? Extra { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DiscriminatedUnionWithMappingReferencingCollisionDifferentiatedSchema_UsesDifferentiatedTypeNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["a"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["b"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("foo"),
                    new OpenApiSchemaReference("Foo")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind",
                    Mapping = new Dictionary<string, OpenApiSchemaReference>
                    {
                        ["lower"] = new OpenApiSchemaReference("foo"),
                        ["upper"] = new OpenApiSchemaReference("Foo")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(FooLowercase), \"lower\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Foo), \"upper\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DiscriminatedUnionWithoutMappingReferencingCollisionDifferentiatedSchema_UsesDifferentiatedTypeNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["a"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["b"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Shape"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("foo"),
                    new OpenApiSchemaReference("Foo")
                ],
                Discriminator = new OpenApiDiscriminator
                {
                    PropertyName = "kind"
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(FooLowercase), \"foo\")]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonDerivedType(typeof(Foo), \"Foo\")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_SimpleUnionReferencingCollisionDifferentiatedSchema_UsesDifferentiatedTypeNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["a"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["b"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Choice"] = new OpenApiSchema
            {
                OneOf =
                [
                    new OpenApiSchemaReference("foo"),
                    new OpenApiSchemaReference("Foo")
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("Union of: FooLowercase | Foo", result, StringComparison.Ordinal);
        Assert.Contains("public partial record FooLowercase : Choice", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Foo : Choice", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultValueReferencingCollisionDifferentiatedEnum_UsesDifferentiatedEnumMember()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = [(JsonNode)"a"]
            },
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = [(JsonNode)"b"]
            },
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["target"] = new OpenApiSchemaReference("foo")
                    {
                        Default = JsonValue.Create("a")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public FooLowercase Target { get; init; } = TestModels.FooLowercase.A;", result, StringComparison.Ordinal);
    }

    #endregion

    #region additionalProperties alongside regular properties

    [Fact]
    public void Emit_RecordWithAdditionalPropertiesAlongsideRegularProperties_EmitsJsonExtensionData()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Flexible"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "name" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                },
                AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.Object }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Flexible", result, StringComparison.Ordinal);
        Assert.Contains("public required string Name { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonExtensionData]", result, StringComparison.Ordinal);
        Assert.Contains("AdditionalProperties", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_AllOfInlinePropertiesWithAdditionalProperties_EmitsJsonExtensionData()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Composed"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> { "known" },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["known"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                ],
                AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.Integer }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Composed", result, StringComparison.Ordinal);
        Assert.Contains("public required string Known { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonExtensionData]", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyDictionary<string, int>? AdditionalProperties { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_AdditionalPropertiesOnInlineAllOfMember_EmitsJsonExtensionData()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Composed"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> { "known" },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["known"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        },
                        AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.Integer }
                    }
                ]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Composed", result, StringComparison.Ordinal);
        Assert.Contains("public required string Known { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonExtensionData]", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyDictionary<string, int>? AdditionalProperties { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DerivedRecordWithRefBaseAndAdditionalProperties_EmitsJsonExtensionData()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Base"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "baseKnown" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["baseKnown"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Composed"] = new OpenApiSchema
            {
                AllOf =
                [
                    new OpenApiSchemaReference("Base")
                ],
                AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.Integer }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Composed : Base", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonExtensionData]", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyDictionary<string, int>? AdditionalProperties { get; init; }", result, StringComparison.Ordinal);
    }

    #endregion

    #region DefaultNonNullable

    [Fact]
    public void Emit_DefaultNonNullable_OptionalWithDefault_EmitsNonNullable()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["enabled"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Boolean,
                        Default = JsonValue.Create(true)
                    },
                    ["threshold"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Format = "int32"
                    }
                }
            }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            DefaultNonNullable = true
        };

        string result = Generate(schemas, options);

        Assert.Contains("public bool Enabled { get; init; } = true;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("bool? Enabled", result, StringComparison.Ordinal);

        Assert.Contains("public int? Threshold { get; init; }", result, StringComparison.Ordinal);
    }

    #endregion

    #region Inline Enum Dedup and Conflict Resolution

    [Fact]
    public void Emit_MatchingInlineEnumsAcrossSchemas_EmitsOnce()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Order"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"active",
                            (JsonNode)"inactive"
                        ]
                    }
                }
            },
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"active",
                            (JsonNode)"inactive"
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public Status? Status { get; init; }", result, StringComparison.Ordinal);

        int enumCount = CountOccurrences(result, "public enum Status");
        Assert.Equal(1, enumCount);
    }

    [Fact]
    public void Emit_ConflictingInlineEnumsAcrossSchemas_EmitsBothWithDifferentiatedNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Order"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"pending",
                            (JsonNode)"shipped",
                            (JsonNode)"delivered"
                        ]
                    }
                }
            },
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"active",
                            (JsonNode)"inactive",
                            (JsonNode)"banned"
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Order", result, StringComparison.Ordinal);
        Assert.Contains("public partial record User", result, StringComparison.Ordinal);

        int enumCount = CountOccurrences(result, "public enum ");
        Assert.Equal(2, enumCount);

        Assert.Contains("Pending", result, StringComparison.Ordinal);
        Assert.Contains("Shipped", result, StringComparison.Ordinal);
        Assert.Contains("Active", result, StringComparison.Ordinal);
        Assert.Contains("Banned", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_MixedMatchingAndConflictingInlineEnums_HandlesCorrectly()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Order"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"active",
                            (JsonNode)"inactive"
                        ]
                    }
                }
            },
            ["Invoice"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"active",
                            (JsonNode)"inactive"
                        ]
                    }
                }
            },
            ["Ticket"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"open",
                            (JsonNode)"closed"
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        int enumCount = CountOccurrences(result, "public enum ");
        Assert.Equal(2, enumCount);
    }

    private static int CountOccurrences(string text, string substring)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(substring, index, StringComparison.Ordinal)) != -1)
        {
            count++;
            index += substring.Length;
        }
        return count;
    }

    #endregion

    #region Inline Object Hoisting

    [Fact]
    public void Emit_InlineObjectProperty_GeneratesNamedRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "id", "permissions" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
                    ["permissions"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["issues"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                            ["pullRequests"] = new OpenApiSchema { Type = JsonSchemaType.Boolean }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record UserPermissions", result, StringComparison.Ordinal);
        Assert.Contains("public bool? Issues { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public bool? PullRequests { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public required UserPermissions Permissions { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Permissions", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectWithoutExplicitType_GeneratesNamedRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "metadata" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["metadata"] = new OpenApiSchema
                    {
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["key"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record UserMetadata", result, StringComparison.Ordinal);
        Assert.Contains("public required UserMetadata Metadata { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Metadata", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectOptionalProperty_MakesTypeNullable()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["profile"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["bio"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record UserProfile", result, StringComparison.Ordinal);

        Assert.Contains("public UserProfile? Profile { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NestedInlineObjects_GeneratesAllLevels()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["App"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "config" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["config"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> { "database" },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["database"] = new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Properties = new Dictionary<string, IOpenApiSchema>
                                {
                                    ["host"] = new OpenApiSchema { Type = JsonSchemaType.String },
                                    ["port"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                                }
                            }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record AppConfig", result, StringComparison.Ordinal);
        Assert.Contains("public partial record AppConfigDatabase", result, StringComparison.Ordinal);
        Assert.Contains("public required AppConfig Config { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required AppConfigDatabase Database { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectInArrayItem_GeneratesNamedRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Repository"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "webhooks" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["webhooks"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Properties = new Dictionary<string, IOpenApiSchema>
                            {
                                ["url"] = new OpenApiSchema { Type = JsonSchemaType.String },
                                ["active"] = new OpenApiSchema { Type = JsonSchemaType.Boolean }
                            }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record RepositoryWebhooks", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyList<RepositoryWebhooks> Webhooks { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("global::System.Collections.Generic.IReadOnlyList<object>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectWithRefProperty_UsesRefType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "owner" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["owner"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["address"] = new OpenApiSchemaReference("Address")
                        }
                    }
                }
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

        string result = Generate(schemas);

        Assert.Contains("public partial record UserOwner", result, StringComparison.Ordinal);
        Assert.Contains("public required UserOwner Owner { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public Address? Address { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectWithInlineEnum_GeneratesBothTypes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Repo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "settings" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["settings"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["visibility"] = new OpenApiSchema
                            {
                                Type = JsonSchemaType.String,
                                Enum = [(JsonNode) "public", (JsonNode) "private"]
                            }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record RepoSettings", result, StringComparison.Ordinal);
        Assert.Contains("public required RepoSettings Settings { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public enum Visibility", result, StringComparison.Ordinal);
        Assert.Contains("Public", result, StringComparison.Ordinal);
        Assert.Contains("Private", result, StringComparison.Ordinal);
        Assert.Contains("public Visibility? Visibility { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectWithModelPrefix_PrefersPrefix()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "permissions" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["permissions"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["admin"] = new OpenApiSchema { Type = JsonSchemaType.Boolean }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas, new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            ModelPrefix = "Api"
        });

        Assert.Contains("public partial record ApiUser", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiUserPermissions", result, StringComparison.Ordinal);
        Assert.Contains("public required ApiUserPermissions Permissions { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectWithAdditionalProperties_EmitsExtensionData()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Webhook"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "config" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["config"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["url"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        },
                        AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record WebhookConfig", result, StringComparison.Ordinal);
        Assert.Contains("public required WebhookConfig Config { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("[global::System.Text.Json.Serialization.JsonExtensionData]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_MultipleInlineObjectsInSameSchema_GeneratesAllTypes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Integration"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "owner", "permissions" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["owner"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["login"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    },
                    ["permissions"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["issues"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record IntegrationOwner", result, StringComparison.Ordinal);
        Assert.Contains("public partial record IntegrationPermissions", result, StringComparison.Ordinal);
        Assert.Contains("public required IntegrationOwner Owner { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required IntegrationPermissions Permissions { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectNameCollision_DifferentiatesNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "address" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["address"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["city"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            },
            ["UserAddress"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["street"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record UserAddress", result, StringComparison.Ordinal);

        Assert.Contains("public partial record UserAddress2", result, StringComparison.Ordinal);

        Assert.Contains("public required UserAddress2 Address { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectInAdditionalPropertiesValue_GeneratesNamedRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Webhook"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "events" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["events"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        AdditionalProperties = new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Properties = new Dictionary<string, IOpenApiSchema>
                            {
                                ["count"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                            }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record WebhookEvents", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyDictionary<string, WebhookEvents> Events { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("global::System.Collections.Generic.IReadOnlyDictionary<string, object>", result, StringComparison.Ordinal);
    }

    #endregion

    #region Inline allOf / oneOf / anyOf Hoisting

    [Fact]
    public void Emit_InlineAllOfWithoutRef_GeneratesNamedRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Webhook"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "forkee" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["forkee"] = new OpenApiSchema
                    {
                        AllOf =
                        [
                            new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Properties = new Dictionary<string, IOpenApiSchema>
                                {
                                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
                                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                                }
                            }
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record WebhookForkee", result, StringComparison.Ordinal);
        Assert.Contains("public required WebhookForkee Forkee { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public int? Id { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public string? Name { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Forkee", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineOneOfAllRefs_GeneratesAbstractUnionRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Integration"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "owner" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["owner"] = new OpenApiSchema
                    {
                        OneOf =
                        [
                            new OpenApiSchemaReference("SimpleUser"),
                            new OpenApiSchemaReference("Enterprise")
                        ]
                    }
                }
            },
            ["SimpleUser"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["login"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Enterprise"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["slug"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record IntegrationOwner", result, StringComparison.Ordinal);
        Assert.Contains("public partial record SimpleUser : IntegrationOwner", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Enterprise : IntegrationOwner", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", result, StringComparison.Ordinal);
        Assert.Contains("public required IntegrationOwner Owner { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Owner", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineAnyOfAllRefs_GeneratesAbstractUnionRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Deployment"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "reviewer" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["reviewer"] = new OpenApiSchema
                    {
                        AnyOf =
                        [
                            new OpenApiSchemaReference("User"),
                            new OpenApiSchemaReference("Team")
                        ]
                    }
                }
            },
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["login"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Team"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["slug"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record DeploymentReviewer", result, StringComparison.Ordinal);
        Assert.Contains("public partial record User : DeploymentReviewer", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Team : DeploymentReviewer", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", result, StringComparison.Ordinal);
        Assert.Contains("public required DeploymentReviewer Reviewer { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineOneOfInArrayItem_GeneratesUnionRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "reviewers" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["reviewers"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema
                        {
                            OneOf =
                            [
                                new OpenApiSchemaReference("User"),
                                new OpenApiSchemaReference("Team")
                            ]
                        }
                    }
                }
            },
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["login"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Team"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["slug"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record EventReviewers", result, StringComparison.Ordinal);
        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyList<EventReviewers> Reviewers { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("global::System.Collections.Generic.IReadOnlyList<object>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineOneOfMixedTypes_FallsBackToObject()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Page"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "id" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["id"] = new OpenApiSchema
                    {
                        OneOf =
                        [
                            new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
                            new OpenApiSchema { Type = JsonSchemaType.String }
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required object Id { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_EmptyObjectProperty_GeneratesDictionary()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Webhook"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "payload" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["payload"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required global::System.Collections.Generic.IReadOnlyDictionary<string, object?> Payload { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("public required object Payload", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineAllOfWithMultipleInlineMembers_MergesProperties()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Webhook"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "data" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["data"] = new OpenApiSchema
                    {
                        AllOf =
                        [
                            new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Properties = new Dictionary<string, IOpenApiSchema>
                                {
                                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                                }
                            },
                            new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Properties = new Dictionary<string, IOpenApiSchema>
                                {
                                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                                }
                            }
                        ]
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record WebhookData", result, StringComparison.Ordinal);
        Assert.Contains("public required WebhookData Data { get; init; }", result, StringComparison.Ordinal);

        Assert.Contains("public int? Id { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public string? Name { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineAllOfWithRefAndInlineProps_NotHoisted_UsesInheritance()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Container"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "item" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["item"] = new OpenApiSchema
                    {
                        AllOf =
                        [
                            new OpenApiSchemaReference("Base"),
                            new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Properties = new Dictionary<string, IOpenApiSchema>
                                {
                                    ["extra"] = new OpenApiSchema { Type = JsonSchemaType.String }
                                }
                            }
                        ]
                    }
                }
            },
            ["Base"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                }
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain("public partial record ContainerItem", result, StringComparison.Ordinal);

        Assert.Contains("public required Base Item { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_TopLevelEmptyObject_StillEmitsAsRecord()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["EmptyObject"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = "An empty object"
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record EmptyObject", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineAnyOfNullableUnion_GeneratesAbstractRecordWithDerivedTypes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Deployment"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "reviewer" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["reviewer"] = new OpenApiSchema
                    {
                        AnyOf =
                        [
                            new OpenApiSchemaReference("User"),
                            new OpenApiSchemaReference("Team"),
                            new OpenApiSchema { Type = JsonSchemaType.Null }
                        ]
                    }
                }
            },
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["login"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Team"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["slug"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public abstract partial record DeploymentReviewer", result, StringComparison.Ordinal);

        Assert.Contains("public partial record User : DeploymentReviewer", result, StringComparison.Ordinal);
        Assert.Contains("public partial record Team : DeploymentReviewer", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.Text.Json.Serialization.JsonDerivedType(", result, StringComparison.Ordinal);

        Assert.Contains("public required DeploymentReviewer Reviewer { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_HoistedObjectNameCollisionBetweenTwoHoistedObjects_DifferentiatesNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "bar" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["bar"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["value"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            },
            ["FooBar"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "baz" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["baz"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["value"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record FooBar2", result, StringComparison.Ordinal);
        Assert.Contains("public partial record FooBarBaz", result, StringComparison.Ordinal);
        Assert.Contains("public required FooBar2 Bar { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public required FooBarBaz Baz { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_HoistedObjectNameCollisionWithPrefixedComponent_PreservesOriginalAndDifferentiatesNames()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["bar"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["x"] = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    }
                }
            },
            ["ApiFooBar"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["original"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            },
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["orig"] = new OpenApiSchemaReference("ApiFooBar")
                }
            }
        };
        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            ModelPrefix = "Api"
        };

        GenerationPlan plan = GenerationPlanner.Build(options, schemas);

        Assert.Contains("ApiFooBar", plan.Schemas.Keys);
        Assert.Contains("ApiFooBar2", plan.Schemas.Keys);
        Assert.Equal("ApiApiFooBar", plan.TypeNames["ApiFooBar"]);
        Assert.Equal("ApiFooBar2", plan.TypeNames["ApiFooBar2"]);

        string result = new CSharpCodeEmitter(plan).Emit();

        Assert.Contains("public partial record ApiFoo", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiFooBar2", result, StringComparison.Ordinal);
        Assert.Contains("public ApiFooBar2? Bar { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public string? X { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiApiFooBar", result, StringComparison.Ordinal);
        Assert.Contains("public string? Original { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record ApiHolder", result, StringComparison.Ordinal);
        Assert.Contains("public ApiApiFooBar? Orig { get; init; }", result, StringComparison.Ordinal);
    }

    #endregion

    #region Default Value Emission

    [Fact]
    public void Emit_DefaultBoolTrue_EmitsDefaultValue()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Settings"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["enabled"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Boolean,
                        Default = JsonValue.Create(true)
                    },
                    ["verbose"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Boolean,
                        Default = JsonValue.Create(false)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public bool Enabled { get; init; } = true;", result, StringComparison.Ordinal);
        Assert.Contains("public bool Verbose { get; init; } = false;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultString_EmitsDefaultValue()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Default = JsonValue.Create("default-name")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public string Name { get; init; } = \"default-name\";", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultInteger_EmitsDefaultValue()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["retries"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Format = "int32",
                        Default = JsonValue.Create(3)
                    },
                    ["maxSize"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Format = "int64",
                        Default = JsonValue.Create(1024L)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public int Retries { get; init; } = 3;", result, StringComparison.Ordinal);
        Assert.Contains("public long MaxSize { get; init; } = 1024L;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultNumber_EmitsDefaultValue()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["rate"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Number,
                        Format = "double",
                        Default = JsonValue.Create(0.5)
                    },
                    ["factor"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Number,
                        Format = "float",
                        Default = JsonValue.Create(1.0)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public double Rate { get; init; } = 0.5d;", result, StringComparison.Ordinal);
        Assert.Contains("public float Factor { get; init; } = 1f;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultEnumValue_EmitsEnumMember()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Settings"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["mode"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum =
                        [
                            (JsonNode)"fast",
                            (JsonNode)"slow",
                            (JsonNode)"auto"
                        ],
                        Default = JsonValue.Create("auto")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public Mode? Mode { get; init; } = TestModels.Mode.Auto;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultEnumValue_TopLevelEnum_EmitsEnumMember()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["LogLevel"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum =
                [
                    (JsonNode)"debug",
                    (JsonNode)"info",
                    (JsonNode)"warn",
                    (JsonNode)"error"
                ]
            },
            ["Logger"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchemaReference("LogLevel")
                    {
                        Default = JsonValue.Create("info")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public LogLevel Level { get; init; } = TestModels.LogLevel.Info;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultIntegerEnumValue_EmitsEnumCast()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "level" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Enum =
                        [
                            (JsonNode)1,
                            (JsonNode)2
                        ],
                        Default = JsonValue.Create(1)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required Level Level { get; init; } = (Level)1;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= 1;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultIntegerEnumValue_NullableProperty_EmitsEnumCast()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Enum =
                        [
                            (JsonNode)1,
                            (JsonNode)2
                        ],
                        Default = JsonValue.Create(1)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public Level? Level { get; init; } = (Level)1;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= 1;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultIntegerEnumValue_TopLevelEnum_EmitsEnumCast()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["LogLevel"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Enum =
                [
                    (JsonNode)1,
                    (JsonNode)2
                ]
            },
            ["Logger"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "level" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchemaReference("LogLevel")
                    {
                        Default = JsonValue.Create(1)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required LogLevel Level { get; init; } = (LogLevel)1;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= 1;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultIntegerEnumValue_NullableTopLevelEnum_EmitsEnumCast()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["LogLevel"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Enum =
                [
                    (JsonNode)1,
                    (JsonNode)2
                ]
            },
            ["Logger"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchemaReference("LogLevel")
                    {
                        Default = JsonValue.Create(1)
                    }
                }
            }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            DefaultNonNullable = false
        };

        string result = Generate(schemas, options);

        Assert.Contains("public LogLevel? Level { get; init; } = (LogLevel)1;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= 1;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultLongIntegerEnumValue_EmitsEnumCastWithLongSuffix()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "level" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Enum =
                        [
                            (JsonNode)1,
                            (JsonNode)1024
                        ],
                        Default = JsonValue.Create(1024L)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required Level Level { get; init; } = (Level)1024L;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= 1024;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultEmptyArray_EmitsEmptyCollection()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["tags"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String },
                        Default = new JsonArray()
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<string> Tags { get; init; } = [];", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultNonEmptyStringArray_EmitsElements()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["tags"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String },
                        Default = new JsonArray(JsonValue.Create("alpha"), JsonValue.Create("beta"))
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<string> Tags { get; init; } = [\"alpha\", \"beta\"];", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultTypedArray_EmitsElementsWithItemFormatting()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["LogLevel"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum =
                [
                    (JsonNode)"debug",
                    (JsonNode)"info",
                    (JsonNode)"warn",
                    (JsonNode)"error"
                ]
            },
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["scores"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "decimal" },
                        Default = new JsonArray(JsonValue.Create(1.5), JsonValue.Create(2.25))
                    },
                    ["levels"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchemaReference("LogLevel"),
                        Default = new JsonArray(JsonValue.Create("info"), JsonValue.Create("warn"))
                    },
                    ["ids"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int64" },
                        Default = new JsonArray(JsonValue.Create(1024L))
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<decimal> Scores { get; init; } = [1.5m, 2.25m];", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<LogLevel> Levels { get; init; } = [TestModels.LogLevel.Info, TestModels.LogLevel.Warn];", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<long> Ids { get; init; } = [1024L];", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultNestedArray_EmitsNestedElements()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["grid"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema
                        {
                            Type = JsonSchemaType.Array,
                            Items = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
                        },
                        Default = new JsonArray(
                            new JsonArray(JsonValue.Create(1), JsonValue.Create(2)),
                            new JsonArray(JsonValue.Create(3)))
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.Collections.Generic.IReadOnlyList<int>> Grid { get; init; } = [[1, 2], [3]];", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultArrayWithUnsupportedElement_DoesNotEmitDefault()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["values"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String },
                        Default = new JsonArray(JsonValue.Create("ok"), new JsonObject { ["key"] = "value" })
                    },
                    ["durations"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "duration" },
                        Default = new JsonArray(JsonValue.Create("PT1M"))
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain("Values { get; init; } =", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<global::System.TimeSpan> Durations { get; init; } = [global::System.Xml.XmlConvert.ToTimeSpan(\"PT1M\")];", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NoDefault_DoesNotEmitDefault()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain("Name { get; init; } =", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_AddDefaultValuesDisabled_EmitsDefaultBang()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Default = JsonValue.Create("hello")
                    }
                }
            }
        };

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            AddDefaultValuesToProperties = false
        };

        string result = Generate(schemas, options);

        Assert.Contains("= default!;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("\"hello\"", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_AddDefaultValuesDisabled_ValueTypeDefaults_EmitDefaultBang()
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

        var options = new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            AddDefaultValuesToProperties = false
        };

        string result = Generate(schemas, options);

        Assert.Contains("public int Retries { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public bool Enabled { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public double Ratio { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public Mode Mode { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.DateTimeOffset CreatedAt { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.DateOnly Date { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.TimeOnly Time { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Guid Id { get; init; } = default!;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultDateTimeString_EmitsDateTimeOffsetParse()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["startDate"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date-time",
                        Default = JsonValue.Create("2025-01-15T10:30:00Z")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("global::System.DateTimeOffset.Parse(", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Globalization.DateTimeStyles.RoundtripKind", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultDateString_EmitsDateOnlyParse()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["eventDate"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date",
                        Default = JsonValue.Create("2025-06-15")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("global::System.DateOnly.ParseExact(\"2025-06-15\", \"yyyy-MM-dd\", global::System.Globalization.CultureInfo.InvariantCulture)", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultTimeString_EmitsTimeOnlyParse()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Schedule"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["duration"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "time",
                        Default = JsonValue.Create("12:30:00")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("global::System.TimeOnly.Parse(\"12:30:00.0000000\", global::System.Globalization.CultureInfo.InvariantCulture)", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultUuidString_EmitsGuidParse()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Entity"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["correlationId"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "uuid",
                        Default = JsonValue.Create("550e8400-e29b-41d4-a716-446655440000")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("global::System.Guid.Parse(\"550e8400-e29b-41d4-a716-446655440000\")", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultUriString_EmitsNewUri()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Link"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["homepage"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "uri",
                        Default = JsonValue.Create("https://example.com")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("new global::System.Uri(\"https://example.com/\")", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultStringWithUnknownFormat_EmitsStringLiteral()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["custom"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "custom-format",
                        Default = JsonValue.Create("some-value")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public string Custom { get; init; } = \"some-value\";", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultDurationString_PT30S_EmitsXmlConvertToTimeSpan()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Job"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["timeout"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "duration",
                        Default = JsonValue.Create("PT30S")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.TimeSpan Timeout { get; init; } = global::System.Xml.XmlConvert.ToTimeSpan(\"PT30S\");", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultDurationString_P1D_EmitsXmlConvertToTimeSpan()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Job"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["retention"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "duration",
                        Default = JsonValue.Create("P1D")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.TimeSpan Retention { get; init; } = global::System.Xml.XmlConvert.ToTimeSpan(\"P1D\");", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultDateTimeString_CaseInsensitiveFormat_EmitsDateTimeOffsetParse()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["createdAt"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "DATE-TIME",
                        Default = JsonValue.Create("2025-01-15T10:30:00Z")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.DateTimeOffset CreatedAt { get; init; } = global::System.DateTimeOffset.Parse(", result, StringComparison.Ordinal);
        Assert.Contains("global::System.Globalization.DateTimeStyles.RoundtripKind", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultByteString_EmitsConvertFromBase64String()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Payload"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["data"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "byte",
                        Default = JsonValue.Create("aGVsbG8=")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public byte[] Data { get; init; } = global::System.Convert.FromBase64String(\"aGVsbG8=\");", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultEmailString_EmitsStringLiteral()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Contact"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["email"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "email",
                        Default = JsonValue.Create("a@b.com")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public string Email { get; init; } = \"a@b.com\";", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultMalformedDurationString_OmitsInitializer()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Job"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["timeout"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "duration",
                        Default = JsonValue.Create("not-a-duration")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public global::System.TimeSpan Timeout { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("Timeout { get; init; } =", result, StringComparison.Ordinal);
        Assert.DoesNotContain("XmlConvert", result, StringComparison.Ordinal);
        Assert.DoesNotContain("= null!;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultStringWithQuotes_EscapesQuotes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["template"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Default = JsonValue.Create("say \"hello\"")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("= \"say \\\"hello\\\"\";", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultDecimalNumber_EmitsDecimalSuffix()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Pricing"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["price"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Number,
                        Format = "decimal",
                        Default = JsonValue.Create(19.99)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public decimal Price { get; init; } = 19.99m;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultJsonObject_DoesNotEmitDefault()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["metadata"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Default = new JsonObject { ["key"] = "value" }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.DoesNotContain("Metadata { get; init; } =", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DefaultOnRequiredProperty_EmitsDefaultWithRequired()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Config"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "retries" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["retries"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Format = "int32",
                        Default = JsonValue.Create(5)
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public required int Retries { get; init; } = 5;", result, StringComparison.Ordinal);
    }

    #endregion
    #region Circular References

    [Fact]
    public void Emit_SelfReferencingSchema_GeneratesCorrectType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["TreeNode"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["value"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["children"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchemaReference("TreeNode")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record TreeNode", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<TreeNode>? Children { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_MutuallyReferencingSchemas_GeneratesCorrectTypes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["A"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["b"] = new OpenApiSchemaReference("B")
                }
            },
            ["B"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["a"] = new OpenApiSchemaReference("A")
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record A", result, StringComparison.Ordinal);
        Assert.Contains("public B? B { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record B", result, StringComparison.Ordinal);
        Assert.Contains("public A? A { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineObjectWithParentRef_GeneratesCorrectTypes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Category"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["subcategory"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["label"] = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["parent"] = new OpenApiSchemaReference("Category")
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Category", result, StringComparison.Ordinal);
        Assert.Contains("public CategorySubcategory? Subcategory { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record CategorySubcategory", result, StringComparison.Ordinal);
        Assert.Contains("public Category? Parent { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DeeplyNestedInlineObjects_GeneratesAllLevels()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Tree"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["value"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["child"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["value"] = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["child"] = new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Properties = new Dictionary<string, IOpenApiSchema>
                                {
                                    ["value"] = new OpenApiSchema { Type = JsonSchemaType.String }
                                }
                            }
                        }
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record Tree", result, StringComparison.Ordinal);
        Assert.Contains("public TreeChild? Child { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record TreeChild", result, StringComparison.Ordinal);
        Assert.Contains("public TreeChildChild? Child { get; init; }", result, StringComparison.Ordinal);
        Assert.Contains("public partial record TreeChildChild", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_SelfReferencingThroughArray_GeneratesCorrectType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["LinkedList"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["value"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["next"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchemaReference("LinkedList")
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public partial record LinkedList", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.Collections.Generic.IReadOnlyList<LinkedList>? Next { get; init; }", result, StringComparison.Ordinal);
    }

    #endregion
    #region Validation Attributes

    [Fact]
    public void Emit_StringWithMinLengthAndMaxLength_EmitsStringLengthAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 1,
                        MaxLength = 100
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 1)]", result, StringComparison.Ordinal);
        Assert.Contains("using System.ComponentModel.DataAnnotations;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_StringWithOnlyMaxLength_EmitsStringLengthAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MaxLength = 50
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.StringLength(50)]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_StringWithOnlyMinLength_EmitsMinLengthAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 3
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.MinLength(3)]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_StringWithPattern_EmitsRegularExpressionAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["email"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Pattern = @"^[^@]+@[^@]+$"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains(@"[global::System.ComponentModel.DataAnnotations.RegularExpression(""^[^@]+@[^@]+$"")]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NumberWithMinimumAndMaximum_EmitsRangeAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Product"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["price"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Number,
                        Minimum = "0",
                        Maximum = "999.99"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.Range(0d, 999.99d)]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NumberWithOnlyMinimum_EmitsRangeAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Product"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["quantity"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Minimum = "1"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.Range(1d, double.MaxValue)]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_ArrayWithMinItemsAndMaxItems_EmitsMinLengthAndMaxLengthAttributes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Collection"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["tags"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchema { Type = JsonSchemaType.String },
                        MinItems = 1,
                        MaxItems = 10
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.MinLength(1)]", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.ComponentModel.DataAnnotations.MaxLength(10)]", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("date-time", "global::System.DateTimeOffset")]
    [InlineData("date", "global::System.DateOnly")]
    [InlineData("time", "global::System.TimeOnly")]
    [InlineData("duration", "global::System.TimeSpan")]
    [InlineData("uuid", "global::System.Guid")]
    [InlineData("uri", "global::System.Uri")]
    [InlineData("byte", "byte[]")]
    [InlineData("binary", "global::System.IO.Stream")]
    public void Emit_FormattedStringWithConstraints_DoesNotEmitStringValidationAttributes(string format, string expectedType)
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["value"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = format,
                        MinLength = 2,
                        MaxLength = 10,
                        Pattern = @"^.+$"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains($"public {expectedType}? Value {{ get; init; }}", result, StringComparison.Ordinal);
        Assert.Contains("[global::System.Text.Json.Serialization.JsonPropertyName(\"value\")]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.StringLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.MinLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.MaxLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.RegularExpression", result, StringComparison.Ordinal);
        Assert.DoesNotContain("System.ComponentModel.DataAnnotations", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_FormattedStringAlongsidePlainString_SuppressesOnlyFormattedConstraints()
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
                        MaxLength = 100,
                        Pattern = @"^[a-z]+$"
                    },
                    ["at"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date-time",
                        MinLength = 10,
                        MaxLength = 40,
                        Pattern = @"^2025-"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 1)]", result, StringComparison.Ordinal);
        Assert.Contains(@"[global::System.ComponentModel.DataAnnotations.RegularExpression(""^[a-z]+$"")]", result, StringComparison.Ordinal);
        Assert.Contains("public global::System.DateTimeOffset? At { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.MinLength(10)]", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.StringLength(40", result, StringComparison.Ordinal);
        Assert.DoesNotContain(@"[global::System.ComponentModel.DataAnnotations.RegularExpression(""^2025-"")]", result, StringComparison.Ordinal);
        Assert.Contains("using System.ComponentModel.DataAnnotations;", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineEnumWithStringConstraints_DoesNotEmitStringValidationAttributes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum = [JsonValue.Create("active"), JsonValue.Create("disabled")],
                        MinLength = 1,
                        MaxLength = 10,
                        Pattern = @"^[a-z]+$"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public Status? Status { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.StringLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.MinLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.MaxLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.RegularExpression", result, StringComparison.Ordinal);
        Assert.DoesNotContain("System.ComponentModel.DataAnnotations", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_InlineIntegerEnumWithRange_DoesNotEmitRangeAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["level"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Enum = [JsonValue.Create(1), JsonValue.Create(2)],
                        Minimum = "1",
                        Maximum = "2"
                    }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("public Level? Level { get; init; }", result, StringComparison.Ordinal);
        Assert.DoesNotContain("[global::System.ComponentModel.DataAnnotations.Range", result, StringComparison.Ordinal);
        Assert.DoesNotContain("System.ComponentModel.DataAnnotations", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NoValidationConstraints_DoesNotEmitDataAnnotationsUsing()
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

        string result = Generate(schemas);

        Assert.DoesNotContain("System.ComponentModel.DataAnnotations", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_WithEmitValidationDisabled_DoesNotEmitValidationAttributes()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 1,
                        MaxLength = 100
                    }
                }
            }
        };

        string result = Generate(schemas, new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            EmitValidationAttributes = false
        });

        Assert.DoesNotContain("StringLength", result, StringComparison.Ordinal);
        Assert.DoesNotContain("System.ComponentModel.DataAnnotations", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Emit_ValidationAttributes_CompilesSuccessfully()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 1,
                        MaxLength = 100,
                        Pattern = @"^[a-zA-Z]+$"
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

        string result = Generate(schemas);

        string tempRoot = Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..",
            "TestResults", "ValidationCompile", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(tempRoot, "Generated.cs"), result, TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(Path.Combine(tempRoot, "Harness.csproj"), """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <Nullable>enable</Nullable>
                    <AnalysisMode>All</AnalysisMode>
                    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
                    <CodeAnalysisTreatWarningsAsErrors>false</CodeAnalysisTreatWarningsAsErrors>
                    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>
                  </PropertyGroup>
                </Project>
                """, TestContext.Current.CancellationToken);
            using var proc = new System.Diagnostics.Process();
            proc.StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{Path.Combine(tempRoot, "Harness.csproj")}\" -v q --nologo",
                WorkingDirectory = tempRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            proc.Start();
            string stdout = await proc.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            string stderr = await proc.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            await proc.WaitForExitAsync(TestContext.Current.CancellationToken);
            Assert.True(proc.ExitCode == 0,
                $"Validation attributes code failed to compile.{Environment.NewLine}STDOUT:{stdout}{Environment.NewLine}STDERR:{stderr}");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    #endregion

    #region Deprecated / Obsolete

    [Fact]
    public void Emit_DeprecatedRecord_EmitsObsoleteAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["OldModel"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Deprecated = true,
                Description = "An old model",
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
        Assert.Contains("public partial record OldModel", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DeprecatedProperty_EmitsObsoleteAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
                    ["oldField"] = new OpenApiSchema { Type = JsonSchemaType.String, Deprecated = true }
                }
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
        Assert.Contains("public string? OldField { get; init; }", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DeprecatedEnum_EmitsObsoleteAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["OldStatus"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Deprecated = true,
                Enum = [JsonValue.Create("active"), JsonValue.Create("inactive")]
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
        Assert.Contains("public enum OldStatus", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DeprecatedTypeAlias_EmitsObsoleteAttribute()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["OldId"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uuid",
                Deprecated = true
            }
        };

        string result = Generate(schemas);

        Assert.Contains("[global::System.Obsolete]", result, StringComparison.Ordinal);
        Assert.Contains("public readonly partial record struct OldId", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_NonDeprecatedSchema_DoesNotEmitObsoleteAttribute()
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

        string result = Generate(schemas);

        Assert.DoesNotContain("[global::System.Obsolete]", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Emit_DeprecatedRecord_WithEmitObsoleteDisabled_DoesNotEmitObsolete()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["OldModel"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Deprecated = true,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            }
        };

        string result = Generate(schemas, new GeneratorOptions
        {
            GenerateFileHeader = false,
            Namespace = "TestModels",
            EmitObsoleteAttribute = false
        });

        Assert.DoesNotContain("[global::System.Obsolete]", result, StringComparison.Ordinal);
    }

    #endregion
}
