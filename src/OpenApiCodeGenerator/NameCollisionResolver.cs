namespace OpenApiCodeGenerator;

/// <summary>
/// Resolves identifier collisions using naturalness ordering and meaningful name differentiation.
/// </summary>
internal static class NameCollisionResolver
{
    public static Dictionary<string, string> ResolveTypeNames(IEnumerable<string> schemaNames, string? modelPrefix)
    {
        return Resolve(
            schemaNames,
            name => NameHelper.ToTypeName(name, prefix: null),
            name => NameHelper.ApplyTypePrefix(name, modelPrefix),
            GeneratedIdentifiers.ReservedTypeNames);
    }

    public static Dictionary<string, string> ResolvePropertyNames(IEnumerable<string> propertyNames, string typeName)
    {
        return Resolve(
            propertyNames,
            name => NameHelper.ToPropertyName(name, typeName),
            name => name);
    }

    private static Dictionary<string, string> Resolve(
        IEnumerable<string> originalNames,
        Func<string, string> toBaseName,
        Func<string, string> finalizeName,
        IEnumerable<string>? reservedNames = null)
    {
        var result = new Dictionary<string, string>();
        var registry = new NameRegistry();
        var finalizedRegistry = new NameRegistry(reservedNames);

        var groups = originalNames
            .Select(name => (Original: name, BaseName: toBaseName(name)))
            .GroupBy(item => item.BaseName)
            .ToList();

        foreach (IGrouping<string, (string Original, string BaseName)> group in groups)
        {
            string baseName = group.Key;
            List<(string Original, string BaseName)> members = [.. group];

            if (members.Count == 1)
            {
                result[members[0].Original] = finalizedRegistry.ReserveUniqueName(finalizeName(baseName));
                registry.TryReserve(baseName);
                continue;
            }

            List<(string Original, string BaseName)> sorted = [.. members.OrderBy(member => NameHelper.NaturalnessScore(member.Original, baseName))];

            result[sorted[0].Original] = finalizedRegistry.ReserveUniqueName(finalizeName(baseName));
            registry.TryReserve(baseName);

            for (int i = 1; i < sorted.Count; i++)
            {
                string differentiated = NameHelper.ToDifferentiatedName(sorted[i].Original, baseName, registry.UsedNames);
                result[sorted[i].Original] = finalizedRegistry.ReserveUniqueName(finalizeName(differentiated));
                registry.TryReserve(differentiated);
            }
        }

        return result;
    }
}
