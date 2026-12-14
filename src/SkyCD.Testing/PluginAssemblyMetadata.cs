using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SkyCD.SDK.Capabilities;

namespace SkyCD.Testing;

/// <summary>Describes the SDK identity and constructible capability types of a plugin assembly under test.</summary>
public sealed record PluginAssemblyMetadata(
    string Id,
    Version AssemblyVersion,
    string? MinHostVersion,
    string? MaxHostVersion,
    IReadOnlyList<Type> CapabilityTypes)
{
    public static PluginAssemblyMetadata Inspect(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var name = assembly.GetName();
        var capabilities = assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(IPluginCapability).IsAssignableFrom(type))
            .Where(type => type.GetConstructor(Type.EmptyTypes) is not null)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToArray();

        var attributes = assembly.GetCustomAttributesData()
            .Where(attribute => attribute.AttributeType.Assembly == typeof(IPluginCapability).Assembly)
            .ToArray();

        return new PluginAssemblyMetadata(
            ReadAttribute(attributes, "PluginIdAttribute") ?? name.Name!,
            name.Version!,
            ReadAttribute(attributes, "MinHostVersionAttribute"),
            ReadAttribute(attributes, "MaxHostVersionAttribute"),
            capabilities);
    }

    private static string? ReadAttribute(IReadOnlyList<CustomAttributeData> attributes, string typeName)
    {
        var attribute = attributes.FirstOrDefault(candidate =>
                candidate.AttributeType.FullName == "SkyCD.SDK.Attributes." + typeName)
            ?? attributes.FirstOrDefault(candidate =>
                candidate.AttributeType.FullName == "SkyCD.SDK.Lifecycle." + typeName);
        return attribute?.ConstructorArguments[0].Value as string;
    }
}
