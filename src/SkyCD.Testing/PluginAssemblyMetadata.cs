using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Lifecycle;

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

        return new PluginAssemblyMetadata(
            assembly.GetCustomAttribute<PluginIdAttribute>()?.Id ?? name.Name!,
            name.Version!,
            assembly.GetCustomAttribute<MinHostVersionAttribute>()?.Version,
            assembly.GetCustomAttribute<MaxHostVersionAttribute>()?.Version,
            capabilities);
    }
}
