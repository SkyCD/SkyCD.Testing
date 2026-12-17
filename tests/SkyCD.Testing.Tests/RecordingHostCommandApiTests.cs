using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Testing;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class RecordingHostCommandApiTests
{
    [Fact]
    public async Task NotifyAsync_RecordsNotificationsInCallOrder()
    {
        var host = new RecordingHostCommandApi();

        await host.NotifyAsync("first", CancellationToken.None);
        await host.NotifyAsync("second");
        await host.NotifyAsync("third", CancellationToken.None);

        Assert.Equal(["first", "second", "third"], host.Notifications);
        Assert.Empty(host.Navigations);
    }

    [Fact]
    public async Task NavigateToNodeAsync_RecordsNavigationsInCallOrder()
    {
        var host = new RecordingHostCommandApi();

        await host.NavigateToNodeAsync(1024, CancellationToken.None);
        await host.NavigateToNodeAsync(7);
        await host.NavigateToNodeAsync(99, CancellationToken.None);

        Assert.Equal([1024L, 7L, 99L], host.Navigations);
        Assert.Empty(host.Notifications);
    }

    [Fact]
    public async Task CancelledToken_ThrowsWithoutRecording()
    {
        var host = new RecordingHostCommandApi();
        await host.NotifyAsync("kept");
        await host.NavigateToNodeAsync(1);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            host.NotifyAsync("cancelled", cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            host.NavigateToNodeAsync(2, cancellation.Token));

        Assert.Equal(["kept"], host.Notifications);
        Assert.Equal([1L], host.Navigations);
    }
}
