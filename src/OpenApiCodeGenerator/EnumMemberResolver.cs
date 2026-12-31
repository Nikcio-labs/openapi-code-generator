using System.Collections.ObjectModel;
using Microsoft.OpenApi;

namespace OpenApiCodeGenerator;

internal sealed record EnumMember(string RawValue, string MemberName);

/// <summary>
/// Resolves OpenAPI enum values into collision-free C# member names.
/// </summary>
internal static class EnumMemberResolver
{
    public static IReadOnlyList<EnumMember> Resolve(IOpenApiSchema schema)
    {
        List<string> enumValues = SchemaInspector.ExtractEnumValues(schema);
        var usedMemberNames = new NameRegistry();
        var members = new List<EnumMember>(enumValues.Count);

        foreach (string rawValue in enumValues)
        {
            string baseName = NameHelper.ToEnumMemberName(rawValue);
            string memberName = usedMemberNames.ReserveUniqueName(baseName);
            members.Add(new EnumMember(rawValue, memberName));
        }

        return members;
    }

    public static IReadOnlyDictionary<string, string> ResolveLookup(IOpenApiSchema schema)
    {
        var lookup = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (EnumMember member in Resolve(schema))
        {
            lookup.TryAdd(member.RawValue, member.MemberName);
        }

        return new ReadOnlyDictionary<string, string>(lookup);
    }
}
