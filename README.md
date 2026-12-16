[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Testing?style=flat-square&label=license&color=blue&logo=opensourceinitiative&logoColor=white)](https://github.com/SkyCD/SkyCD.Testing/blob/main/LICENSE)
[![Release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Testing?style=flat-square&include_prereleases&sort=semver&logo=github&logoColor=white&label=release&color=brightgreen)](https://github.com/SkyCD/SkyCD.Testing/releases)
[![Build](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Testing/nuget.yml?style=flat-square&branch=main&logo=github&logoColor=white&label=build)](https://github.com/SkyCD/SkyCD.Testing/actions/workflows/nuget.yml?branch=main)
[![NuGet downloads](https://img.shields.io/nuget/dt/SkyCD.Testing?style=flat-square&logo=nuget&logoColor=white&label=NuGet%20downloads)](https://www.nuget.org/packages/SkyCD.Testing)
[![.NET](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FSkyCD%2FSkyCD.Testing%2Fmain%2Fsrc%2FSkyCD.Testing%2FSkyCD.Testing.csproj&query=%2F%2FTargetFramework%5B1%5D&label=.NET&color=512BD4&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/core/versions/)

# SkyCD.Testing

A SkyCD plugin can be checked without starting the SkyCD application. This package holds the stand-in pieces a plugin's own test project needs: a host double that remembers what a plugin asked the application to do, a throwaway folder for test files, a limited in-memory file for metadata reads, and a reader that reports which capabilities a plugin assembly declares. It was split out of the SkyCD project so every plugin repository can test the same way.

## Why this library?

- It does not depend on the SkyCD host. `src/SkyCD.Testing/SkyCD.Testing.csproj` has exactly one `PackageReference`, `SkyCD.SDK`, no `ProjectReference`, and no UI framework reference.
- It does not reference a test framework. Neither xUnit, NUnit, MSTest, nor Microsoft.Testing.Platform appears in the project or the source, so the consuming test project picks its own runner and assertion library.
- The public surface stays small: four `sealed` types in two namespaces, `SkyCD.Testing` (`RecordingHostCommandApi`, `PluginAssemblyMetadata`) and the retained `SkyCD.TestSupport` (`TestWorkspace`, `ByteArrayMetadataStream`).
- Inputs are pinned. `RestorePackagesWithLockFile` is enabled, `packages.lock.json` records the resolved SDK version and content hash, CI restores with `--locked-mode`, and `NuGet.Config` clears other sources and maps `SkyCD.SDK` to the `skycd` feed.
- `Nullable` is enabled, `ImplicitUsings` is not set, so every file declares its own usings, and the project targets `net10.0` only.

## Installation

### From the SkyCD NuGet feed

Packages go to the GitHub Packages feed `https://nuget.pkg.github.com/SkyCD/index.json` under the source name `skycd`. GitHub Packages needs a token with the `read:packages` scope even for public packages, and package source mapping must resolve `SkyCD.SDK` from that feed, as `NuGet.Config` here does.

```powershell
dotnet nuget add source https://nuget.pkg.github.com/SkyCD/index.json --name skycd
dotnet add package SkyCD.Testing --version 3.0.0-alpha.4
```

Put the reference in the plugin's test project, because the helpers are needed only while tests run; nothing from this package belongs in a shipped plugin, and SkyCD end users never install it.

The package needs a SkyCD.SDK release at or above `3.0.0-alpha.45` and below `4.0.0`, from `<PackageReference Include="SkyCD.SDK" Version="[3.0.0-alpha.45, 4.0.0)"/>`. Issue #5 replaced the earlier exact pin on `3.0.0-alpha.45` with that range, so a test project may move to a newer SDK prerelease without waiting for a new package here, as long as it stays below 4.0.0. The lock file resolves `3.0.0-alpha.45`.

### From source

```sh
git clone https://github.com/SkyCD/SkyCD.Testing.git
cd SkyCD.Testing
dotnet restore src/SkyCD.Testing/SkyCD.Testing.csproj --locked-mode
dotnet pack src/SkyCD.Testing/SkyCD.Testing.csproj -c Release -o artifacts
dotnet nuget add source "$PWD/artifacts" --name skycd-local
```

The SDK version comes from `global.json`: `10.0.100` with `rollForward` set to `latestFeature` and `allowPrerelease` disabled. Restoring also needs the `skycd` feed reachable and authenticated, because `SkyCD.SDK` is published there.

## Usage

A test creates a helper, hands it to the plugin code, and reads what the helper recorded.

```csharp
using System.Threading;
using SkyCD.Testing;

var host = new RecordingHostCommandApi();
await host.NotifyAsync("Catalog opened", CancellationToken.None);
await host.NavigateToNodeAsync(1024, CancellationToken.None);

IReadOnlyList<string> notifications = host.Notifications;
IReadOnlyList<long> navigations = host.Navigations;
```

```csharp
using System.Reflection;
using SkyCD.Testing;

var metadata = PluginAssemblyMetadata.Inspect(Assembly.GetExecutingAssembly());
Console.WriteLine(metadata.Id);                    // [PluginId] value, else the assembly name
Console.WriteLine(metadata.AssemblyVersion);       // version of the assembly under test
Console.WriteLine(metadata.CapabilityTypes.Count); // capability types the host could construct
```

```csharp
using System.IO;
using SkyCD.TestSupport;

using var workspace = new TestWorkspace();
var path = workspace.CreateFile("data/catalog.cdf", "<catalog/>");

var source = new ByteArrayMetadataStream(File.ReadAllBytes(path), budget: 4096);
source.Read(new byte[256], 0, 256);
Console.WriteLine($"{source.ReadCount} reads charged {source.ChargedBytes} bytes");
```

Behaviour a caller has to know. `RecordingHostCommandApi` implements `SkyCD.SDK.Capabilities.Menu.IHostCommandApi`, stores requests in call order, honours the `CancellationToken`, and has no internal locking. `PluginAssemblyMetadata.Inspect` throws `ArgumentNullException` for a null assembly, reads `PluginIdAttribute`, `MinHostVersionAttribute`, and `MaxHostVersionAttribute` from either `SkyCD.SDK.Attributes` or `SkyCD.SDK.Lifecycle`, leaves a missing host version `null`, and orders `CapabilityTypes` ordinally by full type name after skipping abstract types and types without a parameterless constructor. `TestWorkspace` creates its root on first use rather than in the constructor, rejects a blank relative path, throws `ObjectDisposedException` after disposal, and deletes its tree without throwing, so an undisposed workspace leaves one `skycd-tests-*` directory in the system temp path. `ByteArrayMetadataStream` is read-only, its budget defaults to 16 MiB, a read that would pass the budget throws `InvalidOperationException`, and a zero-length read returns 0 without being charged.

## Testing & Quality

This repository has no test project, so no `dotnet test` runs here. These are the steps from `.github/workflows/nuget.yml`, named "Testing NuGet", which triggers on pull requests, pushes to `main`, and `v*` tags.

```sh
dotnet restore src/SkyCD.Testing/SkyCD.Testing.csproj --locked-mode
dotnet format src/SkyCD.Testing/SkyCD.Testing.csproj --verify-no-changes --no-restore --verbosity minimal
dotnet pack src/SkyCD.Testing/SkyCD.Testing.csproj -c Release --no-restore --output artifacts

# on tag pushes only
git merge-base --is-ancestor HEAD origin/main
version=$(dotnet msbuild src/SkyCD.Testing/SkyCD.Testing.csproj -getProperty:PackageVersion)
test "$GITHUB_REF_NAME" = "v$version"
```

There is one runner, `ubuntu-latest`, and no operating-system matrix; the pack job installs the SDK from `global.json` and the publish job requests `10.0.x`. Quality therefore rests on the format check, the compile inside `dotnet pack`, and the tag-and-version check. That pack step also copies `README.md` and `LICENSE` into the package, so a wrong `PackageReadmeFile` path fails the build. Nothing sets `TreatWarningsAsErrors`, the repository has no `Directory.Build.props`, and there is no license, SBOM, or native-asset gate. Publishing pushes the `.nupkg` to the GitHub Packages feed and creates a missing release with `gh release create --verify-tag --prerelease --generate-notes`. Every release so far is a prerelease; the newest is `v3.0.0-alpha.4`.

## Contributing

- Report a bug at https://github.com/SkyCD/SkyCD.Testing/issues/new with the package version, the operating system, and a minimal repro. Mention `SkyCD/SkyCD` when the symptom appears in the application rather than in a plugin test.
- Before fixing something, open an issue if none covers it, then branch from `main` as `<issue>-<short-slug>` and keep one issue per branch.
- Commit messages begin with the issue number, for example `[12] Accept a wider SDK range in version checks`.
- Pull requests target `main`, start with `Fixes #<issue-number>: <issue title>`, and list the commands from `## Testing & Quality` that you ran locally.
- Run `dotnet format src/SkyCD.Testing/SkyCD.Testing.csproj --verify-no-changes` before committing.
- A new NuGet dependency must pass the SkyCD license gate, which accepts permissive licenses and rejects GPL, LGPL, AGPL, SSPL-1.0, and CC-BY-NC: https://github.com/SkyCD/SkyCD/blob/main/docs/legal/dependency-policy.md

The code is under the BSD-2-Clause license in `LICENSE`, copyright MekDrop. The repository has no third-party notices file, bundled artwork, or native assets.
