using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using SkyCD.SDK.Capabilities;
using Xunit;

[assembly: SkyCD.SDK.Attributes.PluginId("test.plugin")]
[assembly: SkyCD.SDK.Attributes.MinHostVersion("3.0.0")]
[assembly: SkyCD.SDK.Attributes.MaxHostVersion("4.0.0")]
[assembly: SkyCD.SDK.Lifecycle.PluginId("legacy.plugin")]
[assembly: SkyCD.SDK.Lifecycle.MinHostVersion("2.9.0")]
[assembly: SkyCD.SDK.Lifecycle.MaxHostVersion("3.1.0")]

namespace SkyCD.SDK.Lifecycle
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
    public sealed class PluginIdAttribute(string id) : Attribute
    {
        public string Id { get; } = id;
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
    public sealed class MinHostVersionAttribute(string version) : Attribute
    {
        public string Version { get; } = version;
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
    public sealed class MaxHostVersionAttribute(string version) : Attribute
    {
        public string Version { get; } = version;
    }
}

namespace SkyCD.Testing.Tests
{
    public sealed class PluginAssemblyMetadataTests
    {
        [Fact]
        public void Inspect_RejectsNullAssembly()
        {
            Assert.Throws<ArgumentNullException>(() => PluginAssemblyMetadata.Inspect(null!));
        }

        [Fact]
        public void Inspect_ReadsSdkAttributesFromTheAssembly()
        {
            var assembly = typeof(PluginAssemblyMetadataTests).Assembly;
            var metadata = PluginAssemblyMetadata.Inspect(assembly);

            Assert.Equal("test.plugin", metadata.Id);
            Assert.Equal(assembly.GetName().Version, metadata.AssemblyVersion);
            Assert.Equal("3.0.0", metadata.MinHostVersion);
            Assert.Equal("4.0.0", metadata.MaxHostVersion);
        }

        [Fact]
        public void Inspect_UsesAssemblyNameAndNullVersionsWhenAttributesAreMissing()
        {
            var assembly = CreateDynamicAssembly("DynamicPlugin", new Version(1, 2, 3, 4));
            var metadata = PluginAssemblyMetadata.Inspect(assembly);

            Assert.Equal("DynamicPlugin", metadata.Id);
            Assert.Equal(new Version(1, 2, 3, 4), metadata.AssemblyVersion);
            Assert.Null(metadata.MinHostVersion);
            Assert.Null(metadata.MaxHostVersion);
            Assert.Empty(metadata.CapabilityTypes);
        }

        [Fact]
        public void Inspect_OrdersCapabilitiesOrdinallyAndSkipsAbstractAndNonParameterlessTypes()
        {
            var assembly = CreateDynamicAssembly("CapabilitiesPlugin", new Version(1, 0), addCapabilities: true);

            var metadata = PluginAssemblyMetadata.Inspect(assembly);

            Assert.Equal(
                ["AlphaCapability", "ZuluCapability"],
                metadata.CapabilityTypes.Select(type => type.FullName ?? string.Empty).ToArray());
        }

        [Fact]
        public void ReadAttribute_FallsBackToTheLifecycleNamespace()
        {
            var method = typeof(PluginAssemblyMetadata).GetMethod(
                "ReadAttribute", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);

            var attributes = typeof(PluginAssemblyMetadataTests).Assembly.GetCustomAttributesData();
            var lifecycle = attributes
                .Where(attribute => attribute.AttributeType.Namespace == "SkyCD.SDK.Lifecycle")
                .ToArray<CustomAttributeData>();

            Assert.Equal("legacy.plugin",
                method.Invoke(null, [lifecycle, "PluginIdAttribute"]) as string);
            Assert.Equal("2.9.0",
                method.Invoke(null, [lifecycle, "MinHostVersionAttribute"]) as string);
            Assert.Equal("3.1.0",
                method.Invoke(null, [lifecycle, "MaxHostVersionAttribute"]) as string);
        }

        private static Assembly CreateDynamicAssembly(
            string name,
            Version version,
            bool addCapabilities = false)
        {
            var assemblyName = new AssemblyName(name) { Version = version };
            var builder = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run);
            var module = builder.DefineDynamicModule(name);

            if (addCapabilities)
            {
                DefineType(module, "ZuluCapability", typeof(IPluginCapability), defaultConstructor: true);
                DefineType(module, "AlphaCapability", typeof(IPluginCapability), defaultConstructor: true);
                DefineType(module, "AbstractCapability", typeof(IPluginCapability),
                    defaultConstructor: true, isAbstract: true);
                DefineType(module, "NoDefaultConstructorCapability", typeof(IPluginCapability),
                    defaultConstructor: false, parameterConstructor: true);
                DefineType(module, "UnrelatedType", typeof(object), defaultConstructor: true);
            }

            return builder;
        }

        private static void DefineType(
            ModuleBuilder module,
            string name,
            Type baseType,
            bool defaultConstructor,
            bool isAbstract = false,
            bool parameterConstructor = false)
        {
            var attributes = TypeAttributes.Public | TypeAttributes.Class;
            if (isAbstract)
            {
                attributes |= TypeAttributes.Abstract;
            }

            var interfaces = baseType == typeof(IPluginCapability)
                ? new[] { typeof(IPluginCapability) }
                : Type.EmptyTypes;
            var type = module.DefineType(name, attributes, typeof(object), interfaces);

            if (defaultConstructor)
            {
                type.DefineDefaultConstructor(MethodAttributes.Public);
            }

            if (parameterConstructor)
            {
                var constructor = type.DefineConstructor(
                    MethodAttributes.Public,
                    CallingConventions.Standard,
                    [typeof(int)]);
                var il = constructor.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call, typeof(object).GetConstructor(Type.EmptyTypes)!);
                il.Emit(OpCodes.Ret);
            }

            type.CreateType();
        }
    }
}
