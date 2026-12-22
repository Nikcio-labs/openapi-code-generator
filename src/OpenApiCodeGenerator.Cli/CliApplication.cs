using System.Reflection;
using Microsoft.OpenApi;
using OpenApiCodeGenerator;

namespace OpenApiCodeGenerator.Cli;

/// <summary>
/// Runs the command-line application.
/// </summary>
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
            return await GenerateFromUrlAsync(invocation).ConfigureAwait(false);
        }

        if (!File.Exists(invocation.InputPath))
        {
            await WriteErrorAsync($"Input file not found: {invocation.InputPath}").ConfigureAwait(false);
            return 1;
        }

        try
        {
            using FileStream fileStream = File.OpenRead(invocation.InputPath);
            return await GenerateFromStreamAsync(fileStream, invocation).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            await WriteErrorAsync($"Could not read input file '{invocation.InputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }
        catch (UnauthorizedAccessException exception)
        {
            await WriteErrorAsync($"Could not read input file '{invocation.InputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }
    }

    private static async Task<int> GenerateFromUrlAsync(CliInvocation invocation)
    {
        Uri uri;
        try
        {
            uri = new Uri(invocation.InputPath);
        }
        catch (UriFormatException exception)
        {
            await WriteErrorAsync($"Invalid URL '{invocation.InputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }

        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("OpenApiCodeGen/1.0");
            using HttpResponseMessage httpResponse = await httpClient.GetAsync(uri).ConfigureAwait(false);
            httpResponse.EnsureSuccessStatusCode();
            using Stream remoteStream = await httpResponse.Content.ReadAsStreamAsync().ConfigureAwait(false);
            return await GenerateFromStreamAsync(remoteStream, invocation).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            await WriteErrorAsync($"Failed to fetch '{invocation.InputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }
        catch (IOException exception)
        {
            await WriteErrorAsync($"Failed to fetch '{invocation.InputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }
    }

    private static async Task<int> GenerateFromStreamAsync(Stream inputStream, CliInvocation invocation)
    {
        try
        {
            var generator = new CSharpSchemaGenerator(invocation.Options);
            string code = generator.GenerateFromStream(inputStream);
            return await WriteOutputAsync(code, invocation).ConfigureAwait(false);
        }
        catch (ArgumentException exception)
        {
            await WriteErrorAsync(exception.Message).ConfigureAwait(false);
            return 1;
        }
        catch (InvalidOperationException exception)
        {
            await WriteErrorAsync(exception.Message).ConfigureAwait(false);
            return 1;
        }
        catch (OpenApiException exception)
        {
            await WriteErrorAsync(exception.Message).ConfigureAwait(false);
            return 1;
        }
        catch (OpenApiUnsupportedSpecVersionException exception)
        {
            await WriteErrorAsync(exception.Message).ConfigureAwait(false);
            return 1;
        }
    }

    private static async Task<int> WriteOutputAsync(string code, CliInvocation invocation)
    {
        if (invocation.OutputPath is null)
        {
            Console.Write(code);
            return 0;
        }

        try
        {
            string? directory = Path.GetDirectoryName(invocation.OutputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(invocation.OutputPath, code).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            await WriteErrorAsync($"Could not write output file '{invocation.OutputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }
        catch (UnauthorizedAccessException exception)
        {
            await WriteErrorAsync($"Could not write output file '{invocation.OutputPath}': {exception.Message}").ConfigureAwait(false);
            return 1;
        }

        Console.WriteLine($"Generated: {invocation.OutputPath}");
        return 0;
    }

    private static async Task WriteErrorAsync(string message)
    {
        await Console.Error.WriteLineAsync($"Error: {message}").ConfigureAwait(false);
    }

    internal static string GetVersion()
    {
        Assembly assembly = typeof(CliApplication).Assembly;
        Version? version = assembly.GetName().Version;
        return $"openapi-codegen {version?.ToString(3) ?? "1.0.0"}";
    }
}
