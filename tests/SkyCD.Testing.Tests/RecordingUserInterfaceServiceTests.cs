using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Testing;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class RecordingUserInterfaceServiceTests
{
    [Fact]
    public async Task NotifyAsync_RecordsNotificationsInCallOrder()
    {
        var host = new RecordingUserInterfaceService();
        await host.NotifyAsync("first", CancellationToken.None);
        await host.NotifyAsync("second");
        await host.NotifyAsync("third", CancellationToken.None);
        Assert.Equal(["first", "second", "third"], host.Notifications);
    }

    [Fact]
    public async Task CancelledToken_ThrowsWithoutRecording()
    {
        var host = new RecordingUserInterfaceService();
        await host.NotifyAsync("kept");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            host.NotifyAsync("cancelled", cancellation.Token));
        Assert.Equal(["kept"], host.Notifications);
    }
}
