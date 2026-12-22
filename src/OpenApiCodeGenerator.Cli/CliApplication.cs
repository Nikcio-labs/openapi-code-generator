using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using OpenApiCodeGenerator;

namespace OpenApiCodeGenerator.Cli;

/// <summary>
/// Runs the command-line application.
/// </summary>
[SuppressMessage("Globalization", "CA1303:Do not pass literals as localized parameters", Justification = "CLI messages are intentionally not localized.")]
internal static class CliApplication
{
    public static async Task<int> RunAsync(string[] args)
    {
        CliParseResult parseResult = CliArgumentParser.Parse(args);

        if (parseResult.WriteUsage)
        {
            Console.WriteLine(CliArgumentParser.Usage);
            return parseResult.ExitCode ?? 0;
        }

        if (parseResult.WriteVersion)
        {
            Console.WriteLine(GetVersion());
            return 0;
        }

        if (parseResult.ErrorMessage != null)
        {
            await Console.Error.WriteLineAsync(parseResult.ErrorMessage).ConfigureAwait(false);
            if (parseResult.IncludeUsageHint)
            {
                await Console.Error.WriteLineAsync("Run 'openapi-codegen --help' for usage information.").ConfigureAwait(false);
            }

            return parseResult.ExitCode ?? 1;
        }

        if (parseResult.Invocation is not { } invocation)
        {
            return 1;
        }

        return await GenerateAsync(invocation).ConfigureAwait(false);
    }

    private static async Task<int> GenerateAsync(CliInvocation invocation)
    {
        if (invocation.InputPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            invocation.InputPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("OpenApiCodeGen/1.0");
            using HttpResponseMessage httpResponse = await httpClient.GetAsync(new Uri(invocation.InputPath)).ConfigureAwait(false);
            httpResponse.EnsureSuccessStatusCode();
            using Stream remoteStream = await httpResponse.Content.ReadAsStreamAsync().ConfigureAwait(false);
            return await GenerateFromStreamAsync(remoteStream, invocation).ConfigureAwait(false);
        }

        if (!File.Exists(invocation.InputPath))
        {
            await Console.Error.WriteLineAsync($"Error: Input file not found: {invocation.InputPath}").ConfigureAwait(false);
            return 1;
        }

        using FileStream fileStream = File.OpenRead(invocation.InputPath);
        return await GenerateFromStreamAsync(fileStream, invocation).ConfigureAwait(false);
    }

    private static async Task<int> GenerateFromStreamAsync(Stream inputStream, CliInvocation invocation)
    {
        try
        {
            var generator = new CSharpSchemaGenerator(invocation.Options);
            string code = generator.GenerateFromStream(inputStream);

            if (invocation.OutputPath != null)
            {
                string? directory = Path.GetDirectoryName(invocation.OutputPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.WriteAllTextAsync(invocation.OutputPath, code).ConfigureAwait(false);
                Console.WriteLine($"Generated: {invocation.OutputPath}");
            }
            else
            {
                Console.Write(code);
            }

            return 0;
        }
        catch (ArgumentException exception)
        {
            await Console.Error.WriteLineAsync($"Error: {exception.Message}").ConfigureAwait(false);
            return 1;
        }
        catch (InvalidOperationException exception)
        {
            await Console.Error.WriteLineAsync($"Error: {exception.Message}").ConfigureAwait(false);
            return 1;
        }
    }

    private static string GetVersion()
    {
        Assembly assembly = typeof(CSharpSchemaGenerator).Assembly;
        Version? version = assembly.GetName().Version;
        return $"openapi-codegen {version?.ToString(3) ?? "1.0.0"}";
    }
}
