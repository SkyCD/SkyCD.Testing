using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class TestWorkspaceTests
{
    [Fact]
    public void Root_IsCreatedLazilyOnFirstAccess()
    {
        using var workspace = new TestWorkspace();
        var field = typeof(TestWorkspace).GetField("root", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(field);
        Assert.Null(field.GetValue(workspace));

        var root = workspace.Root;

        Assert.True(Directory.Exists(root));
        Assert.StartsWith("skycd-tests-",
            Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
            StringComparison.Ordinal);
        Assert.Equal(root, field.GetValue(workspace));
    }

    [Fact]
    public void PathsAndFiles_AreCreatedInsideTheWorkspace()
    {
        using var workspace = new TestWorkspace();
        var root = workspace.Root;

        var textPath = workspace.CreateFile("nested/text.txt", "hello");
        var emptyPath = workspace.CreateEmptyFile("empty.bin");
        var directory = workspace.CreateDirectory("folders/sub");

        Assert.Equal(Path.Combine(root, "nested", "text.txt"), textPath);
        Assert.Equal("hello", File.ReadAllText(textPath));
        Assert.Equal(0, new FileInfo(emptyPath).Length);
        Assert.Equal(Path.Combine(root, "folders", "sub"), directory);
        Assert.True(Directory.Exists(directory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetPath_RejectsBlankRelativePaths(string relativePath)
    {
        using var workspace = new TestWorkspace();

        Assert.Throws<ArgumentException>(() => workspace.GetPath(relativePath));
        Assert.Throws<ArgumentException>(() => workspace.CreateFile(relativePath, "data"));
        Assert.Throws<ArgumentException>(() => workspace.CreateDirectory(relativePath));
    }

    [Fact]
    public void Dispose_RemovesTreeAndThrowsObjectDisposedAfterwards()
    {
        var workspace = new TestWorkspace();
        var root = workspace.Root;
        var file = workspace.CreateFile("files/readonly.txt", "data");
        File.SetAttributes(file, File.GetAttributes(file) | FileAttributes.ReadOnly);

        workspace.Dispose();

        Assert.False(Directory.Exists(root));
        Assert.Throws<ObjectDisposedException>(() => _ = workspace.Root);
        Assert.Throws<ObjectDisposedException>(() => workspace.GetPath("file.txt"));
        Assert.Throws<ObjectDisposedException>(() => workspace.CreateFile("file.txt", "data"));
        Assert.Throws<ObjectDisposedException>(() => workspace.CreateEmptyFile("file.txt"));
        Assert.Throws<ObjectDisposedException>(() => workspace.CreateDirectory("folder"));
        Assert.Null(Record.Exception(workspace.Dispose));
    }

    [Fact]
    public async Task DisposeAsync_RemovesTree()
    {
        var workspace = new TestWorkspace();
        var root = workspace.Root;
        workspace.CreateFile("file.txt", "data");

        await workspace.DisposeAsync();

        Assert.False(Directory.Exists(root));
        Assert.Throws<ObjectDisposedException>(() => _ = workspace.Root);
    }

    [Fact]
    public void Dispose_DoesNotThrowWhenRootWasAlreadyDeleted()
    {
        var workspace = new TestWorkspace();
        var root = workspace.Root;
        Directory.Delete(root, recursive: true);

        Assert.Null(Record.Exception(workspace.Dispose));
    }

    [Fact]
    public void Dispose_RetriesAndDoesNotThrowWhenAFileRemainsLocked()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var workspace = new TestWorkspace();
        var root = workspace.Root;
        var path = workspace.CreateFile("locked.txt", "data");
        using var hold = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.Null(Record.Exception(workspace.Dispose));

        hold.Dispose();
        Directory.Delete(root, recursive: true);
    }
}
