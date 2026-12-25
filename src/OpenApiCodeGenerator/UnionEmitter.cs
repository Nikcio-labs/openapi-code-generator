using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

/// <summary>
/// Emits polymorphic and marker union declarations for oneOf and anyOf schemas.
/// </summary>
internal sealed class UnionEmitter
{
    private readonly GeneratorOptions _options;
    private readonly CodeWriter _writer;
    private readonly IReadOnlyDictionary<string, string> _typeNames;
    private readonly DocCommentEmitter _docComments;

    public UnionEmitter(
        GeneratorOptions options,
        CodeWriter writer,
        IReadOnlyDictionary<string, string> typeNames,
        DocCommentEmitter docComments)
    {
        _options = options;
        _writer = writer;
        _typeNames = typeNames;
        _docComments = docComments;
    }

    public void Emit(IOpenApiSchema schema, string typeName)
    {
        IList<IOpenApiSchema> variants = schema.OneOf ?? schema.AnyOf ?? [];

        _docComments.Emit(schema.Description);
        _docComments.EmitObsolete(schema);

        if (schema.Discriminator is { PropertyName: not null } discriminator)
        {
            EmitDiscriminatedUnion(typeName, variants, discriminator);
        }
        else
        {
            EmitSimpleUnion(typeName, variants);
        }
    }

    private void EmitDiscriminatedUnion(
        string typeName,
        IList<IOpenApiSchema> variants,
        OpenApiDiscriminator discriminator)
    {
        var mapping = new Dictionary<string, string>();
        if (discriminator.Mapping is { Count: > 0 })
        {
            foreach ((string key, OpenApiSchemaReference? schemaRef) in discriminator.Mapping)
            {
                if (schemaRef?.Reference?.Id is not { } mappedId)
                {
                    continue;
                }

                mapping[key] = ResolveTypeName(mappedId);
            }
        }
        else
        {
            foreach (IOpenApiSchema variant in variants)
            {
                if (variant is OpenApiSchemaReference variantRef)
                {
                    string? name = variantRef.Reference.Id;
                    if (name is null)
                    {
                        continue;
                    }

                    mapping[name] = ResolveTypeName(name);
                }
            }
        }

        foreach ((string discriminatorValue, string derivedType) in mapping)
        {
            _writer.AppendLine($"[{FrameworkTypeNames.JsonDerivedType}(typeof({derivedType}), \"{CSharpEscaping.EscapeStringLiteral(discriminatorValue)}\")]");
        }

        _writer.AppendLine($"[{FrameworkTypeNames.JsonPolymorphic}(TypeDiscriminatorPropertyName = \"{CSharpEscaping.EscapeStringLiteral(discriminator.PropertyName!)}\")]");
        _writer.AppendLine($"public abstract partial record {typeName};");
        _writer.AppendLine();
    }

    private void EmitSimpleUnion(string typeName, IList<IOpenApiSchema> variants)
    {
        List<IOpenApiSchema> nonNullVariants = [.. variants.Where(variant => !SchemaClassifier.IsNullSchema(variant))];
        List<string> variantNames = [.. nonNullVariants
            .OfType<OpenApiSchemaReference>()
            .Select(variant => ResolveTypeName(variant.Reference.Id))];

        if (variantNames.Count > 0)
        {
            _writer.AppendLine("/// <remarks>");
            _writer.AppendLine($"/// Union of: {string.Join(" | ", variantNames)}");
            _writer.AppendLine("/// </remarks>");
        }

        if (nonNullVariants.Count > 0 && nonNullVariants.All(variant => variant is OpenApiSchemaReference))
        {
            foreach (OpenApiSchemaReference variant in nonNullVariants.OfType<OpenApiSchemaReference>())
            {
                string derivedName = ResolveTypeName(variant.Reference.Id);
                _writer.AppendLine($"[{FrameworkTypeNames.JsonDerivedType}(typeof({derivedName}), \"{CSharpEscaping.EscapeStringLiteral(variant.Reference.Id!)}\")]");
            }
        }

        _writer.AppendLine($"public abstract partial record {typeName};");
        _writer.AppendLine();
    }

    private string ResolveTypeName(string? referenceId)
    {
        if (referenceId != null && _typeNames.TryGetValue(referenceId, out string? resolvedTypeName))
        {
            return resolvedTypeName;
        }

        return NameHelper.ToTypeName(referenceId, _options.ModelPrefix);
    }
}
