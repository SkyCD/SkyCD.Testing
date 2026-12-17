using System;
using System.IO;
using System.Linq;
using Xunit;

namespace SkyCD.TestSupport;

/// <summary>Runs a test only on Windows and reports it as skipped on other operating systems.</summary>
public sealed class WindowsFactAttribute(string? reason = null) : FactAttribute
{
    public override string? Skip
    {
        get => OperatingSystem.IsWindows() ? null : (reason ?? "Requires Windows.");
        set => base.Skip = value;
    }
}

/// <summary>Runs a theory only on Windows and reports it as skipped on other operating systems.</summary>
public sealed class WindowsTheoryAttribute(string? reason = null) : TheoryAttribute
{
    public override string? Skip
    {
        get => OperatingSystem.IsWindows() ? null : (reason ?? "Requires Windows.");
        set => base.Skip = value;
    }
}

/// <summary>Runs a test only on Linux or macOS and reports it as skipped elsewhere.</summary>
public sealed class UnixFactAttribute(string? reason = null) : FactAttribute
{
    public override string? Skip
    {
        get => OperatingSystem.IsLinux() || OperatingSystem.IsMacOS() ? null : (reason ?? "Requires Linux or macOS.");
        set => base.Skip = value;
    }
}

/// <summary>Runs a test only when PowerShell 7 (<c>pwsh</c>) is available on <c>PATH</c>.</summary>
public sealed class RequiresPwshFactAttribute(string? reason = null) : FactAttribute
{
    public override string? Skip
    {
        get => IsPwshOnPath() ? null : (reason ?? "Requires PowerShell 7 (pwsh) on PATH.");
        set => base.Skip = value;
    }

    private static bool IsPwshOnPath()
    {
        var fileName = OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh";
        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        return path.Split(Path.PathSeparator).Any(directory =>
        {
            try
            {
                return File.Exists(Path.Combine(directory.Trim(), fileName));
            }
            catch
            {
                return false;
            }
        });
    }
}
