using System.Collections.ObjectModel;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

internal sealed record InlineEnumDeclaration(IOpenApiSchema Schema, string TypeName);

internal sealed class InlineEnumPlan
{
    public required IReadOnlyDictionary<(string SchemaName, string PropertyName), string> Map { get; init; }

    public required IReadOnlyList<InlineEnumDeclaration> Declarations { get; init; }
}

/// <summary>
/// Deduplicates inline enums across schemas and assigns differentiated names to conflicts.
/// </summary>
internal static class InlineEnumResolver
{
    private sealed record InlineEnumCandidate(
        string SchemaName,
        string PropertyName,
        string EnumTypeName,
        List<string> Values,
        IOpenApiSchema Schema);

    public static InlineEnumPlan Resolve(
        IReadOnlyDictionary<string, IOpenApiSchema> allSchemas,
        IReadOnlySet<IOpenApiSchema> knownSchemas,
        IReadOnlyDictionary<string, string> typeNameMap,
        GeneratorOptions options)
    {
        var map = new Dictionary<(string SchemaName, string PropertyName), string>();
        var declarations = new List<InlineEnumDeclaration>();
        var candidates = new List<InlineEnumCandidate>();

        foreach ((string schemaName, IOpenApiSchema schema) in allSchemas)
        {
            Dictionary<string, IOpenApiSchema> properties = SchemaInspector.CollectProperties(schema);
            foreach ((string propertyName, IOpenApiSchema propertySchema) in properties)
            {
                if (SchemaClassifier.IsInlineEnum(propertySchema, knownSchemas))
                {
                    AddCandidate(candidates, schemaName, propertyName, propertySchema, typeNameMap);
                }
            }
        }

        foreach ((string schemaName, IOpenApiSchema schema) in allSchemas)
        {
            if (schema.AllOf is not { Count: > 0 })
            {
                continue;
            }

            Dictionary<string, IOpenApiSchema> properties = SchemaInspector.CollectProperties(schema);
            var directPropertyNames = new HashSet<string>(properties.Keys, StringComparer.Ordinal);
            List<OpenApiSchemaReference> allOfReferences = [.. schema.AllOf.OfType<OpenApiSchemaReference>()];
            OpenApiSchemaReference? baseReference = allOfReferences.FirstOrDefault(reference => reference.Reference?.Id != null);
            HashSet<string>? basePropertyNames = baseReference != null
                ? [.. SchemaInspector.CollectBaseProperties(baseReference, allSchemas).Keys]
                : null;
            var requiredProperties = new HashSet<string>(StringComparer.Ordinal);

            foreach (OpenApiSchemaReference reference in allOfReferences)
            {
                if (!ReferenceEquals(reference, baseReference))
                {
                    SchemaInspector.MergeReferencedPropertiesAndRequired(reference, allSchemas, properties, requiredProperties);
                }
            }

            foreach ((string propertyName, IOpenApiSchema propertySchema) in properties)
            {
                if (directPropertyNames.Contains(propertyName) ||
                    (basePropertyNames != null && basePropertyNames.Contains(propertyName)) ||
                    !SchemaClassifier.IsInlineEnum(propertySchema, knownSchemas))
                {
                    continue;
                }

                AddCandidate(candidates, schemaName, propertyName, propertySchema, typeNameMap);
            }
        }

        var groups = candidates
            .GroupBy(candidate => candidate.EnumTypeName)
            .ToList();
        var registry = new NameRegistry(typeNameMap.Values.Concat(GeneratedIdentifiers.ReservedTypeNames));

        foreach (IGrouping<string, InlineEnumCandidate> group in groups)
        {
            string baseName = group.Key;
            var valueGroups = group
                .GroupBy(candidate => string.Join("|", candidate.Values))
                .ToList();

            if (valueGroups.Count == 1)
            {
                string resolvedName = NameHelper.ApplyTypePrefix(baseName, options.ModelPrefix);
                resolvedName = registry.ReserveUniqueName(resolvedName);
                declarations.Add(new InlineEnumDeclaration(valueGroups[0].First().Schema, resolvedName));
                foreach (InlineEnumCandidate candidate in valueGroups[0])
                {
                    map[(candidate.SchemaName, candidate.PropertyName)] = resolvedName;
                }
            }
            else
            {
                foreach (IGrouping<string, InlineEnumCandidate> valueGroup in valueGroups)
                {
                    InlineEnumCandidate first = valueGroup.First();
                    string schemaTypeName = typeNameMap.GetValueOrDefault(first.SchemaName, first.SchemaName);
                    string candidateName = registry.ReserveUniqueName(schemaTypeName + baseName);
                    declarations.Add(new InlineEnumDeclaration(first.Schema, candidateName));
                    foreach (InlineEnumCandidate candidate in valueGroup)
                    {
                        map[(candidate.SchemaName, candidate.PropertyName)] = candidateName;
                    }
                }
            }
        }

        return new InlineEnumPlan
        {
            Map = new ReadOnlyDictionary<(string SchemaName, string PropertyName), string>(map),
            Declarations = declarations.AsReadOnly(),
        };
    }

    private static void AddCandidate(
        List<InlineEnumCandidate> candidates,
        string schemaName,
        string propertyName,
        IOpenApiSchema propertySchema,
        IReadOnlyDictionary<string, string> typeNameMap)
    {
        string enumTypeName = NameHelper.ToPropertyName(propertyName, typeNameMap.GetValueOrDefault(schemaName));
        List<string> values = SchemaInspector.ExtractEnumValues(propertySchema);
        candidates.Add(new InlineEnumCandidate(schemaName, propertyName, enumTypeName, values, propertySchema));
    }
}
