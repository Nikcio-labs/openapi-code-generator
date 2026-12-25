using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

internal sealed class UnionInheritancePlan
{
    public required IReadOnlyDictionary<string, string> VariantBaseTypes { get; init; }

    public required IReadOnlyDictionary<string, string> VariantDiscriminatorProperties { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlySet<string>> ValidVariantSchemaNamesByUnion { get; init; }

    public string? GetVariantBaseType(string schemaName)
    {
        return VariantBaseTypes.TryGetValue(schemaName, out string? baseType) ? baseType : null;
    }

    public string? GetVariantDiscriminatorProperty(string schemaName)
    {
        return VariantDiscriminatorProperties.TryGetValue(schemaName, out string? propertyName) ? propertyName : null;
    }

    public bool IsValidVariant(string unionSchemaName, string variantSchemaName)
    {
        return ValidVariantSchemaNamesByUnion.TryGetValue(unionSchemaName, out IReadOnlySet<string>? variants) &&
               variants.Contains(variantSchemaName);
    }
}

internal static class UnionInheritancePlanner
{
    public static UnionInheritancePlan Build(
        IReadOnlyDictionary<string, IOpenApiSchema> schemas,
        IReadOnlyDictionary<string, string> typeNames)
    {
        var variantBaseTypes = new Dictionary<string, string>(StringComparer.Ordinal);
        var variantDiscriminatorProperties = new Dictionary<string, string>(StringComparer.Ordinal);
        var validVariantSchemaNamesByUnion = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);

        foreach ((string unionSchemaName, IOpenApiSchema unionSchema) in schemas)
        {
            if (!SchemaClassifier.IsUnion(unionSchema))
            {
                continue;
            }

            IList<IOpenApiSchema> variants = unionSchema.OneOf ?? unionSchema.AnyOf ?? [];
            var candidateVariantSchemaNames = new List<string>();

            foreach (IOpenApiSchema variant in variants)
            {
                if (variant is OpenApiSchemaReference variantRef && variantRef.Reference?.Id is { } variantId)
                {
                    candidateVariantSchemaNames.Add(variantId);
                }
            }

            if (unionSchema.Discriminator?.Mapping is { Count: > 0 } mapping)
            {
                foreach (OpenApiSchemaReference? mappedSchema in mapping.Values)
                {
                    if (mappedSchema?.Reference?.Id is { } mappedId)
                    {
                        candidateVariantSchemaNames.Add(mappedId);
                    }
                }
            }

            var validVariantSchemaNames = new HashSet<string>(StringComparer.Ordinal);
            string? discriminatorProperty = unionSchema.Discriminator?.PropertyName;

            foreach (string variantSchemaName in candidateVariantSchemaNames)
            {
                if (validVariantSchemaNames.Contains(variantSchemaName) ||
                    variantBaseTypes.ContainsKey(variantSchemaName) ||
                    string.Equals(variantSchemaName, unionSchemaName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!typeNames.TryGetValue(variantSchemaName, out _) ||
                    !schemas.TryGetValue(variantSchemaName, out IOpenApiSchema? variantSchema) ||
                    !CanDeriveFromUnion(variantSchema))
                {
                    continue;
                }

                validVariantSchemaNames.Add(variantSchemaName);
                variantBaseTypes[variantSchemaName] = typeNames[unionSchemaName];
                if (discriminatorProperty is not null)
                {
                    variantDiscriminatorProperties[variantSchemaName] = discriminatorProperty;
                }
            }

            validVariantSchemaNamesByUnion[unionSchemaName] = validVariantSchemaNames;
        }

        return new UnionInheritancePlan
        {
            VariantBaseTypes = variantBaseTypes,
            VariantDiscriminatorProperties = variantDiscriminatorProperties,
            ValidVariantSchemaNamesByUnion = validVariantSchemaNamesByUnion,
        };
    }

    private static bool CanDeriveFromUnion(IOpenApiSchema schema)
    {
        if (!SchemaClassifier.ShouldEmitAsRecord(schema) ||
            SchemaClassifier.IsEnum(schema) ||
            SchemaClassifier.IsTypeAlias(schema) ||
            SchemaClassifier.IsUnion(schema))
        {
            return false;
        }

        return schema.AllOf is null || !schema.AllOf.OfType<OpenApiSchemaReference>().Any();
    }
}
