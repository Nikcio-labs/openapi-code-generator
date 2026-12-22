using OpenApiCodeGenerator;

namespace OpenApiCodeGenerator.Wasm;

/// <summary>
/// Maps JavaScript-supplied options to the core generator options.
/// </summary>
internal static class WasmOptionsMapper
{
    public static GeneratorOptions ToGeneratorOptions(WasmGeneratorOptions wasmOptions)
    {
        ArgumentNullException.ThrowIfNull(wasmOptions);

        return new GeneratorOptions
        {
            Namespace = wasmOptions.Namespace,
            ModelPrefix = string.IsNullOrWhiteSpace(wasmOptions.ModelPrefix) ? null : wasmOptions.ModelPrefix,
            IncludeSchemas = wasmOptions.IncludeSchemas is { Length: > 0 } schemas ? schemas : null,
            GenerateDocComments = wasmOptions.GenerateDocComments,
            GenerateFileHeader = wasmOptions.GenerateFileHeader,
            DefaultNonNullable = wasmOptions.DefaultNonNullable,
            AddDefaultValuesToProperties = wasmOptions.AddDefaultValuesToProperties,
            UseImmutableArrays = wasmOptions.UseImmutableArrays,
            UseImmutableDictionaries = wasmOptions.UseImmutableDictionaries,
            OmitJsonPropertyNameAttributes = wasmOptions.OmitJsonPropertyNameAttributes,
            InlinePrimitiveTypeAliases = wasmOptions.InlinePrimitiveTypeAliases,
            EmitValidationAttributes = wasmOptions.EmitValidationAttributes,
            EmitObsoleteAttribute = wasmOptions.EmitObsoleteAttribute,
        };
    }
}
