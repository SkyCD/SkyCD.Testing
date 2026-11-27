using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Menu;

namespace SkyCD.Testing;

/// <summary>Captures host command requests for assertions in standalone plugin tests.</summary>
public sealed class RecordingHostCommandApi : IHostCommandApi
{
    private readonly List<long> navigations = [];
    private readonly List<string> notifications = [];

    public IReadOnlyList<long> Navigations => navigations;
    public IReadOnlyList<string> Notifications => notifications;

    public Task NavigateToNodeAsync(long nodeId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        navigations.Add(nodeId);
        return Task.CompletedTask;
    }

    public Task NotifyAsync(string message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        notifications.Add(message);
        return Task.CompletedTask;
    }
}
