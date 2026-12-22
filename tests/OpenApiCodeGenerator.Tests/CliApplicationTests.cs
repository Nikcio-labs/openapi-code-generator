using System.Net;
using System.Net.Sockets;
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

    private const string ValidSpec = """
        {
          "openapi": "3.0.3",
          "info": { "title": "Test", "version": "1.0.0" },
          "components": {
            "schemas": {
              "User": { "type": "object", "properties": { "name": { "type": "string" } } }
            }
          }
        }
        """;

    [Fact]
    public async Task RunAsync_OutputPathIsExistingDirectory_PrintsErrorAndReturnsOne()
    {
        string tempRoot = CreateTempDirectory();
        try
        {
            string specPath = Path.Combine(tempRoot, "spec.json");
            string outputDirectory = Path.Combine(tempRoot, "output");
            await File.WriteAllTextAsync(specPath, ValidSpec, TestContext.Current.CancellationToken);
            Directory.CreateDirectory(outputDirectory);

            CliRunResult result = await RunCliAsync(specPath, "-o", outputDirectory);

            Assert.Equal(1, result.ExitCode);
            Assert.StartsWith("Error: Could not write output file", result.StandardError, StringComparison.Ordinal);
            Assert.DoesNotContain("Unhandled exception", result.StandardError, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.StandardOutput);
            Assert.Empty(Directory.EnumerateFileSystemEntries(outputDirectory));
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_OutputParentIsFile_PrintsErrorAndReturnsOne()
    {
        string tempRoot = CreateTempDirectory();
        try
        {
            string specPath = Path.Combine(tempRoot, "spec.json");
            string parentFile = Path.Combine(tempRoot, "parent");
            string outputPath = Path.Combine(parentFile, "Models.cs");
            await File.WriteAllTextAsync(specPath, ValidSpec, TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(parentFile, "not a directory", TestContext.Current.CancellationToken);

            CliRunResult result = await RunCliAsync(specPath, "-o", outputPath);

            Assert.Equal(1, result.ExitCode);
            Assert.StartsWith("Error: Could not write output file", result.StandardError, StringComparison.Ordinal);
            Assert.DoesNotContain("Unhandled exception", result.StandardError, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.StandardOutput);
            Assert.False(File.Exists(outputPath));
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("http://")]
    [InlineData("https://")]
    public async Task RunAsync_MalformedUrl_PrintsErrorAndReturnsOne(string input)
    {
        string tempRoot = CreateTempDirectory();
        try
        {
            string outputPath = Path.Combine(tempRoot, "Models.cs");

            CliRunResult result = await RunCliAsync(input, "-o", outputPath);

            Assert.Equal(1, result.ExitCode);
            Assert.StartsWith("Error: Invalid URL", result.StandardError, StringComparison.Ordinal);
            Assert.DoesNotContain("Unhandled exception", result.StandardError, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.StandardOutput);
            Assert.False(File.Exists(outputPath));
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("\"hello\"")]
    [InlineData("123")]
    [InlineData("true")]
    public async Task RunAsync_ScalarJsonRoot_PrintsErrorAndReturnsOne(string specContent)
    {
        string tempRoot = CreateTempDirectory();
        try
        {
            string specPath = Path.Combine(tempRoot, "spec.json");
            string outputPath = Path.Combine(tempRoot, "Models.cs");
            await File.WriteAllTextAsync(specPath, specContent, TestContext.Current.CancellationToken);

            CliRunResult result = await RunCliAsync(specPath, "-o", outputPath);

            Assert.Equal(1, result.ExitCode);
            Assert.StartsWith("Error:", result.StandardError, StringComparison.Ordinal);
            Assert.DoesNotContain("Unhandled exception", result.StandardError, StringComparison.Ordinal);
            Assert.DoesNotContain("   at ", result.StandardError, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.StandardOutput);
            Assert.False(File.Exists(outputPath));
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_HttpRequestFailure_PrintsErrorAndReturnsOne()
    {
        string tempRoot = CreateTempDirectory();
        try
        {
            int port;
            using (var listener = new TcpListener(IPAddress.Loopback, 0))
            {
                listener.Start();
                port = ((IPEndPoint)listener.LocalEndpoint).Port;
            }

            string outputPath = Path.Combine(tempRoot, "Models.cs");
            string url = $"http://127.0.0.1:{port}/spec.json";

            CliRunResult result = await RunCliAsync(url, "-o", outputPath);

            Assert.Equal(1, result.ExitCode);
            Assert.StartsWith("Error: Failed to fetch", result.StandardError, StringComparison.Ordinal);
            Assert.DoesNotContain("Unhandled exception", result.StandardError, StringComparison.Ordinal);
            Assert.Equal(string.Empty, result.StandardOutput);
            Assert.False(File.Exists(outputPath));
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static async Task<CliRunResult> RunCliAsync(params string[] args)
    {
        TextWriter originalOutput = Console.Out;
        TextWriter originalError = Console.Error;
        using var standardOutput = new StringWriter();
        using var standardError = new StringWriter();

        Console.SetOut(standardOutput);
        Console.SetError(standardError);
        try
        {
            int exitCode = await CliApplication.RunAsync(args).ConfigureAwait(false);
            return new CliRunResult(exitCode, standardOutput.ToString(), standardError.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "OpenApiCodeGenTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed record CliRunResult(int ExitCode, string StandardOutput, string StandardError);
}
