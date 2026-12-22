namespace OpenApiCodeGenerator;

/// <summary>
/// Tracks allocated C# identifiers and produces collision-free names.
/// </summary>
internal sealed class NameRegistry
{
    private readonly HashSet<string> _usedNames = new(StringComparer.Ordinal);

    public NameRegistry(IEnumerable<string>? reservedNames = null)
    {
        if (reservedNames is not null)
        {
            _usedNames.UnionWith(reservedNames);
        }
    }

    public IReadOnlySet<string> UsedNames => _usedNames;

    public bool Contains(string name)
    {
        return _usedNames.Contains(name);
    }

    public bool TryReserve(string name)
    {
        return _usedNames.Add(name);
    }

    public string FindUniqueName(string baseName)
    {
        int suffix = 2;
        string candidate = baseName + suffix;
        while (_usedNames.Contains(candidate))
        {
            suffix++;
            candidate = baseName + suffix;
        }

        return candidate;
    }

    public string ReserveUniqueName(string preferredName)
    {
        string name = Contains(preferredName) ? FindUniqueName(preferredName) : preferredName;
        TryReserve(name);
        return name;
    }
}
