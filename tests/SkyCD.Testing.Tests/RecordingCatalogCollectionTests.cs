using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Database.Catalog.Items;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class RecordingCatalogCollectionTests
{
    [Fact]
    public async Task SelectItemAsync_RecordsSelectionsAndReportsMissingItems()
    {
        using var catalog = new InMemoryCatalogRepository([new CatalogItem("present", "Present", CatalogItemKind.File)]);
        var catalogs = new RecordingCatalogCollection(catalog);
        Assert.True(await catalogs.SelectItemAsync("present"));
        Assert.False(await catalogs.SelectItemAsync("missing"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => catalogs.SelectItemAsync("cancelled", new CancellationToken(true)));
        Assert.Equal(["present", "missing"], catalogs.Selections);
    }
}
