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

    public static Dictionary<string, string> ResolvePropertyNames(
        IEnumerable<string> propertyNames,
        string typeName,
        IEnumerable<string>? reservedNames = null)
    {
        IReadOnlySet<string>? reserved = reservedNames is null
            ? null
            : new HashSet<string>(reservedNames, StringComparer.Ordinal);
        return Resolve(
            propertyNames,
            name => NameHelper.ToPropertyName(name, typeName, reserved),
            name => name);
    }

    private static Dictionary<string, string> Resolve(
        IEnumerable<string> originalNames,
        Func<string, string> toBaseName,
        Func<string, string> finalizeName,
        IEnumerable<string>? reservedNames = null)
    {
        var result = new Dictionary<string, string>();
        List<string> reserved = reservedNames is null ? [] : [.. reservedNames];

        var groups = originalNames
            .Select(name => (Original: name, BaseName: toBaseName(name)))
            .GroupBy(item => item.BaseName)
            .Select(group => new
            {
                BaseName = group.Key,
                Members = group
                    .OrderBy(member => NameHelper.NaturalnessScore(member.Original, group.Key))
                    .ThenBy(member => member.Original, StringComparer.Ordinal)
                    .ToList(),
                NaturalName = finalizeName(group.Key),
            })
            .OrderBy(group => group.BaseName, StringComparer.Ordinal)
            .ToList();

        var registry = new NameRegistry(
            groups.Select(group => group.BaseName)
                .Concat(groups.Select(group => group.NaturalName)));
        var finalizedRegistry = new NameRegistry(reserved);
        var naturalNames = new Dictionary<string, string>(StringComparer.Ordinal);
        List<(string BaseName, string NaturalName)> deferredNaturalNames = [];

        foreach (var group in groups)
        {
            if (finalizedRegistry.TryReserve(group.NaturalName))
            {
                naturalNames[group.BaseName] = group.NaturalName;
            }
            else
            {
                deferredNaturalNames.Add((group.BaseName, group.NaturalName));
            }
        }

        foreach ((string baseName, string naturalName) in deferredNaturalNames)
        {
            naturalNames[baseName] = finalizedRegistry.ReserveUniqueName(naturalName);
        }

        foreach (var group in groups)
        {
            result[group.Members[0].Original] = naturalNames[group.BaseName];

            for (int i = 1; i < group.Members.Count; i++)
            {
                string differentiated = NameHelper.ToDifferentiatedName(
                    group.Members[i].Original,
                    group.BaseName,
                    registry.UsedNames);

                if (!registry.TryReserve(differentiated))
                {
                    throw new InvalidOperationException($"The differentiated name '{differentiated}' is already reserved.");
                }

                result[group.Members[i].Original] = finalizedRegistry.ReserveUniqueName(finalizeName(differentiated));
            }
        }

        return result;
    }
}
