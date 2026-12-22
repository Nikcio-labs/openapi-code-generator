using OpenApiCodeGenerator.Cli;

namespace OpenApiCodeGenerator.Tests;

public class CliApplicationTests
{
    [Fact]
    public void GetVersion_ReturnsCliAssemblyVersion()
    {
        string expectedVersion = typeof(CliApplication).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

        string version = CliApplication.GetVersion();

        Assert.Equal($"openapi-codegen {expectedVersion}", version);
    }
}
