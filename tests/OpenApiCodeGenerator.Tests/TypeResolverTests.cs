using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator.Tests;

/// <summary>
/// Tests for <see cref="TypeResolver"/> — resolving OpenAPI schemas to C# type strings.
/// </summary>
public class TypeResolverTests
{
    private static TypeResolver CreateResolver(GeneratorOptions? options = null, IReadOnlyDictionary<string, IOpenApiSchema>? schemas = null)
    {
        return new TypeResolver(options ?? new GeneratorOptions(), schemas ?? new Dictionary<string, IOpenApiSchema>());
    }

    #region Primitive Types

    [Fact]
    public void Resolve_StringType_ReturnsString()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String };
        Assert.Equal("string", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_IntegerInt32_ReturnsInt()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" };
        Assert.Equal("int", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_IntegerInt64_ReturnsLong()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int64" };
        Assert.Equal("long", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_IntegerNoFormat_ReturnsInt()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Integer };
        Assert.Equal("int", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_NumberFloat_ReturnsFloat()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "float" };
        Assert.Equal("float", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_NumberDouble_ReturnsDouble()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Number, Format = "double" };
        Assert.Equal("double", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_NumberNoFormat_ReturnsDouble()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Number };
        Assert.Equal("double", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_Boolean_ReturnsBool()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Boolean };
        Assert.Equal("bool", resolver.Resolve(schema));
    }

    #endregion

    #region String Formats

    [Theory]
    [InlineData("date-time", "global::System.DateTimeOffset")]
    [InlineData("date", "global::System.DateOnly")]
    [InlineData("time", "global::System.TimeOnly")]
    [InlineData("duration", "global::System.TimeSpan")]
    [InlineData("uuid", "global::System.Guid")]
    [InlineData("uri", "global::System.Uri")]
    [InlineData("byte", "byte[]")]
    [InlineData("binary", "global::System.IO.Stream")]
    public void Resolve_StringFormats_MapsCorrectly(string format, string expected)
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = format };
        Assert.Equal(expected, resolver.Resolve(schema));
    }

    #endregion

    #region Nullable

    [Fact]
    public void Resolve_NullableString_ReturnsNullableString()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null };
        Assert.Equal("string?", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_NullableInt32_ReturnsNullableInt()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Integer | JsonSchemaType.Null, Format = "int32" };
        Assert.Equal("int?", resolver.Resolve(schema));
    }

    [Fact]
    public void ResolveWithNullability_RequiredNonNullable_NoQuestionMark()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String };
        Assert.Equal("string", resolver.ResolveWithNullability(schema, isRequired: true));
    }

    [Fact]
    public void ResolveWithNullability_OptionalField_AddsQuestionMark()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String };
        Assert.Equal("string?", resolver.ResolveWithNullability(schema, isRequired: false));
    }

    [Fact]
    public void ResolveWithNullability_RequiredButNullable_AddsQuestionMark()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null };
        Assert.Equal("string?", resolver.ResolveWithNullability(schema, isRequired: true));
    }

    #endregion

    #region Array Types

    [Fact]
    public void Resolve_ArrayOfStrings_ReturnsIReadOnlyList()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema { Type = JsonSchemaType.String }
        };
        Assert.Equal("global::System.Collections.Generic.IReadOnlyList<string>", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_ArrayOfInts_ReturnsIReadOnlyListInt()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
        };
        Assert.Equal("global::System.Collections.Generic.IReadOnlyList<int>", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_ArrayOfObjects_WithMutableOption_ReturnsList()
    {
        TypeResolver resolver = CreateResolver(new GeneratorOptions { UseImmutableArrays = false });
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema { Type = JsonSchemaType.String }
        };
        Assert.Equal("global::System.Collections.Generic.List<string>", resolver.Resolve(schema));
    }

    #endregion

    #region Object Types

    [Fact]
    public void Resolve_ObjectWithAdditionalProperties_ReturnsDictionary()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String }
        };
        Assert.Equal("global::System.Collections.Generic.IReadOnlyDictionary<string, string>", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_ObjectWithAdditionalProperties_MutableOption()
    {
        TypeResolver resolver = CreateResolver(new GeneratorOptions { UseImmutableDictionaries = false });
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String }
        };
        Assert.Equal("global::System.Collections.Generic.Dictionary<string, string>", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_EmptyObject_ReturnsDictionary()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.Object };

        Assert.Equal("global::System.Collections.Generic.IReadOnlyDictionary<string, object?>", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_InlineObjectWithoutRegistration_ReturnsObject()
    {
        TypeResolver resolver = CreateResolver();
        var inlineSchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
        Assert.Equal("object", resolver.Resolve(inlineSchema));
    }

    [Fact]
    public void Resolve_InlineObjectWithRegistration_ReturnsRegisteredTypeName()
    {
        var inlineSchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
        var resolver = new TypeResolver(
            new GeneratorOptions(),
            new Dictionary<string, IOpenApiSchema>(),
            new Dictionary<IOpenApiSchema, string>(ReferenceEqualityComparer.Instance)
            {
                [inlineSchema] = "UserPermissions"
            });
        Assert.Equal("UserPermissions", resolver.Resolve(inlineSchema));
    }

    [Fact]
    public void Resolve_InlineObjectWithoutExplicitType_WithRegistration_ReturnsRegisteredTypeName()
    {
        var inlineSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
        var resolver = new TypeResolver(
            new GeneratorOptions(),
            new Dictionary<string, IOpenApiSchema>(),
            new Dictionary<IOpenApiSchema, string>(ReferenceEqualityComparer.Instance)
            {
                [inlineSchema] = "UserMetadata"
            });
        Assert.Equal("UserMetadata", resolver.Resolve(inlineSchema));
    }

    [Fact]
    public void Resolve_InlineObjectWithoutExplicitType_WithoutRegistration_ReturnsObject()
    {
        TypeResolver resolver = CreateResolver();
        var inlineSchema = new OpenApiSchema
        {
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
        Assert.Equal("object", resolver.Resolve(inlineSchema));
    }

    #endregion

    #region Reference Types

    [Fact]
    public void Resolve_Reference_ReturnsTypeName()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchemaReference("UserStatus");
        Assert.Equal("UserStatus", resolver.Resolve(schema));
    }

    [Fact]
    public void Resolve_Reference_UsesResolvedTypeNameMap()
    {
        var resolver = new TypeResolver(
            new GeneratorOptions(),
            new Dictionary<string, IOpenApiSchema>(),
            null,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["foo"] = "FooLowercase"
            });

        Assert.Equal("FooLowercase", resolver.Resolve(new OpenApiSchemaReference("foo")));
        Assert.Equal("FooLowercase?", resolver.ResolveWithNullability(new OpenApiSchemaReference("foo"), isRequired: false));
    }

    [Fact]
    public void Resolve_ReferenceToTypeAlias_WithInlineOptionAndResolvedTypeNameMap_ReturnsUnderlyingType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["foo"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "date-time"
            }
        };

        var resolver = new TypeResolver(
            new GeneratorOptions { InlinePrimitiveTypeAliases = true },
            schemas,
            null,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["foo"] = "FooLowercase"
            });

        Assert.Equal("global::System.DateTimeOffset", resolver.Resolve(new OpenApiSchemaReference("foo")));
    }

    [Fact]
    public void Resolve_ReferenceToTypeAlias_WithInlineOption_ReturnsUnderlyingType()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["AlertCreatedAt"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "date-time"
            }
        };

        TypeResolver resolver = CreateResolver(new GeneratorOptions { InlinePrimitiveTypeAliases = true }, schemas);
        var schema = new OpenApiSchemaReference("AlertCreatedAt");

        Assert.Equal("global::System.DateTimeOffset", resolver.Resolve(schema));
    }

    #endregion

    #region Schema Classification

    [Fact]
    public void IsEnum_StringEnum_ReturnsTrue()
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Enum = [(JsonNode) "a", (JsonNode) "b"]
        };
        Assert.True(SchemaClassifier.IsEnum(schema));
    }

    [Fact]
    public void GetBaseType_StringEnumWithoutType_InfersString()
    {
        var schema = new OpenApiSchema
        {
            Enum = [(JsonNode) "info", (JsonNode) "warning"]
        };

        Assert.Equal(JsonSchemaType.String, SchemaClassifier.GetBaseType(schema));
        Assert.True(SchemaClassifier.IsEnum(schema));
    }

    [Fact]
    public void GetBaseType_IntegerEnumWithoutType_InfersInteger()
    {
        var schema = new OpenApiSchema
        {
            Enum = [(JsonNode) 1, (JsonNode) 2]
        };

        Assert.Equal(JsonSchemaType.Integer, SchemaClassifier.GetBaseType(schema));
        Assert.True(SchemaClassifier.IsEnum(schema));
    }

    [Fact]
    public void GetBaseType_MixedEnumWithoutType_DoesNotInferType()
    {
        var schema = new OpenApiSchema
        {
            Enum = [(JsonNode) "info", (JsonNode) 1]
        };

        Assert.Null(SchemaClassifier.GetBaseType(schema));
        Assert.False(SchemaClassifier.IsEnum(schema));
    }

    [Fact]
    public void GetBaseType_FractionalEnumWithoutType_DoesNotInferType()
    {
        var schema = new OpenApiSchema
        {
            Enum = [(JsonNode) 1.5, (JsonNode) 2.5]
        };

        Assert.Null(SchemaClassifier.GetBaseType(schema));
        Assert.False(SchemaClassifier.IsEnum(schema));
    }

    [Fact]
    public void IsEnum_NoEnum_ReturnsFalse()
    {
        var schema = new OpenApiSchema { Type = JsonSchemaType.String };
        Assert.False(SchemaClassifier.IsEnum(schema));
    }

    [Fact]
    public void IsTypeAlias_SimpleString_ReturnsTrue()
    {
        var schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" };
        Assert.True(SchemaClassifier.IsTypeAlias(schema));
    }

    [Fact]
    public void IsBinaryStreamPropertyType_BinaryStringAlias_ReturnsTrue()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" };

        Assert.True(resolver.IsBinaryStreamPropertyType(schema));
        Assert.False(resolver.UsesGenericTypeAliasJsonConverter(schema));
    }

    [Fact]
    public void UsesGenericTypeAliasJsonConverter_UuidAlias_ReturnsTrue()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" };

        Assert.True(resolver.UsesGenericTypeAliasJsonConverter(schema));
        Assert.False(resolver.IsBinaryStreamPropertyType(schema));
    }

    [Fact]
    public void ContainsBinaryStream_ArrayItems_ReturnsTrue()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
        };

        Assert.True(resolver.ContainsBinaryStream(schema));
    }

    [Fact]
    public void ContainsBinaryStream_DictionaryAdditionalProperties_ReturnsTrue()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
        };

        Assert.True(resolver.ContainsBinaryStream(schema));
    }

    [Fact]
    public void ContainsBinaryStream_NestedCollections_ReturnsTrue()
    {
        TypeResolver resolver = CreateResolver();
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                }
            }
        };

        Assert.True(resolver.ContainsBinaryStream(schema));
    }

    [Fact]
    public void ContainsBinaryStream_InlineAliasReference_ReturnsTrue()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["FileContent"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" },
            ["Holder"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["files"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = new OpenApiSchemaReference("FileContent")
                    }
                }
            }
        };
        TypeResolver resolver = CreateResolver(new GeneratorOptions { InlinePrimitiveTypeAliases = true }, schemas);

        Assert.True(resolver.ContainsBinaryStream(schemas["Holder"]));
        Assert.True(resolver.ContainsBinaryStream(schemas["Holder"].Properties!["files"]));
    }

    [Fact]
    public void ContainsBinaryStream_RecursiveReferenceCycle_Terminates()
    {
        var node = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>()
        };
        node.Properties["next"] = new OpenApiSchemaReference("Node");
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Node"] = node
        };
        TypeResolver resolver = CreateResolver(schemas: schemas);

        Assert.False(resolver.ContainsBinaryStream(node));
        Assert.False(resolver.ContainsBinaryStream(new OpenApiSchemaReference("Node")));
    }

    [Fact]
    public void ContainsBinaryStream_RecursiveReferenceCycleWithBinary_ReturnsTrue()
    {
        var node = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>()
        };
        node.Properties["next"] = new OpenApiSchemaReference("Node");
        node.Properties["files"] = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
        };
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["Node"] = node
        };
        TypeResolver resolver = CreateResolver(schemas: schemas);

        Assert.True(resolver.ContainsBinaryStream(node));
    }

    [Fact]
    public void RequiresBinaryStreamCollectionConverter_NestedStreamShapes_ReturnsTrue()
    {
        TypeResolver resolver = CreateResolver();
        var arraySchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
        };
        var dictionarySchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
        };
        var directStreamSchema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" };

        Assert.True(resolver.RequiresBinaryStreamCollectionConverter(arraySchema));
        Assert.True(resolver.RequiresBinaryStreamCollectionConverter(dictionarySchema));
        Assert.False(resolver.RequiresBinaryStreamCollectionConverter(directStreamSchema));
    }

    [Fact]
    public void RequiresBinaryStreamCollectionConverter_InlineAliasArray_RespectsInlineOption()
    {
        var schemas = new Dictionary<string, IOpenApiSchema>
        {
            ["FileContent"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
        };
        var arraySchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            Items = new OpenApiSchemaReference("FileContent")
        };
        TypeResolver inlineResolver = CreateResolver(new GeneratorOptions { InlinePrimitiveTypeAliases = true }, schemas);
        TypeResolver wrapperResolver = CreateResolver(new GeneratorOptions(), schemas);

        Assert.True(inlineResolver.RequiresBinaryStreamCollectionConverter(arraySchema));
        Assert.False(wrapperResolver.RequiresBinaryStreamCollectionConverter(arraySchema));
    }

    [Fact]
    public void IsTypeAlias_ObjectWithProperties_ReturnsFalse()
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String }
            }
        };
        Assert.False(SchemaClassifier.IsTypeAlias(schema));
    }

    #endregion

    #region DefaultNonNullable

    [Fact]
    public void ResolveWithNullability_OptionalWithDefault_DefaultNonNullableEnabled_NoQuestionMark()
    {
        TypeResolver resolver = CreateResolver(new GeneratorOptions { DefaultNonNullable = true });
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Default = JsonValue.Create("hello")
        };

        Assert.Equal("string", resolver.ResolveWithNullability(schema, isRequired: false));
    }

    [Fact]
    public void ResolveWithNullability_OptionalWithDefault_DefaultNonNullableDisabled_AddsQuestionMark()
    {
        TypeResolver resolver = CreateResolver(new GeneratorOptions { DefaultNonNullable = false });
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Default = JsonValue.Create("hello")
        };

        Assert.Equal("string?", resolver.ResolveWithNullability(schema, isRequired: false));
    }

    [Fact]
    public void ResolveWithNullability_OptionalNoDefault_DefaultNonNullableEnabled_AddsQuestionMark()
    {
        TypeResolver resolver = CreateResolver(new GeneratorOptions { DefaultNonNullable = true });
        var schema = new OpenApiSchema { Type = JsonSchemaType.String };

        Assert.Equal("string?", resolver.ResolveWithNullability(schema, isRequired: false));
    }

    #endregion
}
