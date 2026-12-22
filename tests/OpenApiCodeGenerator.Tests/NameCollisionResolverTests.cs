namespace OpenApiCodeGenerator.Tests;

public class NameCollisionResolverTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResolveTypeNames_DifferentiatedNameMatchesSingleMemberGroupBaseName_IsOrderIndependent(bool reversed)
    {
        string[] names = reversed
            ? ["FooBarCamelCase", "FooBar", "fooBar"]
            : ["fooBar", "FooBar", "FooBarCamelCase"];

        Dictionary<string, string> result = NameCollisionResolver.ResolveTypeNames(names, modelPrefix: null);

        Assert.Equal("FooBar2", result["fooBar"]);
        Assert.Equal("FooBar", result["FooBar"]);
        Assert.Equal("FooBarCamelCase", result["FooBarCamelCase"]);
        Assert.Equal(result.Count, result.Values.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResolveTypeNames_FooFooFooLowercase_IsOrderIndependent(bool reversed)
    {
        string[] names = reversed
            ? ["FooLowercase", "Foo", "foo"]
            : ["foo", "Foo", "FooLowercase"];

        Dictionary<string, string> result = NameCollisionResolver.ResolveTypeNames(names, modelPrefix: null);

        Assert.Equal("Foo2", result["foo"]);
        Assert.Equal("Foo", result["Foo"]);
        Assert.Equal("FooLowercase", result["FooLowercase"]);
        Assert.Equal(result.Count, result.Values.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResolveTypeNames_WithModelPrefix_DifferentiatedNameAvoidsNaturalFinalName(bool reversed)
    {
        string[] names = reversed
            ? ["FooBarCamelCase", "FooBar", "fooBar"]
            : ["fooBar", "FooBar", "FooBarCamelCase"];

        Dictionary<string, string> result = NameCollisionResolver.ResolveTypeNames(names, modelPrefix: "Api");

        Assert.Equal("ApiFooBar2", result["fooBar"]);
        Assert.Equal("ApiFooBar", result["FooBar"]);
        Assert.Equal("ApiFooBarCamelCase", result["FooBarCamelCase"]);
        Assert.Equal(result.Count, result.Values.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResolvePropertyNames_DifferentiatedNameMatchesSingleMemberGroupBaseName_IsOrderIndependent(bool reversed)
    {
        string[] names = reversed
            ? ["FooBarCamelCase", "FooBar", "fooBar"]
            : ["fooBar", "FooBar", "FooBarCamelCase"];

        Dictionary<string, string> result = NameCollisionResolver.ResolvePropertyNames(names, "M");

        Assert.Equal("FooBar2", result["fooBar"]);
        Assert.Equal("FooBar", result["FooBar"]);
        Assert.Equal("FooBarCamelCase", result["FooBarCamelCase"]);
        Assert.Equal(result.Count, result.Values.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResolvePropertyNames_FooFooFooLowercase_IsOrderIndependent(bool reversed)
    {
        string[] names = reversed
            ? ["FooLowercase", "Foo", "foo"]
            : ["foo", "Foo", "FooLowercase"];

        Dictionary<string, string> result = NameCollisionResolver.ResolvePropertyNames(names, "M");

        Assert.Equal("Foo2", result["foo"]);
        Assert.Equal("Foo", result["Foo"]);
        Assert.Equal("FooLowercase", result["FooLowercase"]);
        Assert.Equal(result.Count, result.Values.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ResolveTypeNames_ModelPrefixFinalNameMatchingGeneratedHelper_ReservesUniqueName()
    {
        Dictionary<string, string> result = NameCollisionResolver.ResolveTypeNames(["BinaryStreamJsonConverter"], modelPrefix: "OpenApiGenerated");

        Assert.Equal("OpenApiGeneratedBinaryStreamJsonConverter2", result["BinaryStreamJsonConverter"]);
    }
}
