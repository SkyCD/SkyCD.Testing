# SkyCD.Testing

Test standalone SkyCD plugins with .NET 10 and the published SkyCD SDK. A test project can reference this package and its plugin project, then run with dotnet test. Restore the SDK and this package through the SkyCD GitHub Packages NuGet feed with read:packages access.

- RecordingHostCommandApi captures notification and navigation requests from menu capabilities.
- PluginAssemblyMetadata.Inspect describes the SDK metadata and capability types of an assembly already loaded by the test.
- TestWorkspace and ByteArrayMetadataStream keep their existing SkyCD.TestSupport namespace.

The package is independent of SkyCD host projects and assertion frameworks.
