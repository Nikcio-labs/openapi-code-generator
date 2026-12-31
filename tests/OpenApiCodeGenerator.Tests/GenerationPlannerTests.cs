using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator.Tests;

public class GenerationPlannerTests
{
    [Fact]
    public void Emit_CalledTwiceOnSameEmitter_ProducesIdenticalOutput()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["id"] = new OpenApiSchema { Type = JsonSchemaType.String },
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
        var options = new GeneratorOptions { GenerateFileHeader = false, Namespace = "TestModels" };
        GenerationPlan plan = GenerationPlanner.Build(options, schemas);
        var emitter = new CSharpCodeEmitter(plan);

        string first = emitter.Emit();
        string second = emitter.Emit();

        Assert.Equal(first, second);
        Assert.Contains("public partial record UserProfile", first, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_DoesNotMutateInputSchemas()
    {
        var profileProperties = new Dictionary<string, IOpenApiSchema>
        {
            ["bio"] = new OpenApiSchema { Type = JsonSchemaType.String }
        };
        var profileSchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = profileProperties
        };
        var userProperties = new Dictionary<string, IOpenApiSchema>
        {
            ["profile"] = profileSchema
        };
        var userSchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = userProperties
        };
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["User"] = userSchema
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.Single(schemas);
        Assert.Equal(["User"], schemas.Keys);
        Assert.Same(userSchema, schemas["User"]);
        Assert.Equal(["profile"], userProperties.Keys);
        Assert.Collection(
            userProperties,
            property =>
            {
                Assert.Equal("profile", property.Key);
                Assert.Same(profileSchema, property.Value);
            });
        Assert.Equal(["bio"], profileProperties.Keys);
        Assert.Contains("UserProfile", plan.Schemas.Keys);
        Assert.True(plan.Schemas.Count > schemas.Count);
        Assert.NotSame(schemas, plan.Schemas);
        IDictionary<string, IOpenApiSchema> writablePlanSchemas = Assert.IsAssignableFrom<IDictionary<string, IOpenApiSchema>>(plan.Schemas);
        Assert.Throws<NotSupportedException>(() => writablePlanSchemas["Injected"] = new OpenApiSchema());
    }

    [Fact]
    public void Build_WithInlineEnumAndValidationConstraints_PopulatesPlan()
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
                        Enum = [JsonValue.Create("active"), JsonValue.Create("disabled")]
                    },
                    ["name"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        MinLength = 1
                    }
                }
            }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.True(plan.EmitValidationAttributes);
        Assert.Single(plan.InlineEnums.Declarations);
        Assert.Single(plan.InlineEnums.Map);
        Assert.Equal("Status", plan.InlineEnums.Declarations[0].TypeName);
    }

    [Fact]
    public void Build_WithOnlyIncompatiblePropertyConstraints_DoesNotSetValidationFlag()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Event"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["at"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "date-time",
                        MinLength = 10
                    },
                    ["status"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum = [JsonValue.Create("active"), JsonValue.Create("disabled")],
                        MinLength = 1
                    }
                }
            }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.False(plan.EmitValidationAttributes);
    }

    [Fact]
    public void Build_WithBinaryTypeAlias_SetsBinaryConverterFlags()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["FileContent"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "binary"
            }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.False(plan.EmitGenericTypeAliasConverters);
        Assert.True(plan.EmitBinaryStreamTypeAliasConverters);
        Assert.True(plan.EmitBinaryStreamJsonConverter);
        Assert.False(plan.EmitDurationTypeAliasConverters);
        Assert.False(plan.EmitDurationJsonConverter);
    }

    [Fact]
    public void Build_WithDurationProperty_SetsDurationJsonConverterFlag()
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
                        Format = "duration"
                    }
                }
            }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.False(plan.EmitGenericTypeAliasConverters);
        Assert.False(plan.EmitBinaryStreamTypeAliasConverters);
        Assert.False(plan.EmitBinaryStreamJsonConverter);
        Assert.False(plan.EmitDurationTypeAliasConverters);
        Assert.True(plan.EmitDurationJsonConverter);
    }

    [Fact]
    public void Build_WithDurationTypeAlias_SetsDurationConverterFlags()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Duration"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "duration"
            }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.False(plan.EmitGenericTypeAliasConverters);
        Assert.False(plan.EmitBinaryStreamTypeAliasConverters);
        Assert.False(plan.EmitBinaryStreamJsonConverter);
        Assert.True(plan.EmitDurationTypeAliasConverters);
        Assert.True(plan.EmitDurationJsonConverter);
    }

    [Theory]
    [InlineData("IOpenApiGeneratedTypeAlias")]
    [InlineData("OpenApiGeneratedBinaryStreamJsonConverter")]
    [InlineData("OpenApiGeneratedTypeAliasJsonConverter")]
    [InlineData("OpenApiGeneratedBinaryStreamTypeAliasJsonConverter")]
    [InlineData("OpenApiGeneratedDurationJsonConverter")]
    [InlineData("OpenApiGeneratedDurationTypeAliasJsonConverter")]
    public void Build_WithSchemaNameMatchingGeneratedHelper_ReservesDistinctTypeName(string helperName)
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            [helperName] = new OpenApiSchema { Type = JsonSchemaType.Integer }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.Equal(helperName + "2", plan.TypeNames[helperName]);
    }

    [Theory]
    [InlineData("IOpenApiGenerated", "TypeAlias", "IOpenApiGeneratedTypeAlias")]
    [InlineData("OpenApiGenerated", "BinaryStreamJsonConverter", "OpenApiGeneratedBinaryStreamJsonConverter")]
    [InlineData("OpenApiGenerated", "TypeAliasJsonConverter", "OpenApiGeneratedTypeAliasJsonConverter")]
    [InlineData("OpenApiGenerated", "BinaryStreamTypeAliasJsonConverter", "OpenApiGeneratedBinaryStreamTypeAliasJsonConverter")]
    [InlineData("OpenApiGenerated", "DurationJsonConverter", "OpenApiGeneratedDurationJsonConverter")]
    [InlineData("OpenApiGenerated", "DurationTypeAliasJsonConverter", "OpenApiGeneratedDurationTypeAliasJsonConverter")]
    public void Build_WithModelPrefixFinalNameMatchingGeneratedHelper_ReservesDistinctTypeName(
        string modelPrefix,
        string schemaName,
        string helperName)
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            [schemaName] = new OpenApiSchema { Type = JsonSchemaType.Integer }
        };
        var options = new GeneratorOptions { ModelPrefix = modelPrefix };

        GenerationPlan plan = GenerationPlanner.Build(options, schemas);

        Assert.Equal(helperName + "2", plan.TypeNames[schemaName]);
    }

    [Fact]
    public void Build_WithHoistedInlineObjectNameMatchingGeneratedHelper_ReservesDistinctTypeName()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["OpenApiGenerated"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["binaryStreamJsonConverter"] = new OpenApiSchema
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

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.Equal("OpenApiGeneratedBinaryStreamJsonConverter2", plan.TypeNames["OpenApiGeneratedBinaryStreamJsonConverter2"]);
    }

    [Fact]
    public void Build_WithInlineEnumNameMatchingGeneratedHelper_ReservesDistinctTypeName()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Envelope"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["openApiGeneratedBinaryStreamJsonConverter"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum = [JsonValue.Create("first"), JsonValue.Create("second")]
                    }
                }
            }
        };

        GenerationPlan plan = GenerationPlanner.Build(new GeneratorOptions(), schemas);

        Assert.Equal("OpenApiGeneratedBinaryStreamJsonConverter2", plan.InlineEnums.Declarations[0].TypeName);
    }
}
