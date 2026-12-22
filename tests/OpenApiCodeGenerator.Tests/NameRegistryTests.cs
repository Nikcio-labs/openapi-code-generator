namespace OpenApiCodeGenerator.Tests;

public class NameRegistryTests
{
    [Fact]
    public void ReserveUniqueName_ReturnsPreferredNameWhenAvailable()
    {
        var registry = new NameRegistry();

        string name = registry.ReserveUniqueName("User");

        Assert.Equal("User", name);
        Assert.True(registry.Contains("User"));
    }

    [Fact]
    public void ReserveUniqueName_IncrementsSuffixUntilAvailable()
    {
        var registry = new NameRegistry(["User", "User2"]);

        string name = registry.ReserveUniqueName("User");

        Assert.Equal("User3", name);
        Assert.True(registry.Contains("User3"));
    }

    [Fact]
    public void FindUniqueName_DoesNotReserveName()
    {
        var registry = new NameRegistry(["User"]);

        string name = registry.FindUniqueName("User");

        Assert.Equal("User2", name);
        Assert.False(registry.Contains("User2"));
    }

    [Fact]
    public void TryReserve_RejectsDuplicateAndIsCaseSensitive()
    {
        var registry = new NameRegistry();

        Assert.True(registry.TryReserve("User"));
        Assert.False(registry.TryReserve("User"));
        Assert.True(registry.TryReserve("user"));
    }
}
