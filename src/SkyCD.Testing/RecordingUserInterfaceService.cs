using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.UI;
using SkyCD.SDK.UI.Catalog.Columns;
using SkyCD.SDK.UI.Configuration;
using SkyCD.SDK.UI.StatusBar;

namespace SkyCD.Testing;

/// <summary>Captures host notifications for assertions in standalone plugin tests.</summary>
public sealed class RecordingUserInterfaceService : IUserInterfaceService
{
    private readonly List<string> notifications = [];

    public IReadOnlyList<string> Notifications => notifications;
    public IReadOnlyList<IDetailsColumn> AvailableDetailsColumns => [];
    public IReadOnlyDictionary<string, IPluginConfigurationPage> AvailableConfigurationPages { get; } =
        new Dictionary<string, IPluginConfigurationPage>();

    public Task NotifyAsync(string message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        notifications.Add(message);
        return Task.CompletedTask;
    }

    public IDisposable ShowStatusMessage(string text) => new StatusProgress();

    public IStatusBarProgress ShowStatusProgressBar(double? maximum = null, string? text = null) => new StatusProgress();

    private sealed class StatusProgress : IStatusBarProgress
    {
        public void Report(double value) { }
        public void Dispose() { }
    }
}
